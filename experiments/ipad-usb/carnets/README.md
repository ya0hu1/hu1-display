# 免费接收端选型：iPhone / iPad

**目标是让晖映自己提供第二块 Windows 桌面**，不是让用户换用另一款副屏软件。区分三个问题：谁生成/选择扩展屏、像素怎么传、谁负责运行 Apple 端的界面。无论选哪条路线，真正的「扩展」都需要 Windows 创建或启用一个非主屏显示目标（可复用项目的 MttVDD），选中它而不是采集主屏；仅能显示色条或播放视频不等于扩展验收通过。

## 结论与边界

| 路线 | 晖映保留什么 | 费用与限制 |
| --- | --- | --- |
| **普通 USB 线 + Carnets 笔记本**（已验证 iPad 色条和扩展屏短测） | Windows 仍由晖映选择 USB 设备、建立通道、发帧；晖映提供接收文件，Carnets 只是设备上的 Python 运行环境。Wi‑Fi 版 iPad 不需要蜂窝热点。 | 普通版 [Carnets – Jupyter](https://apps.apple.com/cn/app/id1450994949) 在中国区商店列为免费，支持 iPhone 和 iPad。使用已经上架的 App，本项目只分发原创笔记本，不分发第三方 App 或自签 IPA，无需自己的付费开发者账户、每周重签或云中继。**已在一台 iPad 的前台 Carnets 中通过 USB 显示动态色条及选定 Windows 虚拟屏的真实窗口，见[扩展桌面实验](../vdd/README.md)。未验证长时间真机表现或 iPhone。** |
| **Safari + 局域网 WebRTC**（面向普通用户） | 晖映提供接收网页、Windows 端配对和指定 VDD 的画面，可使用 [Pion](https://github.com/pion/webrtc) 等开放实现。在 AnyDisplay 帧协议与浏览器 RTP/信令之间需要适配，不能直接把现有字节流交给 Safari。 | 用户免装 App，不经过 App Store 签名。目标是可信局域网内直连，无需租公网 TURN；隔离网络不能保证可连。建议手动选择专用网卡、一次性配对、只读视频；不默认开放到所有接口、不收集麦克风/摄像头。这不是普通 USB 数据线直连。 |
| **Moonlight + Sunshine**（可选兼容后端） | Windows 可探索由晖映管理 VDD，通过 Sunshine 的 `output_name` 选择该显示器；接收 UI 和协议则由第三方负责。 | [Moonlight iOS](https://apps.apple.com/cn/app/id1000551566) 免费、开源；[Sunshine 配置](https://docs.lizardbyte.dev/projects/sunshine/latest/md_docs_2configuration.html)支持选显示器。适合验证局域网桌面性能，不是即插即用的普通 USB 接收端。独立安装和把它们的代码/二进制并入晖映是两件事，后者需遵守各自许可证。 |

不把 spacedesk 当成可直接集成的免费 SDK：[官方许可](https://www.spacedesk.net/licensing/)区分个人使用与系统集成。也不把免费原生签名当作免维护的公开分发：[Apple](https://developer.apple.com/help/account/basics/about-your-developer-account)说明免费个人签名的描述文件有效期为 7 天。Safari 若走 [USB 个人热点](https://support.apple.com/en-us/111785)，使用的是 IP 网络而非 usbmux，取决于 iPhone / 蜂窝版 iPad、运营商与网络可达性；不把它当作所有 iPad 的有线方案。

## 现在能试什么

[Carnets 上游仓库](https://github.com/holzschu/Carnets)说明 Jupyter 服务端和客户端都在本机；其 [Info.plist](https://github.com/holzschu/Carnets/blob/master/Carnets/Info.plist) 声明了文件共享和就地打开。文件共享用于传入笔记本；测试帧另走 usbmux 转发的 47822 端口。 每次只需一个 `.ipynb`，不需要导入 Swift 工程，不需要自己编译 Carnets，也不需要 `pip install`。

1. Windows 运行 `python make-notebook.py Hu1USB-Carnets.ipynb`（从本目录），或直接使用本地实验产物。用已有的 `Hu1.IpadProbe.exe --list` 重新确认 USB 编号，不硬编码曾经的编号。
2. Apple 设备安装普通免费 **Carnets – Jupyter**，打开一次。优先通过 Windows「Apple 设备 → 文件 → Carnets」添加这个 `.ipynb`；若共享列表没有该应用，可用「文件」拷贝到 Carnets 的本机位置。不要选远程 Jupyter 服务器。
3. 在 Carnets 打开笔记本，运行唯一的代码单元，保持前台；如旧 Swift 接收端仍在运行，先停止它以释放端口。在 Windows 端选择对应设备并输入笔记本显示的临时六位码。不要将已运行的输出当作公共模板传播。
4. Windows 须有 `ACK 50/50`，**人眼还须在设备上看到移动白条**。回执只代表 PNG 已提交给笔记本输出，不等于 WebView 已绘制或面板实际刷新。iPad 和 iPhone 分别验收；真实桌面使用单独的笔记本，不与色条握手兼容。不采集桌面来代替合成测试，不声称 Python 笔记本能持续 60 FPS。

接收代码只绑定 `127.0.0.1:47822`，固定帧长度，单次一条连接、最多 50 帧，有配对/空闲/传输超时。只处理固定格式 RGBX，不接受命令、路径或上传文件。接收代码不写文件；Jupyter 前端自身可能自动保存笔记本及输出。中断单元会释放监听，挂起 App 时的系统调度不作保证。

## 证据与复测

- 标准库单测：`python -m unittest discover -s tests -v`，覆盖分片帧、错误连接码、序号错误、截断、提交失败不回执、读取超时和可分发笔记本无运行输出。
- Windows 回环：用 .NET Framework 的 `csc.exe` 编译 `tests/InteropSender.cs`、`../windows/Pattern.cs`、`../windows/UsbMux.cs`（引用 `System.Xml.Linq.dll`）；`python tests/interop.py <生成的.ipynb> <测试EXE>`。真实 C# 发帧函数对接导出的 notebook 单元的 Python 接收函数，使用本机随机 TCP 端口，逐帧检查 PNG 行上的移动白条和回执。不启动 USB、Carnets、浏览器或捕获桌面。
- 2026-11-29：7 项单测通过；Windows 回环 50 帧、2,880,000 字节像素、50 个有序回执通过。这是回环结果，不计入真机验收。
- 2026-11-30 · **iPad 真机通过**：晖映 Windows 发送端经 USB 向前台 Carnets 发送 50 帧 160×90 RGBX 合成色条。发送端逐帧核对编号，最终状态 `acks_complete`，末次回执 `ACK 50/50`；用户在 iPad 上确认白条有移动。两项证据分别证明完整接收和可见运动，不代表面板显示了全部 50 帧。未采集桌面，也未测持续 FPS、断线恢复或 iPhone。

浏览器路线的技术参考：[Safari 的 WebRTC](https://webkit.org/blog/7763/a-closer-look-into-webrtc/)、[Pion 的 H.264 预编码流示例](https://github.com/pion/example-webrtc-applications/tree/main/play-from-disk-h264)。这些是开发依据，不是晖映已有的发布功能或性能数据。
