# 用 iPad 做 Windows USB 扩展屏

在带 **Apple USB** 页面的 Windows 便携包里，晖映把一个独立的 Windows 虚拟桌面送到前台 Carnets。没有固定结束时间，不需要 Apple 开发者账号、付费签名、ADB 或云中继。iPhone 尚未实测。

## 第一次连接

1. 在 Windows 11 x64 上解压整个便携包，运行 `Hu1.Display.exe`，打开 **Apple USB**。用数据线连接并解锁 iPad，确认「Apple 设备」能看到它。Windows 需要已有一块启用为**扩展**的非主屏 MttVDD；工作台不会安装驱动、改变布局或挪动窗口。
2. 在「Apple 设备 → 文件 → Carnets」添加 `packages/Apple/Hu1-Studio-HD.ipynb`，也可展开工作台的使用说明导出同一文件。若已添加，无须重复复制。旧 `Hu1-Studio.ipynb` 仍可用于流畅档；清晰档需要新文件。旧的 `Hu1-Desktop60.ipynb` 只用于独立的限时测试。
3. 结束旧接收单元，在 iPad 的 Carnets 中运行 **Hu1-Studio-HD.ipynb** 的代码单元，保持前台。等待播放器就绪和六位码出现。码在本机输入即可，不要发给他人或分享运行过的笔记本。
4. 在工作台点 **刷新设备和屏幕**。只有一个合格候选的下拉框会预选；有多个时须手选。USB 编号是临时编号，不是设备名。核对设备、虚拟屏和要分享的窗口，选好画质后，输入本轮六位码，按 **Enter** 或 **连接所选扩展屏**。刷新不会启动采集，切换任一目标会清空旧码。配对成功前不采集，也绝不回退采集主屏。

## 画质怎么选

- **流畅（540p）**：默认，960×540，目标码率 6 Mbps，兼容已有的 `Hu1-Studio.ipynb`。优先保证拖窗和滚动的流畅度。
- **清晰（720p）**：1280×720，目标码率 10 Mbps，使用与解码标记匹配的限幅 BT.709 色彩矩阵。适合文档、小字和表格；比 540p 多约 78% 的像素，电脑负载也更高。不等于 iPad 原生分辨率、精确校色或固定 60 fps。
- 画质在连接前选择。对比时用同一虚拟屏、同一页面、同一全屏方式；先看静态小字和色块，再滚动页面。如果清晰档不够顺，停止会话、切回流畅档，再用新码连接。错码或接收端未运行时可保留设备和屏幕选择，修复后用新码重试；USB 设备已变化则重新刷新。

## 全屏、持续显示和停止

- 将一个窗口拖到所选扩展屏。等 iPad 出现视频后，**在视频上点「全屏 / Full screen」**。这是请求系统全屏，不是放大笔记本单元。iPadOS 需要本机手势；若正在分屏或窗口模式，先将 Carnets 最大化。如果没有自动播放先点「播放」，等画面出现再点「全屏」。播放器会尝试标准全屏或 WebKit 原生视频全屏，工作台根据播放器回报显示窗口或全屏状态。
- 默认 **完整显示**，能看到任务栏和桌面四角；画面与屏幕宽高比不同时会有黑边。点 **铺满（裁切）** 可填满视口，但会裁掉部分桌面。点画面可唤回工具栏，退出全屏不等于断开。若进入系统原生视频界面，缩放和退出以系统控件为准。540p 和 720p 的目标都是 60 fps；全屏不是 iPad 原生分辨率，也不自动调整 Windows 显示模式。
- 持续显示时让 Carnets 保持前台。工作台显示共享目标、播放时间、采集/变化/提交数、提交率与掉帧。点 **停止 Apple 会话**（或从托盘停止）后，接收端确认停止并清理预览。拔线、布局变化或播放器中断会结束会话，不会自动重连或换屏。重连时重新运行单元并刷新、核对目标，使用新码。
- 仅传画面：没有主屏镜像、音频、触控或剪贴板回传，不与 Android 同时推流。已有播放器回报时，`%LOCALAPPDATA%\DeskLinkStudio\apple-last-session.json` 保存最近一轮的数字摘要，不含图像、配对码或设备标识。`completed` 表示接收端确认停止，不表示播放足够久；`FullscreenSeen` 表示播放器曾报告全屏，不表示调整了分辨率。掉帧未知时显示「—」。

## English quick start

In a kit with **Apple USB**, add `packages/Apple/Hu1-Studio-HD.ipynb` to Carnets via Apple Devices → Files. Run the code cell in foreground Carnets. In Studio, refresh, verify the USB device and non-primary extended MttVDD, enter the temporary six-digit code and press Enter. Once the video plays, **tap Full screen on the iPad**; maximize Carnets first if multitasking. Fit keeps the whole desktop; fill crops the edges. Native video fullscreen may use system controls. Stay in Carnets until you stop the session in Studio. Choose 540p Smooth or 720p Sharp before you connect; both target 60 fps. Sharp uses more PC resources and requires the HD notebook. The older `Hu1-Studio.ipynb` still works with Smooth. Neither mode uses native panel resolution. To reconnect, rerun the cell and pair again. No iPhone hardware validation yet.

## 验证范围

