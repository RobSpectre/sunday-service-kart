"""Render the four Air Capitol instrumental arrangements. See UnityClient/ENCORES.txt.

The oscillators and kit are shared with the New York score in adcap.py.
Each score combines transcribed hook and chord changes, answers in the
course's own voice and a looping final turnaround.
"""
from functools import lru_cache
from pathlib import Path
import math
import subprocess
import sys

import numpy as np

from adcap import RATE, TAU, degree, kit, tone


OUT = Path(__file__).resolve().parents[1] / "UnityClient/Assets/Resources/Encores"
# Each token is one bar. Two chord roots and eight melody steps per bar.
# 1 is the tonic, 8 is the upper tonic, 9/a/b are higher degrees.
# A hyphen sustains a note. A period leaves the step empty.
SCORES = {
    # D, leaning into the high guitar run and the two-bar call-and-response.
    "2": (62, 158, "ABCBDA", {
        "A": ("11 11 11 44 11 11 65 11",
              "...18-88 8-9a-981 1--.1-33 66-6532. "
              "15-35858 a-98-532 356-5242 1---.553"),
        "B": ("11 11 65 11 44 44 11 33",
              "..123455 55-655.2 3-33-21. 1---.566 "
              "6-4.1-18 8-8-6532 11-1.112 3---.523"),
        "C": ("11 44 55 11 44 55 11 55",
              "55-8--99 9-8--.25 5533-5.6 5---..45 "
              "88-99-88 86--..45 55-5-5-5 54353.45"),
        "D": ("66 66 33 33 66 66 45 11",
              "5566-8-a 98.6-8.6 3-57-975 3-35-6-5 "
              "6-8a-989 8-6-.653 4-655232 1---.355"),
    }),
    # G. In the refrain the upper D floats over the move from C to G.
    "6": (55, 139, "ABCBDA", {
        "A": ("44 11 44 66 44 55 11 11",
              "48-88-ca 9---.575 48-88-9- a---.a98 "
              "4868-6b- 9--8975- 8--5-358 8---.257"),
        "B": ("66 44 11 33 44 11 55 55",
              "3-34-5-8 8---.683 55554-35 3-2-.277 "
              "88-8-885 59-58-7. 7---.665 5--.2345"),
        "C": ("44 11 44 66 44 13 44 55",
              ".8-5c--- c--bcc-- a-987-5. ..36-658 "
              "8-88-8.7 7-aa-a-a a-ab--.7 5---.578"),
        "D": ("44 11 44 66 44 55 11 11",
              "c--b86-8 7-89-5.8 6--8b-a8 6---.368 "
              "bb-a-8-6 57-9-7.5 3-5-8985 3---.567"),
    }),
    # C. The repeated E-F-E-G pickup answers the quieter verse.
    "7": (60, 136, "ABCDBA", {
        "A": ("11 11 44 44 11 11 44 44",
              "....aaba c---.ba8 8----.46 8-6-.531 "
              "....aaba c---bba8 8--.68-b a-865-43"),
        "B": ("11 11 44 44 11 11 44 44",
              "..155558 8-8855-5 3-4--.46 8---.355 "
              "5-555568 8-8855-6 8---...4 68-6-543"),
        "C": ("66 55 44 44 44 44 11 11",
              "3322333- 2--..123 44-43-1- 1---.346 "
              "8---.831 444-32-2 1--.aaba c---.ba8"),
        "D": ("44 44 11 11 44 44 55 55",
              "8----6-7 88-66-5. 5666-55- 3--.58-8 "
              "44435634 1----.15 5555-522 2---.217"),
    }),
    # C. Driving eighths and the C-B-A descent in the second half.
    "8": (60, 151, "ABCDCB", {
        "A": ("11 11 44 44 11 11 44 55",
              "1.1585.1 5-555-3. 64-4..18 8-8-.555 "
              "1.1585.1 55-56865 6-86-541 5--.2579"),
        "B": ("55 13 44 11 44 55 11 11",
              "55777-78 8--.8775 85-4.331 1555-.55 "
              "4--6-5.4 2--.57-5 123-9988 8-77.358"),
        "C": ("44 55 15 44 15 66 44 55",
              "88-99886 55-2...5 .8888876 6-5-4..1 "
              "14555121 1--.8-88 11112113 227-8--5"),
        "D": ("55 15 66 65 44 15 66 45",
              "1-632225 8--87-77 76-2..33 2333-333 "
              "4-1.8-88 7-555555 6-33-222 433-2115"),
    }),
}

