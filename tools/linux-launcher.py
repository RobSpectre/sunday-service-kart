#!/usr/bin/python3 -I
"""Launch the Linux player, applying a verified desktop release before startup."""
import ctypes
import fcntl
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
import re
import shutil
import signal
import subprocess
import sys
import tarfile
import tempfile
from urllib.parse import urlsplit
from urllib.request import HTTPRedirectHandler, Request, build_opener

REPO = 'RobSpectre/sunday-service-kart'
FEED = f'https://api.github.com/repos/{REPO}/releases?per_page=15'
ARCHIVE = 'Sunday-Service-Kart-Linux.tar.gz'
SIGNATURE = 'Linux.ed25519'
PLAYER = 'SundayServiceKart.x86_64'
PUBLIC_KEY = """-----BEGIN PUBLIC KEY-----
MCowBQYDK2VwAyEALWSHLm6lwxufkI9odh1KyJYF6s4YBtAtFMzCJ8Zp+fE=
-----END PUBLIC KEY-----
"""
TAG = re.compile(r'v(\d{1,5})\.(\d{1,5})\.(\d{1,5})-desktop')
MAX_BYTES = 512 * 1024 * 1024


def version(tag):
    match = TAG.fullmatch(tag)
    if not match:
        raise ValueError('Invalid desktop version')
    return tuple(map(int, match.groups()))


def installed(root):
    value = (root / 'version.txt').read_text().strip()
    tag = f'v{value}-desktop'
    version(tag)
    return tag


def latest(releases, current):
    # The web build is a separate, higher-numbered stable release. Desktop
    # previews appear only on the complete feed, never on /releases/latest.
    candidates = {}
    for release in releases:
        tag = release['tag_name']
        if release.get('draft') or not TAG.fullmatch(tag) or version(tag) <= version(current):
            continue
        files = {a['name']: a for a in release['assets'] if a['state'] == 'uploaded'}
        if ARCHIVE not in files or SIGNATURE not in files:
            continue
        digest = files[ARCHIVE].get('digest') or ''
        size = files[ARCHIVE]['size']
        if (not re.fullmatch('sha256:[a-f0-9]{64}', digest) or files[SIGNATURE]['size'] != 64
                or not isinstance(size, int) or not 0 < size <= MAX_BYTES):
            continue
        candidates[version(tag)] = (tag, size, digest[7:])
    return candidates[max(candidates)] if candidates else None


class AssetRedirect(HTTPRedirectHandler):
    def redirect_request(self, request, fp, code, msg, headers, url):
        address = urlsplit(url)
        if address.scheme != 'https' or address.netloc not in {
            'github.com', 'release-assets.githubusercontent.com', 'objects.githubusercontent.com'
        }:
            raise ValueError('Unexpected release redirect')
        return super().redirect_request(request, fp, code, msg, headers, url)


def fetch(url, timeout):
    return build_opener(AssetRedirect()).open(
        Request(url, headers={'User-Agent': 'Sunday-Service-Kart-Linux'}), timeout=timeout)


def check(current):
    with fetch(FEED, 3) as response:
        return latest(json.loads(response.read(2_000_000)), current)


def verify(folder, candidate):
    tag, size, digest = candidate
    base = f'https://github.com/{REPO}/releases/download/{tag}/'
    with fetch(base + SIGNATURE, 6) as response:
        signature = response.read(65)
    if len(signature) != 64:
        raise ValueError('Invalid release signature')
    key, sig, record = folder / 'public.pem', folder / 'signature', folder / 'release'
    key.write_text(PUBLIC_KEY)
    sig.write_bytes(signature)
    record.write_bytes(f'{tag}\n{ARCHIVE}\n{size}\n{digest}\n'.encode('ascii'))
    subprocess.run(['/usr/bin/openssl', 'pkeyutl', '-verify', '-rawin', '-pubin',
                    '-inkey', key, '-in', record, '-sigfile', sig], check=True,
                   stdout=subprocess.DEVNULL, timeout=5)
    return base + ARCHIVE


def download(folder, url, candidate):
    _, size, digest = candidate
    archive = folder / ARCHIVE
    actual = hashlib.sha256()
    with fetch(url, 15) as response, archive.open('xb') as out:
        while chunk := response.read(256 * 1024):
            if out.tell() + len(chunk) > size:
                raise ValueError('Oversized Linux archive')
            out.write(chunk)
            actual.update(chunk)
        if out.tell() != size or actual.hexdigest() != digest:
            raise ValueError('Incomplete download or incorrect Linux checksum')
    return archive


