import struct
import unittest
import zlib
from test_receiver import CORE, Wire


SIZE = (3*960+1)*540

def compress(raw):
    codec = zlib.compressobj(1, wbits=-15)
    return codec.compress(raw) + codec.flush()


class CompactTests(unittest.TestCase):
    def rejected(self, packet, error):
        w = Wire(b'123456'+struct.pack('<I',1)+packet)
        with self.assertRaises(error): CORE['receive'](w, '123456', lambda: None, self.fail, CORE['COMPACT'])
        self.assertEqual(w.sent, b'HUIC0001OK')

    def test_length_rejected_before_read(self):
        for n in (0, SIZE+65537): self.rejected(struct.pack('<I',n), ValueError)

    def test_malformed_rows_and_stream(self):
        valid = compress(bytes(SIZE))
        for blob in (valid[:-1],valid+b'x',compress(bytes(SIZE-1)),compress(bytes(SIZE+1)),compress(b'\x05'+bytes(SIZE-1))):
            self.rejected(struct.pack('<I',len(blob))+blob, ValueError)

    def test_truncated_read(self): self.rejected(struct.pack('<I',8)+b'x', EOFError)

    def test_submit_then_timed_ack(self):
        blob = compress(bytes(SIZE)); tag=lambda n:struct.pack('<I',n)
        w=Wire(b'123456'+tag(1)+tag(len(blob))+blob+tag(0x80000002)+tag(0)); images=[]
        def submit(n,png):
            self.assertEqual(w.sent,b'HUIC0001OK'); self.assertEqual(png[25],2)
            size,=struct.unpack_from('>I',png,33); self.assertEqual(zlib.decompress(png[41:41+size]),bytes(SIZE)); images.append(n)
        self.assertEqual(CORE['receive'](w,'123456',lambda:None,submit,CORE['COMPACT']),(1,1)); self.assertEqual(images,[1])
        self.assertEqual(len(w.sent),10+16+4+4); self.assertEqual(w.sent[10:14],tag(1)); self.assertEqual(w.sent[-8:],tag(0x80000002)+tag(0))
