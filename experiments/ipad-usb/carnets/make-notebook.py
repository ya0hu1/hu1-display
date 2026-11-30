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


DESKTOP_INTRO = """# 晖映 USB · 所选 Windows 虚拟屏预览
这是扩展桌面实验，不是色条。保持本机 Carnets 前台，运行下方单元，将六位实验码输入 Windows 的 Hu1.VddPreview。
每次最多 60 帧，640×360；中断单元、拔线或关发送端可停止。只用无敏感内容的测试窗口：笔记本可能自动保存当前画面及运行输出，不要分享已运行的文件。
"""


LIVE_INTRO = """# 晖映 USB · 持续扩展屏
只接收你在 Windows 明确选择的非主屏虚拟桌面，960×540。先移走不希望共享的窗口。
保持本机 Carnets 前台，运行下方单元，在 Windows 的持续模式窗口输入六位实验码。Windows 按 Q / Esc 正常结束；也可以中断本单元。
静止时保留原图，不会重复刷新。笔记本可能自动保存画面；不要分享运行过的文件。
"""


COMPACT_INTRO = """# 晖映 USB · 无损压缩扩展屏
运行本单元并保持 Carnets 前台，在 Windows 的 Start-Compact 窗口输入六位实验码。
只显示明确选中的虚拟屏，960×540，静止不重传。默认目标 12，Windows 按 3 可试 20，Q / Esc 停止。
接收端只回报序号和处理耗时；不要分享可能保存过画面的笔记本。
"""


def make(desktop=False, live=False, compact=False):
    if sum((live, desktop, compact)) > 1:
        raise ValueError('Choose only one profile')
    entry = 'COMPACT' if compact else 'LIVE' if live else 'DESKTOP' if desktop else 'PATTERN'
    intro = COMPACT_INTRO if compact else LIVE_INTRO if live else DESKTOP_INTRO if desktop else INTRO
    code = (HERE/'receiver.py').read_text(encoding='utf-8') + f"\nif __name__ == '__main__':\n    run_notebook({entry})\n"
    return {'nbformat': 4, 'nbformat_minor': 4,
            'metadata': {'kernelspec': {'name': 'python3', 'display_name': 'Python 3', 'language': 'python'}},
            'cells': [{'cell_type': 'markdown', 'metadata': {}, 'source': intro.splitlines(True)},
                      {'cell_type': 'code', 'metadata': {}, 'execution_count': None, 'outputs': [],
                       'source': code.splitlines(True)}]}


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument('out', type=Path, help='new .ipynb output file')
    group = p.add_mutually_exclusive_group()
    group.add_argument('--compact', action='store_true', help='lossless compact desktop protocol')
    group.add_argument('--live', action='store_true', help='build the continuous session receiver')
    group.add_argument('--desktop', action='store_true', help='build the separate VDD receiver, not the pattern probe')
    args = p.parse_args()
    out = args.out
    data = (json.dumps(make(args.desktop, args.live, args.compact), ensure_ascii=False, indent=1) + '\n').encode()
    if out.suffix != '.ipynb': p.error('Expected a .ipynb file')
    out.parent.mkdir(exist_ok=True, parents=True)
    if not out.exists():
        with out.open('xb') as f: f.write(data)
    elif out.read_bytes() != data:
        p.error('Refusing to overwrite a different notebook')
    print(out)
