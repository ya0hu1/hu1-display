# Carnets USB 扩展桌面短测（本地实验）

与相邻的合成色条探针不同，此发送端采集 **已经启用、明确选择的独立 MttVDD 桌面**。不安装驱动、不激活或停用显示器、不更改 Windows 排列；不用开发者账户、签名、Wi-Fi 或触控回传。启动前把不适合出现在设备上的窗口移走。Carnets / Jupyter 可能自动保存运行中的单元输出；不要分享运行过的笔记本。正常收尾会把图像换成结束提示，但这不是安全擦除。

## 运行

1. Windows 在本目录运行 `./build.ps1`，或使用本地验收件 `Hu1.VddPreview.exe`。用 `python ../carnets/make-notebook.py --desktop Hu1-VddPreview.ipynb` 创建干净接收文件，经 Apple 设备的「文件 → Carnets」添加到目标 iPad。不要用旧色条笔记本代替。
2. `Hu1.VddPreview.exe --list` 只列可用的扩展屏，不捕获像素；没有候选时停止。必要时先在 Windows 显示设置为目标 MttVDD 选择「将桌面扩展到此显示器」。不选择「复制」或「设为主显示器」。USB 临时编号由相邻的 `Hu1.IpadProbe.exe --list` 列出，或在预览程序的交互提示中查看；重插后重新选。
3. 在 Carnets 打开新笔记本，运行代码单元，保持前台。双击 Windows 预览程序，选择 `DISPLAYn` 和 USB 临时编号，输入 **笔记本的六位实验码**（不回显）。要做肉眼验收，可改用 `Hu1.VddPreview.exe --demo DISPLAYn USB_HANDLE`：配对后在那块真实 Windows 桌面上创建蓝色计数窗口，并在结束时关闭它。计数在窗口中绘制，不是对传输帧加的水印。普通模式可以拖入一份无敏感信息的空白文档来核对；没有主屏镜像模式。
4. 一次 60 帧，640×360 等比缩放留边。每帧需完整回执才发送下一帧，并间隔至少 500 ms；这是低帧率验收，不是 60 FPS 视频。手动检查画面和计数是否变化，同时核对 Windows 的 `ACK 60/60`。可用 Ctrl+C、关闭发送端、拔线或中断单元停止；停止不会改动原有显示布局。

## 安全边界与复测

- `QueryDisplayConfig` 绑定活动 source/target、监视器路径、主屏标志与物理像素布局，只接受已知 MttVDD 路径；拒绝共享源、重叠和歧义。仅创建**指定 GDI 显示设备的 DC**；不对全桌面按坐标裁剪，不用主屏作为后备。每次读取前后比对快照，检测到变化就丢弃待发帧并停止。独立握手 `HUIV0001`，与色条 `HUIR0001` 不互通；格式、帧数和超时由两端固定。USB 只复用原有本机 usbmux / 接收端回环端口。
- `Hu1.VddPreview.exe --self-test` 验证 11 项选择与快照断言。`--marker-test DISPLAYn` 仅在显式选中的虚拟屏中央短暂显示两块已知颜色，并从绑定的 DC 核对它们；没有 USB、截图文件或像素日志。
- 在 `carnets/` 运行 `python -m unittest discover -s tests -v`。Windows 跨语言回环：用 .NET Framework `csc /nologo /codepage:65001 /r:System.Xml.Linq.dll /out:TestPeer.exe tests/TestPeer.cs Session.cs ../windows/UsbMux.cs ../windows/Pattern.cs` 构建测试程序；运行 `python tests/interop.py Hu1-VddPreview.ipynb TestPeer.exe`。只传合成像素，验证导出单元、颜色顺序、60 次有序回执，以及旧接收端、错码、错回执和中途断开。
- **2026-11-30 本地证据**：Windows 路径断言 11/11、真实 1920×1080 负坐标 MttVDD 双色标记通过；新协议 Windows 回环 5/5；旧色条 7 项单测和原发送端 50 帧回环通过。本轮验收 EXE 的 SHA-256 为 `85c043f0d573753b196b644e20c4d7b16da95a901ca55400086c3336b44d5c72`，桌面笔记本为 `b4551f1af8deb95bb56bda2080b79f66ad9c2bbe2c6b0ffe2b346db7a000a281`。本记录不含扩展屏的 iPad 真机回执；上一轮真机通过的是色条，不是本轮桌面。未测 iPhone、长时间连续传输及真机热拔插。
