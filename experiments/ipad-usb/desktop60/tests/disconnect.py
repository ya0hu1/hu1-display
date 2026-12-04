"""Synthetic RGB -> real encoder. Wrong profile, bad ACK and disconnect must not pass."""
import argparse
import socket
import struct
import subprocess
p=argparse.ArgumentParser(description=__doc__);p.add_argument('peer');p.add_argument('--studio',action='store_true');m=p.add_mutually_exclusive_group();m.add_argument('--hd',action='store_true');m.add_argument('--hq',choices=('1080','1440'));args=p.parse_args()
if args.hd or args.hq:args.studio=True
mode=bytes([3 if args.hq=='1440' else 2 if args.hq else 1])
profile=b'HUIS0003' if args.hq else b'HUIS0002' if args.hd else b'HUIS0001' if args.studio else b'HUID0001'
old_profile=b'HUIS0002' if args.hq else b'HUIS0001' if args.hd else b'HUID0001' if args.studio else b'HUIF0001'
header=struct.Struct('<QI' if args.studio else '<II')
cases=('wrong profile','wrong code','bad report','disconnect')+(('wrong quality echo',) if args.hd or args.hq else ())
for case in cases+(('stalled player','missing ACK') if args.hq else ()):
    with socket.socket() as server:
        server.bind(('127.0.0.1',0));server.listen(1);server.settimeout(8)
        p=subprocess.Popen([args.peer,str(server.getsockname()[1])]+(['30'] if args.studio else [])+([args.hq or 'hd'] if args.hd or args.hq else []),stdout=subprocess.PIPE,stderr=subprocess.PIPE)
        try:
            c,_=server.accept()
            with c,c.makefile('rb') as f:
                c.settimeout(5);c.sendall(old_profile if case=='wrong profile' else profile)
                if case=='wrong profile':assert f.read(1)==b''
                else:
                    assert f.read(6)==b'012345';c.sendall(b'NO' if case=='wrong code' else b'OK')
                    if case=='wrong code':assert f.read(1)==b''
                    else:
                        if args.hd or args.hq:
                            assert f.read(1)==mode;c.sendall(b'\0' if case=='wrong quality echo' else mode)
                        if case=='wrong quality echo':assert f.read(1)==b''
                        else:
                            seq,n=header.unpack(f.read(header.size));assert seq==1 and 0<n<=(6 if args.hq else 2)*1024*1024 and len(f.read(n))==n
                            if case=='bad report':c.sendall(bytes(72 if args.studio else 32));assert f.read(1)==b''
                            elif case=='stalled player':c.sendall(struct.pack('<9q',1,0,0,0,-1,0,0,0,16));assert f.read(1)==b''
                            elif case=='missing ACK':c.settimeout(3);assert f.read(1)==b''
            out,err=p.communicate(timeout=8);assert p.returncode!=0 and b'DESKTOP_END' not in out and err
            if case=='stalled player':assert b'Receiver playback stalled' in err
        finally:
            if p.poll() is None:p.kill();p.wait()
    print('PASS:',case)
