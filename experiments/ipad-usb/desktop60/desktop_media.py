"""Receiver-owned Baseline AVC container; no peer-supplied MP4 headers or HTML."""
import re
import struct

# Exact SPS/PPS observed from the Windows system encoder for this candidate configuration.
SPS=bytes.fromhex('6742c02095a03c045fbc0440000003004000001e03682211a8')
SPS_HD=bytes.fromhex('6742c02095a014016ec044000003000400000301e03682211a80')
SPS_FULL_HD=bytes.fromhex('6742c02a95a01e0089f97011000003000100000300780da08846a0')
SPS_QUAD_HD=bytes.fromhex('6742c03295a00a002d6c0440000003004000000f03682211a8')
PPS=bytes.fromhex('68ce3c80')
LIMIT=2*1024*1024
MODES=((960,540,SPS,60,15),(1280,720,SPS_HD,60,15),
       (1920,1080,SPS_FULL_HD,60,12),(2560,1440,SPS_QUAD_HD,30,6))

def u32(*v):return struct.pack('>'+str(len(v))+'I',*v)
def box(k,b):return u32(8+len(b))+k+b

def desktop_init(mode=0,high_quality=False):
    width,height,sps,_,_=MODES[mode]
    matrix=u32(65536,0,0,0,65536,0,0,0,0x40000000)
    mvhd=box(b'mvhd',u32(0,0,0,60000,0,65536)+b'\x01\x00'+bytes(10)+matrix+bytes(24)+u32(2))
    tkhd=box(b'tkhd',u32(3,0,0,1,0,0)+bytes(16)+matrix+u32(width<<16,height<<16))
    mdhd=box(b'mdhd',u32(0,0,0,60000,0)+b'\x55\xc4\0\0');hdlr=box(b'hdlr',bytes(8)+b'vide'+bytes(12)+b'Video\0')
    avcc=b'\x01'+sps[1:4]+b'\xff\xe1'+struct.pack('>H',len(sps))+sps+b'\x01'+struct.pack('>H',len(PPS))+PPS
    color=box(b'colr',b'nclx'+struct.pack('>HHHB',1,1,1 if mode else 6,0)) if mode or high_quality else b''
    avc1=box(b'avc1',bytes(6)+b'\0\1'+bytes(16)+struct.pack('>HH',width,height)+u32(72<<16,72<<16,0)+b'\0\1'+bytes(32)+b'\0\x18\xff\xff'+box(b'avcC',avcc)+color)
    stbl=box(b'stbl',box(b'stsd',u32(0,1)+avc1)+b''.join(box(k,u32(0,0)) for k in (b'stts',b'stsc',b'stco'))+box(b'stsz',u32(0,0,0)))
    minf=box(b'minf',box(b'vmhd',u32(1)+bytes(8))+box(b'dinf',box(b'dref',u32(0,1)+box(b'url ',u32(1))))+stbl)
    return box(b'ftyp',b'iso6'+u32(1)+b'iso6mp41avc1')+box(b'moov',mvhd+box(b'trak',tkhd+box(b'mdia',mdhd+hdlr+minf))+box(b'mvex',box(b'trex',u32(0,1,1,0,0,0))))


