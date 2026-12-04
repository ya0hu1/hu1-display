using System;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using Hu1.IpadLab;

namespace DeskMateLearning {
    internal sealed class AppleDisplay {
        internal readonly Route Path;
        internal AppleDisplay(Route path){Path=path;}
        public override string ToString(){return String.Format("{0}   ·   {1} × {2}   ·   {3:0.#} Hz",Path.Name.Substring(4),Path.W,Path.H,(double)Path.RateNum/Math.Max(1u,Path.RateDen));}
    }
    internal sealed class AppleScan {
        internal readonly Route[] Baseline;internal readonly uint[] Devices;internal readonly AppleDisplay[] Displays;
        internal AppleScan(Route[] all,uint[] devices){Baseline=all;Devices=devices;Displays=all.Where(x=>Route.Eligible(all,x)).Select(x=>new AppleDisplay(x)).ToArray();}
        internal bool Contains(uint id,AppleDisplay display){return Devices.Contains(id) && display!=null && Displays.Contains(display) && Route.Eligible(Baseline,display.Path);}
    }
    internal interface IAppleUsb {
        AppleScan Scan();
        void Send(AppleScan scan,uint id,AppleDisplay display,string code,DesktopQuality quality,CancellationToken cancel,Action paired,Action<DesktopReport> report);
    }
    internal sealed class AppleSessionInUse:InvalidOperationException { }
    internal sealed class AppleUsbMissing:IOException { }
    internal sealed class AppleUsb:IAppleUsb {
        internal const string Notebook="Hu1-Studio-HQ.ipynb";
        internal static Stream OpenNotebook(){var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Huiying.AppleNotebook");if(stream==null)throw new InvalidDataException("Apple receiver is missing");return stream;}
        static uint[] Devices(){using(var c=UsbMux.Open())return UsbMux.Inspect(c.GetStream()).Usb;}
        public AppleScan Scan(){using(new Inventory.PhysicalPixels())return new AppleScan(Inventory.Read(),Devices());}
        public void Send(AppleScan scan,uint id,AppleDisplay display,string code,DesktopQuality quality,CancellationToken cancel,Action paired,Action<DesktopReport> report){
            if(scan==null || !scan.Contains(id,display) || !Pattern.ValidCode(code))throw new InvalidOperationException(UiText.Get("请重新选择 USB 设备、虚拟屏并输入六位码。"));
            // The guard is shared with every Android controller and layout watchdog. Take/release
            // on this one synchronous worker thread, never across an await or on the UI dispatcher.
            using(var gate=new Mutex(false,ScreenSessions.SessionMutex))using(new Inventory.PhysicalPixels()){
                bool held=false;try{
                    try{held=gate.WaitOne(0);}catch(AbandonedMutexException){held=true;}
                    if(!held)throw new AppleSessionInUse();
                    cancel.ThrowIfCancellationRequested();Route.RequireUnchanged(scan.Baseline,Inventory.Read());
                    if(!Devices().Contains(id))throw new AppleUsbMissing();
                    int streaming=0;
                    using(var c=UsbMux.Open())using(cancel.Register(()=>{if(Interlocked.CompareExchange(ref streaming,0,0)==0)c.Close();})){
                        cancel.ThrowIfCancellationRequested();var s=c.GetStream();UsbMux.Tunnel(s,id);
                        DesktopFeed.Send(s,code,scan.Baseline,display.Path,null,()=>cancel.IsCancellationRequested,()=>{Interlocked.Exchange(ref streaming,1);paired();},report,true,cancel,quality);
                    }
                }finally{if(held)gate.ReleaseMutex();}
            }
        }
    }
}
