# iPad USB 色条实验 / iPad USB pattern probe

这是独立的开发原型，不是可用的 iPad 扩展桌面。电脑只生成动态 RGB 色条；不捕获桌面、不使用 VDD、ADB、Wi-Fi、Safari、第三方转发工具或 iPad 照片库。Windows 工作台和 Android 客户端都不需要更新。USB 插线、Apple 服务能列出设备、实验接收端收到帧、人眼看到画面是四个不同的验收点。

不使用 Swift Playgrounds 也有一个实验选项：[Carnets 免费 USB 接收文件与 iPhone / iPad 路线比较](carnets/README.md)。它沿用同一份 Windows 发送端，已在一台 iPad 上通过 USB 色条验收（50 个有序回执，用户确认可见移动白条）；Swift 接收端和 iPhone 未验收。

另一条已在 iPad 上跑通的[指定虚拟屏 USB 桌面路径](vdd/README.md)使用单独的 Windows 程序，提供短测和持续模式。另有[H.264 分片视频实验](video/README.md)，用于测边收边播和播放器提交帧率，不采集真实桌面。真实窗口、采集与播放器指标见[实时 H.264 桌面验收](desktop60/README.md)。下列步骤仍只用于色条，各接收端不可混用。

## 本机尝试

1. **先验证连接。** 在 Windows 打开 Apple Devices（「Apple 设备」），解锁 iPad。若 iPad 显示「信任此电脑」，仅在你信任这台电脑时手动确认；不需要点同步、备份或修改驱动。先看 Apple Devices 左侧是否列出了这台 iPad。参见 [Apple 设备识别排查](https://support.apple.com/en-us/108643)。
2. **先列 USB 候选，不发图。** 把本地 Windows 实验 ZIP 解压到新的 Windows 本地目录（实验 EXE 未签名，不要关闭系统防护），运行 `./Hu1.IpadProbe.exe --list`。只列本机 Apple usbmux 服务明确标为 USB 的临时编号，不输出序列号。`ConnectionRefused` 表示本机标准服务端点尚不可用；`Apple USB service OK; routes USB=0` 表示服务已响应但没有可选 USB 路由，**不是接收端 APP 没开**。在 USB 列表为空时先停在这一步，不改用网络条目，也不要猜编号。
3. **在 iPad 打开接收端。** 把 `Hu1USB-Playgrounds.zip` 通过你自己选择的文件传输方式放进 iPad 的「文件」，解压后用 Apple 的 **Swift Playground(s)** 打开 `Hu1USB.swiftpm` 项目，运行并保持前台，点「开始 USB 色条测试」。传工程文件的方式不是传画面的通道。如果系统不关联该工程，也可在兼容的 Playgrounds 中创建空白 App，用 `App/Hu1USBApp.swift` 替换模板 App 入口（整个工程只留一个 `@main`）。这是需要编译的 SwiftUI 源码，不是签名 IPA；工程部署目标 iPadOS 16，工具链需支持 Swift 5.9 和 Apple App Playground 格式。也可在装有 Xcode 的 Mac 上打开工程并按正常的设备签名流程运行。参见 [Swift Playgrounds iPad 指南](https://support.apple.com/guide/playgrounds-ipad/welcome/ipados)。
4. **发送色条。** Windows 双击 `Run-Windows.cmd`，或在终端执行 `./Hu1.IpadProbe.exe --send <USB编号>`。选择自己刚核对的 USB 编号（有多台时可先仅保留待测设备），输入**实验接收端画面上**的六位码，不是 Apple ID 密码或 iPad 解锁码。不要把连接码发到日志或聊天里。新一轮测试会换码。
5. **怎样算通过。** Windows 应收到 `ACK 50/50`；iPad 应看到从左向右移动的白条和底色，并显示计数 `50 / 50`。下次可在传输中点「停止测试」、切后台或拔线，确认发送端及时退出；再开始时重新列设备和输入新码。回执只表示接收端将完整图像提交给 UI，不证明面板实际扫出，更不是视频解码帧率。

## 原型边界

- Windows .NET Framework 4.8，仅连接 `127.0.0.1:27015`：`ListDevices` 筛出 USB，`Connect` 仅指向选中临时设备的 **47822**。没有读写配对记录、自动信任、同步或开防火墙的代码。usbmux plist 行为参考 [libusbmuxd](https://github.com/libimobiledevice/libusbmuxd)；不打包它的程序或库。Apple Devices 能看到设备不保证其版本提供此接口。
- iPad 的前台 `NWListener` 只绑定 IPv4 回环，不发布 Bonjour。接收端先回 `HUIR0001`，核对六位 ASCII 码后回 `OK`；之后每帧是小端 uint32 编号（1…50）和固定 `160×90×4` 字节 RGBX8888。收到完整帧并设置预览图像才回相同的四字节编号。一次仅一帧在途；停止、后台、错误、读超时或完成都会关闭本轮连接。
- 每次只测 50 帧、总计 2,880,000 字节像素；帧间约 100 ms，不测带宽上限。Carnets 路线已验证实机可见运动；色条测试本身不覆盖断线恢复或真实桌面。不能据此宣称 iPad 镜像或扩展已支持。

## 构建与测试记录

在 Windows 本地源码目录运行 `./windows/build.ps1`，输出 `windows/bin/Hu1.IpadProbe.exe`，不依赖现有工作台。`--self-test` 使用内存中的分片 USB/帧消息；`--loopback-self-test` 使用操作系统分配的本机端口和模拟接收端，不绑定 Apple 服务端口。两者都不接触设备。需要重新整理本地试用包时，从本目录运行 `python package-kit.py <输出目录>`，不会上传文件。

**2026-11-28：** Windows 发送端已编译；12 项内存测试通过；独立套接字回环检查了 50 帧、2,880,000 字节像素、50 个有序回执与正常 EOF。实机 USB 总线报告 iPad；打开已安装的 Apple Devices 后标准服务从拒绝连接变为能响应 `ListDevices`，但检查时 USB、Network、Unclassified 数量均为 0；只读 `Listen` 成功，3 秒观察窗内也没有设备附加事件。这不能单独判定是否已信任电脑。随后用户换了电脑上的 USB 接口，并确认 Apple Devices 已能看到 iPad；发送端再次执行 `--list`，实测 USB=1、Network=0、Unclassified=0，取得临时 USB 编号。至此验证的是有线设备枚举，不是应用端口或画面传输。**当日没有向真机发送图像。** 此环境无 Xcode，iPad 接收工程尚未完成 Apple 工具链编译、真机启动或可见性验收。

**English:** This is a local USB transport experiment, not iPad display support. Open Apple Devices, unlock the iPad and check `Hu1.IpadProbe.exe --list`. Only proceed when an explicit USB handle exists. Run `Hu1USB.swiftpm` in Swift Playgrounds on the iPad, start the receiver, then use `--send <handle>` and enter its one-time code on Windows. Look for the moving white stripe on the iPad and 50 acknowledgements on the PC. No desktop capture, network fallback, pairing-record access or driver changes. A passing loopback test is not a hardware result.
