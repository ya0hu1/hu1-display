"""Validate a packaged notebook against the original C# frame sender on localhost, not an iOS device."""
import argparse,json,socket,subprocess
from pathlib import Path
from test_receiver import png_pixels


def main():
    args=argparse.ArgumentParser(description=__doc__)
    args.add_argument('notebook',type=Path);args.add_argument('sender',type=Path);options=args.parse_args()
    doc=json.loads(options.notebook.read_text(encoding='utf-8'));ns={'__name__':'interop_test'}
    exec(compile(''.join(doc['cells'][1]['source']),'receiver-cell','exec'),ns)
    received=[]
    def submit(n,png):
        pixels=png_pixels(png);offset=(640+1)*45+1
        row=[pixels[offset+4*x:offset+4*x+4] for x in range(160)]
        assert [x for x,p in enumerate(row) if p==b'\xff\xff\xff\xff'] == list(range(3*n,3*n+5))
        received.append(n)
    with socket.socket(socket.AF_INET,socket.SOCK_STREAM) as server:
        server.bind(('127.0.0.1',0)); server.listen(1);server.settimeout(8)
        p=subprocess.Popen([str(options.sender.resolve()),str(server.getsockname()[1])])
        try:
            conn,_=server.accept()
            with conn: ns['receive'](conn,'012345',lambda:None,submit)
            assert p.wait(timeout=5)==0 and received==list(range(1,51))
        finally:
            if p.poll() is None: p.kill();p.wait()
    print('PASS: production C# pattern -> notebook Python core -> PNG stripe verified -> 50 ordered ACKs (localhost, no Carnets UI)')


if __name__=='__main__':main()