# First voice, contrasting voice, bass attacks, drum pattern and swing.
BANDS = {
    "2": ("reed", "twang", (0, 2, 4, 6), (0, 3, 8, 10), .19),
    "6": ("bell", "reed", (0, 3, 6), (0, 6, 8, 11), .09),
    "7": ("glass", "pulse", (0, 5, 6), (0, 4, 8, 12), .0),
    "8": ("pulse", "reed", (0, 2, 4, 6), (0, 2, 6, 8, 11), .0),
}


@lru_cache(maxsize=256)
def instrument(name, midi, samples):
    if name not in ("twang", "glass"):
        return tone(name, midi, samples)
    t = np.arange(samples) / RATE
    phase = TAU * t * 440 * 2 ** ((midi - 69) / 12)
    if name == "twang":
        sound = np.sin(phase + 1.65 * np.exp(-12 * t) * np.sin(2.01 * phase))
        sound += .18 * np.sin(2 * phase) + .14 * np.sin(3 * phase)
        shape = .50 + .5 * np.exp(-10 * t)
    else:
        sound = np.sin(phase * .998) * .56 + np.sin(phase * 1.002) * .56
        sound += .22 * np.sin(3.005 * phase) + .24 * np.sin(4 * phase) * np.exp(-7 * t)
        shape = .62 + .38 * np.exp(-4 * t)
    envelope = np.minimum(1, t * 250) * np.minimum(1, (t[-1] - t) * 30)
    return (envelope * shape * sound).astype('f')


