"""Optional regeneration of the fictional roadside chorus. Supply Kokoro ONNX model directory."""
from pathlib import Path
import sys
import subprocess
import tempfile
import wave
import numpy as np
import onnxruntime as ort
from kokoro_onnx import Kokoro

base = Path(sys.argv[1])
target = Path(__file__).resolve().parents[1] / "UnityClient/Assets/Resources/Hecklers"
target.mkdir(exist_ok=True, parents=True)
opt = ort.SessionOptions()
opt.intra_op_num_threads = 3
model = ort.InferenceSession(str(base / 'kokoro-v1.0.int8.onnx'), sess_options=opt,
                             providers=['CPUExecutionProvider'])
voice = Kokoro.from_session(model, str(base / 'voices-v1.0.bin'))
lines = [
    ("Biden! You shook up my beer!", "am_michael", 1.08, 1.10),
    ("Oh, come on! Biden moved the finish line!", "am_fenrir", 1.10, 1.14),
    ("Biden! Give me back my cup holder!", "af_bella", 1.12, 1.08),
    ("My beer is warm! Thanks, Biden!", "am_eric", 1.07, 1.04),
    ("Biden put the wind in my face!", "am_fenrir", 1.2, 1.05),
    ("Biden! I paid for a full six pack!", "af_bella", 1.14, 1.12),
    ("Joe Biden stole my shortcut!", "am_eric", 1.03, 1.13),
    ("Why, Biden? Why the foam?", "am_michael", .98, 1.14),
]
with tempfile.TemporaryDirectory() as tmp:
    for i,(line,speaker,rate,pitch) in enumerate(lines):
        print(line, flush=True)
        data,hz = voice.create(line, voice=speaker, speed=rate, lang="en-us")
        # Exaggerate the upswings and add a wavering yell without hard clipping.
        t = np.arange(data.size)/hz
        tremor = 1 + .018*np.sin(2*np.pi*5.7*t) + .055*np.sin(2*np.pi*1.2*t)
        data = np.interp(np.cumsum(tremor),np.arange(data.size),data,right=0)
        pcm = np.tanh(data*2.45)
        raw = Path(tmp) / 'raw.wav'
        with wave.open(str(raw), 'wb') as f:
            f.setparams((1,2,hz,0,'NONE',''))
            f.writeframes((pcm*32000).astype('<i2').tobytes())
        fx = (f'asetrate={int(hz*pitch)},aresample=32000,highpass=f=165,'
              'equalizer=f=1900:t=q:w=0.8:g=3,acompressor=threshold=0.10:ratio=4:attack=7:release=100:makeup=2.2,'
              'aecho=0.8:0.82:39|85:0.12|0.061,loudnorm=I=-15:TP=-2:LRA=6,aresample=32000,adelay=20')
        subprocess.run(['ffmpeg','-nostdin','-loglevel','error','-y','-i',str(raw),'-af',fx,
                        '-codec:a','libmp3lame','-b:a','80k','-map_metadata','-1',str(target/f'{i}.mp3')],check=True)
