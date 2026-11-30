"""Validate the actual packed fixture, fragment timeline, receiver limits, and loopback origin policy."""
import argparse
import hashlib
import http.client
import io
import json
from pathlib import Path
import struct
import sys
import unittest
from urllib.parse import urlsplit

sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from verify_clip import one
parser=argparse.ArgumentParser();parser.add_argument('bundle',type=Path);bundle=parser.parse_args().bundle
nb=json.loads((bundle/'Hu1-Video60.ipynb').read_text(encoding='utf8'));cell=nb['cells'][1];ns={'__name__':'test'}
exec(compile(''.join(cell['source']),'notebook-cell','exec'),ns)
pack=(bundle/'fixture.pack').read_bytes();parts=[];i=0
while i<len(pack):
    n,=struct.unpack_from('<I',pack,i);i+=4;parts.append(pack[i:i+n]);i+=n
assert i==len(pack)


class Wire:
    def __init__(self,data): self.data=io.BytesIO(data);self.sent=bytearray()
    def settimeout(self,t): assert t>0
    def recv(self,n):return self.data.read(min(n,47))
    def sendall(self,b):self.sent.extend(b)


class StreamTests(unittest.TestCase):
    def test_timeline(self):
        self.assertFalse(cell['outputs']);self.assertIsNone(cell['execution_count']);self.assertEqual(len(parts),257)
        self.assertEqual([hashlib.sha256(p).hexdigest() for p in parts],ns['HASHES']);self.assertLessEqual(max(map(len,parts)),ns['MAX_PACKET'])
        trex=one(one(one(parts[0],b'moov'),b'mvex'),b'trex');delta,=struct.unpack_from('>I',trex,12)
        for seq,blob in enumerate(parts[1:],1):
            moof=one(blob,b'moof');media=one(blob,b'mdat');traf=one(moof,b'traf');trun=one(traf,b'trun')
            self.assertEqual(struct.unpack_from('>I',one(moof,b'mfhd'),4)[0],seq)
            self.assertEqual(struct.unpack_from('>Q',one(traf,b'tfdt'),4)[0],(seq-1)*15*delta)
            self.assertEqual(struct.unpack_from('>III',trun),(0x601,15,len(moof)+16))
            entries=list(struct.iter_unpack('>II',trun[12:]));self.assertEqual(sum(n for n,_ in entries),len(media))
            if seq%16==1:self.assertEqual(entries[0][1],0x02000000)
    def test_wrong_code(self):
        w=Wire(b'123457');state=ns['Playback']()
        with self.assertRaises(ValueError):ns['receive'](w,'123456',state)
        self.assertEqual(w.sent,b'HUIF0001NO');self.assertIsNone(state.init)
    def test_reject_bad_packet_before_exposure(self):
        for seq,n,data,exc in [(1,3,b'abc',ValueError),(0,524289,b'',ValueError),(0,8,b'x',EOFError),(0,1,b'x',ValueError)]:
            w=Wire(b'123456'+struct.pack('<II',seq,n)+data);state=ns['Playback']()
            with self.assertRaises(exc):ns['receive'](w,'123456',state)
            self.assertEqual(w.sent,b'HUIF0001OK');self.assertIsNone(state.init)
    def test_disconnect_after_init(self):
        w=Wire(b'123456'+struct.pack('<II',0,len(parts[0]))+parts[0]);s=ns['Playback']()
        with self.assertRaises(EOFError):ns['receive'](w,'123456',s)
        self.assertEqual(s.init,parts[0]);self.assertFalse(s.ended);self.assertEqual(len(w.sent),42)
    def test_bounded_storage_and_no_fake_completion(self):
        s=ns['Playback']();s.event('ready',[])
        for i in range(24):s.put(i,b'x')
        self.assertEqual(len(s.parts),16)
        with self.assertRaises(ValueError):s.get(1)
        with self.assertRaises(ValueError):s.event('done',[1,10,20,-1])
        with self.assertRaises(ValueError):s.event('stats',[99999,0,0,0])
        with self.assertRaises(ValueError):s.put(24,b'x')
        s.close();self.assertFalse(s.parts)
    def test_no_frame_report_means_no_success(self):
        s=ns['Playback']();s.event('ready',[]);s.put(0,b'x');s.put(1,b'x');self.assertEqual(s.first,0)
        s.event('stats',[2,17,33,0]);self.assertEqual(s.first,1)
        with self.assertRaises(ValueError):s.event('stats',[1,16,20,0])
        for seq in range(2,25):s.put(seq,b'x')
        with self.assertRaises(ValueError):s.put(25,b'x')
    def test_http_boundary(self):
        s=ns['Playback']()
        with ns['player_server'](s) as url:
            root=urlsplit(url);origin='http://'+root.netloc
            def req(path,method='GET',headers=None,data=None):
                conn=http.client.HTTPConnection(root.hostname,root.port,timeout=2)
                try:
                    conn.request(method,path,body=data,headers=headers or {});r=conn.getresponse();r.read();return r.status
                finally:conn.close()
            self.assertEqual(req(root.path),200);self.assertEqual(req('/'),404);self.assertEqual(req(root.path,headers={'Host':'invalid.example'}),404)
            self.assertEqual(req(root.path+'ready','POST',{'Origin':'https://invalid.example'},b'[]'),403)
            self.assertEqual(req(root.path+'ready','POST',{'Origin':origin,'Content-Type':'application/json'},b'[]'),204)
            self.assertTrue(s.ready)

if __name__=='__main__':unittest.main(argv=[sys.argv[0]],verbosity=2)
