"""Build and check Sunday-Service-Kart-Setup.exe with NSIS 3, FFmpeg and 7-Zip."""

import argparse
import filecmp
import hashlib
import os
from pathlib import Path, PurePosixPath
import re
import runpy
import shutil
import subprocess
import tempfile

TOOLS = Path(__file__).resolve().parent
PROJECT = TOOLS.parent / 'UnityClient'
LOCAL = TOOLS.parent / '.unity-local/windows-tools/usr'
OUTPUT = 'Sunday-Service-Kart-Setup.exe'


def program(local, *names):
    if (LOCAL / local).is_file():
        return str(LOCAL / local)
    for name in names:
        if path := shutil.which(name):
            return path
    raise ValueError(f"Install {names[0]} to build the Windows installer")


def payload():
    # The exact same validated player and credits as the portable archive.
    package = runpy.run_path(str(TOOLS / 'unity-package.py'))
    files = {}
    for source, relative in package['contents'](PROJECT, 'windows'):
        if source.is_symlink():
            raise ValueError(f'Unexpected symbolic link {source}')
        if source.is_dir():
            continue
        path = PurePosixPath(relative).relative_to('Sunday Service Kart')
        if '..' in path.parts or re.search(r'["*$?:<>|\\\x00-\x1f]', path.as_posix()):
            raise ValueError(f'Invalid installer path {path}')
        files[path] = source
    for name in ('UnityPlayer.dll', 'SundayServiceKart.exe', 'UnityCrashHandler64.exe',
                 'MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll',
                 'SundayServiceKart_Data/Managed/Assembly-CSharp.dll',
                 'SundayServiceKart_Data/globalgamemanagers', 'SundayServiceKart_Data/level0'):
        package['require'](files[PurePosixPath(name)])
    version = files[PurePosixPath('version.txt')].read_text().strip()
    if not re.fullmatch(r'\d+\.\d+\.\d+', version):
        raise ValueError(f'Expected a three-part version, received {version}')
    return version, files


