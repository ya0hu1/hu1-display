using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Hu1.IpadLab {
    internal static class Pattern {
        internal const int Width=160, Height=90, Frames=50, FrameBytes=Width*Height*4;
        // RGBX with a moving white stripe. Intentionally no API for accepting desktop pixels or files.
        internal static void Fill(byte[] b,int seq) {
            int[] colors={0xdddd00,0x00cccc,0x00aa00,0xcc00cc,0xdd1111,0x2222dd,0x555555,0x111111};
            for(int y=0,i=0;y<Height;y++) for(int x=0;x<Width;x++,i+=4) {
                int rgb=(x+Width-seq*3%Width)%Width<5 ? 0xffffff : colors[x*8/Width];
                b[i]=(byte)(rgb>>16);b[i+1]=(byte)(rgb>>8);b[i+2]=(byte)rgb;b[i+3]=255;
            }
        }
        internal static bool ValidCode(string code) { return code!=null && code.Length==6 && code.All(c=>c>='0' && c<='9'); }
        internal static void Send(Stream s,string code,Action<int> ack,bool paced) {
            if(!ValidCode(code)) throw new ArgumentException("Enter the six digits shown by this receiver.");
            if(Encoding.ASCII.GetString(UsbMux.ReadExact(s,8))!="HUIR0001") throw new InvalidDataException("This is not the hu1 iPad test receiver.");
            var digits=Encoding.ASCII.GetBytes(code); s.Write(digits,0,digits.Length);
            if(Encoding.ASCII.GetString(UsbMux.ReadExact(s,2))!="OK") throw new InvalidDataException("Receiver rejected the code. Start a new test on iPad.");
            var frame=new byte[FrameBytes];var header=new byte[4];var watch=Stopwatch.StartNew();
            for(int i=1;i<=Frames;i++) {
                if(watch.ElapsedMilliseconds>30000) throw new TimeoutException("Pattern session exceeded 30 seconds.");
                Fill(frame,i);UsbMux.Put(header,0,(uint)i);s.Write(header,0,4);s.Write(frame,0,frame.Length);
                if(UsbMux.U32(UsbMux.ReadExact(s,4),0)!=i) throw new InvalidDataException("Wrong preview acknowledgement.");
                ack(i);
                if(paced && i!=Frames) Thread.Sleep(100);
            }
        }
    }
}
