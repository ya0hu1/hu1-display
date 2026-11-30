using System;
using System.Linq;
using System.Text;
namespace Hu1.IpadLab {
    internal static class VideoProbe {
        static uint[] Routes(){using(var c=UsbMux.Open())return UsbMux.Inspect(c.GetStream()).Usb;}
        static int Main(string[] args){Console.OutputEncoding=new UTF8Encoding(false);
            try{
                var ids=Routes();Console.WriteLine("USB 临时编号："+String.Join(", ",ids));
                if(args.SequenceEqual(new[]{"--list"}))return 0;
                bool explicitUsb=args.Length==2 && args[0]=="--usb";
                if(!explicitUsb && args.Length!=0)throw new ArgumentException("Hu1.Video60 [--list | --usb USB_HANDLE]");
                if(ids.Length==0)throw new InvalidOperationException("Apple USB 路由为空，请先检查 Apple 设备。");
                if(!explicitUsb)Console.Write("输入所选 USB 编号（回车取消）：");
                string choice=explicitUsb?args[1]:Console.ReadLine();if(String.IsNullOrEmpty(choice))return 0;
                uint id;if(!uint.TryParse(choice,out id)||!ids.Contains(id))throw new ArgumentException("必须选择列出的 USB 设备。");
                Console.WriteLine("仅发送内置动态测试图，不采集桌面。保持 Carnets 前台，运行 Hu1-Video60.ipynb。");
                Console.Write("输入该笔记本显示的六位实验码（不回显，回车取消）：");var s=new StringBuilder();
                while(true){var k=Console.ReadKey(true);if(k.Key==ConsoleKey.Enter)break;
                    if(k.Key==ConsoleKey.Backspace && s.Length>0)s.Length--;else if(k.KeyChar>='0' && k.KeyChar<='9' && s.Length<7)s.Append(k.KeyChar);}
                Console.WriteLine();if(s.Length==0)return 0;if(!Pattern.ValidCode(s.ToString()))throw new ArgumentException("需要六位实验码");
                if(!Routes().Contains(id))throw new InvalidOperationException("USB 路由已变化");
                using(var c=UsbMux.Open()){var wire=c.GetStream();UsbMux.Tunnel(wire,id);FragmentFeed.Send(wire,s.ToString());}return 0;
            }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}
        }
    }
}
