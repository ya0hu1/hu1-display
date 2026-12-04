"""Build a local Studio integration kit using allowlisted dependencies from the verified public 0.7 package."""
import argparse
import hashlib
import json
from pathlib import Path
import zipfile

ROOT = Path(__file__).resolve().parents[1]
BASE = '53054776ab382bd11cf812c570cd66cfb18c715200450dfc4800e3e60fa751fa'
DEP = '''android-client/UPSTREAM_LICENSE licenses/AnyDisplay-MIT.txt licenses/Google-ADB-NOTICE.txt licenses/VirtualDisplayDriver-MIT.txt licenses/android/AnyDisplay-MIT.txt licenses/android/Apache-2.0.txt licenses/android/NOTICE.txt licenses/android/hu1-display-MIT.txt packages/Hu1Display-Android.apk packages/VirtualDisplayDriver/MttVDD.dll packages/VirtualDisplayDriver/MttVDD.inf packages/VirtualDisplayDriver/mttvdd.cat packages/VirtualDisplayDriver/vdd_settings.xml protocol/UPSTREAM_LICENSE tools/adb/AdbWinApi.dll tools/adb/AdbWinUsbApi.dll tools/adb/NOTICE.txt tools/adb/adb.exe tools/adb/source.properties tools/engine/anydisplay-win.exe'''.split()
DOC = '''LICENSE README.md README.en.md THIRD_PARTY_NOTICES.md UPSTREAM.json docs/testing.md docs/android-performance.md docs/vdd-high-refresh.xml docs/assets/hud-compact.png docs/assets/hud-detail.png docs/assets/themes-preview.png docs/assets/workspace-en-US.png docs/assets/workspace-zh-CN.png docs/assets/apple-usb-en-US.png docs/assets/apple-usb-zh-CN.png docs/apple-studio.md'''.split()
def sha(data): return hashlib.sha256(data).hexdigest()

def main():
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('base',type=Path);parser.add_argument('exe',type=Path);parser.add_argument('out',type=Path);a=parser.parse_args()
    if sha(a.base.read_bytes())!=BASE:parser.error('Not the verified dependency archive')
    with zipfile.ZipFile(a.base) as base:
        files={name:base.read('hu1-display-0.7.0-preview-windows-x64/'+name) for name in DEP}
    files.update({name:(ROOT/name).read_bytes() for name in DOC});files['Hu1.Display.exe']=a.exe.read_bytes();files['packages/Apple/Hu1-Studio-HQ.ipynb']=(ROOT/'windows-controller/assets/apple/Hu1-Studio-HQ.ipynb').read_bytes()
    files['package-manifest.json']=(json.dumps({'candidate':'Apple USB continuous desktop / local acceptance','files':[{'path':n,'bytes':len(data),'sha256':sha(data)} for n,data in sorted(files.items())]},indent=2)+'\n').encode()
    a.out.parent.mkdir(parents=True,exist_ok=True)
    with zipfile.ZipFile(a.out,'x') as dest:
        for n,data in sorted(files.items()):dest.writestr(zipfile.ZipInfo(a.out.stem+'/'+n),data,compress_type=zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(a.out) as check:
        if check.testzip() or len(check.namelist())!=len(files):raise ValueError('Kit verification failed')
    digest=sha(a.out.read_bytes());a.out.with_name(a.out.name+'.sha256').write_text(digest+'  '+a.out.name+'\n',encoding='ascii');print(a.out.name,digest)
if __name__=='__main__':main()
