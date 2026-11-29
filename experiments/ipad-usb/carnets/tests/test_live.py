import struct
import unittest
from test_receiver import CORE, Wire


def tag(n):
    return struct.pack('<I', n)


class LiveReceiverTests(unittest.TestCase):
    def rejected(self, payload, error):
        wire = Wire(b'012345'+payload)
        with self.assertRaises(error):
            CORE['receive'](wire, '012345', lambda: None, self.fail, CORE['LIVE'])
        self.assertEqual(wire.sent, b'HUIL0001OK')

    def test_no_idle_before_first_frame(self): self.rejected(tag(0x80000001), ValueError)
    def test_sequence_gap(self): self.rejected(tag(2), ValueError)
    def test_partial_frame_is_not_normal_stop(self): self.rejected(tag(1)+bytes(4), EOFError)

    def test_short_receiver_cannot_accept_live_stop(self):
        wire = Wire(b'012345'+tag(0))
        with self.assertRaises(ValueError):
            CORE['receive'](wire, '012345', lambda: None, self.fail, CORE['DESKTOP'])
        self.assertEqual(wire.sent, b'HUIV0001OK')
