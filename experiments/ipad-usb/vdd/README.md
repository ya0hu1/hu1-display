# Carnets USB 扩展桌面（独立实验）

与相邻的合成色条探针不同，此发送端采集 **已经启用、明确选择的独立 MttVDD 桌面**。不安装驱动、不激活或停用显示器、不更改 Windows 排列；不用开发者账户、签名、Wi-Fi 或触控回传。启动前把不适合出现在设备上的窗口移走。Carnets / Jupyter 可能自动保存运行中的单元输出；不要分享运行过的笔记本。正常收尾会把图像换成结束提示，但这不是安全擦除。

## 无损压缩模式：滚动文档

在 Windows 的「Apple 设备 → 文件 → Carnets」把 **`Hu1-Compact.ipynb`** 添加到 iPad。运行笔记本单元、保持前台，在 **`Start-Compact.cmd`** 窗口选定独立虚拟屏、USB 编号并输入该轮六位码。默认 12 次/秒以便与原模式比较；在发送窗口按 **3** 试目标 20、**2** 回到 12、**1** 切换省电，**Q/Esc** 停止。分辨率均为 960×540，并非 iPad 面板刷新率。没有付费签名或额外 Python 包，仍不支持触控回传；Carnets 可能自动保存输出。

从源码构建：运行本目录 `build.ps1`，把 `Start-Compact.cmd` 放到 EXE 旁。运行 `python ../carnets/make-notebook.py --compact Hu1-Compact.ipynb` 生成无输出的接收端。命令行入口为 `Hu1.VddPreview.exe --compact [DISPLAYn USB_HANDLE]`。握手 `HUIC0001` 区别于 `HUIL0001`；两套文件不能交叉配对。原始模式和旧笔记本可保留供对照或回退。

**English:** Use `Hu1-Compact.ipynb` with `Start-Compact.cmd` for lossless compression. Enter the code in the Windows console, try the same scrolling page at the default 12 target and press **3** for a 20 target. Q/Esc stops the session. The old Live receiver still works with `--live`.

## 原始持续模式

1. 使用本地验收目录中的 `Hu1.VddPreview.exe`、`Start-Live.cmd` 和 `Hu1-Live.ipynb`。从源码构建时，在本目录运行 `./build.ps1`，将 `Start-Live.cmd` 拷到生成的 EXE 旁边；用 `python ../carnets/make-notebook.py --live Hu1-Live.ipynb` 生成接收文件。
2. Windows「Apple 设备 → 文件 → Carnets」添加 **Hu1-Live.ipynb**。在 iPad 的 Carnets 中运行代码单元；在 Windows 双击 **Start-Live.cmd**，明确选择列出的非主屏 MttVDD 与 USB 临时编号，再输入当次六位码。或使用 `Hu1.VddPreview.exe --live DISPLAYn USB_HANDLE` 指定刚核对过的两个目标。重插设备后重新核对。已有的 `Hu1-Live.ipynb` 可沿用；色条和短测笔记本不能用于持续模式。
3. 将空白文档拖入所选屏幕。960×540 等比显示；鼠标在该屏幕范围内时显示对比色指针，仍用电脑的键盘鼠标操作。持续模式没有 60 帧或 90 秒总时限，默认用流畅档，活动时目标 12 次/秒。Windows 发送窗口按 **1** 切换到省电档（4 次/秒），按 **2** 回到流畅档，无需重连。静止时只交换心跳；流畅档持续静止后的采样间隔约 250 ms，省电档约 500 ms。适合拖动、滚动和放参考资料，不是高刷视频方案。
4. 在 **Windows 发送窗口**按 **Q / Esc** 正常停止；`STOP ACK` 表示对端确认收尾。中断 Carnets 单元、拔线、回执错误、传输超时或已检测到的布局变化都会结束当前会话，不回退主屏或自动重连。要重新使用，请重新运行单元并输入新码。不要分享已运行的笔记本。

