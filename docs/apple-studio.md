# 晖映工作台：Apple USB 桌面预览

这是工作台内的本地验收入口，不是单独的控制台启动器，也不是已发布的 iPhone 客户端。工作台直接使用 Windows 的 Apple USB 服务和 H.264 编码器。前台 Carnets 负责接收并显示：不使用 ADB、Apple 开发者账号、付费签名或云中继。

## 使用

1. 解压完整便携包并运行 `Hu1.Display.exe`，点左侧 **Apple USB**。只有带此页面的构建支持这个流程。需要 Windows 11 x64、数据线、能在 Apple 设备中看到的已解锁设备，以及一个已启用且独立扩展的非主屏 MttVDD。iPad 已测；iPhone 尚未实测，不能从 Apple USB 路由推断机型或兼容性。
2. 如果 iPad 已有 **Hu1-Desktop60.ipynb**，直接在 Carnets 运行它。第一次使用可从工作台导出干净笔记本，或取 `packages/Apple/Hu1-Desktop60.ipynb`，经「Apple 设备 → 文件 → Carnets」添加。请保留 Carnets 在前台，等播放器就绪。不导入 APK，不用合成视频或逐图显示的笔记本代替它。
3. 点击 **刷新 Apple USB 和虚拟屏**，明确选择当前 USB 临时编号和要共享的虚拟屏。若同时插着多台不易辨认的设备，建议只保留目标设备。移走敏感窗口，输入笔记本的六位码，点 **开始 64 秒扩展屏预览**。只有接收端确认配对后才采集；不持久信任 Apple 编号，不与 Android 信任列表混用。
4. 将普通窗口拖到该屏并滚动。在页面上可以看到实际采集、像素变化、播放器提交、提交率与掉帧。累计提交率不是面板扫描率，静止桌面也不表示每一帧都有内容变化。64 秒正常结束；可按 **停止 Apple 会话**、托盘停止或关闭工作台提前结束。提前停止会断开接收单元，不算完整的 64 秒验收。重试请刷新目标并重新运行单元获取新码。

**边界：** 一次只运行一路 Apple 或 Android 工作流，不混合并发。不会安装/激活/停用显示器、切换主屏、改变排列或迁移窗口；布局变化后需重新选择。仅 USB、960×540、目标 60 fps，无镜像、触控、音频或剪贴板回传。配对码不写到文件、日志或命令行。页面保留本轮的数字摘要；已有播放器回报时，默认在 `%LOCALAPPDATA%\DeskLinkStudio\apple-last-session.json` 覆盖保存最近一轮数字，不包含图像或设备标识。不要分享已运行的笔记本。

## English quick start

Open `Hu1.Display.exe` from the full local kit and select **Apple USB** in the sidebar. Run **Hu1-Desktop60.ipynb** in foreground Carnets (reuse the existing file or export it from Studio and add it via Apple Devices → Files → Carnets). Refresh in Studio, choose the USB handle and a non-primary extended MttVDD, enter the temporary notebook code, then start the 64-second trial. Stop on the page or from the tray. This is a read-only, single-session preview targeting 960×540 at 60 fps; no iPhone hardware validation or indefinite session is claimed.

## 测试范围与复现

- 真实 USB 桌面路径：独立发送端候选 `4902dee` 在一台 iPad 上完成完整窗口。实际采集 3839 幅，其中 132 幅像素变化；播放器提交 3839 幅 / 63997 ms，报告 59.97 fps、0 掉帧，首片起播。只适用于该负载和该发送端；不是工作台新二进制的真机传输报告。
- 工作台集成候选：`Hu1.Display.exe` SHA-256 `0d49e1b65bbb66fce22186473404f88abec8d97f0a59dae3d90fdd3aa5f0acdc`。同一 EXE 在 Windows 本地磁盘运行 `--self-test`、`--layout-self-test`、`--relay-self-test`、`--ui-self-test`，分别为 **104/104、35/35、9/9、20/20**。WPF 自测使用模拟 USB 后端，覆盖不自动启动、目标选择与换码、停止、完整结束、刷新失败、关闭窗口回收和中英文页面。接收端生成一致性及 438 条双语资源检查通过。Android APK 沿用发行包中的原文件，未修改或重新构建 Android 客户端；本次没有新的 Android 或 iPhone 真机测试。
- 工作台首次真机验收：用同一个笔记本，在工作台内先跑完整一轮，再试提前停止、拔线并重新刷新配对。不要把模拟 WPF 的通过数替代这些场景。通过后再迭代可主动收尾的持续会话和 iPhone 屏幕适配。
- 构建：按主 README 构建工作台；`python windows-controller/tests/check_resources.py` 也会核对嵌入笔记本。开发者可用 `tools/make-apple-studio-kit.py <原始便携ZIP> <已测EXE> <新ZIP>` 打本地验收包，不会推送或发布。
