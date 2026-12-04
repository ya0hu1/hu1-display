# 晖映 · hu1 display

**用一根 USB 数据线，把 Android 手机、平板或 iPad 变成 Windows 的第二块屏幕。** 把参考资料拖到副屏，让主屏留给手头的工作。Android 也支持镜像；iPad 通过 Carnets 接收扩展桌面，目前为预览功能。视频通过本机 USB 传输，不经过云端。

**简体中文** · [English](README.en.md)　｜　[下载 Windows 便携包](https://github.com/ya0hu1/hu1-display/releases) · [快速上手](#快速上手) · [功能特色](#功能特色) · [常见问题](#常见问题)

![中文工作台：排列图中选中了虚拟屏 5，右侧显示其 Windows 源规格为 1920 × 1080、60 Hz](docs/assets/workspace-zh-CN.png)

*工作台示例：编号对应 Windows 显示器，右侧显示选中屏幕的信息。图中使用合成布局。*

## 功能特色

| 功能 | 可以怎么用 |
| --- | --- |
| Apple USB（预览） | 把 Windows 的独立虚拟屏持续显示在前台 Carnets 中，可在 iPad 上点按全屏，直到从工作台停止。iPhone 尚未实测。 |
| Android 扩展或镜像 | 扩展时，手机是可以拖入窗口的独立桌面；镜像时，它显示实体主屏，不需要虚拟显示驱动。 |
| Android 多屏会话 | 为每台受信任的设备选择一个空闲虚拟屏，可单独停止某一路连接。断开时，默认先把该屏上的普通窗口迁回实体主屏，再停用虚拟桌面。镜像独占，不与扩展同时运行。 |
| Android 屏幕排列 | 传输中也能拖动已连接虚拟屏的编号。拖动只改草稿；点「应用到 Windows」后有 15 秒确认，未保留就自动还原。不会移动实体屏。 |
| Android 画质与统计 | 扩展模式可跟随手机设置，或指定 720p / 1080p、30 / 60 / 90 / 120 fps 的目标。仅在扩展屏显示的统计小窗可选角落、透明度以及紧凑或详细视图。 |
| 手机帧率与功耗 | 镜像和扩展时，都可以在手机的 FPS 菜单中选「关闭」「仅帧率」或「详细统计」。若更看重长时间显示的流畅度，可在手机设置中开启「持续性能优先」，重新连接后生效；系统温控仍然有效。 |
| 工作台外观 | 可切换简体中文与英语，选择预设或自定义配色。排列图用同一主题的不同明暗区分主屏、其他屏和当前选中屏。 |
| 便携退出 | 「退出并释放便携目录」会结束本工作台的会话，不会强制停止其他调试工具共用的 ADB，也不清除设备信任或偏好。 |

![樱粉与薄荷主题并排对照：各自最深的色块都是选中的虚拟屏 5](docs/assets/themes-preview.png)

**副屏统计小窗** · 紧凑视图显示实际解码帧率、协商分辨率、码率和往返延迟；详细视图另列目标帧率和累计丢帧。下图为同一组合成数据，不是设备跑分。

![紧凑视图：59.9 FPS、1920 × 1080、12.4 Mbps、RTT 4 ms](docs/assets/hud-compact.png)

![详细视图：保留完整分辨率，另列目标 60 fps 和丢帧 0](docs/assets/hud-detail.png)

## 快速上手

**Android 准备：** Windows 11 x64（.NET Framework 4.8）、Android 8.0 或更高版本，以及支持数据传输的 USB 线。只看工作台界面不需要连接设备。

1. **下载便携包。** 从 [GitHub Releases](https://github.com/ya0hu1/hu1-display/releases) 选择要使用的版本，下载该版本以 `windows-x64.zip` 结尾的便携包和同名 `.sha256`，不要选 *Source code (zip)*。在下载目录运行 `Get-FileHash .\hu1-display-*-windows-x64.zip -Algorithm SHA256`，核对对应文件的哈希。将整个 ZIP 解压到新的本地目录，双击 `Hu1.Display.exe`。Windows 可执行文件未签名，不要关闭系统防护。
2. **连接手机。** 打开 Android 的「USB 调试」，接线并解锁，核对手机上的 RSA 授权提示。回到工作台点「刷新」，选择自己的设备，再点「信任此设备」。手机授权和工作台信任是两步。
3. **准备客户端。** 若手机尚未安装对应客户端，在「连接与安装」点「安装手机端」，并在手机上确认。便携包已包含签名的晖映 Android 客户端，不必另行下载或卸载原版 AnyDisplay。
4. **选择桌面并开始。** 只看主屏就选「镜像」。要扩展，先在 **Windows 设置 → 系统 → 显示** 确认可用的非主屏虚拟显示器（MttVDD），再在工作台选「扩展」和目标屏。没有虚拟屏时，请按 [VDD 官方说明](https://github.com/VirtualDrivers/Virtual-Display-Driver) 手动准备驱动；工作台的「准备 VDD 文件」不会替你安装驱动。已有可用虚拟屏无需重装。

**使用 iPad：** 在含「Apple USB」页面的 Windows 便携包中打开 `Hu1.Display.exe`，按[工作台配对步骤](docs/apple-studio.md)操作；不使用 ADB，也不需要安装 Android APK。

## 常见问题

**如何接第二台设备？** 每个扩展会话需要单独的 MttVDD 槽位。刷新并信任第二台设备，为它选择不同的空闲屏幕即可。若只有一个槽位，在「连接与安装」可生成容量为 2、3 或 4 的配置副本。先停止使用该驱动的会话，备份原配置，再按驱动说明应用副本并只重载虚拟适配器。首次在 Windows 显示设置中断开闲置虚拟屏，此后工作台按会话启停，不会热重载驱动或占用实体屏。双机并发仍待实机验证。

**为什么目标选了 90 fps，画面却不到 90？** 排列图旁的 Hz 是 **Windows 源刷新率**，目标帧率是请求；手机浮层的 FPS 是解码器每秒提交给显示系统的帧数，不是面板实际刷新的次数。明确选择 90 或 120 fps 时，若 Windows 在当前分辨率提供该刷新率，工作台会临时切换所选虚拟屏，正常停止后还原。手机仍可能协商到更低帧率，静止桌面的 FPS 也可能很低。如果虚拟屏只列出 60 Hz，可对照 [MttVDD 的 1080p 配置示例](docs/vdd-high-refresh.xml) 和[实机测试记录](docs/testing.md)，不必更改实体显卡。

**断开后找不到窗口，或另一款软件还需要虚拟屏？** 默认的窗口迁回适用于普通应用，提权或自行控制位置的窗口可能不接受移动。若其他软件还要使用一块已经启用的虚拟屏，连接前可在偏好设置取消「断开时停用所选 MttVDD 桌面」。由本次会话从待机启用的屏幕仍会释放。异常退出后可到 Windows 显示设置核对布局。

**手机未出现？** 确认线缆能传数据，解锁并检查 USB 调试授权，然后刷新。这里使用 ADB，不需要 Root，也不要用 Zadig 替换手机的 USB 驱动。

**支持哪些平台和输入？** 支持 Windows 到 Android，以及通过 USB 扩展到 iPad（预览）；不支持 macOS、HarmonyOS NEXT、无线传输、手机触控或键鼠回传、音频及剪贴板同步。Android 版本达到最低要求不等于每台设备都已验证。

**iPad 能当副屏吗？** 带「Apple USB」页面的工作台可直接刷新设备、配对、传输和停止。iPad 使用免费的 Carnets。所选 MttVDD 可按 540p、720p 或 1080p 传输，目标为 60 fps，另有 1440p、目标 30 fps 的预览档。1080p 和 1440p 需要匹配的源分辨率和 `Hu1-Studio-HQ.ipynb`。全屏默认保留完整桌面，也可选择铺满裁切。不提供主屏镜像、触控回传或 Android / Apple 并发会话。iPhone 待真机验证。

## 从源码构建

在 Windows 本地磁盘使用 .NET Framework 4.8、WPF 及对应编译器：

```powershell
git clone https://github.com/ya0hu1/hu1-display.git
cd hu1-display
.\windows-controller\build.ps1
.\bin\Hu1.Display.exe
```

[构建脚本](windows-controller/build.ps1)只编译 Windows 控制端，不下载依赖或安装驱动。要测试传输，可在完整便携包的**独立副本**里替换 `Hu1.Display.exe`。如需让工作台安装晖映客户端，请在编译时传入对应的签名 APK，见 [Android 构建说明](docs/android-performance.md#rebuild)；不传入时，安装器只接受固定哈希的上游 APK。自行组装时，使用匹配的 [AnyDisplay 引擎](https://github.com/efekurucay/anydisplay/releases/tag/v0.1.4) 和 [Google Platform-Tools](https://developer.android.com/tools/releases/platform-tools)（已验证 37.0.3），保留 `tools/engine/`、`tools/adb/` 和 `packages/` 目录结构。

[版本发布与更新记录](https://github.com/ya0hu1/hu1-display/releases) · [测试方法与结果](docs/testing.md) · [第三方来源](THIRD_PARTY_NOTICES.md) · [MIT 许可](LICENSE)
