using System;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Hu1.IpadLab {
    internal static class Preview {
        static uint[] Usb(){using(var c=UsbMux.Open())return UsbMux.Inspect(c.GetStream()).Usb;}
        static string Code(){
            var s=new StringBuilder();
            while(true){var key=Console.ReadKey(true);if(key.Key==ConsoleKey.Enter){Console.WriteLine();return s.ToString();}
                if(key.Key==ConsoleKey.Backspace && s.Length>0)s.Length--;
                else if(key.KeyChar>='0' && key.KeyChar<='9' && s.Length<7)s.Append(key.KeyChar);}
        }
        [STAThread] static int Main(string[] args) {
            Console.OutputEncoding=new UTF8Encoding(false);
            try {
                if(args.SequenceEqual(new[]{"--self-test"}))return Checks.Run();
                bool demo=args.Length==3 && args[0]=="--demo";
                bool compact=(args.Length==1 || args.Length==3) && args[0]=="--compact";
                bool live=compact || ((args.Length==1 || args.Length==3) && args[0]=="--live");
                bool explicitTargets=demo || (live && args.Length==3);
                bool list=args.SequenceEqual(new[]{"--list"});
                bool marker=args.Length==2 && (args[0]=="--marker-test" || args[0]=="--live-marker-test");
                if(args.Length!=0 && !list && !marker && !demo && !live)throw new ArgumentException("Hu1.VddPreview [--list | --compact [DISPLAYn USB_HANDLE] | --live [DISPLAYn USB_HANDLE] | --marker-test DISPLAYn | --demo DISPLAYn USB_HANDLE | --self-test]");
                if(!Inventory.SetProcessDpiAwarenessContext(new IntPtr(-4)))throw new InvalidOperationException("无法启用物理像素坐标，不采集。");
                var all=Inventory.Read(); var candidates=all.Where(r=>Route.Eligible(all,r)).ToArray();
                Console.WriteLine("可采集的独立非主屏 MttVDD："+candidates.Length);
                foreach(var r in candidates)Console.WriteLine("{0}  {1}×{2}  ({3},{4})",r.Name.Substring(4),r.W,r.H,r.X,r.Y);
                if(list)return 0;
                if(candidates.Length==0)throw new InvalidOperationException("没有可采集屏幕。请先在 Windows 启用独立扩展的 MttVDD。");
                if(!marker && !explicitTargets)Console.Write("仅发送所选虚拟屏，请输入上列 DISPLAY 编号全名（例如 DISPLAY5；回车取消）：");
                string name=(marker || explicitTargets)?args[1]:Console.ReadLine(); if(String.IsNullOrEmpty(name))return 0;
                var selected=candidates.SingleOrDefault(r=>String.Equals(r.Name.Substring(4),name,StringComparison.OrdinalIgnoreCase));
                if(selected==null)throw new ArgumentException("没有选择列表中的虚拟屏。");
                if(marker){Checks.Marker(all,selected,args[0]=="--live-marker-test");return 0;}
                var ids=Usb(); if(ids.Length==0)throw new InvalidOperationException("没有 USB 设备，请在 Apple 设备中检查连接。");
                if(!explicitTargets) Console.Write("已列出 USB 临时编号 ["+String.Join(", ",ids)+"]。输入目标编号（回车取消）：");
                string chosen=explicitTargets?args[2]:Console.ReadLine(); if(String.IsNullOrEmpty(chosen))return 0;
                uint id; if(!uint.TryParse(chosen,NumberStyles.None,CultureInfo.InvariantCulture,out id) || !ids.Contains(id))throw new ArgumentException("必须选择列出的 USB 编号。");
                string notebook=compact?"Hu1-Compact.ipynb":live?"Hu1-Live.ipynb":"Hu1-VddPreview.ipynb";
                Console.WriteLine("USB 编号：{0}。请在 iPad 的 Carnets 中运行 {1}，保持前台。",id,notebook);
                Console.WriteLine("将显示 {0} 的桌面，{1}。请移走敏感窗口；Carnets 可能自动保存输出。",name,
                    live?"持续到按 Q / Esc 或断开":"最多 60 帧");
                Console.Write("输入 {0} 当前显示的六位实验码（不回显，回车取消）：",notebook);
                string code=Code(); if(code.Length==0)return 0;
                if(!Usb().Contains(id))throw new InvalidOperationException("USB 路由已变化。");
                using(var c=UsbMux.Open()) {
                    var s=c.GetStream(); UsbMux.Tunnel(s,id); Session.Pair(s,code,compact?CompactFrame.Greeting:live?LiveSession.Greeting:"HUIV0001");
                    using(var source=new Capture(all,selected,live))
                    using(var card=demo?new DemoCard(selected):null) {
                        if(live){LiveSession.Interactive(s,source.Read,compact);return 0;}
                        int seq=0;
                        Session.StreamFrames(s,()=>{
                            if(card!=null){Route.RequireUnchanged(all,Inventory.Read());card.UpdateCount(++seq);}
                            return source.Read();
                        },n=>{
                        if(n==1 || n%10==0)Console.WriteLine("ACK {0}/{1}",n,Session.Frames);},true);
                    }
                }
                Console.WriteLine("本轮结束。回执代表提交到笔记本，请另行核对屏上窗口。"); return 0;
            } catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
        }
    }
}
