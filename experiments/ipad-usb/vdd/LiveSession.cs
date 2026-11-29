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
        internal sealed class Counts { internal long Images, Heartbeats; }

        static bool Identical(byte[] current, byte[] previous) {
            if(previous==null)return false;
            for(int i=0;i<current.Length;i++)if(current[i]!=previous[i])return false;
            return true;
        }
        static void ExpectEcho(Stream s,uint tag) {
            if(UsbMux.U32(UsbMux.ReadExact(s,4),0)!=tag)throw new InvalidDataException("持续会话回执不符，已停止。");
        }
        internal static Counts Run(Stream s,Func<byte[]> capture,Func<bool> stop,Action<Counts> progress,bool pace) {
            byte[] previous=null,header=new byte[4]; var counts=new Counts(); var report=Stopwatch.StartNew();
            uint seq=1; int idleRun=0;
            try {
                while(!stop()) {
                    var cycle=Stopwatch.StartNew(); byte[] pixels=capture();
                    if(pixels==null || pixels.Length!=Bytes)throw new InvalidDataException("持续画面尺寸不匹配。");
                    bool idle=Identical(pixels,previous); uint tag=idle?seq|Idle:seq;
                    if(stop())break; // do not publish a pending capture after a stop request
                    UsbMux.Put(header,0,tag); s.Write(header,0,4);
                    if(!idle)s.Write(pixels,0,pixels.Length);
                    ExpectEcho(s,tag);
                    if(idle){counts.Heartbeats++; idleRun=Math.Min(8,idleRun+1);}
                    else {
                        if(previous==null)previous=new byte[Bytes];
                        Buffer.BlockCopy(pixels,0,previous,0,Bytes); counts.Images++; idleRun=0;
                    }
                    if((counts.Images==1 && counts.Heartbeats==0) || report.ElapsedMilliseconds>=10000){progress(counts);report.Restart();}
                    seq=seq==0x7fffffff?1:seq+1;
                    if(pace) {
                        int interval=idleRun>=8?500:250;
                        while(cycle.ElapsedMilliseconds<interval && !stop())Thread.Sleep(25);
                    }
                }
                UsbMux.Put(header,0,0); s.Write(header,0,4); ExpectEcho(s,0);
                return counts;
            } finally {if(previous!=null)Array.Clear(previous,0,previous.Length);}
        }
        internal static void Interactive(Stream s,Func<byte[]> capture) {
            int requested=0;
            ConsoleCancelEventHandler cancel=(sender,e)=>{e.Cancel=true;Interlocked.Exchange(ref requested,1);};
            Func<bool> stop=()=>{
                if(Interlocked.CompareExchange(ref requested,0,0)!=0)return true;
                if(Console.KeyAvailable){var key=Console.ReadKey(true).Key;if(key==ConsoleKey.Q || key==ConsoleKey.Escape)Interlocked.Exchange(ref requested,1);}
                return Interlocked.CompareExchange(ref requested,0,0)!=0;
            };
            Console.CancelKeyPress+=cancel;
            try {
                Console.WriteLine("已连接。将普通窗口拖入所选扩展屏；在此窗口按 Q 或 Esc 结束。");
                var total=Run(s,capture,stop,c=>Console.WriteLine("LIVE images={0} idle={1}",c.Images,c.Heartbeats),true);
                Console.WriteLine("STOP ACK images={0} idle={1}",total.Images,total.Heartbeats);
            } finally {Console.CancelKeyPress-=cancel;}
        }
    }
}
