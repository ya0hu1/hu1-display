# 60 fps 视频路径：USB 增量播放实验

## iPad 实机短测

Windows 使用 `Hu1.Video60.exe`，iPad 使用配套的 `Hu1-Video60.ipynb`。Windows 将已编码的 960×540 合成图按实际时间经 USB 发送。画面中 000–239 是编码前绘制的帧号，每四秒重复；视频时间戳不重置，整场 64 秒。**这是验证传输和播放的实验，不采集真实桌面**；不依赖 MttVDD 启用状态，不需要付费签名、额外 Python 包、Wi-Fi 或互联网。

1. 经 Windows「Apple 设备 → 文件 → Carnets」添加笔记本。在 iPad 的本机 Carnets 中运行单元并保持播放器可见，不切 Safari。若之前的接收单元还在运行，先停止它释放端口。
2. Windows 双击 EXE（或 `Hu1.Video60.exe --list` 列候选后用 `--usb 编号`）。核对 USB 编号，将**笔记本里**的六位码输入电脑；不用 iPad 密码。等播放器就绪才显示码，如需手势，点嵌入页的「播放 / Play」。
3. 视频播放到结束才回 `PLAY_END`。`first_part` 是播放器的第一次视频帧回报到达时，接收端已收到的媒体片数（共 256）。`compositor_fps` 来自 `requestVideoFrameCallback` 的 `presentedFrames` 增量和播放器侧经过时间；`drops` 是浏览器报告的掉帧（-1 表示未知）。`peak_lead_ms` 是回报采样点上的已收媒体末端与已呈现媒体时间差，不是鼠标到面板的端到端延迟。能按时结束也不等于跑满 60 帧。关发送端、中断单元或拔线可提前结束；重新运行生成新码。
4. 如页面不出现、没有实验码或没有持续的视频帧回报，保留页面上的错误提示。前台 WebView 必须支持该 AVC 编码的 MediaSource 或 ManagedMediaSource、视频帧回调及本机 iframe；不支持就停止，不会把完整文件播放、分片接收数或离线编码速度当作替代证据。现有图片扩展屏接收端不变。

**English:** Run the matching notebook in foreground Carnets and enter its local code in the Windows sender. Watch the synthetic frame counter while the 64-second USB feed is still arriving. This measures player presentation reports, not physical scanout or interactive desktop streaming.

## Windows 离线编码探针

这个探针只回答「本机能否为 960×540 的连续变化源生成 60 fps 的 H.264 数据？」。它不读桌面、不连接 iPad、不启用虚拟屏，也不修改现有 Carnets 图片接收协议。

在 x64 Windows 的本目录运行 `./build.ps1`，再运行 `./bin/Synthetic60.exe scroll60.mp4`（指定新文件，不覆盖）。使用系统自带 WinRT Media Transcoder 和内存 NV12 源，无需下载安装 FFmpeg 或开发者签名。源画面每帧滚动并移动标记，时间戳按每秒 60 个样本生成；请求硬件加速不等于确认选中了硬件编码器。此处生成**完整 MP4 文件**，不是低延迟流式发送实现。

`python verify_clip.py scroll60.mp4` 核对单一 AVC 视频轨、分辨率、240 个非空画面样本及其 NAL / 块边界、样本时间表和 4 秒时长。`python tests/check_fixture.py scroll60.mp4` 另用内存中的五份损坏副本做负例。检查器针对本探针输出的非分片 MP4，不是通用解码器。

**2026-11-30 本地证据**：Windows 编码准备和离线转码合计 896 ms，所得文件的样本表和画面数据检查通过。该测试片 SHA-256 `40f2a482f509f496abcb9b352f12bbfe681abda341b3782e09dc33bfd13b7a6f`，产物不纳入仓库。这个时间不含真实桌面采集、USB 或播放；不能作为端到端 FPS 或逐帧延迟。

## 构建和验证增量路径

在本目录使用 Windows Python 3.12：

```powershell
./build.ps1
./bin/Synthetic60.exe counter.mp4
python prepare_stream.py counter.mp4 bundle
./build-stream.ps1 -FixtureDirectory bundle
python tests/check_stream.py bundle
python tests/playback.py bundle --browser "${env:ProgramFiles(x86)}/Microsoft/Edge/Application/msedge.exe"
```

`prepare_stream.py` 只接受验证过且无时间重排、单块的固定 240 帧源；为 15 帧一个的媒体片生成独立 `moof/mdat`，重新编号，跨循环连续累积 `tfdt`。只分发 `Hu1.Video60.exe`、`Hu1-Video60.ipynb` 和许可。合成媒体嵌入 EXE，接收单元逐片校验固定 SHA-256，来自不同生成批次的笔记本不能混用。`LoopPeer.exe` 只是回环测试程序。

专用握手 `HUIF0001`。停止逐图更新 notebook：Carnets 将验证后的分片放入最多 16 片的内存缓存，由嵌入播放器按序取得。设备内 HTTP 只监听 IPv4 回环随机端口、使用随机会话路径、同源 POST 检查及禁止缓存；没有目录或任意文件访问接口。分片等待、无首帧、播放严重落后、错码、错片或 USB 断开都会终止，不回退到 LAN 或主屏。

**本地测试证据，2026-11-30**：7 项结构/协议/边界回归通过；最终笔记本代码 + 实际 C# 发送循环 + Windows Edge 临时配置的跨源 iframe 回环，64 秒合成源，第 **1/256** 片即有首帧回报。最终 `presented=3839`、`wall_ms=63971`、`drops=1`、`peak_lead_ms=283`、播放器提交率约 **60.00/s**。不是 iPad 数据，也没有实时桌面编码或硬件解码证明。EXE SHA-256 `c2f35065bed9ff29c4cdeed2202bf462a31eab38de6f790cbc1413130bec41f2`，笔记本 `349751258d2e9d83a8fa2537a285f11f06bb5963b6c05615b66d9f44142655c3`。随后同一组产物在一台 iPad 的前台 Carnets 经 USB 跑完 64 秒：`presented=3840`、`wall_ms=63981`、`drops=0`、`first_part=1`、`peak_lead_ms=250`，播放器提交率 **60.00/s**，用户反馈画面很顺。提前量不是鼠标到屏幕的延迟，这次也不是实时桌面。下一步使用[真实虚拟屏实时编码验收](../desktop60/README.md)。
