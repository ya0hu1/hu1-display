using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace Hu1.IpadLab {
    internal static class Checks {
        static Route Row(bool v){return new Route{Name=v?@"\\.\DISPLAY5":@"\\.\DISPLAY1",Monitor=v?@"\\?\DISPLAY#MTT1337#test":"physical",Source=v?"s2":"s1",Target=v?"t2":"t1",X=v?-1920:0,Y=0,W=1920,H=1080,Primary=!v};}
        static void Check(bool yes,string label){if(!yes)throw new Exception("FAIL: "+label);Console.WriteLine("PASS: "+label);}
        internal static int Run(){
            var p=Row(false); var v=Row(true); var all=new[]{p,v};
            Check(Route.Eligible(all,v),"independent negative-coordinate VDD");
            Check(!Route.Eligible(all,p),"never physical primary");
            v.Primary=true; Check(!Route.Eligible(all,v),"reject primary VDD");v.Primary=false;
            v.X=-100;Check(!Route.Eligible(all,v),"reject overlap");v.X=-1920;
            v.Source=p.Source;Check(!Route.Eligible(all,v),"reject shared source");v.Source="s2";
            v.Monitor="physical2";Check(!Route.Eligible(all,v),"reject non-primary physical monitor");v.Monitor=Row(true).Monitor;
            Route.RequireUnchanged(all,new[]{Row(true),Row(false)});Check(true,"enumeration order irrelevant");
            var changed=Row(true);changed.X--;var rebind=Row(true);rebind.Target="changed";var primary=Row(true);primary.Primary=true;
            foreach(var after in new[]{new[]{p}, new[]{p,changed},new[]{p,rebind},new[]{p,primary}}){
                bool stopped=false;try{Route.RequireUnchanged(all,after);}catch(InvalidOperationException){stopped=true;}
                Check(stopped,"stop on target removal, move, rebind or primary change");}
            // Portrait source in a letterboxed output: no pointer from adjacent displays or into the bars.
            var portrait=Row(true);portrait.W=1080;portrait.H=1920;portrait.X=-1080;
            const int scaledW=304, scaledH=540; int left=(LiveSession.Width-scaledW)/2;
            var px=new byte[LiveSession.Bytes];for(int i=0;i<px.Length;i++)px[i]=128;
            CursorMark.Draw(px,portrait,scaledW,scaledH,0,0);
            Check(Array.TrueForAll(px,b=>b==128),"pointer on adjacent screen omitted");
            CursorMark.Draw(px,portrait,scaledW,scaledH,-1080,0);
            Check(px[4*left]==0 && px[4*(left-1)]==128,"map negative source origin into image, not left bar");
            CursorMark.Draw(px,portrait,scaledW,scaledH,-1,1919);
            int end=4*((LiveSession.Height-1)*LiveSession.Width+left+scaledW-1);
            Check(px[end]==0 && px[end+4]==128,"clip pointer at bottom right of scaled image");
            const int wideWidth=2560,wideHeight=1440,portraitWidth=810;
            var large=new byte[wideWidth*wideHeight*4];
            CursorMark.Draw(large,portrait,portraitWidth,wideHeight,-1080,960,wideWidth,wideHeight);
            int anchor=4*(720*wideWidth+(wideWidth-portraitWidth)/2);
            Check(large[anchor+4*(wideWidth*3+1)]==255 && large[anchor+4*(LiveSession.Width*3+1)]==0,
                  "1440p pointer uses the full canvas stride and letterbox offset");
            var pacing=new LivePacing();
            Check(pacing.Target==12 && pacing.IntervalMs(0)==84,"smooth motion pacing by default");
            Check(pacing.IntervalMs(8)==125 && pacing.IntervalMs(16)==250 && pacing.IntervalMs(0)==84,"back off on idle, reset on motion");
            pacing.Smooth=false;
            Check(pacing.Target==4 && pacing.IntervalMs(0)==250 && pacing.IntervalMs(8)==500,"original low-power pacing");
            var window=new LiveWindow();long f=System.Diagnostics.Stopwatch.Frequency;
            window.Begin(4,0); Check(window.Add(false,0,f,f,0,f)==null,"no FPS from first partial window");
            window.Begin(12,f);window.Add(true,0,0,0,0,2*f);window.Begin(12,2*f);
            string stats=window.Add(false,0,f/100,f/50,0,4*f);
            Check(stats!=null && stats.Contains("ack_fps=0.3 frames=1 heartbeats=1") && stats.Contains("write_ms=10.0 ack_ms=20.0"),"switch resets window; heartbeats not counted as images");
            stats=window.Add(true,0,0,0,0,7*f);
            Check(stats.Contains("ack_fps=0.0 frames=0 heartbeats=1") && stats.Contains("write_ms=- ack_ms=-"),"no fabricated image timings on idle");
            pacing.Smooth=pacing.Fast=true;
            Check(pacing.Target==20 && pacing.IntervalMs(0)==50 && pacing.IntervalMs(16)==250,"compact fast target retains idle backoff");
            var data=new byte[LiveSession.Bytes];new Random(19).NextBytes(data);
            using(var codec=new CompactFrame()){
                int length=codec.Encode(data);var scanlines=new byte[(1+3*LiveSession.Width)*LiveSession.Height];int got=0;
                using(var input=new System.IO.MemoryStream(codec.Payload,0,length))
                using(var inflate=new System.IO.Compression.DeflateStream(input,System.IO.Compression.CompressionMode.Decompress)){
                    int n;while(got<scanlines.Length && (n=inflate.Read(scanlines,got,scanlines.Length-got))>0)got+=n;
                    Check(got==scanlines.Length && inflate.ReadByte()==-1,"bounded high-entropy frame round trip");
                }
                bool equal=true;for(int y=0,i=0,j=0;y<LiveSession.Height;y++){
                    equal &= scanlines[j++]==0;
                    for(int x=0;x<LiveSession.Width;x++,i+=4){for(int ch=0;ch<3;ch++)equal &= data[i+ch]==scanlines[j++];}
                }
                Check(equal,"all RGB channels lossless; skip X and preserve row order");
                Array.Clear(data,0,data.Length);Check(codec.Encode(data)<length,"reuse bounded encoder for a shorter second image");
            }
            window.Begin(20,7*f);var echo=new byte[16];UsbMux.Put(echo,4,2000);UsbMux.Put(echo,8,3000);UsbMux.Put(echo,12,4000);
            window.Compact(1000,f/100,echo);stats=window.Add(false,0,0,0,0,10*f);
            Check(stats.Contains("bytes=1000 encode_ms=10.0 rx_ms=2.0 png_ms=3.0 submit_ms=4.0"),"compact timings in receiver/host units");
            return 0;
        }
        sealed class Patch : Form {protected override bool ShowWithoutActivation {get{return true;}}}
        // No transmission or file output. Show two known colors at the *selected* output center.
        internal static void Marker(Route[] all,Route r,bool live=false){
            int width=live?LiveSession.Width:Session.Width,height=live?LiveSession.Height:Session.Height;
            using(var capture=new Capture(all,r,live,false))using(var f=new Patch()){
                f.FormBorderStyle=FormBorderStyle.None; f.StartPosition=FormStartPosition.Manual;
                f.ShowInTaskbar=false; f.TopMost=true; f.Bounds=new Rectangle(r.X+r.W/2-64,r.Y+r.H/2-64,128,128);
                foreach(var color in new[]{Color.FromArgb(48,180,92),Color.FromArgb(221,64,145)}){
                    Route.RequireUnchanged(all,Inventory.Read()); f.BackColor=color; if(!f.Visible)f.Show(); f.Refresh(); Application.DoEvents();Thread.Sleep(350);
                    byte[] b=capture.Read(); int i=4*((height/2)*width+width/2);
                    if(Math.Abs(b[i]-color.R)>3 || Math.Abs(b[i+1]-color.G)>3 || Math.Abs(b[i+2]-color.B)>3)
                        throw new InvalidOperationException("标记颜色不匹配，未验证屏幕绑定。不记录像素。");
                }
            } Console.WriteLine("PASS: selected VDD displayed two local marker colors; no USB, images or files emitted.");
        }
    }
}
