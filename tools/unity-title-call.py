"""Render the two opening voice tracks using the same voice bank as unity-hecklers.py.

Run with the Kokoro model directory as the sole argument. Requires kokoro-onnx
0.6.1, ONNX Runtime, NumPy and FFmpeg. No recorded dialogue or voice models ship.
"""
import subprocess
import sys
from pathlib import Path

import numpy as np
import onnxruntime as ort
from kokoro_onnx import Kokoro


RATE = 24000
OUT = Path(__file__).resolve().parents[1] / 'UnityClient/Assets/Resources/Opening'


def performances(bank):
    options = ort.SessionOptions()
    options.intra_op_num_threads = 3
    session = ort.InferenceSession(str(bank / 'kokoro-v1.0.int8.onnx'), sess_options=options,
                                   providers=['CPUExecutionProvider'])
    engine = Kokoro.from_session(session, str(bank / 'voices-v1.0.bin'))
    v = engine.voices
    host = .70 * v['am_fenrir'] + .30 * v['am_puck']
    narrator = .38 * v['am_michael'] + .36 * v['am_eric'] + .26 * v['am_fenrir']
    fan = .40 * v['af_bella'] + .60 * v['am_puck']
    # Use the verb pronunciation of "presents". Record both friends
    # independently so the big finish stays clear when folded to mono.
    takes = [
        (host, 'sˈʌndˌeɪ!!', .68),
        (host, 'sˈɜɹvɪs!!', .71),
        (host, 'kˈɑːːɹt!!!', .61),
        (narrator, 'ʃˈɪvəlɹəs pɹədˈʌkʃənz pɹɪzˈɛnts…', .83),
        (narrator, 'ə klˈʌtʃ kˈɪk ɡˈeɪm.', .86),
        (narrator, 'kˈɑːːɹt!!!', .65),
        (fan, 'kˈɑːːɹt!!!', .66),
    ]
    for voice, phrase, speed in takes:
        audio, rate = engine.create(phrase, voice, speed=speed, is_phonemes=True)
        assert rate == RATE
        yield audio


def sample(seconds):
    return round(RATE * seconds)


def hold_vowel(x, start, end, extra):
    # Extend only the open vowel. Match the wave period at every splice
    # so the release can still be punched out by the real T consonant.
    length = sample(.027)
    center = sample(end)
    left = x[center-length:center]
    candidates = np.arange(sample(start), sample(start+.023))
    costs = [np.sum((x[i-length:i] - left)**2) for i in candidates]
    point = candidates[np.argmin(costs)]
    count = round(sample(extra) / (center - point))
    cross = np.linspace(0, 1, length)
    out = x[:center].copy()
    for _ in range(count):
        out[-length:] += cross * (x[point-length:point] - out[-length:])
        out = np.r_[out, x[point:center]]
    return np.r_[out, x[center:]]


def contour(x, start, end, pitch, weight):
    x = x[sample(start):sample(end)]
    u = np.linspace(0, 1, len(x))
    speed = np.interp(u, np.linspace(0, 1, len(pitch)), pitch)
    level = np.interp(u, np.linspace(0, 1, len(weight)), weight)
    level *= np.clip(np.minimum(u * 160, (1 - u) * 43), 0, 1)
    mapped = np.cumsum(1 / speed)
    return np.interp(np.arange(mapped[-1]), mapped, x * level)


def bus(length):
    return np.zeros((sample(length), 2))


def place(track, offset, voice, level=1, pan=0):
    # Parallel soft clipping adds the PA grit without sharpening the S sounds.
    voice = voice / np.sqrt(np.mean(voice**2))
    voice = .66 * np.tanh(.34 * voice) + .080 * voice
    start = sample(offset)
    assert start + len(voice) <= len(track)
    track[start:start+len(voice)] += voice[:, None] * level * np.sqrt([1-pan, 1+pan])


def arena(track, amount, decay):
    rng = np.random.default_rng(1701)
    mono = track.mean(axis=1)
    for channel in range(2):
        # Distinct discrete bleacher reflections going into a diffuse, dark tail.
        t = np.arange(sample(decay)) / RATE
        noise = np.convolve(rng.normal(size=len(t)), np.hanning(10), 'same')
        response = noise * np.exp(-6*t/decay) * np.clip((t-.049)/.077, 0, 1)
        response *= .11 / np.linalg.norm(response)
        for delay, gain in [(.039, .145), (.079, .10), (.138, .105), (.235, .083), (.35, .052)]:
            response[sample(delay+rng.uniform(-.007, .007))] += gain
        n = 1 << (len(track) + len(response)).bit_length()
        wet = np.fft.irfft(np.fft.rfft(mono, n) * np.fft.rfft(response, n), n)
        track[:, channel] += amount * wet[:len(track)]
    track[-sample(.125):] *= np.linspace(1, 0, sample(.125))[:, None]


def master(name, mix, target):
    effects = ('highpass=f=76,equalizer=f=204:t=q:w=1.1:g=1.5,'
               'equalizer=f=2400:t=q:w=0.9:g=3.2,treble=f=7600:g=-2,'
               'acompressor=threshold=0.14:ratio=3.8:attack=4:release=76:makeup=1.6,'
               f'loudnorm=I={target}:TP=-2.1:LRA=5,aresample=32000')
    OUT.mkdir(exist_ok=True, parents=True)
    subprocess.run(['ffmpeg', '-v', 'error', '-nostdin', '-y', '-f', 'f32le',
                    '-ar', str(RATE), '-ac', '2', '-i', 'pipe:0', '-af', effects,
                    '-c:a', 'pcm_s16le', '-bitexact', str(OUT / (name+'.wav'))],
                   input=mix.astype('<f4').tobytes(), check=True)


def render(takes):
    sunday, service, kart, presents, game, low, high = takes
    credit = bus(4.50)
    place(credit, 0, contour(presents, .047, 2.02, [.93,.925,.9,.948], [1,.96,1,1.34]))
    place(credit, 2.65, contour(game, .042, 1.40, [.965,.96,.97,.916], [1.37,1,1,1.17]))
    arena(credit, .34, .56)
    master('Credit', credit, -16)

    call = bus(3.2)
    place(call, 0, contour(sunday, .065, .785, [1,1.05,1.07,1.08,1.19,1.34,1.38,1.07],
                           [1.63,1,.88,1,1.26,1.63,1.87,1.22]))
    place(call, .72, contour(service, .098, .865, [1,1.09,1.145,1.17,1.28,1.39,1.12,1],
                             [1.98,1,.84,1.13,1.38,1.74,1.82,1.87]))
    # Break into a sustained, rising call with the whole gang shouting "KART!"
    kart = hold_vowel(kart, .284, .391, .435)
    low = hold_vowel(low, .356, .443, .19)
    high = hold_vowel(high, .29, .409, .39)
    place(call, 1.46, contour(kart, .138, 1.35, [1,1.13,1.32,1.344,1.38,1.366,1.29,1.14,.95,.94],
                              [2,1.05,1,1,1,1.2,1.45,1.45,1.7]), 1.20)
    place(call, 1.478, contour(low, .176, 1.17, [.96,.906,.92,.95], [1,.98,1,1.15]), .23, -.81)
    place(call, 1.501, contour(high, .149, 1.26, [1,1.14,1.18,1.04], [1,1,1,1.18]), .23, .81)
    arena(call, .84, 1.32)
    master('Call', call, -13.8)


if __name__ == '__main__':
    render(performances(Path(sys.argv[1])))
