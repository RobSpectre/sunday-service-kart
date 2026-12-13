"""Render the New York cup's original chip arrangements with NumPy, SciPy and FFmpeg.

Music adapted from MVP by Adventure Capitalists (https://adcap.biz/).
CC BY 3.0 US, https://creativecommons.org/licenses/by/3.0/us/
The transcription, instrumentation, tempo changes, variations and loop edits
are specific to Sunday Service Kart. Synthesis uses only this score.
"""

import math
import subprocess
import sys
from functools import lru_cache
from pathlib import Path

import numpy as np
from scipy.signal import butter, sosfilt

RATE = 44100
TAU = 2 * math.pi
SCALE = (0, 2, 4, 5, 7, 9, 11)
DEST = Path(__file__).resolve().parents[1] / "soundtrack"


def degree(n):
    octave, index = divmod(n - 1, 7)
    return 12 * octave + SCALE[index]


# One bar per token. Two chord roots per bar. Lead notes are major-scale
# degrees in eighths, 8 = upper tonic, a = upper third, 0 = leading tone,
# '.' = rest and '-' ties to the preceding note. The letters naming each
# phrase in the form also control the instrumentation and drum fills.
SONGS = {
    # The two-bar E, suspended B, A, B figure under the rising vocal pickup.
    "3": (
        "I'm Not Sick",
        64,
        130,
        "ABCDC",
        {
            "A": (
                "11 11 55 55 44 44 55 55",
                "15-15-85 15-1.685 25-25-85 25-2.875 "
                "41-41-86 41-4.685 57-57-97 57-5.735",
            ),
            "B": (
                "11 11 55 55 44 44 55 55",
                "...9a-8- 8-86-5-5 5-85--.3 8-88-876 "
                "8888-89- 86-58-65 5-55-679 87-5.753",
            ),
            "C": (
                "11 55 44 44 11 55 44 55",
                "ba9876-8 8787-88- 8765--.5 8----.58 "
                "88-978-5 7-755679 a-98-865 79-75-32",
            ),
            "D": (
                "11 11 55 55 44 44 55 55",
                "3--.58-3 6-53--12 5-.25-75 9---87-5 "
                "6-1.6-85 41-61-85 59-7.57- 97987532",
            ),
        },
    ),
    # The opening B–F#–G#m hook and the answering E–C#m–F# cadence.
    "9": (
        "Heartbleed",
        59,
        144,
        "ABCBA",
        {
            "A": (
                "15 66 42 55 15 65 45 11",
                "8aa-a998 98-78--- 68-88caa a999---- "
                "aa-a999a bb-aa8-8 ab-a98-9 8---.568",
            ),
            "B": (
                "11 55 66 44 11 55 66 44",
                "58-88-75 59-99-98 89-a-988 68-86-5. "
                "5-88-5-7 59-99-98 89-a-985 68-68-95",
            ),
            "C": (
                "44 55 15 66 44 55 15 65",
                "8-8aa-8a c--bac-9 8-a-c-a9 86-58-65 "
                "8-8aa-8a c--bac-9 8-a-cbab a986-589",
            ),
        },
    ),
    # Skip the dialogue. Use the singing over D / G / D / A and the bridge.
    "10": (
        "No Spoilers Allowed",
        62,
        136,
        "ABACB",
        {
            "A": (
                "11 44 11 55 11 44 15 11",
                "8-88-888 8-65-43- 12-45433 3-23435- "
                "88-888-9 a-b8-654 33-21-52 1---.355",
            ),
            "B": (
                "66 44 55 11 66 44 55 11",
                "6-86-6.3 4-65-43. 55-57-95 8---6535 "
                "6-86-6.3 4-65-438 9757-952 3-5-8-53",
            ),
            "C": (
                "11 55 11 55 11 44 15 11",
                "3.5.8-85 7565-32. 3.5.8-85 79-875-2 "
                "35-38-98 64-86-43 55-977-5 8-5-3-53",
            ),
        },
    ),
    # WFH's ascending guitar changes and long A landing on the refrain.
    "11": (
        "WFH",
        57,
        174,
        "ABCBAC",
        {
            "A": (
                "11 33 44 55 11 33 44 55",
                "...67888 7-.7-876 6778-888 ba-a9988 "
                "8.aa-a8. 9-9-98-7 68-89-86 a-7-7875",
            ),
            "B": (
                "33 44 55 11 33 44 55 55",
                "aa-7ac-a 9-8-8653 5-55-567 8--8.8aa "
                "a-998-88 8-89ba99 77-7.779 88-9-5-7",
            ),
            "C": (
                "11 22 44 55 11 22 44 55",
                "aa788--- 8----.57 89-ba-98 7--5.788 "
                "aa788--- 8---.597 68-b-a98 79-78-75",
            ),
        },
    ),
    # The opening clipped guitar line with its descending A–G# bass motion.
    "ny-finish": (
        "Someone on the Internet (Is Wrong)",
        57,
        180,
        "ABA",
        {
            "A": (
                "11 77 33 44 11 77 33 44",
                "1-3c.55c 0-29.55c 3-58.55c 4-8c-6c8 "
                "1-3c.55c 0-29.55c 3-58.588 4-8c-6c8",
            ),
            "B": (
                "11 66 55 55 66 44 65 11",
                "67886887 5788-88. ab8aa-aa a-a7788. "
                "88-86-87 85-67988 98-9b-98 8--.358a",
            ),
        },
    ),
}


