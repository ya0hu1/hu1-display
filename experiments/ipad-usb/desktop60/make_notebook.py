"""Build a separate receiver; the pre-recorded video notebook still uses its hash-pinned protocol."""
import argparse
import json
from pathlib import Path
from desktop_media import SPS

HERE=Path(__file__).resolve().parent;VIDEO=HERE.parent/'video'
p=argparse.ArgumentParser(description=__doc__);p.add_argument('out',type=Path);m=p.add_mutually_exclusive_group();m.add_argument('--studio',action='store_true');m.add_argument('--studio-hd',action='store_true');m.add_argument('--studio-hq',action='store_true');args=p.parse_args();out=args.out
live=args.studio or args.studio_hd or args.studio_hq
player=(VIDEO/'player.html').read_text().replace('MIME_LITERAL',json.dumps('video/mp4; codecs="avc1.'+SPS[1:4].hex()+'"'))
if live:player=player.replace('data-mode="trial"','data-mode="high"' if args.studio_hq else 'data-mode="live"')
code='PLAYER='+repr(player)+'\n'+(VIDEO/'stream_receiver.py').read_text()+'\n'+(HERE/'desktop_media.py').read_text()+'\nif __name__=="__main__": run_notebook(receive_desktop, desktop=True)\n'
if live:
    flag='high_quality' if args.studio_hq else 'profiles' if args.studio_hd else None
    receive='lambda conn,code,state,paired: receive_desktop(conn,code,state,paired,'+flag+'=True)' if flag else 'receive_desktop'
    code=code.replace('run_notebook(receive_desktop, desktop=True)','run_notebook('+receive+', desktop=True, continuous=True)')
intro='晖映 · Windows 指定虚拟屏实时 H.264 验收。只在自己的 USB 电脑上输入本单元显示的临时码，先移走不希望显示的内容。保持前台，64 秒后结束；可以随时中断。不要分享运行过的笔记本。'
if live:intro='晖映 · 持续扩展屏。运行单元，在 Windows 工作台选屏幕和画质后输入临时码。视频出现后点「全屏」，可选完整显示或铺满裁切；点画面可找回工具栏。保持 Carnets 前台，Windows 点停止即可结束。不要分享运行过的笔记本。'
nb={'nbformat':4,'nbformat_minor':4,'metadata':{'kernelspec':{'display_name':'Python 3','language':'python','name':'python3'}},'cells':[{'cell_type':'markdown','metadata':{},'source':[intro]},{'cell_type':'code','execution_count':None,'outputs':[],'metadata':{},'source':code.splitlines(True)}]}
out.parent.mkdir(parents=True,exist_ok=True);data=(json.dumps(nb,ensure_ascii=False,indent=1)+'\n').encode()
if out.exists():
    if out.read_bytes()!=data:p.error('not overwriting a different file')
else:
    with out.open('xb') as f:f.write(data)
print(out)
