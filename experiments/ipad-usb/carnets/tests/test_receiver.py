"""Exercise the cell that is actually packaged (no IPython, listener or hardware required)."""
import io
from pathlib import Path
import runpy
import struct
import time
import unittest
import zlib

ROOT = Path(__file__).resolve().parents[1]
DOC = runpy.run_path(str(ROOT/'make-notebook.py'))['make']()
CORE = {'__name__': 'hu1_test'}
exec(compile(''.join(DOC['cells'][1]['source']), 'notebook-cell', 'exec'), CORE)


class Wire:
    def __init__(self, data): self.data, self.sent = io.BytesIO(data), bytearray()
    def recv(self, n): return self.data.read(min(997, n))
    def settimeout(self, seconds): assert seconds > 0
    def sendall(self, data): self.sent.extend(data)


def png_pixels(blob):
    assert blob.startswith(b'\x89PNG\r\n\x1a\n')
    pos, image = 8, bytearray()
    while pos < len(blob):
        n, kind = struct.unpack_from('>I4s', blob, pos)
        data = blob[pos+8:pos+8+n]
        assert zlib.crc32(kind + data) & 0xffffffff == struct.unpack_from('>I', blob, pos+8+n)[0]
        if kind == b'IHDR': assert struct.unpack('>2I5B', data) == (160, 90, 8, 6, 0, 0, 0)
        if kind == b'IDAT': image.extend(data)
        pos += 12+n
    assert pos == len(blob) and kind == b'IEND'
    pixels = zlib.decompress(image)
    assert len(pixels) == 90*(640+1)
    return pixels


class ReceiverTests(unittest.TestCase):
    def test_notebook_is_clean_and_self_contained(self):
        self.assertEqual(DOC['nbformat'], 4)
        self.assertEqual(DOC['cells'][1]['outputs'], [])
        self.assertIsNone(DOC['cells'][1]['execution_count'])
        code = ''.join(DOC['cells'][1]['source'])
        self.assertTrue(code.startswith((ROOT/'receiver.py').read_text(encoding='utf-8')))
        self.assertTrue(code.rstrip().endswith('run_notebook(PATTERN)'))

    def test_fifty_fragmented_frames_in_order(self):
        frames = [struct.pack('<I', n) + bytes([n, 12, 34, 0])*(160*90) for n in range(1,51)]
        wire = Wire(b'123456'+b''.join(frames)); seen = []
        def submit(n, png):
            p = png_pixels(png)
            self.assertEqual(p[:5], bytes([0,n,12,34,255]))
            self.assertEqual(p[-4:], bytes([n,12,34,255]))
            self.assertEqual(len(wire.sent), 10+4*(n-1))  # not ACKed before submit
            seen.append(n)
        CORE['receive'](wire, '123456', lambda: seen.append('paired'), submit)
        self.assertEqual(seen, ['paired']+list(range(1,51)))
        self.assertEqual(wire.sent, b'HUIR0001OK'+b''.join(struct.pack('<I', n) for n in range(1,51)))

    def test_wrong_code_no_frames(self):
        w=Wire(b'123457')
        with self.assertRaises(PermissionError): CORE['receive'](w,'123456',self.fail,self.fail)
        self.assertEqual(w.sent, b'HUIR0001NO')

    def test_bad_sequence_no_ack(self):
        w=Wire(b'123456'+struct.pack('<I',2))
        with self.assertRaises(ValueError): CORE['receive'](w,'123456',lambda: None,self.fail)
        self.assertEqual(w.sent, b'HUIR0001OK')

    def test_partial_pixels_no_ack(self):
        w=Wire(b'123456'+struct.pack('<I',1)+b'\x00'*53)
        with self.assertRaises(EOFError): CORE['receive'](w,'123456',lambda: None,self.fail)
        self.assertEqual(w.sent,b'HUIR0001OK')

    def test_render_failure_not_acknowledged(self):
        w=Wire(b'123456'+struct.pack('<I',1)+b'\x00'*57600)
        def fail_submit(*args): raise RuntimeError('synthetic rendering failure')
        with self.assertRaises(RuntimeError): CORE['receive'](w,'123456',lambda: None,fail_submit)
        self.assertEqual(w.sent,b'HUIR0001OK')

    def test_expired_deadline_does_not_read(self):
        w=Wire(b'abc')
        with self.assertRaises(TimeoutError): CORE['read_exact'](w,3,time.monotonic()-1)
        self.assertEqual(w.data.tell(),0)


if __name__=='__main__': unittest.main()
