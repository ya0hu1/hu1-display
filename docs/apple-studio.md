# 用 iPad 做 Windows USB 扩展屏

在带 **Apple USB** 页面的 Windows 便携包里，晖映把一个独立的 Windows 虚拟桌面送到前台 Carnets。没有固定结束时间，不需要 Apple 开发者账号、付费签名、ADB 或云中继。iPhone 尚未实测。

## 第一次连接

1. 在 Windows 11 x64 上解压整个便携包，运行 `Hu1.Display.exe`，打开 **Apple USB**。用数据线连接并解锁 iPad，确认「Apple 设备」能看到它。Windows 需要已有一块启用为**扩展**的非主屏 MttVDD；工作台不会安装驱动、改变布局或挪动窗口。
2. 在「Apple 设备 → 文件」选择 iPad 上安装的 Carnets 或 Carnets Plus，添加 `packages/Apple/Hu1-Studio-HQ.ipynb`。也可在工作台的「准备 iPad 接收端」中导出同一文件。已有 `Hu1-Studio-HD.ipynb` 可用于 540p 和 720p，更早的 `Hu1-Studio.ipynb` 可用于 540p。
3. 结束旧接收单元，在 iPad 的 Carnets 中运行 **Hu1-Studio-HQ.ipynb** 的代码单元，保持前台。等待播放器就绪和六位码出现。码在本机输入即可，不要发给他人或分享运行过的笔记本。
4. 在工作台点 **刷新设备和屏幕**。只有一个合格候选的下拉框会预选；有多个时须手选。USB 编号是临时编号，不是设备名。核对设备、虚拟屏和要分享的窗口，选好画质后，输入本轮六位码，按 **Enter** 或 **连接所选扩展屏**。刷新不会启动采集，切换任一目标会清空旧码。配对成功前不采集，也绝不回退采集主屏。

## 画质怎么选

| 档位 | 传输分辨率 | 目标帧率 | 目标码率 |
| --- | --- | --- | --- |
| 流畅（默认） | 960×540 | 60 fps | 6 Mbps |
| 清晰 | 1280×720 | 60 fps | 10 Mbps |
| 全高清 | 1920×1080 | 60 fps | 18 Mbps |
| 高分辨率（预览） | 2560×1440 | 30 fps | 22 Mbps |

- 1080p 和 1440p 需要 `Hu1-Studio-HQ.ipynb`。为保留源细节，这两档会在需要放大源画面时提示调整虚拟屏。对常规 16:9 副屏，在 Windows 显示设置中选对应分辨率或更高，再回工作台刷新。工作台保留源画面的宽高比。
- `Hu1-Studio-HQ.ipynb` 明确标记 540p 使用的限幅 BT.601 矩阵，720p 及以上使用限幅 BT.709 矩阵。对比时用同一虚拟屏、同一页面、同一全屏方式，先看静态小字和色块，再滚动页面。帧率取决于 Windows 采集与编码、USB 传输和接收端播放。
- 连接前选好画质。采集或播放跟不上时，工作台显示对应提示并保留原设备与屏幕选择。降低画质后重新运行接收单元，用新码重连。USB 设备已变化时重新刷新。

## 全屏、持续显示和停止

- 将一个窗口拖到所选扩展屏。等 iPad 出现视频后，**在视频上点「全屏 / Full screen」**。这是请求系统全屏，不是放大笔记本单元。iPadOS 需要本机手势；若正在分屏或窗口模式，先将 Carnets 最大化。如果没有自动播放先点「播放」，等画面出现再点「全屏」。播放器会尝试标准全屏或 WebKit 原生视频全屏，工作台根据播放器回报显示窗口或全屏状态。
- 默认 **完整显示**，能看到任务栏和桌面四角，宽高比不同时留黑边。点 **铺满（裁切）** 可填满视口，桌面边缘可能被裁掉。点画面可唤回工具栏，退出全屏后会话继续。若进入系统原生视频界面，缩放和退出以系统控件为准。
- 持续显示时让 Carnets 保持前台。工作台显示共享目标、播放时间、采集/变化/提交数、提交率与掉帧。点 **停止 Apple 会话**（或从托盘停止）后，接收端清理预览并确认停止。确认停止后，设备和屏幕选择会保留，重新运行单元并输入新码即可重连。拔线或布局变化后，先刷新并核对目标再配对。
- 仅传画面：没有主屏镜像、音频、触控或剪贴板回传，不与 Android 同时推流。已有播放器回报时，`%LOCALAPPDATA%\DeskLinkStudio\apple-last-session.json` 保存最近一轮的数字摘要，不含图像、配对码或设备标识。`completed` 表示接收端确认停止，不表示播放足够久；`FullscreenSeen` 表示播放器曾报告全屏，不表示调整了分辨率。掉帧未知时显示「—」。

