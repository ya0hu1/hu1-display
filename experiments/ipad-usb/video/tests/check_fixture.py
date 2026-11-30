"""Run against the Windows-generated fixture. All mutations are in memory."""
import struct
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from verify_clip import verify

clip = Path(sys.argv[1]).read_bytes()
assert verify(clip) == 4.0

def wrong_field(offset, fmt, value):
    changed = bytearray(clip)
    struct.pack_into(fmt, changed, offset, value)
    return changed

# Locate table fields in the trailer of this specific Windows muxer fixture.
chunk = struct.unpack_from('>I', clip, clip.rindex(b'stco')+12)[0]
for bad in (clip[:-1], wrong_field(clip.rindex(b'stsz')+12, '>I', 239),
            wrong_field(clip.rindex(b'stts')+16, '>I', 2000),
            wrong_field(clip.rindex(b'avc1')+28, '>H', 320),
            wrong_field(chunk, '>I', 0)):
    try:
        verify(bad)
    except ValueError:
        continue
    raise AssertionError('Damaged fixture unexpectedly passed')
print('PASS: valid generated clip; rejected truncation, bad sample count, cadence, dimensions and NAL length')
