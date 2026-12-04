using System;
using System.Runtime.InteropServices;

namespace Hu1.IpadLab {
    // A local high-contrast pointer, not input forwarding or a copy of another app's cursor image.
    internal static class CursorMark {
        [StructLayout(LayoutKind.Sequential)] struct Info {public int Size,Flags; public IntPtr Handle;public int X,Y;}
        [DllImport("user32")] static extern bool GetCursorInfo(ref Info info);
        internal static void Add(byte[] pixels,Route r,int w,int h,int width,int height) {
            Info info=new Info{Size=Marshal.SizeOf(typeof(Info))};
            if(GetCursorInfo(ref info) && info.Flags==1) Draw(pixels,r,w,h,info.X,info.Y,width,height);
        }
        internal static void Draw(byte[] pixels,Route r,int w,int h,int x,int y,int width=LiveSession.Width,int height=LiveSession.Height) {
            long dx=(long)x-r.X,dy=(long)y-r.Y;
            if(dx<0 || dx>=r.W || dy<0 || dy>=r.H)return;
            int left=(width-w)/2, top=(height-h)/2;
            int px=left+(int)(dx*w/r.W), py=top+(int)(dy*h/r.H);
            for(int j=0;j<15 && py+j<top+h;j++) {
                int edge=Math.Min(j,14-j/2);
                for(int i=0;i<=edge && px+i<left+w;i++){
                    int pos=4*((py+j)*width+px+i);
                    byte color=(byte)(i==0 || i==edge || j==14?0:255);
                    pixels[pos]=pixels[pos+1]=pixels[pos+2]=color;
                }
            }
        }
    }
}
