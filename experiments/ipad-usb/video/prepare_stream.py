"""Turn exactly the verified Synthetic60 fixture into 64s of separately appendable fMP4 records."""
import argparse
import hashlib
import json
from pathlib import Path
import struct

from verify_clip import LIMIT, boxes, one, require, verify

HERE = Path(__file__).resolve().parent
N = 256  # 15 pictures per record, 4 records/s, 16 repetitions of the 4s source.


def u32(*v): return struct.pack('>'+len(v)*'I', *v)
def box(kind, body): return u32(len(body)+8)+kind+bytes(body)


def fixture(clip):
    verify(clip)
    moov = one(clip,b'moov'); trak = one(moov,b'trak'); mdia = one(trak,b'mdia')
    minf = one(mdia,b'minf'); stbl = one(minf,b'stbl'); stsd = one(stbl,b'stsd')
    require(not any(k==b'edts' for k,_ in boxes(trak)) and not any(k==b'ctts' for k,_ in boxes(stbl)), 'requires no edits or reordered PTS')
    def zero_duration(payload, offset):
        require(payload[0]==0, 'requires v0 header'); data=bytearray(payload); data[offset:offset+4]=u32(0); return data
    track, = struct.unpack_from('>I', one(trak,b'tkhd'),12)
    mdhd = zero_duration(one(mdia,b'mdhd'),16); scale, = struct.unpack_from('>I',mdhd,12)
    require(scale%60==0 and one(stbl,b'stts')==u32(0,1,240,scale//60), 'requires exact CFR')
    require(one(stbl,b'stsc')==u32(0,1,1,240,1) and len(one(stbl,b'stco'))==12, 'requires single source chunk')
    offset, = struct.unpack_from('>I',one(stbl,b'stco'),8); sizes=struct.unpack_from('>240I',one(stbl,b'stsz'),12)
    samples=[]
    for size in sizes:
        samples.append(clip[offset:offset+size]); offset+=size
    sync = one(stbl,b'stss'); count,=struct.unpack_from('>I',sync,4)
    require(count<=240 and len(sync)==8+count*4,'bad sync samples'); keys=set(struct.unpack_from('>'+str(count)+'I',sync,8))
    require(1 in keys and min(keys)>=1 and max(keys)<=240,'source does not begin at sync sample')
    avcc=one(one(stsd[8:],b'avc1')[78:],b'avcC'); mime='video/mp4; codecs="avc1.'+bytes(avcc[1:4]).hex()+'"'
    empty=b''.join(box(k,u32(0,0)) for k in (b'stts',b'stsc',b'stco'))+box(b'stsz',u32(0,0,0))
    info=box(b'vmhd',one(minf,b'vmhd'))+box(b'dinf',one(minf,b'dinf'))+box(b'stbl',box(b'stsd',stsd)+empty)
    media=box(b'mdhd',mdhd)+box(b'hdlr',one(mdia,b'hdlr'))+box(b'minf',info)
    tr=box(b'tkhd',zero_duration(one(trak,b'tkhd'),20))+box(b'mdia',media)
    mvex=box(b'mvex',box(b'trex',u32(0,track,1,scale//60,0,0)))
    init=box(b'ftyp',b'iso6'+u32(1)+b'iso6mp41avc1')+box(b'moov',box(b'mvhd',zero_duration(one(moov,b'mvhd'),16))+box(b'trak',tr)+mvex)
    def chunks():
        yield init
        for seq in range(N):
            j=seq*15%240; group=samples[j:j+15]
            entries=b''.join(u32(len(s),0x02000000 if i+1 in keys else 0x01010000) for i,s in enumerate(group,j))
            tf=box(b'tfhd',u32(0x020000,track))+box(b'tfdt',u32(0x01000000)+struct.pack('>Q',seq*scale//4))
            def moof(offset):return box(b'moof',box(b'mfhd',u32(0,seq+1))+box(b'traf',tf+box(b'trun',u32(0x601,15,offset)+entries)))
            yield moof(len(moof(0))+8)+box(b'mdat',b''.join(group))
    return mime,chunks()


def write_new(path,data):
    if path.exists(): require(path.read_bytes()==data,'refusing to replace '+path.name)
    else:
        with path.open('xb') as f: f.write(data)


def main():
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('clip',type=Path);p.add_argument('out',type=Path);a=p.parse_args()
    with a.clip.open('rb') as f: mime,chunks=fixture(f.read(LIMIT+1))
    pack=bytearray(); hashes=[]
    for data in chunks:
        require(0<len(data)<=524288 and len(pack)+len(data)<32*1024*1024,'fixture too large')
        pack+=struct.pack('<I',len(data))+data;hashes.append(hashlib.sha256(data).hexdigest())
    html=(HERE/'player.html').read_text().replace('MIME_LITERAL',json.dumps(mime))
    prefix='HASHES='+repr(hashes)+'\nPLAYER='+repr(html)+'\n';code=prefix+(HERE/'stream_receiver.py').read_text()+'\nif __name__ == "__main__": run_notebook()\n'
    intro='晖映 USB · H.264 60 fps 合成视频验收（不是桌面）。运行单元，保持 Carnets 前台；播放器就绪后把六位实验码输入 Windows。若提示，点播放器的播放按钮。64 秒后自动结束；也可中断单元。不要分享已运行的笔记本。'
    nb={'nbformat':4,'nbformat_minor':4,'metadata':{'kernelspec':{'display_name':'Python 3','language':'python','name':'python3'}},'cells':[{'cell_type':'markdown','metadata':{},'source':[intro]},{'cell_type':'code','execution_count':None,'outputs':[],'metadata':{},'source':code.splitlines(True)}]}
    a.out.mkdir(parents=True,exist_ok=True);write_new(a.out/'fixture.pack',pack);write_new(a.out/'Hu1-Video60.ipynb',(json.dumps(nb,ensure_ascii=False,indent=1)+'\n').encode());print(mime,len(hashes),'records;',len(pack),'bytes')

if __name__=='__main__':main()
