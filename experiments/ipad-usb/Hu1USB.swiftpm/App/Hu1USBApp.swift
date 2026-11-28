import Foundation
import SwiftUI
import Network
import CoreGraphics

@main
struct Hu1USBApp: App {
    var body: some Scene { WindowGroup { ProbeView() } }
}

private struct ProbeView: View {
    @StateObject private var model = Receiver()
    @Environment(\.scenePhase) private var phase
    var body: some View {
        VStack(spacing: 14) {
            Text("晖映 · iPad USB 实验").font(.title)
            Text(model.status)
            if !model.code.isEmpty { Text(model.code).font(.largeTitle.monospacedDigit()).accessibilityLabel("连接码 \(model.code)") }
            if let image = model.image {
                Image(decorative: image, scale: 1).interpolation(.none).resizable().aspectRatio(16.0/9.0, contentMode: .fit)
            }
            Text("已提交给预览的测试帧：\(model.count) / 50").monospacedDigit()
            Button(model.running ? "停止测试" : "开始 USB 色条测试") {
                if model.running { model.stop("已停止") } else { model.start() }
            }.buttonStyle(.borderedProminent)
        }.padding()
         .onChange(of: phase) { if $0 != .active && model.running { model.stop("已离开前台，请重新开始") } }
         .onDisappear { if model.running { model.stop("已停止") } }
    }
}

// All network callbacks and preview state are serialized on the main queue. No blocking socket reads.
private final class Receiver: ObservableObject {
    @Published private(set) var status = "只接收电脑生成的色条，不接收桌面。"
    @Published private(set) var code = ""
    @Published private(set) var image: CGImage?
    @Published private(set) var count = 0
    @Published private(set) var running = false
    private var listener: NWListener?
    private var connection: NWConnection?
    private var timeout: DispatchSourceTimer?
    private static let width = 160, height = 90

    func start() {
        guard !running else { return }
        image = nil; count = 0
        code = String(format: "%06d", Int.random(in: 0..<1_000_000))
        let params = NWParameters.tcp
        // The device side of a usbmux tunnel connects locally. Never listen on Wi-Fi or advertise Bonjour.
        params.requiredInterfaceType = .loopback
        params.requiredLocalEndpoint = .hostPort(host: "127.0.0.1", port: 47822)
        do {
            let l = try NWListener(using: params)
            listener = l; running = true; status = "正在准备 USB 接收端…"
            l.stateUpdateHandler = { [weak self, weak l] state in
                guard let self, let l, self.listener === l else { return }
                switch state {
                case .ready: self.status = "等待电脑；请在电脑端输入上面的六位码"
                case .failed: self.stop("无法监听本机端口，请停止其他测试后重试")
                default: break
                }
            }
            l.newConnectionHandler = { [weak self, weak l] c in
                guard let self, let l, self.listener === l, self.connection == nil else { c.cancel(); return }
                self.accept(c)
            }
            l.start(queue: .main)
        } catch { stop("无法创建本机监听") }
    }

    func stop(_ reason: String) {
        timeout?.cancel(); timeout = nil
        let l = listener, c = connection
        listener = nil; connection = nil
        l?.cancel(); c?.cancel(); code = ""; running = false; status = reason
    }
    private func deadline(_ c: NWConnection) {
        timeout?.cancel()
        let timer = DispatchSource.makeTimerSource(queue: .main)
        timer.schedule(deadline: .now() + 8)
        timer.setEventHandler { [weak self, weak c] in
            guard let self, let c, self.connection === c else { return }
            self.stop("连接超时，请重新开始")
        }
        timeout = timer; timer.resume()
    }
    private func accept(_ c: NWConnection) {
        connection = c; deadline(c)
        c.stateUpdateHandler = { [weak self, weak c] state in
            guard let self, let c, self.connection === c else { return }
            switch state {
            case .ready:
                self.send(Data("HUIR0001".utf8), c) {
                    self.read(6, c) { digits in
                        if digits != Data(self.code.utf8) {
                            self.send(Data("NO".utf8), c) { self.stop("连接码不匹配，请重新开始") }
                            return
                        }
                        self.code = ""; self.status = "正在接收 Windows 色条"
                        self.send(Data("OK".utf8), c) { self.next(c) }
                    }
                }
            case .failed, .cancelled: self.stop("连接已断开，请重新开始")
            default: break
            }
        }
        c.start(queue: .main)
    }
    private func send(_ data: Data, _ c: NWConnection, then: @escaping () -> Void) {
        c.send(content: data, completion: .contentProcessed { [weak self] error in
            guard let self, self.connection === c else { return }
            if error != nil { self.stop("回执发送失败"); return }; then()
        })
    }
    private func read(_ size: Int, _ c: NWConnection, then: @escaping (Data) -> Void) {
        c.receive(minimumIncompleteLength: size, maximumLength: size) { [weak self] data, _, _, error in
            guard let self, self.connection === c else { return }
            guard error == nil, let data, data.count == size else { self.stop("接收中断或数据不完整"); return }
            then(data)
        }
    }
    private func next(_ c: NWConnection) {
        deadline(c)
        read(4, c) { header in
            let seq = header.enumerated().reduce(UInt32(0)) { $0 | UInt32($1.element) << ($1.offset * 8) }
            guard seq == UInt32(self.count + 1) else { self.stop("帧编号不连续"); return }
            self.read(Self.width * Self.height * 4, c) { pixels in
                let flags = CGBitmapInfo.byteOrder32Big.union(CGBitmapInfo(rawValue: CGImageAlphaInfo.noneSkipLast.rawValue))
                guard let provider = CGDataProvider(data: pixels as CFData),
                      let frame = CGImage(width: Self.width, height: Self.height, bitsPerComponent: 8,
                                          bitsPerPixel: 32, bytesPerRow: Self.width * 4, space: CGColorSpaceCreateDeviceRGB(),
                                          bitmapInfo: flags, provider: provider, decode: nil, shouldInterpolate: false,
                                          intent: .defaultIntent) else { self.stop("无法生成预览图像"); return }
                self.image = frame; self.count = Int(seq)
                // This acknowledges a validated image handed to the UI, not a panel scan-out.
                self.send(header, c) {
                    if seq == 50 { self.stop("测试完成，请核对移动白条是否可见") } else { self.next(c) }
                }
            }
        }
    }
}
