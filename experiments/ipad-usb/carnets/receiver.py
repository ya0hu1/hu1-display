"""Foreground Carnets receiver. The notebook selects a fixed profile, never the peer."""
from collections import namedtuple
import hmac
import secrets
import socket
import struct
import time
import zlib

Profile = namedtuple('Profile', 'greeting width height frames deadline label')
PATTERN = Profile(b'HUIR0001', 160, 90, 50, 30, '色条')
DESKTOP = Profile(b'HUIV0001', 640, 360, 60, 90, '所选虚拟屏')
LIVE = Profile(b'HUIL0001', 960, 540, None, None, '持续扩展屏')
COMPACT = Profile(b'HUIC0001', 960, 540, None, None, '无损压缩扩展屏')
PORT = 47822


def chunk(kind, data):
    return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data) & 0xffffffff)


def rgbx_png(pixels, profile=PATTERN):
    width, height = profile.width, profile.height
    if len(pixels) != width * height * 4:
        raise ValueError('Unexpected pixel count')
    rgba = bytearray(pixels)
    rgba[3::4] = b'\xff' * (width * height)  # X in RGBX is padding, not alpha
    stride = width * 4
    rows = b''.join(b'\x00' + rgba[y:y + stride] for y in range(0, len(rgba), stride))

    ihdr = struct.pack('>2I5B', width, height, 8, 6, 0, 0, 0)
    return b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', ihdr) + chunk(b'IDAT', zlib.compress(rows, 1)) + chunk(b'IEND', b'')


def compact_png(payload):
    # Validate a single bounded DEFLATE member *before* exposing its IDAT to the UI.
    stride = 1 + 3 * COMPACT.width
    expected = stride * COMPACT.height
    decoder = zlib.decompressobj(-15)
    raw = decoder.decompress(payload, expected + 1)
    if (len(raw) != expected or not decoder.eof or decoder.unconsumed_tail or
            decoder.unused_data or any(raw[::stride])):
        raise ValueError('Invalid fixed-size RGB scanlines')
    # PNG expects RFC 1950. Wrap the validated RFC 1951 data without recompressing it.
    idat = b'\x78\x01' + payload + struct.pack('>I', zlib.adler32(raw) & 0xffffffff)
    ihdr = struct.pack('>2I5B', COMPACT.width, COMPACT.height, 8, 2, 0, 0, 0)
    return b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', ihdr) + chunk(b'IDAT', idat) + chunk(b'IEND', b'')


def read_exact(conn, size, end):
    data = bytearray()
    while len(data) < size:
        remaining = end - time.monotonic()
        if remaining <= 0:
            raise TimeoutError('Frame deadline expired')
        conn.settimeout(remaining)
        part = conn.recv(size - len(data))
        if not part:
            raise EOFError('Sender disconnected')
        data.extend(part)
    return bytes(data)


def receive(conn, code, paired, submit, profile=PATTERN):
    """Fixed-size RGBX frames; desktop and pattern greetings are incompatible. ACK = notebook output submitted, not physical refresh."""
    streaming = profile.frames is None
    end = None if streaming else time.monotonic() + profile.deadline
    conn.settimeout(5)
    conn.sendall(profile.greeting)
    if not hmac.compare_digest(read_exact(conn, 6, time.monotonic() + 5), code.encode('ascii')):
        conn.sendall(b'NO')
        raise PermissionError('连接码不匹配；重新运行生成新码。')
    conn.sendall(b'OK')
    paired()
    expected, images, idle = 1, 0, 0
    while streaming or expected <= profile.frames:
        deadline = time.monotonic() + 5
        if end is not None:
            deadline = min(end, deadline)
        header = read_exact(conn, 4, deadline)
        tag, = struct.unpack('<I', header)
        if streaming and tag == 0:
            conn.sendall(header)
            return images, idle  # End only at message boundaries, never in a partial frame.
        if streaming and tag == (expected | 0x80000000) and images:
            idle += 1  # previous output stays visible; no image allocation or UI update
        elif tag == expected:
            if profile == COMPACT:
                start = time.perf_counter_ns()
                size, = struct.unpack('<I', read_exact(conn, 4, deadline))
                if not 0 < size <= (1+3*profile.width)*profile.height + 65536:
                    raise ValueError('Compressed frame length out of bounds')
                payload = read_exact(conn, size, deadline)
                received = time.perf_counter_ns()
                png = compact_png(payload)
                prepared = time.perf_counter_ns()
            else:
                png = rgbx_png(read_exact(conn, profile.width * profile.height * 4, deadline), profile)
            images += 1
            submit(images, png)
            if profile == COMPACT:
                stages = (received-start, prepared-received, time.perf_counter_ns()-prepared)
                header += struct.pack('<3I', *(min(0xffffffff, t//1000) for t in stages))
        else:
            raise ValueError('帧编号不连续。')
        conn.sendall(header)
        expected = 1 if expected == 0x7fffffff else expected + 1
    return images, idle


def run_notebook(profile=PATTERN):
    from IPython.display import Image, Markdown, display
    status = display(Markdown('准备接收…'), display_id=True)
    if status is None:
        print('请在本机 Carnets 笔记本界面运行。')
        return
    frame = None

    def submit(number, png):
        nonlocal frame
        img = Image(data=png, format='png', width=max(480, profile.width))
        if number == 1:
            frame = display(img, display_id=True)
            if frame is None:
                raise RuntimeError('当前界面不支持更新笔记本图像。')
        else:
            frame.update(img)

    def message(text):
        status.update(Markdown(text))

    try:
        with socket.socket(socket.AF_INET, socket.SOCK_STREAM) as server:
            server.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
            server.bind(('127.0.0.1', PORT))  # Never advertise or bind a LAN/Wi-Fi listener.
            server.listen(1)
            server.settimeout(120)
            code = f'{secrets.randbelow(1_000_000):06d}'
            message(f'请在 Windows 晖映{profile.label}窗口输入 **{code}**。保持 Carnets 前台，两分钟内有效。')
            conn, _ = server.accept()
            with conn:
                images, idle = receive(conn, code, lambda: message(f'连接码已核对，正在接收{profile.label}。'), submit, profile)
        if profile.frames is None:
            message(f'**电脑已正常停止。** 已提交 {images} 幅画面，{idle} 次静止心跳。再次连接请重新运行单元。')
        else:
            message(f'**已向笔记本提交 {profile.frames}/{profile.frames} 帧。** 请核对是否看到' + ('拖入虚拟屏的窗口。' if profile == DESKTOP else '移动的白条。'))
    except KeyboardInterrupt:
        message('已停止，端口已释放。')
    except (OSError, EOFError, ValueError, RuntimeError, zlib.error) as err:
        message(f'测试未完成，已停止：{type(err).__name__}。端口被占用时先关闭旧接收端；重试请重新运行。')

    finally:
        if profile != PATTERN and frame is not None:
            frame.update(Markdown('本轮扩展屏预览已结束。'))