@lru_cache(maxsize=512)
def tone(kind, note, samples):
    t = np.arange(samples) / RATE
    f = 440 * 2 ** ((note - 69) / 12)
    # Fast scoop, then light vibrato on sustained lead notes.
    phase = TAU * f * t
    if kind in ("pulse", "reed", "bell"):
        phase += (
            TAU
            * f
            * (
                0.00058 * np.exp(-t / 0.013)
                + 0.00011 * np.sin(TAU * 5.7 * t) * np.minimum(t / 0.23, 1)
            )
        )
    sin = np.sin
    if kind == "bass":
        x = sin(phase) + 0.43 * sin(2 * phase) + 0.18 * sin(3 * phase)
        env = 0.65 + 0.35 * np.exp(-12 * t)
    elif kind == "pluck":
        x = sin(phase + 1.45 * np.exp(-18 * t) * sin(phase * 2)) + 0.17 * sin(
            2.01 * phase
        )
        env = np.exp(-9 * t)
    elif kind == "bell":
        x = sin(phase + 0.82 * np.exp(-7 * t) * sin(2.998 * phase)) + 0.14 * sin(
            2 * phase
        )
        env = 0.44 + 0.56 * np.exp(-5 * t)
    elif kind == "pad":
        x = (
            0.55 * sin(phase * 1.003)
            + 0.55 * sin(phase * 0.997)
            + 0.14 * sin(3 * phase)
        )
        env = 0.7 + 0.3 * np.exp(-7 * t)
    else:
        # Band-limited pulse with two duty cycles, softened toward the top.
        width = 0.32 if kind == "reed" else 0.5
        x = sum(
            sin(math.pi * h * width)
            * sin(h * phase)
            * math.exp(-((h * f / 4600) ** 2))
            / h
            for h in range(1, 12)
        )
        env = 0.71 + 0.29 * np.exp(-10 * t)
    attack = 0.022 if kind == "pad" else 0.004
    release = min(0.04, samples / RATE * 0.25)
    return (
        x * env * np.minimum(1, t / attack) * np.minimum(1, (t[-1] - t) / release)
    ).astype("f")


def kit():
    t = np.arange(round(RATE * 0.46)) / RATE
    rng = np.random.default_rng(277)
    noise = rng.standard_normal(len(t))

    def high(hz):
        return sosfilt(butter(2, hz, "highpass", fs=RATE, output="sos"), noise)

    kick = np.sin(TAU * (54 * t + 2.65 * (1 - np.exp(-69 * t)))) * np.exp(-17 * t)
    snare = 0.72 * np.sin(TAU * (166 * t + 0.38 * (1 - np.exp(-41 * t)))) * np.exp(
        -26 * t
    ) + 0.45 * high(1200) * np.exp(-21 * t)
    hat = high(6100)
    return [
        x * np.minimum(1, t / 0.001) * np.minimum(1, (t[-1] - t) / 0.02)
        for x in (
            kick,
            snare,
            hat * np.exp(-83 * t),
            hat * np.exp(-18 * t),
            high(3300) * np.exp(-9 * t),
        )
    ]


