"""Bundled into a clean Carnets notebook. Only SHA-pinned synthetic fragments; no LAN or filesystem server."""
from collections import OrderedDict
from contextlib import contextmanager
import hashlib
import hmac
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import re
import secrets
import socket
import struct
import threading
import time

COUNT, MAX_PACKET, KEEP = 256, 524288, 16


class PlaybackStalled(ValueError):
    pass


class Playback:
    def __init__(self, continuous=False):
        self.continuous = continuous
        self.view = 0; self.full_seen = False
        self.cv = threading.Condition()
        self.ready = self.ended = self.closed = False
        self.error = ''; self.init = None; self.parts = OrderedDict(); self.received = -1
        self.metrics = [0, 0, 0, -1]; self.first = self.peak = 0
        self.part_ms = 250; self.slots = 15; self.codec = None; self.part_bytes = 0

    def configure(self, part_ms, slots, codec):
        with self.cv:
            self.part_ms, self.slots, self.codec = part_ms, slots, codec

    def check(self):
        if self.error or self.closed: raise ValueError(self.error or '会话已关闭')

    def wait(self, predicate, seconds):
        with self.cv:
            if not self.cv.wait_for(lambda: predicate() or self.closed or self.error, seconds):
                raise TimeoutError('等待播放器超时')
            self.check()

    def put(self, seq, payload):
        with self.cv:
            self.check()
            if self.ended or seq != self.received+1: raise ValueError('分片编号错误')
            media_ms = seq*self.part_ms
            if media_ms >= 6000 and (not self.first or media_ms-self.metrics[2]>(3000 if self.codec else 6000)):
                raise PlaybackStalled('未及时收到视频帧回报。请保持前台、点播放，或在工作台选择低一档画质')
            if seq == 0: self.init = payload
            else:
                self.parts[seq] = payload
                self.part_bytes += len(payload)
                while len(self.parts)>KEEP or self.part_bytes>24*1024*1024:
                    self.part_bytes -= len(self.parts.popitem(last=False)[1])
            self.received = seq; self.cv.notify_all()

    def get(self, seq):
        with self.cv:
            self.wait(lambda:self.received>=seq or self.continuous and self.ended, 150 if seq==0 else 8)
            if self.continuous and self.ended: return None
            if seq == 0: return self.init
            if seq not in self.parts: raise ValueError('分片已过期')
            return self.parts[seq]

    def event(self, name, data):
        with self.cv:
            self.check()
            if name in ('ready','fail') and data==[]:
                if name=='fail': self.error='前台播放器不支持此路径或播放中断，请查看播放器提示。'
                elif self.ready: raise ValueError('播放器重复打开，请重新运行单元')
                else: self.ready=True
            elif name=='view' and self.continuous and self.ready and not self.ended:
                if not (isinstance(data,list) and len(data)==2 and all(type(v) is int for v in data) and data[0] in (0,1,2) and data[1] in (0,1)):
                    raise ValueError('非法显示模式')
                mode,cover=data; self.full_seen |= mode!=0
                self.view=int(mode!=0) | (2*int(self.full_seen)) | (4*cover) | (8*int(mode==2))
            elif name in ('stats','done') and self.ready and not self.ended:
                if not (isinstance(data,list) and len(data)==4 and all(type(v) is int for v in data)):
                    raise ValueError('非法统计')
                frames,span,pos,drops=data
                media_ms = self.received*self.part_ms; slots = self.received*self.slots
                if not (self.received>0 and self.metrics[0]<=frames<=slots and frames>0 and
                        self.metrics[1]<=span<=(media_ms+36000 if self.continuous else 100000) and self.metrics[2]<=pos<=media_ms and -1<=drops<=(slots+10000 if self.continuous else 10000)):
                    raise ValueError('播放统计超出测试范围')
                if name=='done' and (self.continuous or self.received!=COUNT or pos<63000 or span<60000):
                    raise ValueError('没有完整播放实时测试')
                self.metrics=data; self.peak=max(self.peak,media_ms-pos)
                if not self.first: self.first=self.received
                if name=='done': self.ended=True
            else: raise ValueError('未知播放器状态')
            self.cv.notify_all()

    def stop_live(self):
        with self.cv:
            self.check()
            if not self.continuous or self.ended: raise ValueError('意外的停止标记')
            self.ended=True; self.parts.clear(); self.part_bytes=0; self.init=None; self.cv.notify_all()

    def ack(self, seq, stalled=False):
        with self.cv:
            self.check()
            values=(seq,*self.metrics,self.first,self.peak,int(self.ended))
            return struct.pack('<9q',*values,self.view | (16 if stalled else 0)) if self.continuous else struct.pack('<8i',*values)

    def close(self):
        with self.cv:
            self.closed=True; self.parts.clear(); self.part_bytes=0; self.init=None; self.cv.notify_all()