def render(course):
    key, bpm, sequence, parts = SCORES[course]
    lead, alternate, bass, kicks, swing = BANDS[course]
    tick = RATE * 15 / bpm
    size = round(len(sequence) * 8 * 16 * tick)
    mix = np.zeros((size, 2), dtype='f')
    hook = np.zeros_like(mix)
    drums = kit()

    def layer(bus, position, sound, volume, pan=0):
        # Wrap cymbal decays, delays and sustains through the loop boundary.
        offset = round(tick * (position + (swing if int(position) % 4 == 2 else 0))) % size
        count = min(size - offset, len(sound))
        for ch, weight in enumerate((1 - pan, 1 + pan)):
            wave = sound * (volume * math.sqrt(weight))
            bus[offset:offset + count, ch] += wave[:count]
            if count < len(wave):
                bus[:len(wave) - count, ch] += wave[count:]

    def play(start, duration, voice, note, volume, pan=0, bus=mix):
        layer(bus, start, instrument(voice, note, round(duration * tick)), volume, pan)

    for section, part in enumerate(sequence):
        harmony, melody = (line.split() for line in parts[part])
        assert len(harmony) == len(melody) == 8
        voice = [lead, alternate, lead, "glass", alternate, lead][section]
        for bar, (chords, phrase) in enumerate(zip(harmony, melody)):
            assert len(phrase) == 8 and len(chords) == 2
            t = (section * 8 + bar) * 16
            quiet = (section == 3 and bar < 4) or (course == "7" and section == 0 and bar < 2)
            big = section in (2, 5)
            for j, symbol in enumerate(phrase):
                if symbol in ".-":
                    continue
                note = int(symbol, 16)
                count = 1
                while j + count < 8 and phrase[j + count] == "-":
                    count += 1
                pitch = key + degree(note)
                span = 2 * count - (.34 if count == 1 else .16)
                at = t + 2 * j
                vol = .179 if j % 2 == 0 else .156
                play(at, span, voice, pitch, vol, -.05, hook)
                if big or (count > 1 and bar > 3):
                    play(at + .065, span, "bell", pitch - 12, .073, .22, hook)
                if section == 5 and (count > 1 or not j % 4):
                    play(at + .035, span, "reed", key + degree(note - 2), .048, .42)
                if course == "7" and (bar % 2 == 1 and count > 1):
                    play(at + 3, 1.87, "bell", pitch + 12, .041, -.45)
            for half, root in enumerate(map(int, chords)):
                stamp = t + half * 8
                triad = [key + degree(root + interval) for interval in (0, 2, 4, 7)]
                bottom = 35 + (triad[0] - 35) % 12
                for j in ((0,) if quiet else bass):
                    note = bottom
                    if j == 6 and bar % 2:
                        note += 12
                    elif (j == 4 and course == "2") or (j == 3 and course == "6"):
                        note += 7
                    play(stamp + j, 5.83 if quiet else 1.8, "bass", note, .167 if not j else .126)
                for j, pitch in enumerate(triad[:3]):
                    pan = (-.58, .52, .12)[j]
                    play(stamp, 7.95, "pad", pitch - 12, .060 if quiet else .038, pan)
                    if not quiet:
                        for v in (2, 6):
                            play(stamp + v + .055 * j, 1.45, "pulse", pitch - 12, .034, pan)
                # Fingerpicked replies on the backbeat, changing to a rapid
                # arpeggio during the drum dropout and the closing build.
                pattern = (0, 2, 1, 3, 2, 1, 0, 2) if not half else (3, 2, 1, 2, 0, 1, 2, 3)
                for j, index in enumerate(pattern):
                    if j % 2 == 0 and not (quiet or big and bar == 7):
                        continue
                    voice2 = "twang" if course == "2" else "pluck"
                    play(stamp + j, 1.03, voice2, triad[index], .075 if quiet else .047, (-1)**half * .61)

            if bar == 0 and not quiet:
                layer(mix, t, drums[4], .068, -.3)
            for j in ((0, 8) if quiet else kicks):
                layer(mix, t + j, drums[0], .35)
            for j in ((8,) if quiet else (4, 12)):
                layer(mix, t + j, drums[1], .13 if quiet else .21, -.12)
            for j in range(2 if quiet else 0, 16, 4 if quiet else 2):
                opened = j == 14 and bar % 2
                layer(mix, t + j, drums[3 if opened else 2], .052 if j % 4 else .04, .38)
            if bar == 7 or (bar == 3 and section == 3):
                for j in (10, 11, 13, 14, 15):
                    layer(mix, t + j, drums[1], .073 + .018 * (j - 10), .13 * (j - 12))

    mix += hook
    mix[:, 0] += np.roll(hook[:, 1], round(tick * 3)) * .19
    mix[:, 1] += np.roll(hook[:, 0], round(tick * 5)) * .14
    instrument.cache_clear()
    tone.cache_clear()
    return .77 * np.tanh(mix * 1.83)


def export(course):
    mix = render(course)
    # Use one constant gain for the entire loop so a drum break stays quiet.
    gain = min(.77 / abs(mix).max(), .1275 / np.sqrt(np.mean(mix ** 2)))
    OUT.mkdir(parents=True, exist_ok=True)
    subprocess.run([
        "ffmpeg", "-nostdin", "-loglevel", "error", "-y", "-f", "f32le", "-ar", str(RATE),
        "-ac", "2", "-i", "pipe:0", "-c:a", "libmp3lame", "-b:a", "160k", "-map_metadata", "-1",
        "-metadata", "artist=Aaron Traffas Band", "-metadata", "title=Air Capitol Encore",
        str(OUT / f"{course}.mp3"),
    ], input=(gain * mix).astype('<f4').tobytes(), check=True)
    print(course, round(len(mix) / RATE, 3), "seconds", flush=True)


if __name__ == "__main__":
    for course in sys.argv[1:] or SCORES:
        export(course)
