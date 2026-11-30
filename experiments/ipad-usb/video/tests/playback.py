"""Real Windows browser + exported notebook + production fMP4 feeder. Loopback, no iPad or desktop capture."""
import argparse
import json
from contextlib import contextmanager
from http.server import BaseHTTPRequestHandler, HTTPServer
import threading
from pathlib import Path
import socket
import subprocess
import tempfile

@contextmanager
def iframe_page(src):
    # Exercise cross-origin embedding as in the notebook, not just a top-level player tab.
    class Shell(BaseHTTPRequestHandler):
        def log_message(self,*args): pass
        def do_GET(self):
            if self.path!='/':self.send_error(404);return
            html=f'<iframe allow="autoplay" width="960" height="400" src="{src}"></iframe>'.encode()
            self.send_response(200);self.send_header('Content-Type','text/html');self.send_header('Content-Length',str(len(html)));self.end_headers();self.wfile.write(html)
    with HTTPServer(('127.0.0.1',0),Shell) as shell:
        t=threading.Thread(target=shell.serve_forever,daemon=True);t.start()
        try:yield 'http://127.0.0.1:'+str(shell.server_port)+'/'
        finally:shell.shutdown();t.join()

p=argparse.ArgumentParser(description=__doc__);p.add_argument('bundle',type=Path);p.add_argument('--browser',type=Path,required=True);p.add_argument('--desktop',action='store_true');args=p.parse_args();b=args.bundle.resolve()
cell=json.loads((b/('Hu1-Desktop60.ipynb' if args.desktop else 'Hu1-Video60.ipynb')).read_text(encoding='utf8'))['cells'][1];assert cell['outputs']==[]
ns={'__name__':'loop_test'};exec(compile(''.join(cell['source']),'exported-cell','exec'),ns);state=ns['Playback']()
with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as profile, ns['player_server'](state) as src, iframe_page(src) as url, socket.socket() as server:
    server.bind(('127.0.0.1',0));server.listen(1);server.settimeout(8)
    browser=subprocess.Popen([str(args.browser),'--headless=new','--no-first-run','--disable-background-networking','--disable-sync','--no-default-browser-check','--disable-background-timer-throttling','--disable-renderer-backgrounding','--autoplay-policy=no-user-gesture-required','--user-data-dir='+profile,url],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
    peer=None
    try:
        state.wait(lambda:state.ready,25)
        peer=subprocess.Popen([str(b/('DesktopLoopPeer.exe' if args.desktop else 'LoopPeer.exe')),str(server.getsockname()[1])]);conn,_=server.accept()
        with conn:ns['receive_desktop' if args.desktop else 'receive'](conn,'012345',state)
        assert peer.wait(timeout=6)==0 and state.ended and 0<state.first<=24 and state.metrics[1]>=60000
        print('PASS: real compositor reports before feed EOF; playback ended after 60+s; not iPad scanout')
    finally:
        if peer and peer.poll() is None:peer.kill();peer.wait()
        if browser.poll() is None:browser.terminate();browser.wait(timeout=8)
