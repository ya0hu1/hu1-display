using System;
using System.Diagnostics;
using System.Linq;
namespace Hu1.IpadLab {
    // Deliberately no USB/HTTP/file output: benchmark only an explicitly selected eligible route.
    class VddBench {
        [MTAThread]static int Main(string[] args){try{
            if(args.Length!=1 || !Inventory.SetProcessDpiAwarenessContext(new IntPtr(-4)))return 2;
            var all=Inventory.Read();var selected=all.Single(r=>Route.Eligible(all,r) && r.Name.Substring(4)==args[0]);
            Checks.Marker(all,selected,true);
            using(var dc=new Capture(all,selected,true))using(var enc=new MfEncoder())using(var clock=new FrameClock()){
                long a=0,b=0,c=0;int frames=0;var nv=new byte[960*540*3/2];
                for(long next=0;next<240;){clock.Wait(next);long slot=Math.Max(clock.Slot,next);if(slot>=240)break;
                    long t=Stopwatch.GetTimestamp();var rgb=dc.Read();long cap=Stopwatch.GetTimestamp();
                    Color420.Convert(rgb,nv,960,540);long col=Stopwatch.GetTimestamp();enc.Encode(nv,slot);long end=Stopwatch.GetTimestamp();
                    a+=cap-t;b+=col-cap;c+=end-col;frames++;next=slot+1;}
                double ms=1000.0/Stopwatch.Frequency/frames;
                Console.WriteLine("4s VDD-only: actual={0}/240 capture_ms={1:F1} convert_ms={2:F1} encode_ms={3:F1}; no transmission or recording",frames,a*ms,b*ms,c*ms);
            }return 0;}catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
    }
}
