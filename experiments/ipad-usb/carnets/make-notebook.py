"""Build a single portable notebook with no saved outputs or codes. Standard library only."""
import argparse
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
INTRO = '''# 晖映 USB · iPhone / iPad 色条接收实验
使用本机 Carnets 内核，保持前台，运行下方代码单元（▶）。无需 Swift Playgrounds、pip 或远程 Jupyter 服务器。
在 Windows 的 Hu1.IpadProbe 窗口选择本次 USB 编号并输入本机显示的一次性六位码。停止：中断单元 / 内核。
只接收 50 帧合成图像，不收桌面、不读文件；成功时还需人工确认白条移动。重复测试请重新运行。不要分享带运行输出的笔记本。
'''


def make():
    return {'nbformat': 4, 'nbformat_minor': 4,
            'metadata': {'kernelspec': {'name': 'python3', 'display_name': 'Python 3', 'language': 'python'}},
            'cells': [{'cell_type': 'markdown', 'metadata': {}, 'source': INTRO.splitlines(True)},
                      {'cell_type': 'code', 'metadata': {}, 'execution_count': None, 'outputs': [],
                       'source': (HERE/'receiver.py').read_text(encoding='utf-8').splitlines(True)}]}


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('out', type=Path, help='new .ipynb output file')
    out = p.parse_args().out
    data = (json.dumps(make(), ensure_ascii=False, indent=1) + '\n').encode()
    if out.suffix != '.ipynb': p.error('Expected a .ipynb file')
    out.parent.mkdir(exist_ok=True, parents=True)
    if not out.exists():
        with out.open('xb') as f: f.write(data)
    elif out.read_bytes() != data:
        p.error('Refusing to overwrite a different notebook')
    print(out)
