"""Verify the finite Synthetic60 MP4 sample tables, not a device's playback rate."""
import argparse
import struct
from pathlib import Path

LIMIT = 16 * 1024 * 1024


def require(ok, message):
    if not ok:
        raise ValueError(message)


def boxes(data):
    pos = 0
    while pos < len(data):
        require(len(data)-pos >= 8, 'short box header')
        size, kind = struct.unpack_from('>I4s', data, pos)
        require(8 <= size <= len(data)-pos, 'invalid box size')
        yield kind, data[pos+8:pos+size]
        pos += size


def one(data, kind):
    parts = [payload for key, payload in boxes(data) if key == kind]
    require(len(parts) == 1, f'expected exactly one {kind!r}')
    return parts[0]


def verify(clip):
    require(0 < len(clip) <= LIMIT, 'unexpected clip size')
    root = memoryview(clip)
    media = one(one(one(root, b'moov'), b'trak'), b'mdia')
    require(one(media, b'hdlr')[8:12] == b'vide', 'not a video track')
    mdhd = one(media, b'mdhd')
    require(len(mdhd) == 24 and mdhd[0] == 0 or len(mdhd) == 36 and mdhd[0] == 1, 'unexpected media header')
    scale, = struct.unpack_from('>I', mdhd, 12 if mdhd[0] == 0 else 20)
    require(scale >= 60, 'bad timebase')
    table = one(one(media, b'minf'), b'stbl')
    description = one(table, b'stsd')
    require(description[:8] == b'\0\0\0\0\0\0\0\1', 'expected one sample description')
    avc = one(description[8:], b'avc1')
    require(len(avc) >= 78 and struct.unpack_from('>HH', avc, 24) == (960, 540), 'unexpected dimensions')
    config = one(avc[78:], b'avcC')
    require(len(config) >= 7 and config[0] == 1, 'missing AVC configuration')
    prefix = 1+(config[4]&3)
    sizes = one(table, b'stsz')
    require(len(sizes) == 12+240*4 and struct.unpack_from('>II', sizes, 4) == (0, 240), 'expected 240 variable-size samples')
    lengths = struct.unpack_from('>240I', sizes, 12)
    # The Windows muxer can pad mdat before its first chunk. Follow stco/stsc,
    # not an assumption that a sample starts at the first payload byte.
    mdat = one(root, b'mdat'); begin = 8
    for key, payload in boxes(root):
        if key == b'mdat': break
        begin += 8+len(payload)
    stco = one(table, b'stco'); stsc = one(table, b'stsc')
    require(len(stco) >= 12 and len(stco) == 8+4*struct.unpack_from('>I', stco, 4)[0], 'bad chunk offsets')
    require(len(stsc) >= 20 and len(stsc) == 8+12*struct.unpack_from('>I', stsc, 4)[0], 'bad chunk runs')
    rules = list(struct.iter_unpack('>III', stsc[8:])); rule = used = 0; last = begin
    require(rules[0][0] == 1 and all(a[0] < b[0] for a,b in zip(rules,rules[1:])), 'bad chunk order')
    for index, (offset,) in enumerate(struct.iter_unpack('>I', stco[8:]),1):
        if rule+1 < len(rules) and rules[rule+1][0] == index: rule += 1
        _, count, desc = rules[rule]
        require(desc == 1 and 0 < count <= 240-used and offset >= last, 'invalid chunk')
        for length in lengths[used:used+count]:
            end = offset+length; has_picture = False
            require(length and end <= begin+len(mdat), 'sample outside media data')
            while offset < end:
                require(offset+prefix < end, 'short NAL header')
                n = int.from_bytes(root[offset:offset+prefix], 'big'); offset += prefix
                require(0 < n <= end-offset, 'bad NAL length')
                has_picture |= (root[offset]&31) in (1,5)
                offset += n
            require(has_picture, 'missing coded picture')
        used += count; last = offset
    require(used == 240 and rule == len(rules)-1, 'incomplete chunk mapping')
    timing = one(table, b'stts')
    require(len(timing) >= 8 and len(timing) == 8+8*struct.unpack_from('>I', timing, 4)[0], 'bad time table size')
    runs = tuple(struct.iter_unpack('>II', timing[8:]))
    require(sum(n for n, _ in runs) == 240 and all(n and abs(delta*60-scale) <= 60 for n, delta in runs), 'not 240 samples at 60 fps')
    duration = sum(n*delta for n, delta in runs)
    require(abs(duration-4*scale) <= 1, 'not a 4-second clip')
    return duration/scale


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('file', type=Path)
    args = parser.parse_args()
    with args.file.open('rb') as f:
        duration = verify(f.read(LIMIT+1))
    print(f'PASS: 960x540 AVC, 240 nonempty samples, {duration:.3f} s, 60 fps media timeline (not live playback).')
