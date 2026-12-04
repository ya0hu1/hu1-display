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
        DesktopQuality appleLastQuality;
        static readonly DesktopQuality[] AppleQualities={DesktopQuality.Smooth,DesktopQuality.Sharp,DesktopQuality.FullHd,DesktopQuality.QuadHd};
        string appleStatus="点击刷新，确认设备和屏幕后再配对。", appleTarget="";
        void BindAppleControls(){
            AdaptPair("ApplePagePair",735);AdaptPair("AppleTargetPair",410,6);
            Click("AppleOpenDisplays",delegate {StudioServices.Open("ms-settings:display",false);});
            C<PasswordBox>("AppleCode").KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Enter && C<Button>("AppleStart").IsEnabled){e.Handled=true;StartApple();}};
            Click("AppleRefresh",ScanApple);Click("AppleStart",StartApple);Click("AppleStop",CancelApple);Click("AppleExport",ExportApple);
            C<ComboBox>("AppleUsbPicker").SelectionChanged+=delegate{C<PasswordBox>("AppleCode").Clear();UpdateAppleButtons();};
            C<ComboBox>("AppleDisplayPicker").SelectionChanged+=delegate{C<PasswordBox>("AppleCode").Clear();RefreshAppleText();UpdateAppleButtons();};
            C<ComboBox>("AppleQuality").SelectionChanged+=delegate{RefreshAppleText();UpdateAppleButtons();};
            C<PasswordBox>("AppleCode").PasswordChanged+=delegate{UpdateAppleButtons();};RefreshAppleText();
        }
        bool AppleIdleAndExclusive {get{return !busy && !closing && stop==null && routes.Count==0 && (topology==null || !topology.IsApplying);}}
        DesktopQuality AppleQualitySelected {get{return AppleQualities[Math.Max(0,C<ComboBox>("AppleQuality").SelectedIndex)];}}
        void UpdateAppleButtons(){
            bool idle=AppleIdleAndExclusive;var usb=C<ComboBox>("AppleUsbPicker");var screen=C<ComboBox>("AppleDisplayPicker");var code=C<PasswordBox>("AppleCode");
            C<Button>("AppleRefresh").IsEnabled=idle;usb.IsEnabled=screen.IsEnabled=idle && appleScan!=null;
            C<ComboBox>("AppleQuality").IsEnabled=idle;
            var display=screen.SelectedItem as AppleDisplay;
            code.IsEnabled=idle && usb.SelectedItem is uint && display!=null && AppleQualitySelected.FitsSource(display.Path);
            C<Button>("AppleStart").IsEnabled=code.IsEnabled && appleScan!=null && appleScan.Contains((uint)usb.SelectedItem,screen.SelectedItem as AppleDisplay) && Pattern.ValidCode(code.Password);
            bool active=appleCancel!=null;
            C<FrameworkElement>("AppleConnectionCard").Visibility=C<FrameworkElement>("AppleHelpCard").Visibility=active?Visibility.Collapsed:Visibility.Visible;
            C<Button>("AppleStop").Visibility=active?Visibility.Visible:Visibility.Collapsed;
            C<FrameworkElement>("AppleSessionInfo").Visibility=active || appleLast!=null?Visibility.Visible:Visibility.Collapsed;
            C<Button>("AppleStop").IsEnabled=appleCancel!=null && !appleCancel.IsCancellationRequested;
        }
        void CancelApple(){if(appleCancel==null || appleCancel.IsCancellationRequested)return;appleCancel.Cancel();AppleState("正在停止 Apple 会话…");UpdateAppleButtons();}
        void AppleState(string status){appleStatus=status;RefreshAppleText();}
        void RefreshAppleText(){
            Text("AppleStatus",UiText.Get(appleStatus));
            var quality=AppleQualitySelected;var display=C<ComboBox>("AppleDisplayPicker").SelectedItem as AppleDisplay;
            Text("AppleQualityHint",display!=null && !quality.FitsSource(display.Path)?
                UiText.Format("当前虚拟屏分辨率不足。在 Windows 显示设置中选择 {0}×{1} 或更高，再刷新；也可选择低一档。",quality.Width,quality.Height):
                UiText.Get(quality.WireId>=2?"需要 Hu1-Studio-HQ.ipynb。高画质会增加编码与解码负载。":
                    quality==DesktopQuality.Sharp?"适合文字和表格。支持 Hu1-Studio-HD.ipynb 和 Hu1-Studio-HQ.ipynb。":"优先流畅。兼容已有的 Hu1-Studio.ipynb 和新版接收文件。"));
            Text("AppleRouteText",appleLastQuality==null?appleTarget:UiText.Format("{0} · 传输 {1}×{2} / 目标 {3} fps",appleTarget,appleLastQuality.Width,appleLastQuality.Height,appleLastQuality.Fps));
            Text("AppleTime",appleLast==null?"":UiText.Format("{0} · 播放 {1} · 媒体提前量峰值 {2} ms",UiText.Get(appleLast.Fullscreen?"iPad 全屏":"iPad 窗口"),TimeSpan.FromMilliseconds(appleLast.SpanMs).ToString(appleLast.SpanMs>=86400000?@"d\.hh\:mm\:ss":@"hh\:mm\:ss"),appleLast.PeakLeadMs));
            Text("AppleMetrics",appleLast==null?UiText.Get("尚无播放器回执。"):
                UiText.Format("采集 {0} 幅 · 变化 {1} 幅 · 播放器提交 {2} 幅 · {3} fps · 掉帧 {4}",appleLast.Captured,appleLast.Changed,appleLast.Presented,
                    appleLast.SpanMs>0?appleLast.Fps.ToString("0.00"):"—",appleLast.Drops<0?"—":appleLast.Drops.ToString()));
        }
        void ClearAppleTargets(){appleScan=null;C<PasswordBox>("AppleCode").Clear();C<ComboBox>("AppleUsbPicker").ItemsSource=null;C<ComboBox>("AppleDisplayPicker").ItemsSource=null;}
        async void ScanApple(){
            if(!AppleIdleAndExclusive)return;SetBusy(true);ClearAppleTargets();appleLast=null;appleLastQuality=null;appleTarget="";AppleState("正在查询 Apple USB 和虚拟屏…");
            try{
                var result=await Task.Run(()=>AppleBackend.Scan());if(closing)return;appleScan=result;
                var usb=C<ComboBox>("AppleUsbPicker");var displays=C<ComboBox>("AppleDisplayPicker");
                usb.ItemsSource=result.Devices;displays.ItemsSource=result.Displays;usb.SelectedIndex=result.Devices.Length==1?0:-1;displays.SelectedIndex=result.Displays.Length==1?0:-1;
                AppleState(result.Devices.Length==0?"没有 USB 设备。请解锁设备，并确认 Windows 的 Apple 设备应用能看到它。":
                    result.Displays.Length==0?"没有可用虚拟屏。请在 Windows 显示设置中启用独立扩展的 MttVDD，再刷新。":result.Devices.Length==1 && result.Displays.Length==1?"已列出唯一设备和屏幕。核对后输入本次配对码。":"请选择 USB 临时编号和要共享的虚拟屏。");
            }catch(Exception){ClearAppleTargets();AppleState("扫描失败。请检查 Windows 的 Apple 设备服务和显示设置后重试。");}
            finally{SetBusy(false);if(closing)Window.Close();else if(selectedPage=="Apple" && C<PasswordBox>("AppleCode").IsEnabled)C<PasswordBox>("AppleCode").Focus();}
        }
        async void StartApple(){
            if(!AppleIdleAndExclusive)return;var snapshot=appleScan;var handle=C<ComboBox>("AppleUsbPicker").SelectedItem;var display=C<ComboBox>("AppleDisplayPicker").SelectedItem as AppleDisplay;
            var box=C<PasswordBox>("AppleCode");var code=box.Password;
            var quality=AppleQualitySelected;
            if(snapshot==null || !(handle is uint) || !snapshot.Contains((uint)handle,display) || !quality.FitsSource(display.Path) || !Pattern.ValidCode(code))return;
            var owner=new CancellationTokenSource();appleLastQuality=quality;
            appleCancel=owner;appleTarget="USB "+handle+"   →   "+display;box.Clear();appleLast=null;SetBusy(true);
            AppleState("正在核对设备和接收端；配对前不会采集。");Text("StatusPill",UiText.Get("Apple USB · 配对中"));
            bool paired=false,retrySameTargets=false;DesktopReport last=null;
            try{
                await Task.Run(()=>AppleBackend.Send(snapshot,(uint)handle,display,code,quality,owner.Token,()=>{
                    paired=true;Window.Dispatcher.BeginInvoke(new Action(()=>{if(appleCancel==owner && !owner.IsCancellationRequested){AppleState("已连接 · 在 iPad 播放区点「全屏」，工作台可随时停止。");Text("StatusPill",UiText.Get("Apple USB · 传输中"));}}));
                },r=>{last=r;Window.Dispatcher.BeginInvoke(new Action(()=>{if(appleCancel==owner){appleLast=r;RefreshAppleText();}}));}));
                retrySameTargets=last!=null && last.Ended;
                AppleState(retrySameTargets?"已停止。重新运行接收单元，输入新码即可重连。":"Apple 会话已停止。");
            }catch(Exception e){
                var tunnel=e as UsbTunnelRejected;
                if(owner.IsCancellationRequested)AppleState(paired?"已断开，未收到接收端结束回执。":"Apple 会话已停止。");
                else if(e is AppleSessionInUse)AppleState("另一个会话正在运行，请先在其窗口中停止。");
                else if(e is AppleUsbMissing || (tunnel!=null && tunnel.Result==2))AppleState("所选 USB 设备已不在列表。请解锁、检查数据线，再刷新设备和屏幕。");
                else if(e is CodeRejected){retrySameTargets=true;AppleState("配对码不正确。请在 iPad 重新运行接收单元，输入新显示的六位码。");}
                else if(e is ReceiverMismatch){retrySameTargets=true;AppleState(quality.WireId>=2?"1080p 和 1440p 需要 Hu1-Studio-HQ.ipynb，请导出新版接收文件后重试。":
                    quality==DesktopQuality.Sharp?"清晰档需要 Hu1-Studio-HD.ipynb 或 Hu1-Studio-HQ.ipynb；也可切换流畅档。":"接收文件不匹配。请运行工作台导出的接收文件或 Hu1-Studio.ipynb。");}
                else if(tunnel!=null && tunnel.Result==3){retrySameTargets=true;AppleState("iPad 未打开接收端。请保持 Carnets 在前台，运行笔记本，等六位码出现再连接。");}
                else if(e is DesktopFrameBudgetExceeded){retrySameTargets=true;AppleState("电脑未能及时采集或编码。可降低画质，用新码重连。");}
                else if(e is DesktopPlaybackStalled){retrySameTargets=true;AppleState("播放跟不上。请保持 Carnets 在前台并确认能播放；必要时降低画质，用新码重连。");}
                else AppleState(paired?"连接已中断。请检查数据线、显示布局，并确认 Carnets 仍在前台；刷新后重新配对。":"未建立连接。请确认 Carnets 在前台并显示新码；再刷新设备和屏幕。");
            }finally{
                code=null;appleLast=last;appleCancel=null;owner.Dispose();if(!retrySameTargets)ClearAppleTargets();SetBusy(false);RefreshAppleText();
                if(retrySameTargets && !closing && selectedPage=="Apple")box.Focus();
                Text("StatusPill",UiText.Get("●  等待连接"));Log(UiText.Get(appleStatus));
                if(last!=null){Log(C<TextBlock>("AppleMetrics").Text);try{StudioServices.AtomicJson(Path.Combine(settings.StateDirectory,"apple-last-session.json"),new {completed=last.Ended,width=quality.Width,height=quality.Height,targetFps=quality.Fps,last.Part,last.Captured,last.Changed,last.Presented,last.SpanMs,last.Drops,last.PeakLeadMs,last.FullscreenSeen});}catch(IOException){/* UI still has the report */}catch(UnauthorizedAccessException){}}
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
