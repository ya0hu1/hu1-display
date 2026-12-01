"""Boundary tests against the *exported* continuous cell; no codecs, desktop or device required."""
import json
import struct
import sys
from pathlib import Path
import unittest

ns={'__name__':'studio_receiver_test'};nb=json.loads(Path(sys.argv[1]).read_text(encoding='utf8'));cell=nb['cells'][1];src=''.join(cell['source']);assert cell['outputs']==[] and src.rstrip().endswith('desktop=True, continuous=True)');exec(compile(src,'studio-cell','exec'),ns)

def header(seq,size):return struct.pack('<QI',seq,size)
class Wire:
    def __init__(self,data): self.data=data;self.sent=bytearray()
    def recv(self,n): b=self.data[:min(11,n)];self.data=self.data[len(b):];return b
    def settimeout(self,_):pass
    def sendall(self,b):self.sent.extend(b)
class StudioTests(unittest.TestCase):
    def setUp(self):self.s=ns['Playback'](True)
    def test_stop_without_frame(self):
        wire=Wire(b'012345'+header(1,0));ns['receive_desktop'](wire,'012345',self.s);self.assertEqual(wire.sent[:10],b'HUIS0001OK');self.assertEqual(struct.unpack('<9q',wire.sent[10:]),(1,0,0,0,-1,0,0,1,0));self.assertIsNone(self.s.get(1))
    def test_partial_packet_is_not_stop(self):
        with self.assertRaises(EOFError):ns['receive_desktop'](Wire(b'012345'+header(1,100)+b'x'),'012345',self.s)
        self.assertFalse(self.s.ended)
    def test_modes_are_confirmed_and_unknown_mode_fails_before_frames(self):
        for mode in (0,1):
            self.setUp(); wire=Wire(b'012345'+bytes([mode])+header(1,0))
            ns['receive_desktop'](wire,'012345',self.s,profiles=True)
            self.assertEqual(wire.sent[:11],b'HUIS0002OK'+bytes([mode]));self.assertTrue(self.s.ended)
        self.setUp();wire=Wire(b'012345\xff'+header(1,0))
        with self.assertRaises(ValueError):ns['receive_desktop'](wire,'012345',self.s,profiles=True)
        self.assertFalse(self.s.ended);self.assertEqual(self.s.received,-1)
    def test_hd_init_and_strict_sps(self):
        data=ns['desktop_init'](1); self.assertEqual(struct.unpack_from('>HH',data,data.index(b'avc1',data.index(b'stsd'))+28),(1280,720))
        self.assertIn(b'colrnclx'+struct.pack('>HHHB',1,1,1,0),data)
        self.assertNotIn(b'colrnclx',ns['desktop_init'](0))
        def fragment(sps):
            nals=b''.join(b'\0\0\0\1'+x for x in (sps,ns['PPS'],b'\x65\x99'))
            return struct.pack('<BBI',1,15,len(nals))+nals
        self.assertIn(b'mdat',ns['desktop_fragment'](1,fragment(ns['SPS_HD']),True,1))
        with self.assertRaises(ValueError):ns['desktop_fragment'](1,fragment(ns['SPS']),True,1)
    def test_out_of_order_end_is_rejected(self):
        with self.assertRaises(ValueError):ns['receive_desktop'](Wire(b'012345'+header(2,0)),'012345',self.s)
        self.assertFalse(self.s.ended)
    def test_wide_counters_bounded_retention(self):
        n=(1<<32)+19;self.s.ready=True;self.s.received=n;self.s.first=1;self.s.event('stats',[n*15,250*n,250*n,12]);
        for j in range(1,22):self.s.put(n+j,b'x')
        self.assertEqual(len(self.s.parts),16);self.assertEqual(struct.unpack('<9q',self.s.ack(n+21))[:4],(n+21,n*15,250*n,250*n));self.s.stop_live();self.assertFalse(self.s.parts);self.assertIsNone(self.s.get(n+22))
    def test_time_does_not_reset_on_mfhd_wrap(self):
        seq=(1<<32)+9;data=b'\x01\x0f\x06\0\0\0\0\0\0\x01\x41\x99';m=ns['desktop_fragment'](seq,data,True)
        self.assertEqual(struct.unpack_from('>Q',m,m.index(b'tfdt')+8)[0],(seq-1)*15000);self.assertEqual(struct.unpack_from('>I',m,m.index(b'mfhd')+8)[0],1+(seq-1)%0xffffffff)
    def test_fullscreen_actual_state_separate_from_fit(self):
        self.s.ready=True;self.s.event('view',[0,1]);self.assertFalse(self.s.full_seen);self.s.event('view',[2,0]);self.assertEqual(self.s.view,11);self.s.event('view',[0,0]);self.assertEqual(self.s.view,2)
        with self.assertRaises(ValueError):self.s.event('view',[9,0])
        with self.assertRaises(ValueError):self.s.event('done',[0,0,0,0]);
    def test_large_sequence_http_guard(self):
        # Long session retains finite-check limits separately from the new protocol.
        self.assertIn('allowfullscreen',src);self.assertIn('allow="autoplay; fullscreen"',src);self.assertIn('webkitEnterFullscreen',ns['PLAYER'])
        f=ns['Playback']();f.ready=True;f.received=256;f.event('stats',[20,64000,63000,-1]);f.event('done',[22,64000,63700,-1]);self.assertEqual(len(f.ack(257)),32)
if __name__=='__main__':unittest.main(argv=[sys.argv[0]])
