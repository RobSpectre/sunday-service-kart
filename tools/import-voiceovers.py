"""Validate and import locally exported speech stems. See docs/voiceovers.md."""
import argparse
import array
import csv
import os
from pathlib import Path
import subprocess
import sys
import tempfile

ROOT = Path(__file__).resolve().parents[1]
RESOURCES = ROOT / 'UnityClient/Assets/Resources'


def inventory():
    cues = {}
    with (ROOT / 'docs/voiceovers.csv').open(encoding='utf-8', newline='') as f:
        for row in csv.DictReader(f):
            cues.setdefault(row['cue'], []).append(row)
    return cues


def ffmpeg(*args, pcm=None):
    result = subprocess.run(['ffmpeg', '-nostdin', '-v', 'error', '-xerror', *args],
                            input=pcm, capture_output=True)
    if result.returncode:
        raise ValueError(result.stderr.decode(errors='replace').strip() or 'FFmpeg failed')
    return result.stdout


def decode(path, rate, max_ms):
    # Decode one extra second so an oversized file is rejected without reading it all.
    pcm = ffmpeg('-protocol_whitelist', 'file,pipe', '-i', path, '-map', '0:a:0',
                 '-t', str(max_ms / 1000 + 1), '-ac', '1', '-ar', str(rate),
                 '-f', 's16le', 'pipe:1')
    samples = array.array('h', pcm)
    if sys.byteorder != 'little':
        samples.byteswap()
    if len(samples) > max_ms * rate // 1000:
        raise ValueError(f'{path.name} exceeds {max_ms} ms')
    if len(samples) < rate // 10 or max(samples) - min(samples) < 300:
        raise ValueError(f'{path.name} is too short, silent or too quiet')
    return pcm


def render(folder, rows, output):
    name = rows[0]['cue']
    opening = rows[0]['resource'].startswith('Opening/')
    rate = 48000 if name == 'announcer' else 32000
    stride = 2 * rate // 1000  # bytes per millisecond of mono PCM16
    mix = bytearray()
    for row in rows:
        stem = row['stem']
        files = [p for p in folder.iterdir() if p.is_file() and p.stem == stem
                 and p.suffix.lower() in ('.wav', '.flac', '.mp3')]
        if len(files) != 1:
            raise ValueError(f'Expected a single WAV, FLAC or MP3 for {stem}, found {len(files)}')
        limit = int(row['max_ms'])
        start = int(row['start_ms']) * stride
        if start < len(mix):
            raise ValueError(f'Overlapping takes in {name}')
        mix.extend(bytes(start - len(mix)))
        mix.extend(decode(files[0], rate, limit))
    # Preserve the full opening timeline even when the last syllable ends early.
    if opening or name == 'announcer':
        mix.extend(bytes(start + limit * stride - len(mix)))
    target = {'call': -13.8, 'credit': -16}.get(name, -15)
    codec = ['-c:a', 'pcm_s16le']
    if output.suffix == '.mp3':
        bitrate = '128k' if name == 'announcer' else '80k' if name.startswith('heckler-') else '64k'
        codec = ['-c:a', 'libmp3lame', '-b:a', bitrate]
    ffmpeg('-f', 's16le', '-ar', str(rate), '-ac', '1', '-i', 'pipe:0',
           '-af', f'loudnorm=I={target}:TP=-2.5:LRA=6,aresample={rate}',
           '-ac', '2' if opening else '1', *codec, '-map_metadata', '-1',
           '-bitexact', output, pcm=mix)
    duration = (len(mix) + stride - 1) // stride
    encoded = decode(output, rate, duration)
    if abs(len(encoded) - len(mix)) > stride:
        raise ValueError(f'Unexpected duration after encoding {output.name}')
    print(f'{name:14} {duration:4} ms  {rows[0]["resource"]}')


def install(staged):
    for destination, source in staged.items():
        destination.parent.mkdir(parents=True, exist_ok=True)
        with tempfile.NamedTemporaryFile(dir=destination.parent, delete=False) as f:
            temp = Path(f.name)
        try:
            temp.write_bytes(source.read_bytes())
            temp.chmod(0o644)
            os.replace(temp, destination)
        finally:
            temp.unlink(missing_ok=True)


def main():
    cues = inventory()
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path, help='Directory of speech takes named per docs/voiceovers.csv')
    parser.add_argument('--only', action='append', choices=cues, help='Select a complete cue (repeatable)')
    parser.add_argument('--apply', action='store_true', help='Replace assets after validation')
    args = parser.parse_args()
    staged = {}
    with tempfile.TemporaryDirectory() as tmp:
        for name, rows in cues.items():
            if args.only and name not in args.only:
                continue
            resource = Path(rows[0]['resource'])
            output = Path(tmp) / (name + resource.suffix)
            render(args.folder.resolve(), rows, output)
            staged[RESOURCES / resource] = output
            if resource.parts[0] == 'Ported':
                staged[ROOT / resource.relative_to('Ported')] = output
        # Keep browser captions paired with distinct audio even for partial imports.
        seen = {}
        for rows in cues.values():
            resource = rows[0]['resource']
            if resource.startswith('Ported/temperance/'):
                path = ROOT / Path(resource).relative_to('Ported')
                audio = staged.get(path, path).read_bytes()
                if audio in seen:
                    raise ValueError(f'Duplicate Carry clips: {seen[audio]} and {path.name}')
                seen[audio] = path.name
        if args.apply:
            install(staged)
            print(f'Installed {len(staged)} files.')
        else:
            print(f'Validated {len(staged)} files. Dry run only. Use --apply to install.')


if __name__ == '__main__':
    try:
        main()
    except (ValueError, OSError) as error:
        sys.exit(str(error))
