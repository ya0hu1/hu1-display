using System;
using System.Diagnostics;
using System.Globalization;

namespace Hu1.IpadLab {
    // No timer-resolution changes, busy waiting or capture backlog. This is a ceiling, not a promise.
    internal sealed class LivePacing {
        internal bool Smooth=true;
        internal int Target {get{return Smooth?12:4;}}
        internal int IntervalMs(int unchanged) {
            if(!Smooth)return unchanged>=8?500:250;
            if(unchanged>=16)return 250;
            return unchanged>=8?125:84;
        }
    }
    // Clock boundaries are on the sender. ACK includes the receiver's notebook submission, not panel scanout.
    internal sealed class LiveWindow {
        long start,images,idle,capture,write,ack,wait;
        int target;
        internal void Begin(int fps,long now){
            if(fps==target)return;
            target=fps;start=now;images=idle=capture=write=ack=wait=0;
        }
        internal string Add(bool same,long captureTicks,long writeTicks,long ackTicks,long waitTicks,long end){
            capture+=captureTicks; wait+=waitTicks;
            if(same)idle++;else{images++;write+=writeTicks;ack+=ackTicks;}
            double seconds=(end-start)/(double)Stopwatch.Frequency;
            if(seconds<3)return null;
            double tick=1000.0/Stopwatch.Frequency, cycles=images+idle;
            string text=String.Format(CultureInfo.InvariantCulture,
                "target={0} ack_fps={1:F1} frames={2} heartbeats={3} capture_ms={4:F1} write_ms={5} ack_ms={6} wait_ms={7:F1}",
                target,images/seconds,images,idle,capture*tick/cycles,
                images==0?"-":(write*tick/images).ToString("F1",CultureInfo.InvariantCulture),
                images==0?"-":(ack*tick/images).ToString("F1",CultureInfo.InvariantCulture),wait*tick/cycles);
            start=end;images=idle=capture=write=ack=wait=0;
            return text;
        }
    }
}
