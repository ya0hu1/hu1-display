using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace Hu1.IpadLab {
    internal sealed class ReceiverMismatch:IOException { internal ReceiverMismatch():base("Incompatible receiver; the desktop was not shared."){} }
    internal sealed class CodeRejected:IOException { internal CodeRejected():base("Pairing code rejected; the desktop was not shared."){} }
    internal static class Session {
        internal const int Width=640, Height=360, Frames=60, Bytes=Width*Height*4;
        internal static string Pair(Stream s,string code,params string[] greetings) {
            if(!Pattern.ValidCode(code))throw new ArgumentException("需要六位实验连接码。");
            string actual=Encoding.ASCII.GetString(UsbMux.ReadExact(s,8));
            if(greetings.Length==0?actual!="HUIV0001":Array.IndexOf(greetings,actual)<0)throw new ReceiverMismatch();
            var digits=Encoding.ASCII.GetBytes(code); s.Write(digits,0,digits.Length);
            string result=Encoding.ASCII.GetString(UsbMux.ReadExact(s,2));
            if(result=="NO")throw new CodeRejected();
            if(result!="OK")throw new InvalidDataException("Unexpected pairing response.");
            return actual;
        }
        internal static void StreamFrames(Stream s,Func<byte[]> read,Action<int> ack,bool paced) {
            var header=new byte[4]; var timer=Stopwatch.StartNew();
            for(int i=1;i<=Frames;i++) {
                if(timer.ElapsedMilliseconds>=90000)throw new TimeoutException("本轮预览已超时。");
                var frame=read();
                if(frame==null || frame.Length!=Bytes)throw new InvalidDataException("帧尺寸不符。");
                UsbMux.Put(header,0,(uint)i); s.Write(header,0,4); s.Write(frame,0,frame.Length);
                if(UsbMux.U32(UsbMux.ReadExact(s,4),0)!=i)throw new InvalidDataException("扩展屏回执编号不符。");
                ack(i); if(paced && i!=Frames)Thread.Sleep(500);
            }
        }
    }
}
