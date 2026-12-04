using System;
using System.Diagnostics;
using System.Linq;
namespace Hu1.IpadLab {
    // Deliberately no USB/HTTP/file output: benchmark only an explicitly selected eligible route.
    class VddBench {
        [MTAThread]static int Main(string[] args){try{
            if(args.Length<1 || args.Length>2 || !Inventory.SetProcessDpiAwarenessContext(new IntPtr(-4)))return 2;
            var quality=DesktopQuality.Smooth;
            if(args.Length==2){
                if(args[1]=="1080")quality=DesktopQuality.FullHd;
                else if(args[1]=="1440")quality=DesktopQuality.QuadHd;
                else return 2;
            }
            var all=Inventory.Read();var selected=all.Single(r=>Route.Eligible(all,r) && r.Name.Substring(4)==args[0]);
            if(!quality.FitsSource(selected))return 2;
            Checks.Marker(all,selected,true);
            int target=4*quality.Fps;
            using(var dc=new Capture(all,selected,true,true,quality.Width,quality.Height))using(var enc=new MfEncoder(quality))using(var clock=new FrameClock(quality.Fps)){
                long a=0,b=0,c=0;int frames=0;var nv=new byte[quality.Width*quality.Height*3/2];
                for(long next=0;next<target;){clock.Wait(next);long slot=Math.Max(clock.Slot,next);if(slot>=target)break;
                    long t=Stopwatch.GetTimestamp();var rgb=dc.Read(false);long cap=Stopwatch.GetTimestamp();
                    Color420.Convert(rgb,nv,quality.Width,quality.Height,quality!=DesktopQuality.Smooth,true);
                    long col=Stopwatch.GetTimestamp();enc.Encode(nv,slot);long end=Stopwatch.GetTimestamp();
                    a+=cap-t;b+=col-cap;c+=end-col;frames++;next=slot+1;}
                double ms=1000.0/Stopwatch.Frequency/frames;
                Console.WriteLine("4s VDD-only {0}x{1}: actual={2}/{3} capture_ms={4:F1} convert_ms={5:F1} encode_ms={6:F1}; no transmission or recording",quality.Width,quality.Height,frames,target,a*ms,b*ms,c*ms);
            }return 0;}catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
    }
}
