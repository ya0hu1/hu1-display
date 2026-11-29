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
PORT = 47822


def rgbx_png(pixels, profile=PATTERN):
    width, height = profile.width, profile.height
    if len(pixels) != width * height * 4:
        raise ValueError('Unexpected pixel count')
    rgba = bytearray(pixels)
    rgba[3::4] = b'\xff' * (width * height)  # X in RGBX is padding, not alpha
    stride = width * 4
    rows = b''.join(b'\x00' + rgba[y:y + stride] for y in range(0, len(rgba), stride))

    def chunk(kind, data):
        return struct.pack('>I', len(data)) + kind + data + struct.pack('>I', zlib.crc32(kind + data) & 0xffffffff)

    ihdr = struct.pack('>2I5B', width, height, 8, 6, 0, 0, 0)
    return b'\x89PNG\r\n\x1a\n' + chunk(b'IHDR', ihdr) + chunk(b'IDAT', zlib.compress(rows, 1)) + chunk(b'IEND', b'')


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
    end = time.monotonic() + profile.deadline
    conn.settimeout(5)
    conn.sendall(profile.greeting)
    if not hmac.compare_digest(read_exact(conn, 6, time.monotonic() + 5), code.encode('ascii')):
        conn.sendall(b'NO')
        raise PermissionError('连接码不匹配；重新运行生成新码。')
    conn.sendall(b'OK')
    paired()
    for expected in range(1, profile.frames + 1):
        deadline = min(end, time.monotonic() + 5)
        header = read_exact(conn, 4, deadline)
        if struct.unpack('<I', header)[0] != expected:
            raise ValueError('帧编号不连续。')
        png = rgbx_png(read_exact(conn, profile.width * profile.height * 4, deadline), profile)
        submit(expected, png)
        conn.sendall(header)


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
                receive(conn, code, lambda: message(f'连接码已核对，正在接收{profile.label}。'), submit, profile)
        message(f'**已向笔记本提交 {profile.frames}/{profile.frames} 帧。** 请核对是否看到' + ('拖入虚拟屏的窗口。' if profile == DESKTOP else '移动的白条。'))
    except KeyboardInterrupt:
        message('已停止，端口已释放。')
    except (OSError, EOFError, ValueError, RuntimeError) as err:
        message(f'测试未完成，已停止：{type(err).__name__}。端口被占用时先关闭旧接收端；重试请重新运行。')

    finally:
        if profile == DESKTOP and frame is not None:
            frame.update(Markdown('本轮扩展屏预览已结束。'))
