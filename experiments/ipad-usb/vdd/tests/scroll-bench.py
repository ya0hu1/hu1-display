"""Compare paced senders with an unchanged Live notebook. Windows localhost, no UI, capture or USB."""
import argparse
import json
from pathlib import Path
import socket
import subprocess
import time

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('notebook', type=Path)
parser.add_argument('senders', nargs='+', type=Path, help='ScrollPeer.exe compiled against each production sender')
opt = parser.parse_args()
cell = json.loads(opt.notebook.read_text(encoding='utf-8'))['cells'][1]
assert cell['source'][-1].strip()=='run_notebook(LIVE)' and not cell['outputs']
for peer in opt.senders:
    ns = {'__name__': 'scroll_bench'}
    exec(compile(''.join(cell['source']), 'live-cell', 'exec'), ns)
    elapsed_png = []; encode = ns['rgbx_png']
    def measured(*args):
        start = time.perf_counter(); png = encode(*args); elapsed_png.append(time.perf_counter()-start); return png
    ns['rgbx_png'] = measured
    with socket.socket() as server:
        server.bind(('127.0.0.1', 0)); server.listen(1); server.settimeout(8)
        proc = subprocess.Popen([str(peer.resolve()), str(server.getsockname()[1])], stdout=subprocess.PIPE, text=True)
        try:
            conn, _ = server.accept()
            with conn:
                images, idle = ns['receive'](conn, '012345', lambda: None, lambda n, png: None, ns['LIVE'])
            out, _ = proc.communicate(timeout=7)
            frames, beats, ms = map(int, out.split()); assert proc.returncode==0 and images==frames==len(elapsed_png) and idle==beats and ms>=12000 and images>0
        finally:
            if proc.poll() is None: proc.kill(); proc.wait()
    print(f'{peer.stem}: {images} images, {idle} idle, {ms} ms, {images*1000/ms:.2f} ACK/s, local PNG {sum(elapsed_png)*1000/images:.2f} ms/image')
