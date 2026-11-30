"""Synthetic RGB -> real encoder. Wrong profile, bad ACK and disconnect must not pass."""
import socket
import struct
import subprocess
import sys
peer=sys.argv[1]
for case in ('wrong profile','wrong code','bad report','disconnect'):
    with socket.socket() as server:
        server.bind(('127.0.0.1',0));server.listen(1);server.settimeout(8)
        p=subprocess.Popen([peer,str(server.getsockname()[1])],stdout=subprocess.PIPE,stderr=subprocess.PIPE)
        try:
            c,_=server.accept()
            with c,c.makefile('rb') as f:
                c.settimeout(5);c.sendall(b'HUIF0001' if case=='wrong profile' else b'HUID0001')
                if case=='wrong profile':assert f.read(1)==b''
                else:
                    assert f.read(6)==b'012345';c.sendall(b'NO' if case=='wrong code' else b'OK')
                    if case=='wrong code':assert f.read(1)==b''
                    else:
                        seq,n=struct.unpack('<II',f.read(8));assert seq==1 and n<=2*1024*1024 and len(f.read(n))==n
                        if case=='bad report':c.sendall(bytes(32));assert f.read(1)==b''
            out,err=p.communicate(timeout=8);assert p.returncode!=0 and b'DESKTOP_END' not in out and err
        finally:
            if p.poll() is None:p.kill();p.wait()
    print('PASS:',case)
