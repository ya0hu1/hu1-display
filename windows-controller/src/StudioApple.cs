using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using Hu1.IpadLab;

namespace DeskMateLearning {
    public sealed partial class StudioWindow {
        internal IAppleUsb AppleBackend=new AppleUsb(); // replaced only by the offline UI test
        AppleScan appleScan; CancellationTokenSource appleCancel; DesktopReport appleLast;
        string appleStatus="尚未扫描。不自动信任或连接设备。";
        void BindAppleControls(){
            Click("AppleRefresh",ScanApple);Click("AppleStart",StartApple);Click("AppleStop",CancelApple);Click("AppleExport",ExportApple);
            C<ComboBox>("AppleUsbPicker").SelectionChanged+=delegate{C<PasswordBox>("AppleCode").Clear();UpdateAppleButtons();};
            C<ComboBox>("AppleDisplayPicker").SelectionChanged+=delegate{C<PasswordBox>("AppleCode").Clear();UpdateAppleButtons();};
            C<PasswordBox>("AppleCode").PasswordChanged+=delegate{UpdateAppleButtons();};RefreshAppleText();
        }
        bool AppleIdleAndExclusive {get{return !busy && !closing && stop==null && routes.Count==0 && (topology==null || !topology.IsApplying);}}
        void UpdateAppleButtons(){
            bool idle=AppleIdleAndExclusive;var usb=C<ComboBox>("AppleUsbPicker");var screen=C<ComboBox>("AppleDisplayPicker");var code=C<PasswordBox>("AppleCode");
            C<Button>("AppleRefresh").IsEnabled=idle;usb.IsEnabled=screen.IsEnabled=idle && appleScan!=null;
            code.IsEnabled=idle && usb.SelectedItem is uint && screen.SelectedItem!=null;
            C<Button>("AppleStart").IsEnabled=code.IsEnabled && appleScan!=null && appleScan.Contains((uint)usb.SelectedItem,screen.SelectedItem as AppleDisplay) && Pattern.ValidCode(code.Password);
            C<Button>("AppleStop").IsEnabled=appleCancel!=null && !appleCancel.IsCancellationRequested;
        }
        void CancelApple(){if(appleCancel==null || appleCancel.IsCancellationRequested)return;appleCancel.Cancel();AppleState("正在停止 Apple 会话…");UpdateAppleButtons();}
        void AppleState(string status){appleStatus=status;RefreshAppleText();}
        void RefreshAppleText(){
            Text("AppleStatus",UiText.Get(appleStatus));
            Text("AppleMetrics",appleLast==null?UiText.Get("尚无播放器回执。"):
                UiText.Format("采集 {0} 幅 · 变化 {1} 幅 · 播放器提交 {2} 幅 · {3} fps · 掉帧 {4}",appleLast.Captured,appleLast.Changed,appleLast.Presented,
                    appleLast.SpanMs>0?appleLast.Fps.ToString("0.00"):"—",appleLast.Drops<0?"—":appleLast.Drops.ToString()));
        }
        void ClearAppleTargets(){appleScan=null;C<PasswordBox>("AppleCode").Clear();C<ComboBox>("AppleUsbPicker").ItemsSource=null;C<ComboBox>("AppleDisplayPicker").ItemsSource=null;}
        async void ScanApple(){
            if(!AppleIdleAndExclusive)return;SetBusy(true);ClearAppleTargets();appleLast=null;AppleState("正在查询 Apple USB 和虚拟屏…");
            try{
                var result=await Task.Run(()=>AppleBackend.Scan());if(closing)return;appleScan=result;
                var usb=C<ComboBox>("AppleUsbPicker");var displays=C<ComboBox>("AppleDisplayPicker");
                usb.ItemsSource=result.Devices;displays.ItemsSource=result.Displays;usb.SelectedIndex=displays.SelectedIndex=-1;
                AppleState(result.Devices.Length==0?"没有 USB 设备。请解锁设备，并确认 Windows 的 Apple 设备应用能看到它。":
                    result.Displays.Length==0?"没有可用虚拟屏。请在 Windows 显示设置中启用独立扩展的 MttVDD，再刷新。":"请选择 USB 临时编号和要共享的虚拟屏。");
            }catch(Exception){ClearAppleTargets();AppleState("扫描失败。请检查 Windows 的 Apple 设备服务和显示设置后重试。");}
            finally{SetBusy(false);if(closing)Window.Close();}
        }
        async void StartApple(){
            if(!AppleIdleAndExclusive)return;var snapshot=appleScan;var handle=C<ComboBox>("AppleUsbPicker").SelectedItem;var display=C<ComboBox>("AppleDisplayPicker").SelectedItem as AppleDisplay;
            var box=C<PasswordBox>("AppleCode");var code=box.Password;
            if(snapshot==null || !(handle is uint) || !snapshot.Contains((uint)handle,display) || !Pattern.ValidCode(code))return;
            var owner=new CancellationTokenSource();appleCancel=owner;box.Clear();appleLast=null;SetBusy(true);
            AppleState("正在核对设备和接收端；配对前不会采集。");Text("StatusPill",UiText.Get("Apple USB · 配对中"));
            bool paired=false;DesktopReport last=null;
            try{
                await Task.Run(()=>AppleBackend.Send(snapshot,(uint)handle,display,code,owner.Token,()=>{
                    paired=true;Window.Dispatcher.BeginInvoke(new Action(()=>{if(appleCancel==owner && !owner.IsCancellationRequested){AppleState("已配对，正在传输所选桌面。");Text("StatusPill",UiText.Get("Apple USB · 传输中"));}}));
                },r=>{last=r;Window.Dispatcher.BeginInvoke(new Action(()=>{if(appleCancel==owner){appleLast=r;RefreshAppleText();}}));}));
                AppleState(owner.IsCancellationRequested?"Apple 会话已停止。":"64 秒播放验收已完成。");
            }catch(Exception e){
                if(owner.IsCancellationRequested)AppleState("Apple 会话已停止。");
                else if(e is AppleSessionInUse)AppleState("另一个会话正在运行，请先在其窗口中停止。");
                else AppleState(paired?"连接已中断。请检查 USB 和显示布局，刷新后重新配对。":"未建立连接。请刷新目标，在 Carnets 重跑匹配的笔记本并输入新码。");
            }finally{
                code=null;appleLast=last;appleCancel=null;owner.Dispose();ClearAppleTargets();SetBusy(false);RefreshAppleText();
                Text("StatusPill",UiText.Get("●  等待连接"));Log(UiText.Get(appleStatus));
                if(last!=null){Log(C<TextBlock>("AppleMetrics").Text);try{StudioServices.AtomicJson(Path.Combine(settings.StateDirectory,"apple-last-session.json"),new {completed=last.Part==257,last.Part,last.Captured,last.Changed,last.Presented,last.SpanMs,last.Drops,last.PeakLeadMs});}catch(IOException){/* UI still has the report */}catch(UnauthorizedAccessException){}}
                if(closing)Window.Close();
            }
        }
        void ExportApple(){
            var dlg=new Microsoft.Win32.SaveFileDialog{Title=UiText.Get("另存 Carnets 接收文件"),FileName=AppleUsb.Notebook,DefaultExt=".ipynb",Filter="Carnets (*.ipynb)|*.ipynb"};
            if(dlg.ShowDialog(Window)!=true)return;
            if(File.Exists(dlg.FileName)){MessageBox.Show(Window,UiText.Get("请选新文件名；不会覆盖已有笔记本。"));return;}
            using(var src=AppleUsb.OpenNotebook())using(var dst=new FileStream(dlg.FileName,FileMode.CreateNew,FileAccess.Write,FileShare.None))src.CopyTo(dst);
            Log(UiText.Get("已导出接收文件，请通过 Apple 设备添加到 Carnets。"));
        }
    }
}
