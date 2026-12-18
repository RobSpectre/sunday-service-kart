"""Smoke-test the complete offline import on temporary copies of shipped speech."""
import csv
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import wave

ROOT = Path(__file__).resolve().parents[1]
RESOURCES = Path('UnityClient/Assets/Resources')


def test(root):
    def run(*args, error=None):
        result = subprocess.run([sys.executable, root / 'tools/import-voiceovers.py', takes, *args],
                                capture_output=True, text=True)
        if error:
            assert result.returncode and error in result.stderr, result
        else:
            assert not result.returncode, result

    takes = root / 'takes'
    takes.mkdir()
    for path in ('tools/import-voiceovers.py', 'docs/voiceovers.csv'):
        (root / path).parent.mkdir()
        shutil.copyfile(ROOT / path, root / path)
    with (root / 'docs/voiceovers.csv').open(encoding='utf-8') as f:
        rows = list(csv.DictReader(f))
    assert len({r['stem'] for r in rows}) == len(rows) == 33
    assert len({r['resource'] for r in rows}) == len({r['cue'] for r in rows}) == 25
    for row in rows:
        resource = Path(row['resource'])
        if resource.parts[0] == 'Ported':
            browser = resource.relative_to('Ported')
            (root / browser).parent.mkdir(exist_ok=True)
            shutil.copyfile(ROOT / browser, root / browser)
            shutil.copyfile(ROOT / browser, takes / (row['stem'] + '.mp3'))
        elif resource.suffix == '.mp3':
            shutil.copyfile(ROOT / RESOURCES / resource, takes / (row['stem'] + '.mp3'))
        else:
            with wave.open(str(ROOT / RESOURCES / resource)) as src:
                rate = src.getframerate()
                src.setpos(rate * int(row['start_ms']) // 1000)
                with wave.open(str(takes / (row['stem'] + '.wav')), 'wb') as dst:
                    dst.setparams(src.getparams())
                    dst.writeframes(src.readframes(rate * int(row['max_ms']) // 1000))

    run('--only', 'announcer', '--only', 'call')
    (takes / 'call-sunday.wav').rename(takes / 'backup.wav')
    run('--apply', '--only', 'announcer', '--only', 'call', error='found 0')
    shutil.copyfile(takes / 'announcer.mp3', takes / 'call-sunday.mp3')
    run('--only', 'call', error='exceeds 720 ms')
    (takes / 'backup.wav').rename(takes / 'call-sunday.wav')
    run('--only', 'call', error='found 2')
    (takes / 'call-sunday.mp3').unlink()
    assert not (root / RESOURCES).exists()
    assert (root / 'announcer.mp3').read_bytes() == (ROOT / 'announcer.mp3').read_bytes()
    run('--apply')
    for row in rows:
        resource = Path(row['resource'])
        output = root / RESOURCES / resource
        assert output.stat().st_size > 0
        if resource.parts[0] == 'Ported':
            assert output.read_bytes() == (root / resource.relative_to('Ported')).read_bytes()
    for cue, ms in [('Credit', 4500), ('Call', 3200)]:
        with wave.open(str(root / RESOURCES / f'Opening/{cue}.wav')) as f:
            assert (f.getnchannels(), f.getframerate(), f.getnframes()) == (2, 32000, 32 * ms)
    shutil.copyfile(takes / 'booze.mp3', takes / 'juice.mp3')
    run('--only', 'juice', error='Duplicate Carry clips')
    print('All 25 cues, ten browser mirrors, opening timing and rejection tests passed.')


if __name__ == '__main__':
    with tempfile.TemporaryDirectory() as tmp:
        test(Path(tmp))
