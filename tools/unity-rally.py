"""Rebuild Sharon's offline calls with the same Kokoro bank as unity-picket.py."""
from pathlib import Path
import subprocess
import sys

from kokoro_onnx import Kokoro
import numpy as np
import onnxruntime as ort

bank = Path(sys.argv[1])
out = Path(__file__).resolve().parents[1] / "UnityClient/Assets/Resources/Plant"
opts = ort.SessionOptions()
opts.intra_op_num_threads = 3
session = ort.InferenceSession(str(bank / 'kokoro-v1.0.int8.onnx'), sess_options=opts,
                               providers=['CPUExecutionProvider'])
synth = Kokoro.from_session(session, str(bank / 'voices-v1.0.bin'))
rate = 24000
voices = ['af_heart', 'am_fenrir', 'af_bella', 'am_michael', 'am_puck', 'am_eric']
# A lead caller leaves a short gap for the group. Offset the crowd entrances
# and align their last syllables so the words still carry over racing audio.
calls = [
    ('Wells', 0, 'Hey, Google!', 'Hands off our wells!'),
    ('Whose', 1, 'Whose water?', 'Our water!'),
    ('Farms', 2, 'What do we want?', 'Farms, not servers!'),
]
def speak(line, index, speed):
    samples, hz = synth.create(line, voice=voices[index], speed=speed, lang='en-us')
    assert hz == rate
    a, b = np.flatnonzero(np.abs(samples) > .012)[[0, -1]]
    samples = samples[max(0,a-640):b+1250]
    t = np.linspace(0,1,len(samples))
    y = np.interp(t, [0,.12,.28,.62,.86,1], [1,1.09,1.05,1.13,.93,.96])
    y *= [1.03,.97,1,.94,1.07,1][index]
    data = np.interp(np.cumsum(y), np.arange(len(samples)), samples, right=0)
    data = data[:np.flatnonzero(np.abs(data)>.002)[-1]+600]
    return np.tanh(data * (.23/np.sqrt(np.mean(data**2))))

for stem, lead, line, response in calls:
    first = speak(line, lead, .98)
    chorus = [speak(response, (i+lead+1)%len(voices), 1.01) for i in range(len(voices))]
    length = int(np.median([len(clip) for clip in chorus]))
    mix = np.zeros(len(first)+length+int(rate*.36))
    mix[480:480+len(first)] = first
    for clip, delay, level in zip(chorus, [0,23,44,15,52,68], [.78,.61,.53,.50,.38,.31]):
        start = len(first)+int(rate*(.118+delay*.001))
        stretch = np.linspace(0,len(clip)-1,length)
        mix[start:start+length] += np.interp(stretch,np.arange(len(clip)),clip)*level
    effects = ('highpass=f=108,equalizer=f=2150:t=q:w=1:g=2.3,'
               'acompressor=threshold=0.11:ratio=3:attack=6:release=82:makeup=1.5,'
               'aecho=0.84:0.84:59|104|165:0.14|0.08|0.045,'
               'loudnorm=I=-15:TP=-2.5:LRA=6,aresample=32000')
    subprocess.run(['ffmpeg', '-nostdin', '-loglevel', 'error', '-y', '-f', 'f32le',
                    '-ar', str(rate), '-ac', '1', '-i', 'pipe:0', '-af', effects,
                    '-c:a', 'pcm_s16le', '-bitexact', str(out/(stem+'.wav'))],
                   input=(mix / np.max(np.abs(mix))).astype('<f4').tobytes(), check=True)