@contextmanager
def player_server(state):
    token=secrets.token_hex(24); prefix='/'+token+'/'
    nonce=secrets.token_hex(16)
    class Handler(BaseHTTPRequestHandler):
        def log_message(self,*args): pass  # tokens, addresses and content are never logged
        def setup(self):
            super().setup(); self.connection.settimeout(5)
        def reply(self,code,body=b'',mime='text/plain'):
            self.send_response(code); self.send_header('Content-Type',mime); self.send_header('Content-Length',str(len(body)))
            self.send_header('Cache-Control','no-store');self.send_header('Referrer-Policy','no-referrer')
            self.send_header('X-Content-Type-Options','nosniff');self.send_header('Content-Security-Policy',
                "default-src 'none'; script-src 'nonce-"+nonce+"'; style-src 'unsafe-inline'; connect-src 'self'; media-src blob:; base-uri 'none'")
            self.end_headers();self.wfile.write(body)
        def allowed(self):return self.headers.get('Host')==authority and self.path.startswith(prefix)
        def do_GET(self):
            if not self.allowed():return self.reply(404)
            route=self.path[len(prefix):]
            if not route:return self.reply(200,PLAYER.replace('<script>','<script nonce="'+nonce+'">').encode(),'text/html; charset=utf-8')
            if route=='codec' and state.continuous:
                try: state.wait(lambda:state.init is not None or state.ended,150)
                except (ValueError,TimeoutError): return self.reply(410)
                return self.reply(200,state.codec.encode()) if state.codec and not state.ended else self.reply(204)
            m=re.fullmatch(r'part/(0|[1-9][0-9]{0,15})',route)
            if not m or int(m[1])>(state.received+1 if state.continuous else COUNT):return self.reply(404)
            try: body=state.get(int(m[1]))
            except (ValueError,TimeoutError):return self.reply(410)
            if body is None:return self.reply(204)
            self.reply(200,body,'video/mp4')
        def do_POST(self):
            if not self.allowed() or self.headers.get('Origin')!='http://'+authority:return self.reply(403)
            if self.headers.get('Content-Type')!='application/json':return self.reply(415)
            try:
                size=int(self.headers.get('Content-Length','0'))
                if not 1<=size<=128: return self.reply(413)
                state.event(self.path[len(prefix):],json.loads(self.rfile.read(size)))
            except (ValueError,OSError):return self.reply(400)
            self.reply(204)
    class LocalHTTP(ThreadingHTTPServer):
        def handle_error(self,*args): pass  # e.g. a view closed during a long poll
    with LocalHTTP(('127.0.0.1',0),Handler) as http:
        authority='127.0.0.1:'+str(http.server_port);thread=threading.Thread(target=http.serve_forever,daemon=True);thread.start()
        try: yield 'http://'+authority+prefix
        finally:state.close();http.shutdown();thread.join(2)


def exact(conn,n,deadline):
    buf=bytearray()
    while len(buf)<n:
        left=deadline-time.monotonic()
        if left<=0:raise TimeoutError('接收分片超时')
        conn.settimeout(left);block=conn.recv(n-len(buf))
        if not block:raise EOFError('USB 发送端已断开')
        buf.extend(block)
    return bytes(buf)


def receive(conn,code,state,paired=lambda:None):
    conn.settimeout(5);conn.sendall(b'HUIF0001')
    if not hmac.compare_digest(exact(conn,6,time.monotonic()+5),code.encode('ascii')):
        conn.sendall(b'NO');raise ValueError('实验码不匹配')
    conn.sendall(b'OK');paired()
    for seq,digest in enumerate(HASHES):
        deadline=time.monotonic()+5; ordinal,size=struct.unpack('<II',exact(conn,8,deadline))
        if ordinal!=seq or not 0<size<=MAX_PACKET:raise ValueError('分片编号或长度不符')
        data=exact(conn,size,deadline)
        if not hmac.compare_digest(hashlib.sha256(data).hexdigest(),digest):raise ValueError('不是本笔记本匹配的合成片段')
        state.put(seq,data);conn.sendall(state.ack(seq))
    if exact(conn,8,time.monotonic()+5)!=struct.pack('<II',COUNT+1,0):raise ValueError('结束标志不符')
    state.wait(lambda:state.ended,4.5);conn.sendall(state.ack(COUNT+1))


def run_notebook(receive_fn=receive, desktop=False, continuous=False):
    from IPython.display import HTML, Markdown, display
    status=display(Markdown('准备播放器…'),display_id=True);state=Playback(continuous); view=None
    if status is None: print('请用本机 Carnets 运行');return
    def text(s):status.update(Markdown(s))
    try:
        with player_server(state) as url, socket.socket() as server:
            server.setsockopt(socket.SOL_SOCKET,socket.SO_REUSEADDR,1);server.bind(('127.0.0.1',47822));server.listen(1);server.settimeout(120)
            view=display(HTML('<iframe title="晖映视频测试" allow="autoplay; fullscreen" allowfullscreen webkitallowfullscreen style="width:100%;height:360px;border:0" src="'+url+'"></iframe>'),display_id=True)
            text('等待 Carnets 本机播放器就绪。如提示，请点播放器的「播放」。');state.wait(lambda:state.ready,60)
            code=f'{secrets.randbelow(1000000):06d}';text(f'在 Windows 视频测试窗口输入 **{code}**。两分钟内有效，请保持前台。')
            conn,_=server.accept()
            with conn:receive_fn(conn,code,state,lambda:text('已连接。在播放区点「全屏」；电脑可随时停止。' if continuous else '正在接收所选虚拟屏；64 秒后结束。' if desktop else '正在经 USB 边收边播；64 秒后自动结束。'))
            frames,span,_,drops=state.metrics
            if span>0 and frames>1:text(f'已结束：播放器提交回调约 **{(frames-1)*1000/span:.1f} 幅/秒**；丢帧 {drops}（-1 为未知）。不是面板扫描率。')
            else:text('会话已结束，尚无足够的播放器帧回报。')
    except KeyboardInterrupt:text('已停止。')
    except (ValueError,OSError,EOFError) as exc:text('未通过，已停止：'+str(exc)+'。请重新运行单元再试。')
    finally:
        if desktop and view is not None:view.update(Markdown('桌面预览已关闭。'))
