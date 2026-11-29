"""Run with Windows Python: exported receiver cell + compiled TestPeer, loopback only."""
import json
from pathlib import Path
import socket
import struct
import subprocess
import sys
import zlib

notebook, peer = map(Path, sys.argv[1:])
doc = json.loads(notebook.read_text(encoding='utf-8'))
cell = ''.join(doc['cells'][1]['source'])
assert cell.rstrip().endswith('run_notebook(DESKTOP)') and doc['cells'][1]['outputs'] == []
ns = {'__name__': 'interop'}
exec(compile(cell, 'receiver', 'exec'), ns)


def submit(n, png):
    assert struct.unpack_from('>II', png, 16) == (640, 360)
    length, kind = struct.unpack_from('>I4s', png, 33)
    assert kind == b'IDAT'
    rows = zlib.decompress(png[41:41+length])
    assert len(rows) == 360*(1+640*4)
    assert rows[:5] == bytes([0, n, 12, 34, 255]) and rows[-4:] == bytes([255-n, 0, 0, 255])
    seen.append(n)


for case in ('complete', 'pattern receiver', 'wrong code', 'bad ack', 'disconnect'):
    seen = []
    with socket.socket() as server:
        server.bind(('127.0.0.1', 0)); server.listen(1); server.settimeout(8)
        p = subprocess.Popen([str(peer.resolve()), str(server.getsockname()[1])])
        try:
            conn, _ = server.accept()
            with conn:
                conn.settimeout(5)
                if case == 'complete':
                    ns['receive'](conn, '012345', lambda: None, submit, ns['DESKTOP'])
                    assert seen == list(range(1, 61))
                elif case == 'pattern receiver':
                    conn.sendall(b'HUIR0001'); assert conn.recv(1) == b''  # before six digits
                elif case == 'wrong code':
                    conn.sendall(b'HUIV0001')
                    with conn.makefile('rb') as f: assert f.read(6) == b'012345'
                    conn.sendall(b'NO'); assert conn.recv(1) == b''  # before first pixel
                else:
                    conn.sendall(b'HUIV0001'); f = conn.makefile('rb')
                    assert f.read(6) == b'012345'; conn.sendall(b'OK')
                    assert f.read(4) == struct.pack('<I', 1) and len(f.read(640*360*4)) == 640*360*4
                    if case == 'bad ack':
                        conn.sendall(struct.pack('<I', 2)); assert f.read(1) == b''  # no second frame
                    f.close()
            assert (p.wait(timeout=7) == 0) == (case == 'complete')
        finally:
            if p.poll() is None: p.kill(); p.wait()
    print('PASS:', case)
