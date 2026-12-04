using System;
using System.Runtime.InteropServices;

namespace Hu1.IpadLab {
    // Only a named output DC. Never GetDC(NULL), CreateDC("DISPLAY", null), or virtual-screen coordinates.
    internal sealed class Capture : IDisposable {
        [StructLayout(LayoutKind.Sequential)] struct Dib {
            internal uint Size; internal int Width,Height; internal ushort Planes,Bits;
            internal uint Compression,ImageSize; internal int XPels,YPels; internal uint Used,Important;
        }
        [DllImport("gdi32", CharSet=CharSet.Unicode)] static extern IntPtr CreateDC(string driver,string device,IntPtr port,IntPtr mode);
        [DllImport("gdi32")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32")] static extern IntPtr CreateDIBSection(IntPtr dc,ref Dib info,uint usage,out IntPtr bits,IntPtr section,uint offset);
        [DllImport("gdi32")] static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32")] static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32")] static extern int GetDeviceCaps(IntPtr dc,int index);
        [DllImport("gdi32")] static extern bool StretchBlt(IntPtr dst,int x,int y,int w,int h,IntPtr src,int sx,int sy,int sw,int sh,uint rop);
        [DllImport("gdi32")] static extern bool BitBlt(IntPtr dst,int x,int y,int w,int h,IntPtr src,int sx,int sy,uint rop);
        [DllImport("gdi32")] static extern bool GdiFlush();
        IntPtr output,memory,bitmap,previous,pixels;
        readonly Route selected;
        readonly Route[] baseline;
        readonly byte[] rgbx;
        readonly int w,h,width,height;
        readonly bool cursor;
        internal Capture(Route[] baseline, Route selected, bool live=false,bool showCursor=true,int canvasWidth=0,int canvasHeight=0) {
            cursor=live && showCursor;
            width=canvasWidth==0?(live?LiveSession.Width:Session.Width):canvasWidth;
            height=canvasHeight==0?(live?LiveSession.Height:Session.Height):canvasHeight;
            rgbx=new byte[width*height*4];
            if(!Route.Eligible(baseline,selected)) throw new InvalidOperationException("非独立 MttVDD，未采集。");
            this.selected=selected; this.baseline=baseline;
            Route.RequireUnchanged(baseline,Inventory.Read());
            try {
                output=CreateDC(selected.Name,selected.Name,IntPtr.Zero,IntPtr.Zero);
                if(output==IntPtr.Zero || GetDeviceCaps(output,8)!=selected.W || GetDeviceCaps(output,10)!=selected.H)
                    throw new InvalidOperationException("无法绑定所选显示器的专属 DC 或尺寸不符。");
                memory=CreateCompatibleDC(output);
                if(memory==IntPtr.Zero) throw new InvalidOperationException("创建帧缓冲失败。");
                var d=new Dib{Size=(uint)Marshal.SizeOf(typeof(Dib)),Width=width,Height=-height,Planes=1,Bits=32};
                bitmap=CreateDIBSection(output,ref d,0,out pixels,IntPtr.Zero,0);
                if(bitmap==IntPtr.Zero || pixels==IntPtr.Zero)throw new InvalidOperationException("创建像素缓冲失败。");
                previous=SelectObject(memory,bitmap);
                if(previous==IntPtr.Zero || previous==new IntPtr(-1))throw new InvalidOperationException("绑定帧缓冲失败。");
                Marshal.Copy(rgbx,0,pixels,rgbx.Length); // clear letterbox
                double scale=Math.Min((double)width/selected.W,(double)height/selected.H);
                w=Math.Max(1,(int)Math.Round(selected.W*scale)); h=Math.Max(1,(int)Math.Round(selected.H*scale));
            } catch { Dispose(); throw; }
        }
        internal byte[] Read(){return Read(true);}
        internal byte[] Read(bool rgba) {
            Route.RequireUnchanged(baseline,Inventory.Read());
            int left=(width-w)/2,top=(height-h)/2;
            bool copied=w==selected.W && h==selected.H?BitBlt(memory,left,top,w,h,output,0,0,0x00CC0020):
                StretchBlt(memory,left,top,w,h,output,0,0,selected.W,selected.H,0x00CC0020);
            if(!copied || !GdiFlush())
                throw new InvalidOperationException("所选屏幕读取失败；没有后备显示器。");
            Marshal.Copy(pixels,rgbx,0,rgbx.Length);
            if(rgba)for(int i=0;i<rgbx.Length;i+=4) { byte b=rgbx[i]; rgbx[i]=rgbx[i+2]; rgbx[i+2]=b; rgbx[i+3]=255; }
            if(cursor)CursorMark.Add(rgbx,selected,w,h,width,height);
            Route.RequireUnchanged(baseline,Inventory.Read()); // discard in-flight frame on change
            return rgbx;
        }
        public void Dispose() {
            if(memory!=IntPtr.Zero && previous!=IntPtr.Zero && previous!=new IntPtr(-1))SelectObject(memory,previous);
            if(bitmap!=IntPtr.Zero)DeleteObject(bitmap); if(memory!=IntPtr.Zero)DeleteDC(memory); if(output!=IntPtr.Zero)DeleteDC(output);
            previous=bitmap=memory=output=IntPtr.Zero; Array.Clear(rgbx,0,rgbx.Length);
        }
    }
}
