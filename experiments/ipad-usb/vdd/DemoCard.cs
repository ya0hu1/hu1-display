using System;
using System.Drawing;
using System.Windows.Forms;

namespace Hu1.IpadLab {
    // This is an ordinary window on the selected Windows desktop, not an encoder overlay.
    internal sealed class DemoCard : Form {
        readonly string name; int count;
        protected override bool ShowWithoutActivation {get{return true;}}
        internal DemoCard(Route r){
            name=r.Name.Substring(4); Text="晖映 USB 验收"; ShowInTaskbar=false; TopMost=true;
            FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual;
            Bounds=new Rectangle(r.X+r.W/6,r.Y+r.H/6,Math.Max(1,2*r.W/3),Math.Max(1,2*r.H/3));
            BackColor=Color.FromArgb(26,52,83); DoubleBuffered=true;
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e); var bounds=ClientRectangle;
            using(var f=new Font(FontFamily.GenericSansSerif,Math.Max(8,bounds.Height/9),GraphicsUnit.Pixel))
            using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center})
                e.Graphics.DrawString("HU1 USB  /  "+name+"\n"+count.ToString("00")+" / 60",f,Brushes.White,bounds,format);
            e.Graphics.FillRectangle(Brushes.MediumAquamarine,0,4*bounds.Height/5,bounds.Width*count/60,Math.Max(1,bounds.Height/18));
        }
        internal void UpdateCount(int n){count=n;if(!Visible)Show();Refresh();Application.DoEvents();}
    }
}
