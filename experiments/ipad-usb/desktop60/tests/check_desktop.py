"""Test the exported desktop receiver's timing, identity and bounds without a network connection."""
import io
import json
from pathlib import Path
import struct
import sys
import unittest

nb=json.loads(Path(sys.argv[1]).read_text(encoding='utf8'));cell=nb['cells'][1];ns={'__name__':'probe'};assert cell['outputs']==[]
exec(compile(''.join(cell['source']),'desktop-cell','exec'),ns)
SPS,PPS=ns['SPS'],ns['PPS'];frag=ns['desktop_fragment'];start=b'\0\0\0\1'
idr=start+SPS+start+PPS+start+b'\x65\x88';delta=start+b'\x41\x99'
def group(*items):return bytes([len(items)])+b''.join(struct.pack('<BI',d,len(n))+n for d,n in items)
class Wire:
    def __init__(self,data):self.data=io.BytesIO(data);self.sent=bytearray()
    def sendall(self,b):self.sent+=b
    def settimeout(self,t):assert t>0
    def recv(self,n):return self.data.read(min(9,n))
class DesktopTests(unittest.TestCase):
    def test_variable_duration(self):
        payload=frag(1,group((3,idr),(12,delta)));idx=payload.index(b'trun');v=struct.unpack_from('>9I',payload,idx+4)
        self.assertEqual(v[:2],(0x701,2));self.assertEqual(v[3:],(3000,6,0x02000000,12000,6,0x01010000));self.assertNotIn(SPS,payload)
        self.assertEqual(struct.unpack_from('>Q',frag(2,group((15,delta))),frag(2,group((15,delta))).index(b'tfdt')+8)[0],15000)
    def test_requires_known_config_and_keyframe(self):
        for bad in (delta,start+b'\x65\x88',idr.replace(PPS,b'\x68\xff'),idr.replace(SPS,SPS+b'\x01'),idr+delta):
            with self.assertRaises(ValueError):frag(1,group((15,bad)))
    def test_bounds_and_timing(self):
        for bad in (b'',bytes([16]),group((0,idr)),group((14,idr)),group((15,idr))+b'0',group((15,idr))[:-2],group((15,idr+start+b'\x18\xff'))):
            with self.assertRaises(ValueError):frag(1,bad)
    def test_wrong_code_no_init(self):
        s=ns['Playback']();w=Wire(b'012346')
        with self.assertRaises(ValueError):ns['receive_desktop'](w,'012345',s)
        self.assertIsNone(s.init);self.assertEqual(w.sent,b'HUID0001NO')
    def test_invalid_or_partial_payload_no_ack(self):
        for ordinal,length,body,error in ((2,2,b'',ValueError),(1,2**21+1,b'',ValueError),(1,9,b'x',EOFError),(1,1,b'x',ValueError)):
            s=ns['Playback']();w=Wire(b'012345'+struct.pack('<II',ordinal,length)+body)
            with self.assertRaises(error):ns['receive_desktop'](w,'012345',s)
            self.assertEqual(s.received,0);self.assertFalse(s.parts);self.assertEqual(w.sent,b'HUID0001OK')
    def test_first_part_before_eof(self):
        body=group((15,idr));s=ns['Playback']();w=Wire(b'012345'+struct.pack('<II',1,len(body))+body)
        with self.assertRaises(EOFError):ns['receive_desktop'](w,'012345',s)
        self.assertEqual(s.received,1);self.assertFalse(s.ended);self.assertEqual(len(w.sent),42)
if __name__=='__main__':unittest.main(argv=[sys.argv[0]])