def render(track):
    title, key, bpm, form, parts = SONGS[track]
    tick = RATE * 15 / bpm
    size = round(16 * tick * 8 * len(form))
    mix = np.zeros((size, 2), "f")
    melody = np.zeros_like(mix)
    leads = {
        "3": "reed",
        "9": "bell",
        "10": "pulse",
        "11": "reed",
        "ny-finish": "pluck",
    }
    bassline = {
        "3": (0, 2, 3, 6),
        "9": (0, 3, 6),
        "10": (0, 2, 5, 6),
        "11": (0, 2, 4, 6),
        "ny-finish": (0, 3, 5, 6),
    }
    drums = kit()

    def add(bus, step, signal, level, pan=0):
        pos = round(step * tick) % size
        stop = min(size - pos, len(signal))
        for channel, weight in enumerate((1 - pan, 1 + pan)):
            audio = signal * (level * math.sqrt(weight))
            bus[pos : pos + stop, channel] += audio[:stop]
            if stop < len(signal):
                bus[: len(signal) - stop, channel] += audio[stop:]

    def play(step, length, kind, pitch, level, pan=0, bus=mix):
        add(bus, step, tone(kind, pitch, round(length * tick)), level, pan)

    for section, part in enumerate(form):
        harmony, pattern = [s.split() for s in parts[part]]
        assert len(pattern) == len(harmony) == 8
        final = section == len(form) - 1
        voice = leads[track]
        if section % 2:
            voice = "pulse" if voice != "pulse" else "bell"
        if section == 2 and not final:
            voice = "bell" if voice != "bell" else "reed"
        for bar, (changes, phrase) in enumerate(zip(harmony, pattern)):
            assert len(phrase) == 8, (track, phrase)
            t = (8 * section + bar) * 16
            breakbeat = section == len(form) - 2 and bar < 2 and len(form) > 3
            if track == "ny-finish" and part == "A" and bar in (0, 4):
                # A chip-brass salute above the clipped guitar figure.
                for at, length, high, low in (
                    (0, 2.6, 8, 5),
                    (3, 2.6, 10, 8),
                    (6, 5.2, 12, 10),
                    (12, 1.7, 10, 8),
                    (14, 1.7, 12, 10),
                    (16, 6.5, 14, 12),
                ):
                    play(
                        t + at, length, "reed", key + degree(high), 0.138, 0.27, melody
                    )
                    play(
                        t + at, length, "pulse", key + degree(low), 0.077, -0.26, melody
                    )
                add(mix, t + 6, drums[4], 0.07, -0.32)
            for j, text in enumerate(phrase):
                if text in "-.":
                    continue
                n = int(text, 16)
                k = j + 1
                while k < 8 and phrase[k] == "-":
                    k += 1
                length = 2 * (k - j) - (0.31 if k - j == 1 else 0.14)
                lead = key + degree(n)
                amp = 0.173 if j % 2 == 0 else 0.15
                if voice == "pluck":
                    amp *= 1.24
                play(t + 2 * j, length, voice, lead, amp, -0.06, melody)
                if final or (bar > 3 and k - j > 1):
                    play(
                        t + 2 * j + 0.06, length, "bell", lead - 12, 0.077, 0.23, melody
                    )
                if j % 4 == 0 and part == "C":
                    play(t + 2 * j, length, "pulse", key + degree(n - 2), 0.041, 0.37)
            for half, symbol in enumerate(changes):
                root = int(symbol)
                start = t + half * 8
                chord = [key + degree(root + j) for j in [0, 2, 4, 7]]
                # Keep the bass in a useful two-octave register.
                bottom = 35 + (chord[0] - 35) % 12
                if track == "ny-finish" and root in (7, 3):
                    # E/G# and A/C# in the opening riff.
                    chord = [key + degree(root - 2 + j) for j in [0, 2, 4, 7]]
                for pos in bassline[track]:
                    if breakbeat and pos not in (0, 6):
                        continue
                    leap = 12 if pos == 6 and bar % 2 else 7 if pos == 3 else 0
                    play(
                        start + pos,
                        1.82 if pos % 2 == 0 else 0.86,
                        "bass",
                        bottom + leap,
                        0.163 if pos == 0 else 0.122,
                    )
                if section or track in ("3", "9"):
                    for j, pitch in enumerate(chord[:3]):
                        play(
                            start, 7.92, "pad", pitch - 12, 0.04, (-0.65, 0.65, 0.23)[j]
                        )
                if not breakbeat:
                    offbeat = 2 if track in ("9", "10", "ny-finish") else 3
                    for pos in (offbeat, 6):
                        for j, pitch in enumerate(chord[:3]):
                            play(
                                start + pos,
                                1.51,
                                "pulse",
                                pitch - 12,
                                0.037,
                                (-0.64, 0.62, 0.41)[j],
                            )
                run = (
                    [0, 1, 2, 3, 2, 1, 3, 1] if half == 0 else [3, 2, 1, 2, 0, 1, 2, 1]
                )
                for pos, index in enumerate(run):
                    if pos % 2 == 0 and not (breakbeat or (bar == 7 and final)):
                        continue
                    play(
                        start + pos,
                        0.98,
                        "pluck",
                        chord[index],
                        0.081 if breakbeat else 0.045,
                        0.62 if pos % 4 < 2 else -0.62,
                    )
            if not bar:
                add(mix, t, drums[4], 0.071, 0.33)
            kicks = {
                "3": (0, 3, 6, 8, 11),
                "9": (0, 4, 8, 12),
                "10": (0, 2, 7, 8, 10),
                "11": (0, 3, 8, 10),
                "ny-finish": (0, 6, 8, 11),
            }
            for j in kicks[track]:
                if not breakbeat or j in (0, 8):
                    add(mix, t + j, drums[0], 0.35)
            for j in (4, 12):
                if not breakbeat or j == 12:
                    add(mix, t + j, drums[1], 0.21, -0.11)
            for j in range(0, 16, 2):
                opened = j == 14 and bar % 2
                if not breakbeat or j % 4:
                    add(
                        mix,
                        t + j,
                        drums[3 if opened else 2],
                        0.058 if j % 4 else 0.04,
                        0.35,
                    )
            if bar == 7:
                for j in (10, 11, 13, 14, 15):
                    add(mix, t + j, drums[1], 0.067 + (j - 10) * 0.019, (j - 12) * 0.12)

    # Circular delay sends and wrapped note tails let the last bar lead
    # straight through the loop point without a fade to silence.
    mix += melody
    mix[:, 0] += np.roll(melody[:, 1], round(3 * tick)) * 0.19
    mix[:, 1] += np.roll(melody[:, 0], round(5 * tick)) * 0.145
    mix = 0.77 * np.tanh(1.85 * mix)
    print(track, title, bpm, round(len(mix) / RATE, 3), "s", flush=True)
    tone.cache_clear()
    return mix


