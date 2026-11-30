using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;

namespace Hu1.IpadLab {
    // Synthetic-only: no capture API, no user-supplied media path; the matching notebook pins every record.
    internal static class FragmentFeed {
        internal const int Count=256;
        internal static void Send(Stream wire,string code){
            Session.Pair(wire,code,"HUIF0001"); var clock=Stopwatch.StartNew();int previousFrames=0;
            using(var pack=Assembly.GetExecutingAssembly().GetManifestResourceStream("hu1.fixture")){
                if(pack==null)throw new InvalidDataException("Missing embedded fixture");
                for(int seq=0;seq<=Count+1;seq++){
                    int length=0;byte[] bytes=null;
                    if(seq<=Count){
                        length=checked((int)UsbMux.U32(UsbMux.ReadExact(pack,4),0));
                        if(length<1 || length>524288)throw new InvalidDataException("Bad fixture record");
                        bytes=UsbMux.ReadExact(pack,length);
                    }else if(pack.ReadByte()!=-1)throw new InvalidDataException("Unexpected trailing record");
                    if(seq==1)clock.Restart();
                    if(seq>0 && seq<=Count){long left=(seq-1)*250L-clock.ElapsedMilliseconds;
                        if(left < -1000)throw new TimeoutException("发送已积压超过一秒；不突发补发。");
                        if(left>0)Thread.Sleep((int)left);
                    }
                    var header=new byte[8];UsbMux.Put(header,0,(uint)seq);UsbMux.Put(header,4,(uint)length);wire.Write(header,0,8);
                    if(length>0)wire.Write(bytes,0,length);
                    var ack=UsbMux.ReadExact(wire,32);
                    int frames=BitConverter.ToInt32(ack,4),span=BitConverter.ToInt32(ack,8),pos=BitConverter.ToInt32(ack,12),drops=BitConverter.ToInt32(ack,16),first=BitConverter.ToInt32(ack,20),lag=BitConverter.ToInt32(ack,24),ended=BitConverter.ToInt32(ack,28);
                    if(UsbMux.U32(ack,0)!=seq || frames<previousFrames || frames>Math.Min(seq,Count)*15 || span<0 || span>100000 || pos<0 || pos>Math.Min(seq,Count)*250 || first<0 || first>Math.Min(seq,Count) || drops< -1 || drops>10000 || lag<0 || lag>64000 || (ended!=0 && ended!=1))throw new InvalidDataException("Bad player report");
                    previousFrames=frames;
                    if(seq==Count+1 && (ended!=1 || first<1 || first>24 || span<60000 || pos<63000 || frames<2))throw new InvalidDataException("没有在发送中及时开始并持续到结束的播放证据。");
                    if(seq%16==0 || seq==Count+1)Console.WriteLine(String.Format(CultureInfo.InvariantCulture,
                        "{0} part={1} presented={2} wall_ms={3} pos_ms={4} drops={5} first_part={6} peak_lead_ms={7} compositor_fps={8:F2}",
                        seq==Count+1?"PLAY_END":"FEED",seq,frames,span,pos,drops,first,lag,span>0?(frames-1)*1000.0/span:0));
                }
            }
        }
    }
}