def unpack(archive, stage, tag):
    # Only regular files and directories beneath the game's single top folder.
    stage.mkdir()
    remaining = 2 * MAX_BYTES
    with tarfile.open(archive, 'r|gz') as tar:
        for i, member in enumerate(tar):
            path = PurePosixPath(member.name)
            remaining -= member.size
            if (not path.parts or path.parts[0] != 'Sunday Service Kart' or '..' in path.parts
                    or i >= 5000 or remaining < 0 or member.size < 0):
                raise ValueError('Unexpected Linux archive layout')
            dest = stage.joinpath(*path.parts[1:])
            if member.isdir():
                dest.mkdir(parents=True, exist_ok=True)
            elif member.isfile():
                dest.parent.mkdir(parents=True, exist_ok=True)
                with tar.extractfile(member) as src, dest.open('xb') as out:
                    shutil.copyfileobj(src, out, 1024 * 1024)
                dest.chmod(0o755 if member.mode & 0o111 else 0o644)
            else:
                raise ValueError('Unsupported file type in Linux archive')
    if installed(stage) != tag:
        raise ValueError('Release version does not match the archive')
    for name in (PLAYER, 'sunday-service-kart', 'UnityPlayer.so', 'kart.png',
                 'SundayServiceKart_Data/Managed/Assembly-CSharp.dll',
                 'SundayServiceKart_Data/StreamingAssets/Routes/8.json'):
        if not (stage / name).is_file() or not (stage / name).stat().st_size:
            raise ValueError('Incomplete player')
    for name in (PLAYER, 'sunday-service-kart'):
        if not os.access(stage / name, os.X_OK):
            raise ValueError('Missing executable permission')


def swap(root, stage, previous):
    # Move the candidate outside the temporary directory *before* the atomic
    # exchange. A crash or interrupted cleanup must never delete the old game.
    backup = root.with_name(root.name + '-' + previous[1:-8])
    if os.path.lexists(backup):
        raise FileExistsError(f'Backup already exists at {backup}')
    exchange = ctypes.CDLL(None, use_errno=True).renameat2
    stage.rename(backup)
    # AT_FDCWD = -100, RENAME_EXCHANGE = 2. Both paths are on the same volume.
    if exchange(-100, os.fsencode(backup), -100, os.fsencode(root), 2) != 0:
        error = ctypes.get_errno()
        backup.rename(stage)
        raise OSError(error, os.strerror(error))
    return backup


def update(root, dry_run=False, quiet=False):
    current = installed(root)
    candidate = check(current)
    if candidate is None:
        print(f'{current} is current.', flush=True)
        return
    tag, size, _ = candidate
    signal.alarm(300)
    with tempfile.TemporaryDirectory(dir=root.parent, prefix='.ssk-update-') as tmp:
        folder = Path(tmp)
        url = verify(folder, candidate)
        print(f'Signed update available: {tag}', flush=True)
        if dry_run:
            return
        if not quiet and os.getenv('DBUS_SESSION_BUS_ADDRESS') and Path('/usr/bin/notify-send').exists():
            try:
                subprocess.run(['/usr/bin/notify-send', 'Sunday Service Kart',
                                f'Installing {tag} ({size // 1048576} MB). The game will start automatically.'],
                               timeout=2, check=False)
            except (OSError, subprocess.TimeoutExpired):
                pass
        archive = download(folder, url, candidate)
        stage = folder / 'player'
        unpack(archive, stage, tag)
        backup = swap(root, stage, current)
        print(f'Installed {tag}. Previous player: {backup}', flush=True)


def deadline(*_):
    raise TimeoutError('Update timed out')


def main(args):
    root = Path(__file__).resolve().parent
    if args == ['--version']:
        print(installed(root))
        return 0
    explicit = args in (['--check-update'], ['--update-only'])
    skip = '--no-update' in args or os.getenv('SSK_AUTO_UPDATE') == '0'
    args = [arg for arg in args if arg != '--no-update']
    try:
        lock = os.open(root.parent / ('.' + root.name + '.lock'), os.O_CREAT | os.O_RDWR, 0o600)
        # A running player holds a shared lock. A second instance can still
        # launch, but may not replace an active installation beneath it.
        try:
            if explicit or not skip:
                try:
                    fcntl.flock(lock, fcntl.LOCK_EX | fcntl.LOCK_NB)
                except BlockingIOError:
                    if explicit:
                        raise RuntimeError('Game or updater already running')
                else:
                    signal.signal(signal.SIGALRM, deadline)
                    signal.alarm(5)
                    try:
                        update(root, args == ['--check-update'], explicit)
                    finally:
                        signal.alarm(0)
                        signal.signal(signal.SIGALRM, signal.SIG_DFL)
        finally:
            if not explicit:
                fcntl.flock(lock, fcntl.LOCK_SH)
                os.set_inheritable(lock, True)
    except Exception as exc:
        # An unavailable service, read-only folder or bad package must never
        # prevent offline play. Explicit maintenance commands report failure.
        print(f'Sunday Service Kart update skipped: {exc}', file=sys.stderr)
        if explicit:
            return 1
    if not explicit:
        os.chdir(root)
        os.execv(root / PLAYER, [str(root / PLAYER), *args])
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