def export(track):
    import json

    mix = render(track)
    read = [
        "ffmpeg",
        "-nostdin",
        "-hide_banner",
        "-f",
        "f32le",
        "-ar",
        str(RATE),
        "-ac",
        "2",
        "-i",
        "-",
    ]
    stat = subprocess.run(
        read
        + [
            "-af",
            "loudnorm=I=-16.5:TP=-2.5:LRA=6:print_format=json",
            "-f",
            "null",
            "-",
        ],
        input=mix.tobytes(),
        stderr=subprocess.PIPE,
        check=True,
    ).stderr.decode()
    result = json.loads(stat[stat.rfind("{") : stat.rfind("}") + 1])
    gain = min(-16.1 - float(result["input_i"]), -2.55 - float(result["input_tp"]))
    DEST.mkdir(exist_ok=True)
    subprocess.run(
        read
        + [
            "-loglevel",
            "error",
            "-af",
            f"volume={gain}dB",
            "-c:a",
            "libmp3lame",
            "-b:a",
            "128k",
            "-metadata",
            "title=" + SONGS[track][0] + " (Kart mix)",
            "-metadata",
            "artist=Adventure Capitalists",
            "-metadata",
            "comment=Instrumental chip arrangement, https://adcap.biz/ CC BY 3.0 US",
            "-y",
            str(DEST / (track + ".mp3")),
        ],
        input=mix.tobytes(),
        check=True,
    )


if __name__ == "__main__":
    for song in sys.argv[1:] or SONGS:
        export(song)