def write_scripts(work, version, files):
    shutil.copy(TOOLS / 'windows-installer.nsi', work / 'setup.nsi')
    size = sum((p.stat().st_size + 1023) // 1024 for p in files.values())
    (work / 'build.nsh').write_text(
        f'!define VERSION "{version}"\n!define SIZE_KIB {size}\n', encoding='utf-8')
    install, remove, dirs = [], [], set()
    last = None
    for dest, source in sorted(files.items()):
        path = str(dest).replace('/', '\\')
        folder = path.rpartition('\\')[0]
        if last != folder:
            install.append('SetOutPath "$INSTDIR' + ('\\' + folder if folder else '') + '"')
            last = folder
        install.append('File "' + str(source).replace('$', '$$') + '"')
        remove.append(f'Delete "$INSTDIR\\{path}"')
        dirs.update(str(d).replace('/', '\\') for d in dest.parents if d.parts)
    # RMDir only succeeds on empty directories. Do not recurse over user files.
    remove.extend(f'RMDir "$INSTDIR\\{d}"' for d in sorted(dirs, reverse=True))
    for name, lines in [('payload.nsh', install), ('remove.nsh', remove)]:
        (work / name).write_text('\n'.join(lines) + '\n', encoding='utf-8')


def verify(work, files):
    seven = program('lib/7zip/7z', '7zz', '7z')
    checked = work / 'checked'
    subprocess.run([seven, 't', OUTPUT], cwd=work, check=True, stdout=subprocess.DEVNULL)
    subprocess.run([seven, 'x', '-y', '-o' + str(checked), OUTPUT], cwd=work, check=True,
                   stdout=subprocess.DEVNULL)
    for dest, source in files.items():
        if not filecmp.cmp(source, checked / dest, shallow=False):
            raise ValueError(f'File mismatch in setup: {dest}')
    print(f'7-Zip integrity test and byte comparison of {len(files)} files passed.')


def build_launcher(work, env):
    output = work / 'SundayServiceKartLauncher.exe'
    env = dict(env, GOOS='windows', GOARCH='amd64', CGO_ENABLED='0')
    local_go = LOCAL.parent / 'go/usr/lib/go-1.22'
    if (local_go / 'bin/go').is_file():
        env['GOROOT'] = str(local_go)
        env['GOCACHE'] = str(LOCAL.parents[1] / 'go-cache')
        env['PATH'] = str(local_go / 'bin') + os.pathsep + env['PATH']
    source = TOOLS / 'windows-launcher'
    subprocess.run(['go', 'build', '-trimpath', '-buildvcs=false', '-ldflags=-H windowsgui -s -w',
                    '-o', output, '.'], cwd=source, env=env, check=True)
    return output


def sign_setup(version, path):
    signing = runpy.run_path(str(TOOLS / 'sign-linux.py'))
    pinned = runpy.run_path(str(TOOLS / 'linux-launcher.py'))['PUBLIC_KEY']
    public = subprocess.check_output(['openssl', 'pkey', '-in', signing['KEY'], '-pubout'], text=True)
    if public.strip() != pinned.strip() or pinned.strip() not in (TOOLS / 'windows-launcher/update.go').read_text():
        raise ValueError('Signing key does not match the pinned launcher key')
    digest = hashlib.sha256()
    with path.open('rb') as src:
        for chunk in iter(lambda: src.read(1024 * 1024), b''):
            digest.update(chunk)
    message = f'v{version}-desktop\n{path.name}\n{path.stat().st_size}\n{digest.hexdigest()}\n'.encode('ascii')
    signing['sign'](message, path.with_name('Windows.ed25519'))
    print('Signed Windows installer', digest.hexdigest())


def build(sign=False):
    version, files = payload()
    release = PROJECT / 'Builds/Release'
    release.mkdir(exist_ok=True)
    env = os.environ.copy()
    if (LOCAL / 'share/nsis').is_dir():
        env['NSISDIR'] = str(LOCAL / 'share/nsis')
    with tempfile.TemporaryDirectory(dir=release) as tmp:
        work = Path(tmp)
        # Use the same artwork as the Linux launcher for the shell icon.
        sizes = [16, 32, 48, 64]
        subprocess.run(['ffmpeg', '-loglevel', 'error', '-i', PROJECT / 'Assets/Resources/UI/Car2.png',
                        *(['-map', '0:0'] * len(sizes)),
                        *[arg for i, n in enumerate(sizes) for arg in (f'-s:v:{i}', f'{n}x{n}')],
                        '-c:v', 'bmp', '-pix_fmt', 'bgra', work / 'Kart.ico'], check=True)
        files[PurePosixPath('Kart.ico')] = work / 'Kart.ico'
        launcher = build_launcher(work, env)
        files[PurePosixPath(launcher.name)] = launcher
        write_scripts(work, version, files)
        # NSIS constructs the uninstaller at run time. It doesn't always
        # appear in 7-Zip's file list, so check the compiler's summary.
        report = subprocess.run([program('bin/makensis', 'makensis'), '-V3', 'setup.nsi'],
                                check=True, cwd=work, env=env, text=True, stdout=subprocess.PIPE)
        print(report.stdout)
        if not re.search(r'Uninstall code\+data:\s+[1-9]', report.stdout):
            raise ValueError('Missing uninstaller')
        verify(work, files)
        if sign:
            sign_setup(version, work / OUTPUT)
        (work / OUTPUT).replace(release / OUTPUT)
        if sign:
            (work / 'Windows.ed25519').replace(release / 'Windows.ed25519')
        elif (release / 'Windows.ed25519').exists():
            (release / 'Windows.ed25519').unlink()
    print(f'Built Windows {version}: {release / OUTPUT}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--sign', action='store_true', help='Sign Setup for Windows startup updates')
    build(parser.parse_args().sign)
