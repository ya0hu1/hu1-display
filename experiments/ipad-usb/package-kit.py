"""Package the standalone local experiment; no installs, downloads or publishing."""
import argparse
import hashlib
import io
from pathlib import Path
import zipfile

ROOT = Path(__file__).resolve().parent
PROJECT = 'Hu1USB.swiftpm/'
SWIFT = ('Package.swift', 'App/Hu1USBApp.swift', 'App/Assets.xcassets/Contents.json',
         'App/Assets.xcassets/AppIcon.appiconset/Contents.json', 'App/Assets.xcassets/AppIcon.appiconset/ColorBars.png')


def archive(files):
    stream = io.BytesIO()
    with zipfile.ZipFile(stream, 'w') as z:
        for name, data in sorted(files.items()):
            z.writestr(zipfile.ZipInfo(name), data, compress_type=zipfile.ZIP_DEFLATED)
    with zipfile.ZipFile(stream) as z:
        assert set(z.namelist()) == set(files) and z.testzip() is None
        assert all(z.read(k) == v for k, v in files.items())
    return stream.getvalue()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('out', type=Path)
    dest = parser.parse_args().out
    dest.mkdir(exist_ok=True, parents=True)
    license_text = (ROOT.parents[1] / 'LICENSE').read_bytes()
    sources = {PROJECT + n: (ROOT / PROJECT / n).read_bytes() for n in SWIFT}
    ipad = archive(dict(sources, **{'LICENSE.txt': license_text}))
    sender = (ROOT / 'windows/bin/Hu1.IpadProbe.exe').read_bytes()
    windows = archive({'Hu1.IpadProbe.exe': sender, 'Run-Windows.cmd': (ROOT / 'Run-Windows.cmd').read_bytes(),
                       'Hu1USB-Playgrounds.zip': ipad, 'README.md': (ROOT / 'README.md').read_bytes(), 'LICENSE.txt': license_text})
    for name, data in [('Hu1USB-Playgrounds.zip', ipad), ('hu1-ipad-usb-lab-windows.zip', windows)]:
        digest = hashlib.sha256(data).hexdigest()
        for path, content in [(dest / name, data), (dest / (name + '.sha256'), (digest + '  ' + name + '\n').encode())]:
            if not path.exists():
                with path.open('xb') as f: f.write(content)
            elif path.read_bytes() != content:
                raise SystemExit('Refusing to overwrite a different local kit: ' + str(path))
        print(name, len(data), digest)


if __name__ == '__main__':
    main()
