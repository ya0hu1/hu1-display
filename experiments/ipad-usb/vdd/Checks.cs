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
            return 0;
        }
        sealed class Patch : Form {protected override bool ShowWithoutActivation {get{return true;}}}
        // No transmission or file output. Show two known colors at the *selected* output center.
        internal static void Marker(Route[] all,Route r){
            using(var capture=new Capture(all,r))using(var f=new Patch()){
                f.FormBorderStyle=FormBorderStyle.None; f.StartPosition=FormStartPosition.Manual;
                f.ShowInTaskbar=false; f.TopMost=true; f.Bounds=new Rectangle(r.X+r.W/2-64,r.Y+r.H/2-64,128,128);
                foreach(var color in new[]{Color.FromArgb(48,180,92),Color.FromArgb(221,64,145)}){
                    Route.RequireUnchanged(all,Inventory.Read()); f.BackColor=color; if(!f.Visible)f.Show(); f.Refresh(); Application.DoEvents();Thread.Sleep(350);
                    byte[] b=capture.Read(); int i=4*((Session.Height/2)*Session.Width+Session.Width/2);
                    if(Math.Abs(b[i]-color.R)>3 || Math.Abs(b[i+1]-color.G)>3 || Math.Abs(b[i+2]-color.B)>3)
                        throw new InvalidOperationException("标记颜色不匹配，未验证屏幕绑定。不记录像素。");
                }
            } Console.WriteLine("PASS: selected VDD displayed two local marker colors; no USB, images or files emitted.");
        }
    }
}
