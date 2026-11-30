using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace Hu1.IpadLab {
    internal sealed class FrameClock:IDisposable {
        [DllImport("kernel32",CharSet=CharSet.Unicode)]static extern IntPtr CreateWaitableTimerEx(IntPtr a,string name,int flags,int rights);
        [DllImport("kernel32")]static extern bool SetWaitableTimer(IntPtr t,ref long due,int period,IntPtr cb,IntPtr arg,bool resume);
        [DllImport("kernel32")]static extern uint WaitForSingleObject(IntPtr t,uint ms);
        [DllImport("kernel32")]static extern bool CloseHandle(IntPtr t);
        readonly IntPtr timer=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x100002);readonly Stopwatch time=Stopwatch.StartNew();
        internal int Slot {get{return (int)(time.ElapsedTicks*60/Stopwatch.Frequency);}}
        internal void Wait(int slot){while(Slot<slot){
            long ticks=(Stopwatch.Frequency*slot+59)/60-time.ElapsedTicks;if(ticks<=0)break;
            long due=-Math.Max(1,ticks*10000000/Stopwatch.Frequency);
            if(timer!=IntPtr.Zero && SetWaitableTimer(timer,ref due,0,IntPtr.Zero,IntPtr.Zero,false)){
                if(WaitForSingleObject(timer,1000)!=0)throw new TimeoutException("帧时钟超时。");
            }else Thread.Sleep(Math.Max(1,(int)(-due/10000)));
        }}
        public void Dispose(){if(timer!=IntPtr.Zero)CloseHandle(timer);}
    }
    internal static class Color420 {
        // Limited-range BT.601. Average each 2x2 block for chroma; X is not alpha.
        internal static void Convert(byte[] rgb,byte[] yuv,int w,int h){
            if(w<2 || h<2 || (w%2+h%2)!=0 || rgb.LongLength!=4L*w*h || yuv.LongLength!=3L*w*h/2)throw new ArgumentException("NV12 size");
            for(int y=0,uv=w*h;y<h;y+=2)for(int x=0;x<w;x+=2){
                int idx=y*w+x, r=0,g=0,b=0;
                for(int k=0;k<2;k++){int p=idx+k*w;for(int dx=0;dx<2;dx++,p++){
                    int i=p*4,rr=rgb[i],gg=rgb[i+1],bb=rgb[i+2];r+=rr;g+=gg;b+=bb;
                    yuv[p]=(byte)(16+((66*rr+129*gg+25*bb+128)>>8));
                }}
                yuv[uv++]=(byte)(128+((-38*r-74*g+112*b+512)>>10));yuv[uv++]=(byte)(128+((112*r-94*g-18*b+512)>>10));
            }
        }
    }
}
