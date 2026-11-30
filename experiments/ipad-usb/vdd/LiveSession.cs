using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Hu1.IpadLab {
    // A cycle is a full RGBX image or an idle heartbeat; either must be acknowledged.
    internal static class LiveSession {
        internal const int Width=960, Height=540, Bytes=Width*Height*4;
        internal const string Greeting="HUIL0001";
        internal const uint Idle=0x80000000;
        internal sealed class Counts { internal long Images, Heartbeats, PayloadBytes; internal string Report; }

        static bool Identical(byte[] current, byte[] previous) {
            if(previous==null)return false;
            for(int i=0;i<current.Length;i++)if(current[i]!=previous[i])return false;
            return true;
        }
        static void ExpectEcho(Stream s,uint tag) {
            if(UsbMux.U32(UsbMux.ReadExact(s,4),0)!=tag)throw new InvalidDataException("持续会话回执不符，已停止。");
        }
        internal static Counts Run(Stream s,Func<byte[]> capture,Func<bool> stop,Action<Counts> progress,bool pace,LivePacing pacing=null,bool compact=false) {
            byte[] previous=null,header=new byte[4]; var counts=new Counts(); var window=new LiveWindow();
            if(pacing==null)pacing=new LivePacing();
            uint seq=1; int idleRun=0; var codec=compact?new CompactFrame():null; var prefix=new byte[4];
            try {
                while(!stop()) {
                    int target=pacing.Target; long start=Stopwatch.GetTimestamp(); window.Begin(target,start);
                    byte[] pixels=capture();
                    if(pixels==null || pixels.Length!=Bytes)throw new InvalidDataException("持续画面尺寸不匹配。");
                    bool idle=Identical(pixels,previous); uint tag=idle?seq|Idle:seq;
                    if(stop())break; // do not publish a pending capture after a stop request
                    long captured=Stopwatch.GetTimestamp();
                    int size=idle?0:(compact?codec.Encode(pixels):pixels.Length);
                    if(compact && !idle && stop())break;
                    long encoded=Stopwatch.GetTimestamp();
                    UsbMux.Put(header,0,tag); s.Write(header,0,4);
                    if(!idle){
                        if(compact){UsbMux.Put(prefix,0,(uint)size);s.Write(prefix,0,4);}
                        s.Write(compact?codec.Payload:pixels,0,size);
                    }
                    long written=Stopwatch.GetTimestamp();
                    byte[] timings=null;
                    if(compact && !idle){
                        timings=UsbMux.ReadExact(s,16);
                        if(UsbMux.U32(timings,0)!=tag)throw new InvalidDataException("压缩画面回执不符。");
                    }else ExpectEcho(s,tag);
                    long acknowledged=Stopwatch.GetTimestamp();
                    if(idle){counts.Heartbeats++; idleRun=Math.Min(16,idleRun+1);}
                    else {
                        if(previous==null)previous=new byte[Bytes];
                        Buffer.BlockCopy(pixels,0,previous,0,Bytes); counts.Images++; counts.PayloadBytes+=size; idleRun=0;
                    }
                    if(counts.Images==1 && counts.Heartbeats==0)progress(counts); // first ACK, no rate yet
                    seq=seq==0x7fffffff?1:seq+1;
                    long beforeWait=Stopwatch.GetTimestamp();
                    if(pace) {
                        long due=start+(Stopwatch.Frequency*pacing.IntervalMs(idleRun)+999)/1000;
                        while(!stop() && pacing.Target==target) {
                            long left=due-Stopwatch.GetTimestamp(); if(left<=0)break;
                            Thread.Sleep((int)Math.Min(25,(left*1000+Stopwatch.Frequency-1)/Stopwatch.Frequency));
                        }
                    }
                    long end=Stopwatch.GetTimestamp();
                    if(timings!=null)window.Compact(size,encoded-captured,timings);
                    counts.Report=window.Add(idle,captured-start,written-encoded,acknowledged-written,end-beforeWait,end);
                    if(counts.Report!=null)progress(counts);
                }
                UsbMux.Put(header,0,0); s.Write(header,0,4); ExpectEcho(s,0);
                return counts;
            } finally {if(codec!=null)codec.Dispose();if(previous!=null)Array.Clear(previous,0,previous.Length);}
        }
        internal static void Interactive(Stream s,Func<byte[]> capture,bool compact=false) {
            int requested=0; var pacing=new LivePacing();
            ConsoleCancelEventHandler cancel=(sender,e)=>{e.Cancel=true;Interlocked.Exchange(ref requested,1);};
            Func<bool> stop=()=>{
                if(Interlocked.CompareExchange(ref requested,0,0)!=0)return true;
                if(Console.KeyAvailable){
                    var key=Console.ReadKey(true).Key;
                    if(key==ConsoleKey.Q || key==ConsoleKey.Escape)Interlocked.Exchange(ref requested,1);
                    else if(key==ConsoleKey.D1 || key==ConsoleKey.NumPad1 || key==ConsoleKey.D2 || key==ConsoleKey.NumPad2){
                        pacing.Smooth=key==ConsoleKey.D2 || key==ConsoleKey.NumPad2; pacing.Fast=false;
                        Console.WriteLine("目标切换为 {0} fps。",pacing.Target);
                    }
                    else if(compact && (key==ConsoleKey.D3 || key==ConsoleKey.NumPad3)){
                        pacing.Smooth=pacing.Fast=true;Console.WriteLine("压缩模式目标 20 fps。");
                    }
                }
                return Interlocked.CompareExchange(ref requested,0,0)!=0;
            };
            Console.CancelKeyPress+=cancel;
            try {
                Console.WriteLine("已连接。将普通窗口拖入所选扩展屏；本窗口 1=省电 4，2=流畅 12（默认），Q/Esc 结束。ack_fps 是变化图回执率，不是面板刷新率。");
                if(compact)Console.WriteLine("已启用无损压缩。按 3 可试 20 fps；按 2 回到 12 作对比。");
                var total=Run(s,capture,stop,c=>Console.WriteLine("LIVE images={0} idle={1} {2}",c.Images,c.Heartbeats,c.Report),true,pacing,compact);
                Console.WriteLine("STOP ACK images={0} idle={1}",total.Images,total.Heartbeats);
            } finally {Console.CancelKeyPress-=cancel;}
        }
    }
}