**English quick start:** Copy `Hu1-Live.ipynb` into Carnets using Apple Devices file sharing. Run the code cell in foreground Carnets, open `Start-Live.cmd` on Windows, select the extended virtual display and USB handle, then enter the one-time notebook code in the console. Drag a window onto the display. In the Windows console press **1** for power saving (target 4 samples/s), **2** for smooth scrolling (default, target 12), or Q / Esc to stop. The same live notebook works with both profiles. No touch input, Wi-Fi fallback or primary-screen mirroring.

## 60 帧短测

1. Windows 在本目录运行 `./build.ps1`，或使用本地验收件 `Hu1.VddPreview.exe`。用 `python ../carnets/make-notebook.py --desktop Hu1-VddPreview.ipynb` 创建干净接收文件，经 Apple 设备的「文件 → Carnets」添加到目标 iPad。不要用旧色条笔记本代替。
2. `Hu1.VddPreview.exe --list` 只列可用的扩展屏，不捕获像素；没有候选时停止。必要时先在 Windows 显示设置为目标 MttVDD 选择「将桌面扩展到此显示器」。不选择「复制」或「设为主显示器」。USB 临时编号由相邻的 `Hu1.IpadProbe.exe --list` 列出，或在预览程序的交互提示中查看；重插后重新选。
3. 在 Carnets 打开新笔记本，运行代码单元，保持前台。双击 Windows 预览程序，选择 `DISPLAYn` 和 USB 临时编号，输入 **笔记本的六位实验码**（不回显）。要做肉眼验收，可改用 `Hu1.VddPreview.exe --demo DISPLAYn USB_HANDLE`：配对后在那块真实 Windows 桌面上创建蓝色计数窗口，并在结束时关闭它。计数在窗口中绘制，不是对传输帧加的水印。普通模式可以拖入一份无敏感信息的空白文档来核对；没有主屏镜像模式。
4. 一次 60 帧，640×360 等比缩放留边。每帧需完整回执才发送下一帧，并间隔至少 500 ms；这是低帧率验收，不是 60 FPS 视频。手动检查画面和计数是否变化，同时核对 Windows 的 `ACK 60/60`。可用 Ctrl+C、关闭发送端、拔线或中断单元停止；停止不会改动原有显示布局。

## 安全边界与复测

- `QueryDisplayConfig` 绑定活动 source/target、监视器路径、主屏标志与物理像素布局，只接受已知 MttVDD 路径；拒绝共享源、重叠和歧义。仅创建**指定 GDI 显示设备的 DC**；不对全桌面按坐标裁剪，不用主屏作为后备。每次读取前后比对快照，检测到变化就丢弃待发帧并停止。独立握手 `HUIV0001`，与色条 `HUIR0001` 不互通；格式、帧数和超时由两端固定。USB 只复用原有本机 usbmux / 接收端回环端口。
- `Hu1.VddPreview.exe --self-test` 验证显示路径筛选、快照变化和指针裁剪。`--marker-test DISPLAYn` 仅在显式选中的虚拟屏中央短暂显示两块已知颜色，并从绑定的 DC 核对它们；没有 USB、截图文件或像素日志。
- 在 `carnets/` 运行 `python -m unittest discover -s tests -v`。Windows 跨语言回环：用 .NET Framework `csc /nologo /codepage:65001 /r:System.Xml.Linq.dll /out:TestPeer.exe tests/TestPeer.cs Session.cs ../windows/UsbMux.cs ../windows/Pattern.cs` 构建测试程序；运行 `python tests/interop.py Hu1-VddPreview.ipynb TestPeer.exe`。只传合成像素，验证导出单元、颜色顺序、60 次有序回执，以及旧接收端、错码、错回执和中途断开。
- **2026-11-30 本地证据**：Windows 路径断言 11/11、真实 1920×1080 负坐标 MttVDD 双色标记通过；新协议 Windows 回环 5/5；旧色条 7 项单测和原发送端 50 帧回环通过。本轮验收 EXE 的 SHA-256 为 `85c043f0d573753b196b644e20c4d7b16da95a901ca55400086c3336b44d5c72`，桌面笔记本为 `b4551f1af8deb95bb56bda2080b79f66ad9c2bbe2c6b0ffe2b346db7a000a281`。随后用同一对产物在一台 iPad 上短测：Windows 逐帧核对到 `ACK 60/60`，用户确认看到真实虚拟屏上的计数窗口且数字递增。短测通过不等于持续模式真机验收。

