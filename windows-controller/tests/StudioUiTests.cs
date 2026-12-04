using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace DeskMateLearning
{
    internal static class StudioUiTests
    {
        sealed class FakeApple:IAppleUsb {
            internal int Scans,Sends;internal volatile bool Entered;
            internal bool FailScan,Finish,Single,LargeDisplay;internal Exception Failure;internal Hu1.IpadLab.DesktopQuality LastQuality;
            public AppleScan Scan(){Scans++;if(FailScan)throw new IOException("test offline");
                var p=new Hu1.IpadLab.Route{Name=@"\\.\DISPLAY1",Monitor="physical",Source="s1",Target="t1",W=1920,H=1080,Primary=true};
                var v=new Hu1.IpadLab.Route{Name=@"\\.\DISPLAY5",Monitor=@"\\?\DISPLAY#MTT1337#test",Source="s2",Target="t2",X=LargeDisplay?-2560:-1920,W=LargeDisplay?2560:1920,H=LargeDisplay?1440:1080,RateNum=60,RateDen=1};
                return new AppleScan(new[]{p,v},Single?new uint[]{9}:new uint[]{7,9});}
            public void Send(AppleScan snap,uint id,AppleDisplay display,string code,Hu1.IpadLab.DesktopQuality quality,System.Threading.CancellationToken token,Action paired,Action<Hu1.IpadLab.DesktopReport> report){
                if(id!=9 || !snap.Contains(id,display) || code!="012345")throw new Exception("Wrong selection");
                Sends++;LastQuality=quality;if(Failure!=null)throw Failure;paired();report(new Hu1.IpadLab.DesktopReport{Ended=Finish,Part=Finish?410:16,Captured=64,Changed=22,Presented=60,SpanMs=1000,Drops=0});Entered=true;
                if(!Finish){if(!token.WaitHandle.WaitOne(4000))throw new TimeoutException();token.ThrowIfCancellationRequested();}
            }
        }
        static void Until(Func<bool> predicate){
            var watch=System.Diagnostics.Stopwatch.StartNew();
            while(!predicate() && watch.ElapsedMilliseconds<5000){var frame=new DispatcherFrame();Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>frame.Continue=false));Dispatcher.PushFrame(frame);System.Threading.Thread.Sleep(5);}
            if(!predicate())throw new TimeoutException("UI state transition");
        }
        public static int LastExitCode=1;
        public static void Run(StudioWindow studio,string report,string stateDirectory)
        {
            var lines=new List<string>();int failed=0;
            Action<string,Action> test=delegate(string name,Action body){try{body();lines.Add("PASS "+name);}catch(Exception e){failed++;lines.Add("FAIL "+name+": "+e);}};
            test("all actionable setup buttons exist",delegate {
                foreach(string name in new[]{"Trust","HomeInstall","InstallApk","OpenPhone","Developer","DriverFolder","DriverWizard","DisplaySettings","Protection","Refresh","Stop","CustomColor","ForgetDevice","RenameDevice","ReleasePortable","CapacityGuide","LayoutApply","LayoutReset","LayoutRefresh","LayoutIdentify"})
                    if(!(studio.Window.FindName(name) is Button))throw new Exception("Missing button "+name);
            });
            test("default device not selected and no automatic connection",delegate {
                if(((ComboBox)studio.Window.FindName("DevicePicker")).Items.Count!=0 || ((Button)studio.Window.FindName("Start")).IsEnabled)throw new Exception("Unexpected auto scan or start eligibility.");
            });
            test("Apple page: no automatic scan, fixed clean receiver and explicit selections",delegate {
                studio.Page("Apple");if(((Button)studio.Window.FindName("AppleStart")).IsEnabled || ((ComboBox)studio.Window.FindName("AppleUsbPicker")).Items.Count!=0)throw new Exception("Unexpected Apple discovery");
                using(var stream=AppleUsb.OpenNotebook())using(var sha=System.Security.Cryptography.SHA256.Create())if(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant()!="be2862b847a0d946486ec6ee438f767a74a359e01c96da96fc9b8a6ff2beee85")throw new Exception("Unmatched receiver");
                studio.Page("Home");
            });
            test("Apple session: selected targets, masked code, exclusive actions, cancel, complete and rescan failure",delegate {
                var real=studio.AppleBackend;var fake=new FakeApple();studio.AppleBackend=fake;studio.Page("Apple");
                var usb=(ComboBox)studio.Window.FindName("AppleUsbPicker");var screen=(ComboBox)studio.Window.FindName("AppleDisplayPicker");
                var pwd=(PasswordBox)studio.Window.FindName("AppleCode");var start=(Button)studio.Window.FindName("AppleStart");var refresh=(Button)studio.Window.FindName("AppleRefresh");
                var stop=(Button)studio.Window.FindName("AppleStop");Action<Button> click=b=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                try{for(int i=0;i<2;i++){
                    fake.Entered=false;fake.Finish=i==1;fake.Single=i==1;click(refresh);Until(()=>refresh.IsEnabled);
                    if(usb.SelectedIndex!=(fake.Single?0:-1) || screen.SelectedIndex!=0 || screen.Items.Count!=1)throw new Exception("Implicit or unsafe selection");
                    if(start.IsEnabled)throw new Exception("Implicit start before code");
                    usb.SelectedIndex=0;screen.SelectedIndex=0;pwd.Password="012345";if(fake.Single)screen.SelectedIndex=-1;else usb.SelectedIndex=1;
                    if(start.IsEnabled || pwd.Password.Length!=0)throw new Exception("Stale pairing code");
                    screen.SelectedIndex=0;pwd.Password="abcdef";if(start.IsEnabled)throw new Exception("Non-digit code accepted");
                    pwd.Password="012345";if(!start.IsEnabled)throw new Exception("Ready action missing");click(start);
                    if(((Border)studio.Window.FindName("AppleConnectionCard")).Visibility!=Visibility.Collapsed || ((StackPanel)studio.Window.FindName("AppleSessionInfo")).Visibility!=Visibility.Visible || pwd.Password.Length!=0 || ((Button)studio.Window.FindName("Refresh")).IsEnabled)throw new Exception("Session not exclusive or password retained");
                    Until(()=>fake.Entered);if(!fake.Finish){if(!stop.IsEnabled)throw new Exception("Missing stop");click((Button)studio.Window.FindName("Stop"));}
                    Until(()=>refresh.IsEnabled);
                    if(((Border)studio.Window.FindName("AppleConnectionCard")).Visibility!=Visibility.Visible || stop.IsEnabled || start.IsEnabled || pwd.Password.Length!=0)
                        throw new Exception("Stale session or pairing code");
                    if(fake.Finish ? !pwd.IsEnabled || usb.SelectedIndex!=0 || screen.SelectedIndex!=0 : usb.Items.Count!=0)
                        throw new Exception("Only a confirmed stop may retain targets");
                }
                if(!File.ReadAllText(Path.Combine(stateDirectory,"apple-last-session.json")).Contains("\"completed\":true"))throw new Exception("Used old 257-part success sentinel");
                fake.FailScan=true;click(refresh);Until(()=>refresh.IsEnabled);if(screen.Items.Count!=0 || start.IsEnabled || fake.Sends!=2)throw new Exception("Refresh failure retained targets");
                if(((TextBox)studio.Window.FindName("LogText")).Text.Contains("012345"))throw new Exception("Secret logged");
                }finally{studio.AppleBackend=real;studio.Page("Home");}
            });
            test("Apple quality and actionable pairing retries do not retain the code",delegate {
                var backend=studio.AppleBackend;var fake=new FakeApple{Single=true};studio.AppleBackend=fake;studio.Page("Apple");
                var refresh=(Button)studio.Window.FindName("AppleRefresh");var start=(Button)studio.Window.FindName("AppleStart");
                var pwd=(PasswordBox)studio.Window.FindName("AppleCode");var quality=(ComboBox)studio.Window.FindName("AppleQuality");
                var usb=(ComboBox)studio.Window.FindName("AppleUsbPicker");var status=(TextBlock)studio.Window.FindName("AppleStatus");
                Action<Button> click=b=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                try{
                    if(quality.SelectedIndex!=0)throw new Exception("Unexpected default quality");
                    click(refresh);Until(()=>refresh.IsEnabled);quality.SelectedIndex=1;
                    var errors=new Exception[]{new Hu1.IpadLab.CodeRejected(),new Hu1.IpadLab.ReceiverMismatch(),new Hu1.IpadLab.UsbTunnelRejected(3),new AppleUsbMissing()};
                    var messages=new[]{"配对码不正确。请在 iPad 重新运行接收单元，输入新显示的六位码。","清晰档需要 Hu1-Studio-HD.ipynb 或 Hu1-Studio-HQ.ipynb；也可切换流畅档。","iPad 未打开接收端。请保持 Carnets 在前台，运行笔记本，等六位码出现再连接。","所选 USB 设备已不在列表。请解锁、检查数据线，再刷新设备和屏幕。"};
                    for(int i=0;i<errors.Length;i++){
                        fake.Failure=errors[i];pwd.Password="012345";click(start);Until(()=>refresh.IsEnabled);
                        if(start.IsEnabled || pwd.Password.Length!=0 || fake.LastQuality!=Hu1.IpadLab.DesktopQuality.Sharp || status.Text!=UiText.Get(messages[i]) || usb.SelectedIndex!=(i==3?-1:0))throw new Exception("Pairing retry or profile behavior is wrong");
                    }
                    if(fake.Sends!=4)throw new Exception("Unexpected attempts");
                }finally{quality.SelectedIndex=0;studio.AppleBackend=backend;studio.Page("Home");}
            });
            test("Apple HQ binds both quality profiles and preserves targets after overload",delegate {
                var backend=studio.AppleBackend;var fake=new FakeApple{Single=true};studio.AppleBackend=fake;studio.Page("Apple");
                var refresh=(Button)studio.Window.FindName("AppleRefresh");var start=(Button)studio.Window.FindName("AppleStart");
                var pwd=(PasswordBox)studio.Window.FindName("AppleCode");var quality=(ComboBox)studio.Window.FindName("AppleQuality");
                var status=(TextBlock)studio.Window.FindName("AppleStatus");var hint=(TextBlock)studio.Window.FindName("AppleQualityHint");
                Action<Button> click=button=>button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                try{
                    click(refresh);Until(()=>refresh.IsEnabled);quality.SelectedIndex=3;pwd.Password="012345";
                    if(start.IsEnabled || !hint.Text.Contains("2560×1440"))throw new Exception("Invalid 1440p source accepted");
                    quality.SelectedIndex=2;fake.Failure=new Hu1.IpadLab.DesktopPlaybackStalled();
                    if(!start.IsEnabled)throw new Exception("1080p unavailable at native size");
                    click(start);Until(()=>refresh.IsEnabled);
                    if(fake.LastQuality!=Hu1.IpadLab.DesktopQuality.FullHd || pwd.Password.Length!=0 || !pwd.IsEnabled || status.Text!=UiText.Get("播放跟不上。请保持 Carnets 在前台并确认能播放；必要时降低画质，用新码重连。"))
                        throw new Exception("Playback recovery did not preserve targets");
                    fake.LargeDisplay=true;fake.Failure=null;fake.Finish=true;quality.SelectedIndex=3;click(refresh);Until(()=>refresh.IsEnabled);
                    pwd.Password="012345";if(!start.IsEnabled)throw new Exception("1440p unavailable at native size");
                    click(start);Until(()=>refresh.IsEnabled);
                    if(fake.LastQuality!=Hu1.IpadLab.DesktopQuality.QuadHd || !((TextBlock)studio.Window.FindName("AppleRouteText")).Text.Contains("30 fps"))
                        throw new Exception("1440p profile or target FPS is wrong");
                }finally{quality.SelectedIndex=0;studio.AppleBackend=backend;studio.Page("Home");}
            });
            test("close cancels Apple worker and waits for cleanup without persisting a code",delegate {
                var cfg=new Settings{StateDirectory=stateDirectory,LogDirectory=Path.Combine(stateDirectory,"logs"),ApprovedDevices=new ApprovedDevice[0]};
                var probe=new StudioWindow(cfg,true);var fake=new FakeApple();probe.AppleBackend=fake;probe.Window.Show();
                try{probe.Page("Apple");var refresh=(Button)probe.Window.FindName("AppleRefresh");refresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Until(()=>refresh.IsEnabled);
                    ((ComboBox)probe.Window.FindName("AppleUsbPicker")).SelectedIndex=1;((ComboBox)probe.Window.FindName("AppleDisplayPicker")).SelectedIndex=0;
                    ((PasswordBox)probe.Window.FindName("AppleCode")).Password="012345";((Button)probe.Window.FindName("AppleStart")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    Until(()=>fake.Entered);probe.Window.Close();Until(()=>!probe.Window.IsVisible);
                    string saved=File.ReadAllText(Path.Combine(stateDirectory,"apple-last-session.json"));if(saved.Contains("012345") || !saved.Contains("\"completed\":false"))throw new Exception("Invalid cancelled-session report");
                }finally{if(probe.Window.IsVisible)probe.Window.Close();}
            });
            test("default extend and continuous",delegate {
                if(((ComboBox)studio.Window.FindName("ModePicker")).SelectedIndex!=0 || ((CheckBox)studio.Window.FindName("Continuous")).IsChecked!=true)throw new Exception("Wrong defaults.");
            });
            test("extend profile controls bind and mirror never inherits them",delegate {
                var size=(ComboBox)studio.Window.FindName("StreamSize");var fps=(ComboBox)studio.Window.FindName("StreamFps");var mode=(ComboBox)studio.Window.FindName("ModePicker");
                if(!studio.SelectedProfile().IsDefault)throw new Exception("Unexpected override");size.SelectedIndex=1;fps.SelectedIndex=3;
                if(!studio.SelectedProfile().Matches(1280,720,90))throw new Exception("Wrong profile");fps.SelectedIndex=4;if(!studio.SelectedProfile().Matches(1280,720,120))throw new Exception("120 fps not wired");mode.SelectedIndex=1;
                if(size.IsEnabled || fps.IsEnabled || !studio.SelectedProfile().IsDefault)throw new Exception("Mirror override");mode.SelectedIndex=0;size.SelectedIndex=0;fps.SelectedIndex=0;
            });
            test("display inspector opens stream settings and mirror hides them",delegate {
                var options=(Expander)studio.Window.FindName("ProfileOptions");var mode=(ComboBox)studio.Window.FindName("ModePicker");
                var size=(ComboBox)studio.Window.FindName("StreamSize");
                if(options.IsExpanded || size.IsVisible)throw new Exception("Profiles are not initially collapsed");
                studio.Topology.Load(LayoutTests.Sample());
                ((Button)studio.Window.FindName("ToProfile")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));studio.Window.UpdateLayout();
                if(!options.IsExpanded || !size.IsVisible)throw new Exception("Inspector did not reveal stream settings");
                size.SelectedIndex=1;mode.SelectedIndex=1;
                if(options.Visibility!=Visibility.Collapsed || !studio.SelectedProfile().IsDefault)throw new Exception("Mirror shows extend options");
                mode.SelectedIndex=0;if(!options.IsExpanded || size.SelectedIndex!=1)throw new Exception("Mode change lost extension options");
                size.SelectedIndex=0;options.IsExpanded=false;
            });
            test("idle shelf has no HUD or stop actions; window handoff and scoped retirement default on",delegate {
                foreach(string id in new[]{"HudEnabled","HudCompact","HudCorner","HudOpacity","Stop"})if(((FrameworkElement)studio.Window.FindName(id)).IsEnabled)throw new Exception(id);
                foreach(string id in new[]{"RetireDesktop","ReturnWindows"})if(((CheckBox)studio.Window.FindName(id)).IsChecked!=true)throw new Exception(id);
            });
            test("metrics blank until actual samples",delegate {
                if(((TextBlock)studio.Window.FindName("FpsValue")).Text!="—" || ((FrameworkElement)studio.Window.FindName("StreamMetricsCard")).Visibility!=Visibility.Collapsed)
                    throw new Exception("Idle metrics should remain hidden.");
            });
            test("theme updates resources",delegate {studio.ApplyTheme("#66BDE7","天蓝",false);if(((TextBlock)studio.Window.FindName("ThemeName")).Text.IndexOf(UiText.Get("天蓝"))<0)throw new Exception("Theme text missing.");studio.ApplyTheme("#70A5C2","雾霾蓝",false);});
            test("populated device picker opens safely",delegate {
                var picker=(ComboBox)studio.Window.FindName("DevicePicker");
                picker.ItemsSource=new[]{new DeviceInfo {Serial="SYNTHETIC",Model="Synthetic Android",State="device"}};
                picker.SelectedIndex=0;picker.IsDropDownOpen=true;studio.Window.UpdateLayout();
                studio.Window.Dispatcher.Invoke(new Action(delegate {}),DispatcherPriority.ContextIdle);
                if(picker.ItemContainerGenerator.ContainerFromIndex(0)==null)throw new Exception("Dropdown item missing.");
                picker.IsDropDownOpen=false;picker.ItemsSource=null;
            });
            test("topology includes primary physical secondary and virtual monitor",delegate {
                studio.Topology.Load(LayoutTests.Sample());
                if(studio.Topology.CurrentDraft.Length!=3 || studio.Topology.CurrentDraft.Count(d=>!d.Virtual)!=2)throw new Exception("Missing original screens.");
                var picker=(ComboBox)studio.Window.FindName("TopologyPicker");picker.SelectedIndex=2;
                ((Button)studio.Window.FindName("Layoutbottom")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(studio.Topology.CurrentDraft[2].Y!=1440 || !((Button)studio.Window.FindName("LayoutApply")).IsEnabled)throw new Exception("Draft button not wired.");
                ((Button)studio.Window.FindName("LayoutReset")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(studio.Topology.CurrentDraft[2].X!=2560 || ((Button)studio.Window.FindName("LayoutApply")).IsEnabled)throw new Exception("Draft reset failed.");
            });
            test("language selector persists both locales without resetting work",delegate {
                var language=(ComboBox)studio.Window.FindName("LanguagePicker");
                var picker=(ComboBox)studio.Window.FindName("DevicePicker");
                var name=(TextBox)studio.Window.FindName("DeviceNickname");
                var device=new DeviceInfo{Serial="SYNTHETIC",Model="Test Android",Name="My tablet",State="device",Trusted=true};
                picker.ItemsSource=new[]{device};picker.SelectedIndex=0;name.Text="Draft nickname";
                ((Button)studio.Window.FindName("Layoutbottom")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var draft=studio.Topology.CurrentDraft;
                studio.Page("Settings");
                foreach(int index in new[]{1-language.SelectedIndex,language.SelectedIndex}){
                    language.SelectedIndex=index;studio.Window.UpdateLayout();
                    string code=index==1 ? "en-US" : "zh-CN",brand=index==1 ? "hu1 display" : "晖映";
                    if(UiText.Language!=code || UiText.ReadLanguage(stateDirectory)!=code ||
                       ((TextBlock)studio.Window.FindName("BrandName")).Text!=brand || !studio.Window.Title.StartsWith(brand))throw new Exception("Brand, selector or persisted language disagrees");
                    if(picker.SelectedItem!=device || name.Text!="Draft nickname" || !((FrameworkElement)studio.Window.FindName("SettingsPage")).IsVisible || !LayoutPolicy.Same(draft,studio.Topology.CurrentDraft,true))throw new Exception("Switch reset pending work");
                    if(((Button)studio.Window.FindName("Refresh")).Content.ToString()!=(index==1 ? "Refresh" : "刷新"))throw new Exception("Action not translated");
                }
                picker.ItemsSource=null;((Button)studio.Window.FindName("LayoutReset")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            });
            test("unrecognized preference falls back to system language",delegate {
                File.WriteAllText(Path.Combine(stateDirectory,"studio-language.json"),"{\"Language\":\"unsupported\"}");
                if(UiText.ReadLanguage(stateDirectory)!=UiText.SystemLanguage)throw new Exception("Invalid locale accepted");
            });
            test("compact and detailed HUD keep every digit at four DPIs, including narrow work areas",delegate {
                using(var hud=new StudioHud())foreach(int dpi in new[]{96,120,144,192})foreach(bool compact in new[]{false,true})foreach(int available in new[]{280,1000}){
                    var stats=new TelemetrySnapshot{HasConfig=true,HasStats=true,Fresh=true,Width=1920,Height=1080,TargetHz=60,Fps=59.9,Mbps=12.4,RttMs=4,TotalDropped=0};
                    using(var bmp=new System.Drawing.Bitmap(1000,300)){
                        bmp.SetResolution(dpi,dpi);using(var g=System.Drawing.Graphics.FromImage(bmp)){
                            var strip=hud.Measure(g,stats,compact,available);
                            if(strip.Size.Width>available || !strip.Runs.Any(r=>r.Text=="1920 × 1080") || strip.Runs.Count!=(compact?4:6))throw new Exception("Lost a HUD field");
                            foreach(var r in strip.Runs){var size=g.MeasureString(r.Text,r.Font);if(r.Position.X+size.Width>strip.Size.Width || r.Position.Y+size.Height>strip.Size.Height)throw new Exception("Clipped: "+r.Text);}
                            StudioHud.PaintStrip(g,strip,strip.Size);
                            if(dpi==144 && available==1000){var dest=Path.Combine(Path.GetDirectoryName(report),"studio-preview");Directory.CreateDirectory(dest);
                                using(var image=bmp.Clone(new System.Drawing.Rectangle(System.Drawing.Point.Empty,strip.Size),bmp.PixelFormat))image.Save(Path.Combine(dest,compact?"hud-compact.png":"hud-detail.png"),System.Drawing.Imaging.ImageFormat.Png);}
                        }
                    }
                }
            });
            test("a managed active target reports real dimensions; a standby target makes no claim",delegate {
                var d=new DisplayInfo{Virtual=true,MonitorPath="test",Slot=256,Description=@"\\.\DISPLAY5 ""VDD by MTT"" 1920x1080 at (0,0)"};
                if(!d.Label.StartsWith("1920 × 1080") || !d.Label.Contains("DISPLAY5"))throw new Exception("Incomplete active label");
                d.Dormant=true;if(d.Label.Contains("1080"))throw new Exception("Stale standby resolution");
            });
            test("narrow workspace stacks pickers and keeps the full monitor size in the inspector",delegate {
                double old=studio.Window.Width;studio.Page("Home");try{
                    studio.Window.Width=850;studio.Window.UpdateLayout();studio.Topology.Load(LayoutTests.Sample());
                    var picker=(ComboBox)studio.Window.FindName("TopologyPicker");picker.SelectedIndex=2;studio.Window.UpdateLayout();
                    var pair=(Grid)studio.Window.FindName("ConnectionPair");var label=(TextBlock)studio.Window.FindName("SelectedResolution");
                    var canvas=(Canvas)studio.Window.FindName("TopologyCanvas");
                    if(Grid.GetRow(pair.Children[1])!=1 || !label.Text.StartsWith("1920 × 1080") || pair.TranslatePoint(new Point(),studio.Window).Y>=canvas.TranslatePoint(new Point(),studio.Window).Y)
                        throw new Exception("Missing full-size inspection or connection-first layout");
                    studio.Page("Apple");studio.Window.UpdateLayout();
                    var apple=(Grid)studio.Window.FindName("ApplePagePair");var export=(Button)studio.Window.FindName("AppleExport");
                    if(Grid.GetRow(apple.Children[1])!=1 || !export.IsVisible || !export.Focusable)throw new Exception("Receiver setup inaccessible in narrow layout");
                }finally{studio.Page("Home");studio.Window.Width=old;studio.Window.UpdateLayout();}
            });
            test("a streaming VDD can be positioned while physical, pending and stopping routes stay locked",delegate {
                var baseline=LayoutTests.Sample();var v=baseline[2];studio.Topology.Load(baseline);
                var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
                var routes=(System.Collections.IList)typeof(StudioWindow).GetField("routes",flags).GetValue(studio);
                var type=typeof(StudioWindow).GetNestedType("Route",System.Reflection.BindingFlags.NonPublic);var route=Activator.CreateInstance(type,true);
                var worker=new Backend(new Settings{ApprovedDevices=new ApprovedDevice[0]});worker.SessionTarget=v;
                type.GetField("Device").SetValue(route,new DeviceInfo{Serial="TEST",Model="TEST"});type.GetField("Worker").SetValue(route,worker);
                type.GetField("Mode").SetValue(route,DisplayMode.Extend);type.GetField("Display").SetValue(route,new DisplayInfo{Virtual=true,MonitorPath=v.MonitorId});
                var picker=(ComboBox)studio.Window.FindName("TopologyPicker");var move=(Button)studio.Window.FindName("Layoutbottom");var apply=(Button)studio.Window.FindName("LayoutApply");
                routes.Add(route);try{studio.Topology.SetBusy();if(move.IsEnabled)throw new Exception("Move allowed during startup");
                    worker.LayoutReady=true;studio.Topology.PollAccess();picker.SelectedIndex=1;if(move.IsEnabled)throw new Exception("Physical screen movable");
                    picker.SelectedIndex=2;if(!move.IsEnabled)throw new Exception("VDD move locked");move.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    if(!apply.IsEnabled || studio.Topology.CurrentDraft[2].Y!=baseline[0].Height)throw new Exception("Live draft cannot apply");
                    worker.LayoutReady=false;studio.Topology.PollAccess();if(apply.IsEnabled)throw new Exception("Move allowed during teardown");
                }finally{routes.Remove(route);((IDisposable)route).Dispose();studio.Topology.Load(baseline);}
            });
            test("theme surfaces follow seed hue; selected labels and buttons have AA contrast",delegate {
                foreach(var seed in new[]{"#66BDE7","#70A5C2","#E497B4","#65B7A0","#000000","#FFFFFF","#FFFF00"}){
                    studio.ApplyTheme(seed,seed,false);var color=(System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(seed);
                    var palette=new ThemePalette(color);
                    if(ThemePalette.Contrast(palette.Strong,palette.Selection)<4.5 || ThemePalette.Contrast(palette.Strong,System.Windows.Media.Colors.White)<4.5 || ThemePalette.Contrast(palette.Ink,palette.PrimaryTile)<4.5)throw new Exception(seed);
                    if(((System.Windows.Media.SolidColorBrush)studio.Window.Resources["ThemeSidebar"]).Color!=palette.Sidebar)throw new Exception("Stale sidebar");
                }
                studio.ApplyTheme("#70A5C2",UiText.Get("雾霾蓝"),false);
            });
            test("render five pages in both languages with synthetic data only",delegate {
                string dir=Path.Combine(Path.GetDirectoryName(report),"studio-preview");
                var device=(ComboBox)studio.Window.FindName("DevicePicker");var display=(ComboBox)studio.Window.FindName("DisplayPicker");
                var refresh=(Button)studio.Window.FindName("AppleRefresh");var appleQuality=(ComboBox)studio.Window.FindName("AppleQuality");
                var backend=studio.AppleBackend;studio.AppleBackend=new FakeApple{Single=true};
                display.ItemsSource=new[]{new DisplayInfo{Virtual=true,MonitorPath="SYNTHETIC",Slot=5,Description=@"\\.\DISPLAY5 ""VDD by MTT"" 1920x1080 at (2560,0)"}};
                display.SelectedIndex=0;
                studio.Page("Apple");refresh.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Until(()=>refresh.IsEnabled);appleQuality.SelectedIndex=2;
                foreach(string language in new[]{"zh-CN","en-US"}){
                    studio.ApplyLanguage(language,false);
                    device.ItemsSource=new[]{new DeviceInfo{Serial="SYNTHETIC-0005",Model="Android",Name=UiText.English?"Sample Android tablet":"示例 Android 平板",State="device",Trusted=true}};
                    device.SelectedIndex=0;
                    ((TextBlock)studio.Window.FindName("LayoutState")).Text=UiText.Get("合成布局 · 仅作界面预览");
                    ((TextBlock)studio.Window.FindName("FooterStatus")).Text=UiText.Get("工作台已就绪。点击刷新发现设备，启动窗口不会自动操作手机。");
                    foreach(string page in new[]{"Home","Apple","Setup","Settings","Logs"}){
                        studio.Page(page);studio.Window.UpdateLayout();
                        studio.RenderPreview(Path.Combine(dir,language,page.ToLowerInvariant()+".png"));
                    }
                }
                studio.Page("Home");
                studio.ApplyTheme("#65B7A0",UiText.Get("薄荷"),false);studio.Window.UpdateLayout();studio.RenderPreview(Path.Combine(dir,"themes.png"));
                studio.AppleBackend=backend;
                studio.ApplyTheme("#70A5C2",UiText.Get("雾霾蓝"),false);
                studio.Page("Home");
            });
            lines.Add("RESULT passed="+(lines.Count-failed)+" failed="+failed);
            lines.Add("Scope: own WPF window rendered to PNG; no desktop screenshot, ADB, phone or driver actions.");
            File.WriteAllLines(report,lines);LastExitCode=failed==0 ? 0 : 1;
        }
    }
}
