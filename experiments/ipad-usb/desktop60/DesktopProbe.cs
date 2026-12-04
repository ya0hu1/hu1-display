using System;
using System.Linq;
using System.Text;
using System.Globalization;
namespace Hu1.IpadLab {internal static class DesktopProbe {
    static uint[] Usb(){using(var c=UsbMux.Open())return UsbMux.Inspect(c.GetStream()).Usb;}
    [MTAThread]static int Main(string[] args){Console.OutputEncoding=new UTF8Encoding(false);try{
        if(args.SequenceEqual(new[]{"--self-test"})){var rgb=new byte[]{255,0,0,0,255,0,0,0,255,0,0,0,255,0,0,0};var nv=new byte[6];Color420.Convert(rgb,nv,2,2);
            if(!nv.SequenceEqual(new byte[]{82,82,82,82,90,240}))throw new Exception("BT.601 failed");Console.WriteLine("PASS: RGBX to NV12");
            var bgr=new byte[]{0,0,255,0,0,0,255,0,0,0,255,0,0,0,255,0};var native=new byte[6];
            Color420.Convert(rgb,nv,2,2,true);Color420.Convert(bgr,native,2,2,true,true);
            if(!nv.SequenceEqual(native))throw new Exception("BGRA and RGBX differ");Console.WriteLine("PASS: BGRA preserves BT.709 colors");return Checks.Run();}
        bool list=args.SequenceEqual(new[]{"--list"}),picked=args.Length==3 && args[0]=="--send";
        if(args.Length!=0 && !list && !picked)throw new ArgumentException("Hu1.Desktop60 [--list | --send DISPLAYn USB_HANDLE | --self-test]");
        if(!Inventory.SetProcessDpiAwarenessContext(new IntPtr(-4)))throw new InvalidOperationException("无法启用物理像素坐标。");
        var all=Inventory.Read();var choices=all.Where(r=>Route.Eligible(all,r)).ToArray();foreach(var row in choices)Console.WriteLine("{0}  {1}x{2}  {3:F1} Hz",row.Name.Substring(4),row.W,row.H,(double)row.RateNum/Math.Max(1u,row.RateDen));
        var ids=Usb();Console.WriteLine("USB: "+String.Join(", ",ids));if(list)return 0;if(choices.Length==0 || ids.Length==0)throw new InvalidOperationException("没有独立扩展的 MttVDD 或没有 USB 设备。");
        if(!picked)Console.Write("输入要分享的 DISPLAY 全名（回车取消）：");string screen=picked?args[1]:Console.ReadLine();if(String.IsNullOrEmpty(screen))return 0;
        var route=choices.SingleOrDefault(r=>r.Name.Substring(4).Equals(screen,StringComparison.OrdinalIgnoreCase));if(route==null)throw new ArgumentException("拒绝未列出的目标。");
        if(!picked)Console.Write("输入目标 USB 编号：");string handle=picked?args[2]:Console.ReadLine();uint usb;if(!uint.TryParse(handle,NumberStyles.None,CultureInfo.InvariantCulture,out usb)||!ids.Contains(usb))throw new ArgumentException("拒绝未列出的 USB 编号。");
        Console.WriteLine("将实时显示 {0} 到 USB {1}，64 秒。先移走敏感内容。入码前不采集；Q/Esc 或关窗可提前断开。",screen,usb);
        Console.Write("在 iPad 运行 Hu1-Desktop60.ipynb，然后输入本次六位实验码（不回显，回车取消）：");var code=new StringBuilder();
        while(true){var k=Console.ReadKey(true);if(k.Key==ConsoleKey.Enter)break;if(k.Key==ConsoleKey.Backspace && code.Length>0)code.Length--;else if(k.KeyChar>='0' && k.KeyChar<='9' && code.Length<7)code.Append(k.KeyChar);}Console.WriteLine();if(code.Length==0)return 0;
        if(!Usb().Contains(usb))throw new InvalidOperationException("USB 路由已变化");Route.RequireUnchanged(all,Inventory.Read());
        using(var c=UsbMux.Open()){var wire=c.GetStream();UsbMux.Tunnel(wire,usb);DesktopFeed.Send(wire,code.ToString(),all,route,null,()=>{
            if(!Console.KeyAvailable)return false;var k=Console.ReadKey(true).Key;return k==ConsoleKey.Q || k==ConsoleKey.Escape;});}return 0;
    }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
}}