def desktop_fragment(seq,data,continuous=False,mode=0):
    _,_,sps,fps,slots_per_part=MODES[mode]
    if not (seq>=1 and (continuous or seq<=256) and 1<=len(data)<=desktop_limit(mode) and 1<=data[0]<=slots_per_part):raise ValueError('桌面片段格式错误')
    ticks=60000//fps;sample_limit=(1 if mode<2 else 4)*1048576
    start=1;slots=0;entries=bytearray();body=bytearray()
    for i in range(data[0]):
        if len(data)-start<5:raise ValueError('样本头截断')
        duration,size=struct.unpack_from('<BI',data,start);start+=5
        if not(1<=duration<=slots_per_part-slots and 1<=size<=min(len(data)-start,sample_limit)):raise ValueError('样本长度或时长无效')
        parts=re.split(b'\x00\x00\x00?\x01',data[start:start+size],maxsplit=129);start+=size
        if not 2<=len(parts)<=129 or parts[0]!=b'':raise ValueError('无效的 Annex B 样本')
        offset=len(body);kind=None;config=set()
        for nal in parts[1:]:
            if not nal or nal[0]&128:raise ValueError('NAL 头无效')
            t=nal[0]&31
            if t in (7,8):
                if nal!=(sps if t==7 else PPS):raise ValueError('编码配置不匹配，未送入播放器')
                config.add(t)
            elif t in (1,5):
                if (kind is not None and kind!=t) or len(nal)<2:raise ValueError('混合或截断的图像')
                kind=t;body+=u32(len(nal))+nal
            elif t not in (6,9,12):raise ValueError('不支持的 NAL 类型')
        if kind is None or (i==0 and seq==1 and (kind!=5 or config!={7,8})):raise ValueError('缺少配置、首个关键帧或图像')
        entries+=u32(duration*ticks,len(body)-offset,0x02000000 if kind==5 else 0x01010000);slots+=duration
    if start!=len(data) or slots!=slots_per_part:raise ValueError('分片时间线不连续')
    def moof(offset):return box(b'moof',box(b'mfhd',u32(0,1+(seq-1)%0xffffffff))+box(b'traf',box(b'tfhd',u32(0x020000,1))+box(b'tfdt',u32(0x01000000)+struct.pack('>Q',(seq-1)*slots_per_part*ticks))+box(b'trun',u32(0x701,data[0],offset)+entries)))
    return moof(len(moof(0))+8)+box(b'mdat',body)


def desktop_limit(mode):return LIMIT if mode<2 else 3*LIMIT


def receive_desktop(conn,code,state,paired=lambda:None,profiles=False,high_quality=False):
    live=state.continuous
    if (profiles or high_quality) and not live:raise ValueError('画质档位仅用于持续会话')
    conn.settimeout(5);conn.sendall(b'HUIS0003' if high_quality else b'HUIS0002' if profiles else b'HUIS0001' if live else b'HUID0001')
    if not hmac.compare_digest(exact(conn,6,time.monotonic()+5),code.encode('ascii')):
        conn.sendall(b'NO');raise ValueError('实验码不匹配')
    conn.sendall(b'OK');mode=0
    if profiles or high_quality:
        mode=exact(conn,1,time.monotonic()+5)[0]
        if mode>=(len(MODES) if high_quality else 2):raise ValueError('无法识别所选画质档位')
        conn.sendall(bytes([mode]))
    if high_quality:
        _,_,sps,fps,slots=MODES[mode]
        state.configure(1000*slots//fps,slots,'video/mp4; codecs="avc1.'+sps[1:4].hex()+'"')
    paired();state.put(0,desktop_init(mode,high_quality))
    seq=1
    while live or seq<=COUNT:
        until=time.monotonic()+5;ordinal,n=struct.unpack('<QI' if live else '<II',exact(conn,12 if live else 8,until))
        if live and ordinal==seq and n==0:
            state.stop_live();conn.sendall(state.ack(seq));return
        if seq!=ordinal or not 1<=n<=desktop_limit(mode):raise ValueError('桌面分片序号或长度错误')
        fragment=desktop_fragment(seq,exact(conn,n,until),live,mode)
        try:state.put(seq,fragment)
        except PlaybackStalled:
            if high_quality:conn.sendall(state.ack(seq,stalled=True))
            raise
        conn.sendall(state.ack(seq));seq+=1
    if exact(conn,8,time.monotonic()+5)!=struct.pack('<II',COUNT+1,0):raise ValueError('桌面结束标志不符')
    state.wait(lambda:state.ended,4.5);conn.sendall(state.ack(COUNT+1))
