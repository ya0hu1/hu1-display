# 实时 H.264 扩展桌面 · 独立 64 秒验收

本页记录独立发送器 `Hu1.Desktop60.exe` 的限时验收。使用工作台持续扩展和全屏，请看[Apple USB 工作台指南](../../../docs/apple-studio.md)，使用工作台对应的 `Hu1-Studio-HD.ipynb`（流畅档也兼容 `Hu1-Studio.ipynb`）。两种接收文件不能混用。

这次源是你明确选择的 Windows 虚拟显示器，不是预先编码的测试片。只支持已经扩展、非主屏、路径唯一的 MttVDD。默认不采集，六位码和 USB 目标匹配后才创建采集 DC；布局变化、断线、回执错误或队列持续拥塞即停止。不安装驱动、不更改排列、不自动重连、没有触控回传。无需为 iPad 签名。

1. Windows「Apple 设备 → 文件 → Carnets」添加 `Hu1-Desktop60.ipynb`，在前台 Carnets 运行代码单元。前一个接收单元须先结束。不要用合成视频的 `Hu1-Video60.ipynb` 配对。
2. 打开 `Hu1.Desktop60.exe`，选择列出的 `DISPLAYn` 和 USB 临时编号，确认该屏没有敏感窗口，再在电脑上输入笔记本此轮的六位码。CLI 可用 `--list` 只读查看候选，或 `--send DISPLAYn USB_HANDLE` 指定刚核对的目标。未列出的屏幕一律拒绝。
3. 将空白文档或网页拖入这块虚拟屏，滚动至少 10 秒，看看字、颜色、指针和窗口的跟随情况。测试在 64 秒后正常收尾。发送窗口 Q/Esc、关窗、拔线或中断单元可提前断开，提前停止不算完整通过。不要分享运行过的笔记本；关闭预览不是安全擦除。
4. `captured` 是实际采集并编码的样本数，`changed` 是和前一次采样逐字节不同的 RGBX 图数（含指针），`presented` 和 `compositor_fps` 来自 iPad 的视频帧提交回调。静止画面可以重复采到，但不会重复计入 `changed`。`peak_lead_ms` 是播放器报告点上已收媒体末端与播放时间的差，不是输入到面板延迟。编码为有损 960×540，目标 60；如果错过时隙，只延长之前图片的时长，不补造图片凑数。

**English:** Choose the extended virtual display and USB handle in the Windows sender, then enter the local code from `Hu1-Desktop60.ipynb` in foreground Carnets. This 64-second trial encodes live desktop samples, not a stored movie. Compare actual captures, changes, player reports and perceived input lag separately.

## 实现和复现

- x64 Windows 系统自带的**同步** Microsoft H.264 MFT，内存 NV12 输入，Baseline/6 Mbps 目标；不声称在用硬件编码。单独采集线程拥有专属 DC 和 COM 编码器，分片队列最多有一片等待发送。检测到布局变化，不切换主屏。只在内存中传递桌面数据；发送端不写桌面录像。
- 专用握手 `HUID0001`。每 250 ms 传最多 15 个有独立长度和实际媒体时长的访问单元。Carnets 对每片、每个 NAL、源时序和首关键帧做边界检查，只接受此配置的 SPS/PPS；只把 VCL 样本放入**本端**构造的 fMP4，不接受发送端提供的 HTML/MP4 容器。复用经测试的 iPad 本机回环播放器，窗口关闭时移除桌面预览。系统编码器给出不同参数时安全失败，不动态信任新配置。
- 从本目录 `./build.ps1` 构建；`python make_notebook.py bin/Hu1-Desktop60.ipynb` 生成干净的匹配接收文件。`bin/Hu1.Desktop60.exe --self-test`；`python tests/check_desktop.py bin/Hu1-Desktop60.ipynb`；`python tests/disconnect.py bin/DesktopLoopPeer.exe`；再运行 `python ../video/tests/playback.py bin --desktop --browser "${env:ProgramFiles(x86)}/Microsoft/Edge/Application/msedge.exe"`。回环测试使用实时生成的滚动 RGB 页面，和 USB 发送端共用变换、编码、分片、定时与回执逻辑，不采集真实桌面。
- 原生 ABI 依据 Windows SDK 的 `mfapi.h`、`mfobjects.h` 和 `mftransform.h`（[Microsoft Win32 metadata](https://github.com/microsoft/win32metadata/tree/main/generation/WinSDK/RecompiledIdlHeaders/um)）；构建只用系统 .NET Framework 编译器，不需要下载第三方编码器。

## 此候选的证据（2026-11-30）

Windows 下载目录同一 EXE 的内置检查 26 项通过；桌面协议接收端 6 项通过；错握手、错码、错误回执和中途断线 4 项回环通过。真实编码链路 + 临时 Edge iframe 的 64 秒**合成 RGB 实时回环**：3840 次采样、3840 次变化、播放器回报 `presented=3840`、`compositor_fps=59.99`、`drops=3`、`first_part=1`、`peak_lead_ms=267`。这是不同浏览器 API 的独立计数，不做帧数相加。

独立 `tests/VddBench.cs` 用同一采集及编码代码，明确选择本机 1920×1080 MttVDD，先匹配两色标记，再做 4 秒内存测速，不传输、不保存画面：240/240 个采样，平均采集 10.4 ms、RGBX → NV12 0.9 ms、编码 0.8 ms。这不是动态桌面长测。同一对桌面候选产物在一台 iPad 上完成了约 64 秒真实桌面 USB 验收：采集 3839 幅、132 幅与上次采样像素不同、播放器提交 3839 幅、报告掉帧 0、首片起播，播放器回报率 59.97/s；用户确认可用。峰值媒体提前量 250 ms，不是输入到面板延迟。没有据此推断高运动负载、久用或热拔插表现。[工作台集成](../../../docs/apple-studio.md)需按其自身候选另行验收。 iPhone 未测。

候选 `Hu1.Desktop60.exe` SHA-256 `6675ff804ee3d586ce61ce3c01295b951a6612b2a6924ebcf22ce4b414801b97`；`Hu1-Desktop60.ipynb` SHA-256 `d04d345140be9fc451e88220502d04383aa36fbc390f26318fab865618f4b514`。