### 持续模式的协议与测试

- 新笔记本固定握手 `HUIL0001`，同样只有一帧在途。小端 uint32 的低 31 位是本轮序号（从 1 开始）；高位为 0 时附固定长度 RGBX，高位为 1 时表示画面逐字节相同、无像素载荷。先要有完整图才接受心跳。双方用同一标记回执；零标记只在消息边界表示正常结束，也要回执。每次读有截止时间，心跳不触发图像编码或前端更新。
- 回环复现：在本目录用 `csc /nologo /optimize+ /r:System.Xml.Linq.dll /out:LivePeer.exe tests/LivePeer.cs CompactFrame.cs LiveTiming.cs LiveSession.cs Session.cs ../windows/UsbMux.cs ../windows/Pattern.cs` 编译合成源，再运行 `python tests/live-interop.py Hu1-Live.ipynb LivePeer.exe`（加 `--soak` 测 95 秒）。`--live-marker-test DISPLAYn` 在真实虚拟屏验证持续模式尺寸；它不发 USB。
- 2026-11-30 持续模式候选：Windows 本地验收件通过 14 项路径/指针断言，两种画布尺寸均读回正确标记。接收端 11 项单测通过；新协议回环 8/8（含拔线模拟、采集失败、错回执、正常停止确认），95 秒合成回环为 7 幅变化图 + 208 次静止心跳、停止回执正常。旧 60 帧桌面和 50 帧色条回环也通过。**这些不是持续模式的 iPad 长测或 iPhone 实测。** EXE SHA-256：`7ea0910a5959ae301ee5fc2c7e4681f23a4e7f47136178db389e165db7f26727`；持续笔记本 SHA-256：`015a6740577648965e9fb451b1f60e81758e888c583efdc9194b7dedc8f8f5ed`。

### 滚动性能怎么验收

使用相同页面、USB 数据线、960×540 画布和同一份 Live 笔记本，分别在 1/2 两档连续滚动至少 10 秒。Windows 大约每 3 秒输出一次统计：`ack_fps` 是该时间窗内收到回执的**变化画面数 / 秒**，不是面板 FPS，静止时接近零是正常的；切档会重新计窗。`capture_ms`（含采集、布局核对、判重）及 `wait_ms`（主动限速等待）是每次采样的平均值；`write_ms` / `ack_ms` 只统计变化图，分别表示 Windows 写入通道、写完后等待回执的时间。后者包含传输、Carnets 生成 PNG / 提交输出等开销，不能当成纯 USB 时延或 iPad 绘制时间。不会积压帧来追赶目标。

- **上一轮真机**（省电节奏发送端 `b96b649`）：从首个回执到正常停止回执约 184 秒，45 幅变化图、356 次心跳；用户确认拖入页面可用，但感觉滚动帧率偏低。该轮包含大量静止时间，不用全程平均数推断滚动帧率。
- **本机对照**：同一 Windows 主机、同一生成的滚动文档、960×540、12 秒、相同 `Hu1-Live.ipynb`。旧发送逻辑 `b96b649` 收到 48 幅回执（3.99/s）；流畅档 128 幅（10.66/s）。两次均无静止心跳，本机 Python PNG 编码分别为 3.88 / 3.85 ms/图。测试使用本机 TCP 回环，没有采集桌面、使用 USB 或驱动 iPad 面板。候选 Windows EXE SHA-256：`66042bf90143078e322e545df7ca1e1803bd3b24bc3105b0ebc86e64b811db7f`。流畅档 iPad 实际滚动表现需单独验收。
- **同一候选的回归**：Windows 下载目录中的 EXE 通过 20 个内置断言；原接收端 11 项单测、持续协议 9 项回环通过，95 秒合成回环正常停止（17 幅变化图、510 次心跳）。
- **复现回环对照**：用上面的 `LivePeer` 编译命令将 `tests/LivePeer.cs` 换成 `tests/ScrollPeer.cs`，分别编译旧、新发送逻辑，输出 `Baseline.exe` / `Motion.exe`（旧版取 `b96b649` 的 `LiveSession.cs`，当时无需 `LiveTiming.cs`）。运行 `python tests/scroll-bench.py Hu1-Live.ipynb Baseline.exe Motion.exe`。`live-interop.py` 另外验证延迟回执时发送端不会提前传第二帧。

