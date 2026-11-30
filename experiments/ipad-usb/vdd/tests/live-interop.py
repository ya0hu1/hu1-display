"""Windows-only loopback with production C# session and the exported Carnets cell. Optional 95s soak."""
import argparse
import json
import select
import socket
import struct
import subprocess
import time
import zlib
from pathlib import Path

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('notebook', type=Path); parser.add_argument('peer', type=Path)
parser.add_argument('--compact', action='store_true')
parser.add_argument('--soak', action='store_true'); args = parser.parse_args()
cell = json.loads(args.notebook.read_text(encoding='utf-8'))['cells'][1]
code = ''.join(cell['source']); entry='COMPACT' if args.compact else 'LIVE'; assert code.rstrip().endswith(f'run_notebook({entry})') and not cell['outputs']
ns = {'__name__': 'live_test'}; exec(compile(code, 'live-cell', 'exec'), ns)


def submit(number, png):
    assert number == len(seen)+1 and struct.unpack_from('>II', png, 16) == (960, 540)
    length, kind = struct.unpack_from('>I4s', png, 33); assert kind == b'IDAT'
    rows = zlib.decompress(png[41:41+length]); assert len(rows) == 540*(960*(3 if args.compact else 4)+1)
    if args.compact:
        assert rows[:4] == bytes([0,9,20,31]) and rows[-3:] == bytes([number,0,0]) and rows[2881:2885] == bytes([0,0,0,219])
    else:
        assert rows[:5] == bytes([0,0,0,0,255]) and rows[-4:] == bytes([number,0,0,255])
    seen.append(number)


cases = ('soak',) if args.soak else ('complete', 'stop-first', 'old-greeting', 'wrong-code', 'bad-ack', 'slow-ack', 'unplug', 'lost-source', 'bad-stop-ack')
for case in cases:
    seen = []; extra = bytes(12) if args.compact else b''; start = time.monotonic()
    with socket.socket() as server:
        server.bind(('127.0.0.1', 0)); server.listen(1); server.settimeout(8)
        p = subprocess.Popen([str(args.peer.resolve()), str(server.getsockname()[1]), 'stop-first' if case=='bad-stop-ack' else case]+(['compact'] if args.compact else []), stdout=subprocess.PIPE, text=True)
        try:
            conn, _ = server.accept()
            with conn:
                conn.settimeout(6)
                if case in ('complete', 'stop-first', 'soak'):
                    images, idle = ns['receive'](conn, '012345', lambda: None, submit, ns[entry])
                    assert len(seen) == images
                    if case=='complete': assert (images, idle)==(66, 69)
                    if case=='stop-first': assert (images, idle)==(0, 0)
                    if case=='soak': assert time.monotonic()-start >= 95 and images >= 2 and idle>60
                elif case=='old-greeting':
                    conn.sendall(b'HUIL0001' if args.compact else b'HUIV0001'); assert conn.recv(1)==b''
                else:
                    conn.sendall(b'HUIC0001' if args.compact else b'HUIL0001')
                    with conn.makefile('rb') as f:
                        assert f.read(6)==b'012345'
                        if case=='wrong-code':
                            conn.sendall(b'NO'); assert f.read(1)==b''
                        else:
                            conn.sendall(b'OK'); header=f.read(4)
                            if case=='bad-stop-ack':
                                assert header==bytes(4); conn.sendall(struct.pack('<I',1))
                            else:
                                assert header==struct.pack('<I',1)
                                size=struct.unpack('<I',f.read(4))[0] if args.compact else 960*540*4
                                assert 0<size<=960*540*4 and len(f.read(size))==size
                                if case=='slow-ack':
                                    # Wait for more than two smooth-mode intervals: no queued second image.
                                    assert not select.select([conn], [], [], 0.25)[0]
                                    conn.sendall(header+extra)
                                    assert f.read(4)==struct.pack('<I', 0x80000002)  # unchanged frame, no payload
                                    conn.sendall(bytes(4)); assert f.read(1)==b''
                                elif case!='unplug':
                                    conn.sendall((header if case=='lost-source' else bytes(4))+extra); assert f.read(1)==b''
            out,_=p.communicate(timeout=7); assert (p.returncode==0)==(case in ('complete','stop-first','soak'))
            if p.returncode==0: assert f'images={images} idle={idle} ' in out
        finally:
            if p.poll() is None: p.kill(); p.wait()
    print('PASS:',case,out.strip())
