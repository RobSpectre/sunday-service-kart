"""Regenerate the Boeing picket chant with the voice bank used by unity-hecklers.py.

Run with the Kokoro model directory as the only argument. Needs NumPy,
onnxruntime, kokoro-onnx and FFmpeg. No voice models ship with the game.
"""
from pathlib import Path
import subprocess
import sys

import numpy as np
import onnxruntime as ort
from kokoro_onnx import Kokoro


bank = Path(sys.argv[1])
sharon = '--sharon' in sys.argv[2:]
target = Path(__file__).resolve().parents[1] / 'UnityClient/Assets/Resources/Plant/Scab.wav'
if sharon:
    target = target.with_name('Water.wav')
opt = ort.SessionOptions()
opt.intra_op_num_threads = 3
session = ort.InferenceSession(str(bank / 'kokoro-v1.0.int8.onnx'), sess_options=opt,
                               providers=['CPUExecutionProvider'])
synth = Kokoro.from_session(session, str(bank / 'voices-v1.0.bin'))

# Two callers in front, and a looser group joining from the back row.
# Each singer gets a new performance and slightly different timing on beat two.
rows = [
    # Voice         Gain   Rate  Pitch  Onset offsets in ms
    ('am_michael', 1.00,  1.00, 1.18,   0,   8),
    ('af_heart',   0.88,  1.04, 1.09,  10,   1),
    ('am_eric',    0.62,  0.96, 1.09,  17,  23),
    ('am_fenrir',  0.60,  0.86, 1.16,  32,  42),
    ('af_bella',   0.43,  0.90, 1.03,  46,  25),
    ('am_puck',    0.48,  0.94, 1.06,  64,  51),
]
rate = 24000
mix = np.zeros(round(rate * (2.95 if sharon else 1.60)))
for name, gain, speed, pitch, first, second in rows:
    for beat, delay in enumerate((first, (1430 if sharon else 744) + second)):
        voice, hz = synth.create(('Save our water!', 'No data center!')[beat] if sharon else 'Scab!', voice=name, speed=speed * (1 - beat * .055), lang='en-us')
        assert hz == rate
        # Lift into the open vowel and drop at the end of each call.
        t = np.arange(voice.size) / rate
        contour = np.interp(t, [0, .12, .24, .55], [.98, 1.01, 1.08, .94])
        positions = np.cumsum(contour * (pitch - .04 * beat))
        data = np.interp(positions, np.arange(voice.size), voice, right=0)
        data = np.tanh(data * (.21 / np.sqrt(np.mean(data ** 2))))
        start = round((20 + delay) * rate / 1000)
        track = mix[start:start + len(data)]
        track += gain * data[:track.size]

# Short, quiet reflections suggest the assembly hall without blurring the consonants.
effects = ('highpass=f=124,treble=g=-3:f=5800,equalizer=f=1800:t=q:w=1:g=2,'
           'acompressor=threshold=0.12:ratio=3:attack=6:release=85:makeup=1.5,'
           'aecho=0.85:0.85:41|68|112|154:0.14|0.10|0.07|0.04,'
           'loudnorm=I=-15:TP=-2.5:LRA=6,aresample=32000')
target.parent.mkdir(parents=True, exist_ok=True)
subprocess.run(['ffmpeg', '-nostdin', '-loglevel', 'error', '-y',
                '-f', 'f32le', '-ar', str(rate), '-ac', '1', '-i', 'pipe:0',
                '-af', effects, '-c:a', 'pcm_s16le', '-bitexact', str(target)],
               input=(mix / np.max(np.abs(mix))).astype('<f4').tobytes(), check=True)