### 无损压缩验证（2026-11-30）

旧原始流 `63342f2` 的 iPad 验收约 46 秒后正常停止，219 幅变化图、249 次心跳。最近 8 个以变化图为主的统计窗：回执 5.0–9.9 幅/秒，采集 10.5–13.3 ms/采样，发送端写完载荷后等回执 78.9–86.4 ms/变化图。写入本机通道不等于 USB 已传完；这些数据不能区分旧接收端传输、编码和前端提交各占多少。

压缩路径用 Windows 的 DEFLATE 压缩 RGB 扫描行，舍弃 RGBX 中的填充字节而不损失颜色。每幅图有独立的长度、压缩流、序号和回执，静止时只发心跳。接收端限制输入和解压大小、检查行格式和流结束，将已验证的压缩数据封装为 PNG 而不再压缩。Windows 输出 `bytes`（每变化图平均压缩载荷字节）、`encode_ms`；iPad 的变化图回执附 `rx_ms`（读长度和载荷）、`png_ms`（校验与 PNG 封装）、`submit_ms`（提交 notebook 输出）。这些都不是屏幕实际绘制耗时，不跨设备相减时钟。

相同 Windows 主机、相同 960×540 合成滚动页，各 12 秒，**本机回环，无 iPad/UI**：

| 传输 / 目标 | 平均载荷/变化图 | 接收端生成 PNG 平均耗时 | 回执/秒 |
| --- | ---: | ---: | ---: |
| 原始 / 12 | 2,073,600 B | 4.20 ms | 10.64 |
| 压缩 / 12 | 36,655 B | 1.45 ms | 10.64 |
| 压缩 / 20 | 36,654 B | 1.49 ms | 15.97 |

约 98.2% 的载荷降幅仅适用于此合成页，照片/视频的压缩比会不同。Windows 下载目录的 EXE 通过 25 个断言（含高熵帧逐 RGB 字节比较），接收端 15 项单测，压缩与原始持续协议各 9 项回环；压缩 95 秒回环正常停止（17 幅图、505 次心跳）。新版 EXE SHA-256 `16fa334c2c7e9d09dca86635fa07edeeb71965390e5031fa670d07410377bdfc`，压缩笔记本 `0766ce60a5ccff5e9ef51ee436476d9f381ebba54ab89a0a9843fafe7b61ff59`。随后一台 iPad 的真机会话持续约 36 秒后正常停止（148 幅变化图、158 次心跳）；用户反馈 20 档比 12 档顺。在 20 档记录到的一个约 3 秒统计窗中，46 幅变化图和 3 次心跳，变化图回执 15.1/s；采集 12.7 ms/采样，压缩 12.6 ms/变化图，写完至回执 20.1 ms/变化图。这不是持续 20 fps 或面板 FPS 的证明。用于验证更高帧率的[Windows 合成 H.264 编码探针](../video/README.md)与这条图片通道独立。

复现：`live-interop.py --compact Hu1-Compact.ipynb LivePeer.exe`（可另加 `--soak`）；将上文 `ScrollPeer` 编译命令加 `/define:COMPACT_BENCH` 生成 `Compact.exe`，运行 `python tests/scroll-bench.py Hu1-Compact.ipynb Compact.exe`（20 档加 `--fast`）。仅使用合成像素，不保存桌面图像。