| 环境 | 证据与边界 |
| --- | --- |
| 先前的工作台限时构建（EXE `0d49e1b6…`）+ USB iPad | 采集 3825 幅，2699 幅发生变化，播放器提交 3825 幅 / 64013 ms，0 掉帧，确认结束。证明该 iPad 的 USB 桌面链路；不是持续版的真机全屏证据。 |
| 持续候选 · Windows 本地磁盘 | 同一 `Hu1.Display.exe` 的 `--self-test`、`--layout-self-test`、`--relay-self-test`、`--ui-self-test` 分别 **104/104、35/35、9/9、20/20**。UI 使用模拟后端；资源检查覆盖 444 条双语文案和干净接收文件生成一致性。 |
| 持续候选 · Windows Edge 回环 | 导出的笔记本 + 同源代码的实时编码测试发送端，合成滚动页、不采集用户桌面。265 秒后主动停止：1060 个媒体分片，15900 幅输入，播放器提交 15850 幅 / 264182 ms（59.99 fps），报告 2 掉帧，媒体提前量峰值 300 ms。在跨源 iframe 中用浏览器手势进入实际全屏、切换铺满/完整、退出并继续播放，最后收到停止确认。该帧率不是 iPad 面板刷新率。 |
| 异常与协议边界 | Windows 回环错协议、错码、错误回执、中途断开 4 项通过；对导出单元的 7 项测试覆盖立即停止、截断/乱序、长序号/时间戳、有限缓存和全屏状态。 |

持续候选 EXE SHA-256：`011a9138454cb71446146b0e4e13321b5c7033596d2f1c95eceec6daec1991fd`；`Hu1-Studio.ipynb`：`290f0f95a2b4ee6a4c55f48727f56c80ba2c8c05fc64dd783beff9e447b7aa49`。Android APK 使用原发行包的同一文件，本轮没有新的 Android 或 iPhone 真机测试。

**持续候选 · USB iPad 短测：** 用户确认真机可用，并反馈颜色和细节仍需改善。最近一轮播放器报告进入过全屏、提交 3026 幅 / 57414 ms、0 掉帧；未记录接收端确认停止。无固定时限和正常停止已通过较长的 Windows 回环验证，但这次短测不证明 iPad 的长时稳定性、退出全屏后继续播放或不同 iPadOS 的兼容性。复测时建议全屏运行至少两分钟，关闭前检查退出全屏和工作台停止。

### 720p 候选 · Windows 验证

- EXE SHA-256 `6b71a95a1be439821218b0d1e1aafaf53ab0320c389d1cb66a9f5a7d9b852235`：Windows 本地磁盘的四套自测 **104/104、35/35、9/9、21/21**，包含画质选择、错码重试、接收端未启动和设备消失；458 条双语资源及笔记本复现检查通过。
- 接收文件 SHA-256 `e31d080e10689977714537720f409cf532a1e247dd480e405d978f4b67e447c7`。720p 合成滚动页经 Windows 系统 H.264 实时编码、Edge 实际解码；视频尺寸 1280×720，黑/白/R/G/B 中心色块与预期每通道差不超过 12/255。110 秒回环提交 6570 幅 / 109505 ms（59.99 fps），报告 5 掉帧，媒体提前量峰值 283 ms；可进入全屏、切换显示方式并正常停止。结果不代表真实 iPad 色准、持续帧率或采集开销。
- 流畅档分别验证新版与已发布接收文件；协议检查 9 项，错问候、错码、错画质确认、错误回执和中途断开以回环覆盖。新版 iPad 真机画质与流畅度待验收，Android APK 不变。

## 开发者复现

在 Windows 仓库根目录运行以下 PowerShell 命令，需要 .NET Framework 4.8、Python 3.10+ 和 Edge。本地测试文件留在 `bin`，不随便携包发布。

```powershell
$lab = 'experiments/ipad-usb/desktop60'
$video = 'experiments/ipad-usb/video/tests'
$b = Join-Path (Get-Location).ProviderPath 'bin/apple-playback-test'
& "$lab/build.ps1" -OutputDirectory $b
python "$lab/make_notebook.py" --studio-hd "$b/Hu1-Studio-HD.ipynb"
python "$lab/tests/check_studio.py" "$b/Hu1-Studio-HD.ipynb"
python "$lab/tests/disconnect.py" --hd "$b/DesktopLoopPeer.exe"
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /r:System.Web.Extensions.dll "/out:$b/FullscreenCheck.exe" "$video/FullscreenCheck.cs"
python "$video/playback.py" $b --studio 110 --hd --browser "${env:ProgramFiles(x86)}/Microsoft/Edge/Application/msedge.exe" --fullscreen-helper "$b/FullscreenCheck.exe"
```

新版持续协议使用 `HUIS0002`。配对成功后确认一字节的固定画质编号；播放器只接受该档位预先校验的编码配置。流畅档也接受旧问候 `HUIS0001`。握手不符时不发送配对码。带序号的零长度分片表示主动停止，正常结束须收到回执；读到 EOF 不是停止确认。正常传输中只保留有限分片，避免长期累积旧桌面。打本地包可用 `python tools/make-apple-studio-kit.py <原始便携ZIP> <已测EXE> <新ZIP>`，不会推送或发布。
