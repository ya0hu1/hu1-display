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
from urllib.request import urlopen

@contextmanager
def iframe_page(src):
    # Exercise cross-origin embedding as in the notebook, not just a top-level player tab.
    class Shell(BaseHTTPRequestHandler):
        def log_message(self,*args): pass
        def do_GET(self):
            if self.path!='/':self.send_error(404);return
            html=f'<iframe allow="autoplay; fullscreen" allowfullscreen width="960" height="400" src="{src}"></iframe>'.encode()
            self.send_response(200);self.send_header('Content-Type','text/html');self.send_header('Content-Length',str(len(html)));self.end_headers();self.wfile.write(html)
    with HTTPServer(('127.0.0.1',0),Shell) as shell:
        t=threading.Thread(target=shell.serve_forever,daemon=True);t.start()
        try:yield 'http://127.0.0.1:'+str(shell.server_port)+'/'
        finally:shell.shutdown();t.join()

p=argparse.ArgumentParser(description=__doc__);p.add_argument('bundle',type=Path);p.add_argument('--browser',type=Path,required=True);p.add_argument('--desktop',action='store_true');p.add_argument('--studio',type=int,metavar='SECONDS',help='run until an explicit sender stop (continued desktop protocol)');p.add_argument('--fullscreen-helper',type=Path,help='test-only tool for a fresh local Edge target');p.add_argument('--receiver-v2',action='store_true');p.add_argument('--hd',action='store_true');args=p.parse_args();b=args.bundle.resolve();desktop=args.desktop or bool(args.studio)
if args.hd:args.receiver_v2=True
if args.receiver_v2 and not args.studio:p.error('use receiver profiles with --studio')
if args.fullscreen_helper and not args.studio:p.error('use with --studio')
if args.studio is not None and not 1<=args.studio<=86400:p.error('choose test duration 1..86400 seconds')
cell=json.loads((b/('Hu1-Studio-HD.ipynb' if args.receiver_v2 else 'Hu1-Studio.ipynb' if args.studio else 'Hu1-Desktop60.ipynb' if desktop else 'Hu1-Video60.ipynb')).read_text(encoding='utf8'))['cells'][1];assert cell['outputs']==[]
ns={'__name__':'loop_test'};exec(compile(''.join(cell['source']),'exported-cell','exec'),ns);state=ns['Playback'](True) if args.studio else ns['Playback']()
with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as profile, ns['player_server'](state) as src, iframe_page(src) as url, socket.socket() as server:
    server.bind(('127.0.0.1',0));server.listen(1);server.settimeout(8)
    browser=subprocess.Popen([str(args.browser),'--headless=new','--no-first-run','--disable-background-networking','--disable-sync','--no-default-browser-check','--disable-background-timer-throttling','--disable-renderer-backgrounding','--autoplay-policy=no-user-gesture-required','--user-data-dir='+profile]+(['--remote-debugging-port=0','--remote-debugging-address=127.0.0.1'] if args.fullscreen_helper else [])+[url],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
    checked=[];probe=None
    def check_fullscreen():
        try:
            state.wait(lambda:state.first>0,12)
            port=int((Path(profile)/'DevToolsActivePort').read_text().splitlines()[0]); pages=json.load(urlopen(f'http://127.0.0.1:{port}/json/list',timeout=3))
            matches=[tab for tab in pages if tab['type']=='page' and tab['url']==url];assert len(matches)==1
            cmd=[str(args.fullscreen_helper.resolve()),matches[0]['webSocketDebuggerUrl'],src]+(['1280'] if args.hd else [])
            subprocess.run(cmd,check=True,timeout=21);checked.append(True)
        except Exception as e: print('Fullscreen probe failed:',type(e).__name__)
    peer=None
    try:
        state.wait(lambda:state.ready,25)
        peer=subprocess.Popen([str(b/('DesktopLoopPeer.exe' if desktop else 'LoopPeer.exe')),str(server.getsockname()[1])]+([str(args.studio)] if args.studio else [])+(['hd'] if args.hd else []));conn,_=server.accept()
        if args.fullscreen_helper:probe=threading.Thread(target=check_fullscreen,daemon=True);probe.start()
        with conn:ns['receive_desktop' if desktop else 'receive'](conn,'012345',state,**({'profiles':True} if args.receiver_v2 else {}))
        assert peer.wait(timeout=6)==0 and state.ended and 0<state.first<=24 and state.metrics[1]>=(max(0,args.studio-4)*1000 if args.studio else 60000)
        if args.studio:assert state.received>=(args.studio-2)*4 and len(state.parts)==0 and state.init is None
        if probe:
            probe.join(5);assert checked==[True] and state.full_seen and not state.view&1, 'Missing fullscreen evidence'
        print('PASS: real compositor reports before feed EOF; confirmed playback and terminal ACK; not iPad scanout')
    finally:
        if peer and peer.poll() is None:peer.kill();peer.wait()
        if browser.poll() is None:browser.terminate();browser.wait(timeout=8)
