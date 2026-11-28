using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Xml;

namespace Hu1.IpadLab {
    internal static class Probe {
        static UsbMux.Inventory Inspect() { using(var c=UsbMux.Open()) return UsbMux.Inspect(c.GetStream()); }
        static int Run(string[] args) {
            if(args.SequenceEqual(new[]{"--self-test"})) return ProbeTests.Run();
            if(args.SequenceEqual(new[]{"--loopback-self-test"})) return LoopbackTest.Run();
            bool listOnly=args.SequenceEqual(new[]{"--list"});
            if(args.Length!=0 && !listOnly && !(args.Length==2 && args[0]=="--send")) {
                Console.Error.WriteLine("Hu1.IpadProbe [--list | --send USB_HANDLE | --self-test | --loopback-self-test]");return 2;
            }
            var inventory=Inspect();var ids=inventory.Usb;
            Console.WriteLine("Apple USB service OK; routes USB={0}, Network={1}, Unclassified={2}",ids.Length,inventory.Network,inventory.Unclassified);
            Console.WriteLine("USB handles / 临时 USB 编号: "+(ids.Length==0 ? "(none)" : String.Join(", ",ids)));
            Console.WriteLine("USB 候选不是机型或信任证明；Wi-Fi 设备不参与测试。");
            if(listOnly) return 0;
            if(ids.Length==0) throw new IOException("No USB target. Check Apple Devices, cable and unlock state.");
            string selected;
            if(args.Length==2) selected=args[1]; else {Console.Write("选择接收端 USB 编号（回车取消）: ");selected=Console.ReadLine();}
            if(String.IsNullOrEmpty(selected)) return 0;
            uint id;
            if(!UInt32.TryParse(selected,NumberStyles.None,CultureInfo.InvariantCulture,out id) || !ids.Contains(id)) throw new ArgumentException("Choose a listed USB handle.");
            Console.Write("输入 iPad 上 hu1 实验接收端显示的六位连接码（不是系统锁屏密码，回车取消）: ");
            string code=Console.ReadLine(); if(String.IsNullOrEmpty(code)) return 0;
            if(!Pattern.ValidCode(code)) throw new ArgumentException("Invalid receiver code.");
            if(!Inspect().Usb.Contains(id)) throw new IOException("USB handle disappeared; list again.");
            using(var c=UsbMux.Open()) {
                var stream=c.GetStream(); UsbMux.Tunnel(stream,id);
                Pattern.Send(stream,code,n=>{if(n==1 || n%10==0) Console.WriteLine("已收到预览回执 ACK "+n+"/50");},true);
            }
            Console.WriteLine("完成：请在 iPad 上确认移动白条。不是桌面、H.264 或屏幕刷新率测试。");return 0;
        }
        static int Main(string[] args) {
            Console.OutputEncoding=new UTF8Encoding(false);
            try { return Run(args); }
            catch(SocketException e) { Console.Error.WriteLine("Apple USB 通道不可用 ("+e.SocketErrorCode+")。请打开 Apple Devices 检查 iPad；不等于没有插线。"); }
            catch(XmlException) { Console.Error.WriteLine("Unexpected Apple service reply; no device details logged."); }
            catch(Exception e) { Console.Error.WriteLine(e.Message); }
            return 1;
        }
    }
}