## English quick start

In a kit with **Apple USB**, add `packages/Apple/Hu1-Studio-HQ.ipynb` via Apple Devices → Files. Select the installed Carnets or Carnets Plus app. Run the code cell in the foreground. In Studio, refresh and check the USB device and non-primary extended MttVDD. Choose a quality, enter the temporary six-digit code and press Enter. The 540p, 720p and 1080p profiles target 60 fps. The 1440p preview targets 30 fps. For a 16:9 desktop, set the virtual display to at least 1920×1080 or 2560×1440 to use the respective higher quality. The HD notebook works with 540p and 720p on the same Studio build. The original `Hu1-Studio.ipynb` works with 540p. Once the video plays, **tap Full screen on the iPad**. Fit keeps the whole desktop and fill may crop the edges. Keep Carnets in the foreground. To reconnect, rerun the cell and pair with a fresh code. iPhone awaits hardware validation.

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

### 1080p / 1440p · Windows 与 iPad 验证

- EXE SHA-256 `6ba093a809149c2cc0e0442683388fe6b4c4dfb81ecbeaf1d64769a1e6a823c9`。Windows 本地磁盘四套自测依次通过 **104/104、35/35、9/9、22/22**，验证了高画质源分辨率限制、档位与播放异常后重试。464 条双语资源、笔记本生成一致性、HQ 接收边界 11 项和 Windows 错码/异常连接 7 项通过。
- HQ 笔记本 SHA-256 `be2862b847a0d946486ec6ee438f767a74a359e01c96da96fc9b8a6ff2beee85`。每档发送 120 秒合成滚动页。1080p 回环提交 7175 幅 / 119666 ms，**59.95 fps**，播放器报告 7 掉帧，媒体提前量峰值 267 ms。1440p 回环提交 3582 幅 / 119365 ms，**30.00 fps**，4 掉帧，峰值 233 ms。两档都核对了实际解码尺寸、黑白和 RGB 色块、全屏切换和停止回执。540p、720p 及旧接收文件另做短回环。
- Windows 真实 1920×1080 MttVDD 的独立 4 秒采集基准完成 **182/240 帧**，平均采集 14.7 ms、转换 4.7 ms、编码 2.6 ms。基准每帧执行色彩转换，无 USB 传输或画面记录。
- 同一 EXE 和 HQ 笔记本在 iPad 的 Carnets Plus 通过 1080p USB 扩展屏验收。Windows 源为 1920×1080 / 60 Hz，目标 60 fps。约 158 秒内采集 7608 幅，播放器提交 7597 幅 / 158013 ms，平均 **48.07 fps**，报告 0 掉帧，进入过全屏并确认停止。1440p 真机播放、iPhone 和 iPad 色彩对比仍待测试。

## 开发者复现

在 Windows 仓库根目录运行以下 PowerShell 命令，需要 .NET Framework 4.8、Python 3.10+ 和 Edge。本地测试文件留在 `bin`，不随便携包发布。

```powershell
$lab = 'experiments/ipad-usb/desktop60'
$video = 'experiments/ipad-usb/video/tests'
$b = Join-Path (Get-Location).ProviderPath 'bin/apple-playback-test'
& "$lab/build.ps1" -OutputDirectory $b
python "$lab/make_notebook.py" --studio-hq "$b/Hu1-Studio-HQ.ipynb"
python "$lab/tests/check_studio.py" "$b/Hu1-Studio-HQ.ipynb"
python "$lab/tests/disconnect.py" --hq 1080 "$b/DesktopLoopPeer.exe"
& "$env:WINDIR/Microsoft.NET/Framework64/v4.0.30319/csc.exe" /nologo /r:System.Web.Extensions.dll "/out:$b/FullscreenCheck.exe" "$video/FullscreenCheck.cs"
python "$video/playback.py" $b --studio 120 --hq 1080 --browser "${env:ProgramFiles(x86)}/Microsoft/Edge/Application/msedge.exe" --fullscreen-helper "$b/FullscreenCheck.exe"
python "$video/playback.py" $b --studio 120 --hq 1440 --browser "${env:ProgramFiles(x86)}/Microsoft/Edge/Application/msedge.exe" --fullscreen-helper "$b/FullscreenCheck.exe"
```

HQ 持续协议使用 `HUIS0003`。配对成功后确认一字节的固定画质编号，接收端使用匹配的 H.264 编码配置建立播放器。发送端兼容 `HUIS0002` 的两档画质和 `HUIS0001` 的流畅档。握手不符时不发送配对码。带序号的零长度分片表示主动停止，正常结束须收到回执。接收端最多保留 16 个分片和 24 MiB 已封装媒体。打本地包可用 `python tools/make-apple-studio-kit.py <原始便携ZIP> <已测EXE> <新ZIP>`。
