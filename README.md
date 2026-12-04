# 晖映 · hu1 display

**用一根 USB 数据线，把 Android 手机、平板或 iPad 变成 Windows 副屏。** 在工作台选择设备和要分享的桌面，再把窗口拖到副屏上。Android 支持扩展和镜像。iPad 通过 Carnets 或 Carnets Plus 接收扩展桌面。视频在本机通过 USB 传输。

**简体中文** · [English](README.en.md)　｜　[下载 Windows 便携包](https://github.com/ya0hu1/hu1-display/releases) · [快速上手](#快速上手) · [功能特色](#功能特色) · [常见问题](#常见问题)

![Android 页上方是设备与桌面选择，下方是屏幕排列和选中虚拟屏的 1920 × 1080、60 Hz 源规格](docs/assets/workspace-zh-CN.png)

*Android 工作台截图使用示例设备和布局。屏幕编号与 Windows 一致，选中一块屏幕后即可查看源规格。*

## 功能特色

| 功能 | 可以怎么用 |
| --- | --- |
| Apple USB（预览） | 在同一页导出接收文件、选择虚拟屏和配对。连接后可在 iPad 全屏显示，正常停止后可用新码重连。iPhone 尚未实测。 |
| Android 扩展或镜像 | 扩展时，手机是可以拖入窗口的独立桌面；镜像时，它显示实体主屏，不需要虚拟显示驱动。 |
| Android 多屏会话 | 为每台受信任的设备选择一个空闲虚拟屏，可单独停止某一路连接。断开时，默认先把该屏上的普通窗口迁回实体主屏，再停用虚拟桌面。镜像独占，不与扩展同时运行。 |
| Android 屏幕排列 | 传输中也能拖动已连接虚拟屏的编号。拖动只改草稿；点「应用到 Windows」后有 15 秒确认，未保留就自动还原。不会移动实体屏。 |
| Android 画质与统计 | 扩展模式在「传输设置」中可跟随手机，或选择 720p / 1080p、30 / 60 / 90 / 120 fps 的目标。连接后可查看统计，并调整副屏小窗的位置、透明度和详细程度。 |
| 手机帧率与功耗 | 镜像和扩展时，都可以在手机的 FPS 菜单中选「关闭」「仅帧率」或「详细统计」。若更看重长时间显示的流畅度，可在手机设置中开启「持续性能优先」，重新连接后生效；系统温控仍然有效。 |
| 工作台外观 | 可切换简体中文与英语，选择预设或自定义配色。排列图用同一主题的不同明暗区分主屏、其他屏和当前选中屏。 |
| 便携退出 | 「退出并释放便携目录」会结束本工作台的会话，不会强制停止其他调试工具共用的 ADB，也不清除设备信任或偏好。 |

![薄荷主题的 Android 工作台，深色块标出当前选中的虚拟屏 5](docs/assets/themes-preview.png)

**副屏统计小窗** · 紧凑视图显示实际解码帧率、协商分辨率、码率和往返延迟；详细视图另列目标帧率和累计丢帧。下图为同一组合成数据，不是设备跑分。

![紧凑视图：59.9 FPS、1920 × 1080、12.4 Mbps、RTT 4 ms](docs/assets/hud-compact.png)

![详细视图：保留完整分辨率，另列目标 60 fps 和丢帧 0](docs/assets/hud-detail.png)

## 快速上手

**Android 准备：** Windows 11 x64（.NET Framework 4.8）、Android 8.0 或更高版本，以及支持数据传输的 USB 线。只看工作台界面不需要连接设备。

1. **下载便携包。** 从 [GitHub Releases](https://github.com/ya0hu1/hu1-display/releases) 选择要使用的版本，下载该版本以 `windows-x64.zip` 结尾的便携包和同名 `.sha256`，不要选 *Source code (zip)*。在下载目录运行 `Get-FileHash .\hu1-display-*-windows-x64.zip -Algorithm SHA256`，核对对应文件的哈希。将整个 ZIP 解压到新的本地目录，双击 `Hu1.Display.exe`。Windows 可执行文件未签名，不要关闭系统防护。
2. **连接手机。** 打开 Android 的「USB 调试」，接线并解锁，核对手机上的 RSA 授权提示。进入工作台的「Android」页，点「刷新」，选择自己的设备，再点「信任此设备」。手机授权和工作台信任是两步。
3. **准备客户端。** 若手机尚未安装对应客户端，在「连接与安装」点「安装手机端」，并在手机上确认。便携包已包含签名的晖映 Android 客户端，不必另行下载或卸载原版 AnyDisplay。
4. **选择桌面并开始。** 在「选择桌面」中选「镜像」即可显示主屏。选「扩展」时，先在 **Windows 设置 → 系统 → 显示** 确认已有可用的非主屏虚拟显示器（MttVDD），再在工作台选目标屏。点「传输设置」可调整扩展画质。没有虚拟屏时，请按 [VDD 官方说明](https://github.com/VirtualDrivers/Virtual-Display-Driver) 手动准备驱动。工作台的「准备 VDD 文件」提供手动安装所需文件。

**使用 iPad**　打开「Apple USB」页。通过「Apple 设备 → 文件」把包内 `packages/Apple/Hu1-Studio-HQ.ipynb` 添加到 Carnets 或 Carnets Plus，也可从工作台导出。运行接收单元后，回到工作台刷新设备和屏幕，选择画质，再输入六位码。[完整配对步骤](docs/apple-studio.md)

![Apple USB 页的配对表单选中 1080p，旁边可导出 iPad 接收文件或打开 Windows 显示设置](docs/assets/apple-usb-zh-CN.png)

*Apple USB 工作台截图使用示例设备，配对码输入框为空。*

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
