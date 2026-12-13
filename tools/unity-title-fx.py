"""Render the 17.2 second, stereo opening effects bed. Requires NumPy and FFmpeg.

All sounds here are synthesized. The title theme, credits and title call
play independently in Unity and can be mixed or faded separately on skip.
"""
import subprocess
from pathlib import Path

import numpy as np


RATE = 32000
TAU = 2 * np.pi
RNG = np.random.default_rng(63)
BUS = np.zeros((round(17.2 * RATE), 2))
TARGET = Path(__file__).resolve().parents[1] / 'UnityClient/Assets/Resources/Opening/Drive.wav'


def times(duration):
    return np.arange(round(RATE * duration)) / RATE


def ramp(t, *points):
    return np.interp(t, *zip(*points))


def phase(hz):
    return TAU * np.cumsum(hz) / RATE


def noise(t, lo, hi):
    # Band-limited wind, intake, gravel, exhaust or crowd.
    f = np.fft.rfftfreq(len(t), 1 / RATE)
    spectrum = np.fft.rfft(RNG.normal(size=len(t)))
    spectrum /= np.sqrt((1 + (f / hi)**8) * (1 + (lo / (1 + f))**8))
    wave = np.fft.irfft(spectrum, len(t))
    return wave / wave.std()


def add(start, wave, pan=0):
    first = round(start * RATE)
    x = wave[:len(BUS) - first].copy()
    n = min(80, len(x)//4)
    x[:n] *= np.linspace(0, 1, n)
    x[-n:] *= np.linspace(1, 0, n)
    pos = np.clip(pan, -1, 1)
    BUS[first:first+len(x), 0] += x * np.sqrt(1 - pos)
    BUS[first:first+len(x), 1] += x * np.sqrt(1 + pos)


def engine(t, rpm, cylinders):
    # The crank spins twice per four-stroke cycle. Sum slightly unequal
    # cylinder pulses so the V8 keeps its low rumble when it shifts up.
    jitter = .004 * noise(t, 3, 24)
    cycle = phase(rpm * (1 + jitter) / 120)
    pulse = cycle * cylinders
    exhaust = (.58 * np.sin(pulse) + .34 * np.sin(2*pulse+.23)
               + .19 * np.sin(3*pulse+.7) + .105 * np.sin(4*pulse))
    bark = .27 * np.sin(cycle*2) + .23 * np.sin(cycle*3+.4) + .13 * np.sin(cycle*5)
    intake = noise(t, 125, 720) * (.27 + .125*np.cos(pulse))
    return np.tanh(exhaust + bark + intake) + .10 * noise(t, 800, 2500)


def opening():
    t = times(16.92)
    rpm = ramp(t, (0,1150), (.55,3600), (.91,1690), (1.28,2200), (2.97,5890),
               (3.27,3830), (4.74,5580), (4.91,3390), (5.87,4520),
               (6.11,5410), (6.87,4580), (7.59,5960), (7.95,4240),
               (9.92,5060), (11.9,4470), (13.53,5300), (16,3100))
    level = ramp(t, (0,0), (.16,.25), (.6,.4), (1,.13), (1.96,.23), (2.97,.33),
                 (3.08,.15), (3.36,.19), (4.69,.28), (4.8,.10), (5.14,.23),
                 (5.86,.36), (6.21,.3), (7.17,.28), (7.61,.38), (8,.14),
                 (9.7,.16), (11.28,.11), (13.15,.18), (13.45,.055), (16.92,0))
    pan = ramp(t, (0,-.31), (1,.16), (3,-.19), (5.8,-.13), (7.4,.55), (9,.08), (13,0))
    add(0, engine(t,rpm,8) * level, pan)
    for side in (-1,1):
        air = noise(t, 180, 1250) + .38 * noise(t, 2000, 6200)
        add(0, air * ramp(t,(0,0),(2,.013),(5.45,.037),(6.87,.067),(8,.039),
                          (12.83,.043),(13.4,.009),(16.86,0)), side * .84)
    for mark in (3.065,4.78,7.77):
        t = times(.265)
        snap = np.sin(phase(82+211*np.exp(-t*31))) * np.exp(-t*24)
        add(mark, .25*snap + .13 * noise(t,430,5200)*np.exp(-t*25))


def slide():
    t = times(1.75)
    skitter = 1 + .031 * noise(t, 6, 40)
    slip = phase(skitter * ramp(t,(0,455),(.21,735),(.54,920),(.94,818),
                                  (1.31,945),(1.63,593),(1.75,370)))
    tires = .34 * np.sin(slip) + .17 * np.sin(1.04*slip) + .12 * np.sin(2*slip)
    tires += .56 * noise(t, 360, 1930) + .20 * noise(t,1350,6400)
    arc = ramp(t,(0,-.34),(.83,.45),(1.75,.74))
    add(5.84, tires * ramp(t,(0,0),(.22,.17),(.85,.205),(1.46,.138),(1.75,0)), arc)
    for _ in range(113):
        time = RNG.uniform(5.94,7.46)
        t = times(RNG.uniform(.015,.044))
        grit = np.exp(-110*t) * noise(t, 700, RNG.uniform(1300,6500))
        add(time, grit * RNG.uniform(.07,.38), RNG.uniform(-.25,.95))


def friends():
    # Friends overtake the camera. Each motor passes closest just before
    # the pitch drops, and moves toward the middle as the karts regroup.
    for mark, side, cylinders, rpm in [(6.65,-1,6,2030),(7.08,1,4,3880),
                                        (8.24,-1,4,4560),(8.57,1,6,3420)]:
        t = times(1.69)
        travel = np.tanh(4.8*(t-.705))
        pan = side * (.20 + .64*np.exp(-((t-.73)/.41)**2))
        motor = engine(t, rpm*(1.03-.197*travel+.094*t), cylinders)
        wave = motor + .28 * noise(t,220,1400) + .10 * noise(t,1000,4300)
        add(mark, wave * ramp(t,(0,0),(.35,.083),(.68,.29),(.91,.16),(1.69,0)), pan)
    # A friendly double beep in F to fit the menu theme.
    for mark, length, pan in [(8.96,.147,.47),(9.24,.29,.34)]:
        t = times(length + .15)
        pitch = phase(349.23 * (1-.083*np.exp(-t*52)+.005*np.sin(89*t)))
        chord = np.sin(pitch)+.61*np.sin(2*pitch+.33)+.26*np.sin(3*pitch)+.50*np.sin(pitch*1.26)
        amp = ramp(t,(0,0),(.022,.22),(length,.16),(length+.054,0))
        horn = np.tanh(chord)*amp
        add(mark,horn,pan)
        add(mark+.086,horn*.143,-.56)


def rocket():
    t = times(2.99)
    close = np.tanh(4.9*(t-1.53))
    angle = TAU * ramp(t, (0,0),(.69,.19),(1.86,.87),(2.7,1))
    sweep = -.79 * np.cos(angle)
    rush = ramp(t,(0,0),(.29,.058),(1.11,.182),(1.52,.32),(1.98,.166),(2.62,.063),(2.99,0))
    # Match the arcing motion with a climbing turbine and Doppler shift.
    spin = phase((186 + 644*np.minimum(1,t/1.45)) * (1-.42*close))
    burn = noise(t,34,206) * (.79 + .24 * np.sin(angle))
    flame = noise(t,420,3440) * (.27+.04*noise(t,5,36))
    whistle = .23*np.sin(spin) + .105*np.sin(spin*2.016)
    add(10.04, rush*(burn+flame+whistle), sweep)
    add(10.08, rush*.27*noise(t,64,1040), -.87*sweep)
    t = times(.58)
    add(11.53, .27*np.sin(phase(55+86*np.exp(-17*t)))*np.exp(-7*t))


def finish():
    # A distant crowd with scattered handclaps. Let the announcer take
    # the centre and leave a clear pocket around the consonants.
    t = times(3.84)
    level = ramp(t,(0,0),(.36,.018),(.95,.013),(2,.021),(2.7,.04),(3.84,0))
    for side in (-1,1):
        roar = noise(t,320,1400) + .3 * noise(t,1100,3400)
        for _ in range(20):
            freq = RNG.uniform(215,440)
            wobble = RNG.uniform(0,TAU) + RNG.uniform(3,11)*t
            u = phase(freq * (1+.16*np.sin(wobble)))
            roar += .083 * (np.sin(u) + .53*np.sin(2*u) + .26*np.sin(3*u))
        add(13.23, roar*level, .85*side)
    for _ in range(61):
        t = times(.085)
        clap = noise(t,580,3910) * np.exp(-t*76)
        add(RNG.uniform(13.5,16.66), clap*RNG.uniform(.023,.066), RNG.uniform(-1,1))
    for i, f in enumerate([1046.5,1396.9,1760,2093]):
        t = times(.73)
        ring = np.sin(TAU*f*t) + .37*np.sin(TAU*f*2.012*t)
        add(15.88+.109*i, ring*.057*np.exp(-6.15*t), -.58 + .34*i)


def main():
    opening()
    slide()
    friends()
    rocket()
    finish()
    TARGET.parent.mkdir(exist_ok=True, parents=True)
    effects = ('highpass=f=42,treble=f=4200:g=-1,'
               'acompressor=threshold=.18:ratio=2.4:attack=9:release=96,'
               'loudnorm=I=-21:TP=-5:LRA=11:linear=false,aresample=32000')
    subprocess.run(['ffmpeg','-v','error','-nostdin','-y','-f','f32le','-ar',str(RATE),
                    '-ac','2','-i','pipe:0','-af',effects,'-c:a','pcm_s16le','-bitexact',str(TARGET)],
                   input=BUS.astype('<f4').tobytes(), check=True)


if __name__ == '__main__':
    main()
