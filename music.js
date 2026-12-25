import melodies from "./melodies.json" with { type: "json" };
// Transcribed vocal phrases as [start, duration, MIDI note], in sixteenth notes.
const scores = [
  {
    title: "Real Small Town",
    bpm: 155,
    duty: 0.25,
    chords:
      "C C G F C G F C G Dm F C G G C Am F G C Am F G C Am F G F G Am Dm F G",
  },
  {
    title: "Red Dirt Farm",
    bpm: 157,
    duty: 0.125,
    chords:
      "C G Am Em C G Am Em C G Am Em D D G D Em C G D Em C G D Em C G D Em D G D",
  },
  {
    title: "What’s Wrong with Me",
    bpm: 132,
    duty: 0.5,
    chords:
      "G G D D Am Am C G G G D D Am Am C D G D C D G D C D Am Am C C Am Am D D",
  },
  {
    title: "Lonely Misses Me",
    bpm: 140,
    duty: 0.33,
    chords:
      "Bb Bb Bb Bb Dm Eb Bb Bb Bb Bb Bb Bb Dm Eb Bb Bb Bb Bb Bb Bb Dm Eb Bb Bb Bb Bb Bb Bb Dm Eb Bb Bb",
  },
];

// These tracker scores still play on devices without an MP3 decoder. They
// also supply the Kansas cooldown music, which uses a different melody.
for (const [theme, bpm, duty, shift, patch] of [
  [2, 148, 0.24, 2, "train"],
  [3, 144, 0.44, -2, "desert"],
  [0, 146, 0.26, 2, "river"],
  [3, 116, 0.5, -3, "haunted"],
  [1, 172, 0.21, 1, "hangar"],
  [1, 146, 0.38, 3, "harbor"],
  [2, 158, 0.33, 2, "neon"],
  [0, 166, 0.17, -2, "bridge"],
])
  scores.push({ ...scores[theme], theme, bpm, duty, shift, patch });

const newYork = {
  3: "I’m Not Sick",
  9: "Heartbleed",
  10: "No Spoilers Allowed",
  11: "WFH",
};
const nyVictory = "Someone on the Internet (Is Wrong)";
export const songs = scores.map((score, index) => ({
  ...score,
  title: newYork[index] ?? score.title,
  artist: newYork[index] ? "Adventure Capitalists" : "Aaron Traffas Band",
}));

const bassNotes = {
  C: 36,
  D: 38,
  Dm: 38,
  Eb: 39,
  Em: 40,
  F: 41,
  G: 43,
  Am: 33,
  Bb: 34,
};

const rate = 22050;
const tau = 2 * Math.PI;
const size = 1024;
const tables = new Map();

// A pulse's Fourier series still has the chip colour, but dropping the upper
// partials tames the rasp at high pitches. The last point wraps for interpolation.
function pulse(duty, colour, partials) {
  const key = [duty, colour, partials].join("/");
  if (tables.has(key)) return tables.get(key);
  const wave = new Float32Array(size + 1);
  let peak = 0;
  for (let i = 0; i <= size; i++) {
    const phase = (i * tau) / size;
    let sum = Math.cos(phase);
    for (let n = 2; n <= partials; n++) {
      const coefficient =
        Math.sin(Math.PI * duty * n) / (n * Math.sin(Math.PI * duty));
      sum += coefficient * colour ** (n - 1) * Math.cos(n * phase);
    }
    wave[i] = sum;
    peak = Math.max(peak, Math.abs(sum));
  }
  for (let i = 0; i <= size; i++) wave[i] /= peak;
  tables.set(key, wave);
  return wave;
}

// The accompaniment follows the same chord changes, with different grooves
// and spaces between the notes on each course. Offbeats may trail the grid.
const arrangements = [
  // bass line, kick, keyboard, swing in sixteenths, melody delay, brightness
  [[0, 6, 8, 12], [0, 7, 10], [2, 7, 10, 14], 0.05, 0.09, 0.68],
  [[0, 4, 8, 12, 14], [0, 8], [2, 6, 10, 14], 0.12, 0.12, 0.61],
  [[0, 3, 7, 10, 14], [0, 6, 10], [0, 6, 12], 0.04, 0.14, 0.72],
  [[0, 6, 10, 12], [0, 7, 8], [0, 3, 10], 0.16, 0.17, 0.55],
  [[0, 4, 6, 8, 12], [0, 8, 14], [2, 6, 11, 14], 0.18, 0.1, 0.65],
  [[0, 6, 8, 14], [0, 10], [2, 9, 12], 0.12, 0.21, 0.54],
  [[0, 3, 8, 11, 14], [0, 7, 10], [1, 6, 9, 15], 0.09, 0.18, 0.64],
  [[0, 8], [0, 10], [3, 11], 0.0, 0.32, 0.49],
  [[0, 4, 7, 10, 14], [0, 4, 8, 12], [2, 7, 14], 0.02, 0.08, 0.64],
  [[0, 6, 11], [0, 6, 10], [2, 6, 10, 14], 0.15, 0.19, 0.56],
  [[0, 2, 6, 8, 10, 14], [0, 4, 8, 12], [0, 3, 7, 11, 14], 0.03, 0.14, 0.69],
  [[0, 3, 6, 10, 12, 14], [0, 6, 10, 15], [2, 6, 10, 14], 0.08, 0.13, 0.63],
];
const parade = [
  [0, 4, 7, 10, 12, 14],
  [0, 6, 8, 14],
  [0, 3, 6, 10, 12],
  0.06,
  0.12,
  0.73,
];

// Short one-shot drums. A pitched shell gives the snare a centre under the
// noise. The downward kick sweep leaves room for the bass after the transient.
function drumKit() {
  const length = Math.round(rate * 0.29),
    kick = new Float32Array(length),
    snare = new Float32Array(length),
    hat = new Float32Array(length);
  let seed = 435,
    filtered = 0;
  for (let j = 0; j < length; j++) {
    seed = (Math.imul(1664525, seed) + 1013904223) >>> 0;
    const white = seed / 2147483648 - 1,
      t = j / rate;
    const attack = Math.min(1, j / 32, (length - j) / 180);
    filtered += (white - filtered) * 0.62;
    kick[j] =
      attack *
      Math.sin(tau * (54 * t + 2.86 * (1 - Math.exp(-50 * t)))) *
      Math.exp(-16 * t);
    snare[j] =
      attack *
      (0.58 * filtered + 0.41 * Math.sin(tau * 186 * t) * Math.exp(-12 * t)) *
      Math.exp(-18 * t);
    hat[j] = attack * (white - filtered) * Math.exp(-51 * t);
  }
  return { kick, snare, hat };
}
const drums = drumKit();

export function renderSong(index, victory = false) {
  const song = scores[index],
    theme = song.theme ?? index;
  const [bass, kicks, keys, swing, echo, colour] = victory
    ? parade
    : arrangements[index];
  const first = victory ? 16 : 0,
    chords = song.chords.split(" ").slice(first);
  const step = (rate * 15) / song.bpm;
  const length = Math.round(step * 16 * chords.length);
  const melody = new Float32Array(length),
    out = new Float32Array(length);
  const shift = song.shift ?? 0;
  const sample = (tick) => Math.round(tick * step);
  const mellow = song.patch === "haunted";
  function note(tick, pitch, duration, level, voice, bright = colour) {
    const lead = voice === "lead",
      low = voice === "bass",
      pad = voice === "pad";
    const hz = 440 * 2 ** ((pitch + shift - 69) / 12);
    const wave = pulse(
      lead ? song.duty : low ? 0.5 : 0.27,
      lead ? bright : low ? 0.71 : pad ? 0.26 : 0.43,
      Math.min(10, Math.floor(5400 / hz)),
    );
    const n = sample(duration),
      start = sample(tick),
      dest = lead ? melody : out;
    const attack = Math.min(
      n * 0.21,
      rate * (pad ? 0.068 : lead ? 0.008 : 0.004),
    );
    const release = Math.min(
      n * 0.37,
      rate * (pad ? 0.21 : lead ? 0.027 : 0.05),
    );
    const fall = voice === "keys" ? 0.99938 : low ? 0.99994 : 0.99997;
    const sustain = pad ? 1 : lead ? 0.61 : low ? 0.39 : 0;
    const increment = (hz * size) / rate;
    let phase = 0,
      env = 1;
    for (let j = 0; j < n; j++) {
      const i = phase | 0;
      const v = wave[i] + (phase - i) * (wave[i + 1] - wave[i]);
      const gain =
        Math.min(1, j / attack, (n - j) / release) *
        (sustain + (1 - sustain) * env);
      dest[(start + j) % length] += v * gain * level;
      env *= fall;
      phase += increment;
      if (lead && j > rate * 0.12)
        phase += increment * 0.0037 * Math.sin((j * tau * 5.1) / rate);
      if (phase >= size) phase -= size;
    }
  }
  function hit(tick, voice, level) {
    const block = drums[voice],
      start = sample(tick);
    for (let j = 0; j < block.length; j++)
      out[(start + j) % length] += block[j] * level;
  }
  // Preserve the singer's phrasing. Change the pulse tone on the second
  // statement, with octave support saved for the refrain and victory lap.
  for (const [at, duration, pitch] of melodies[theme]) {
    const tick = at - first * 16;
    if (tick < 0) continue;
    const accent = tick % 4 === 0 ? 1.08 : 1;
    const lift = victory || (tick >= 256 && tick < 384);
    note(
      tick,
      pitch,
      duration - 0.045,
      0.33 * accent,
      "lead",
      lift ? colour : colour - 0.11,
    );
    if (lift && pitch >= 62)
      note(tick, pitch - 12, duration * 0.9, 0.091, "keys");
  }
  const lag = sample(3);
  for (let i = 0; i < length; i++) {
    out[i] +=
      melody[i] +
      echo * melody[(length + i - lag) % length] +
      echo * echo * 0.78 * melody[(length + i - 2 * lag) % length];
  }
  chords.forEach((chord, bar) => {
    const root = bassNotes[chord],
      third = chord.endsWith("m") ? 3 : 4;
    const start = bar * 16;
    const quiet = !victory && (bar % 16 === 14 || bar === 15 || bar === 0);
    const refrain = victory || bar >= 16;
    const kit = mellow ? 0.68 : 1;
    const rhythm = (k) => start + k + (k % 4 === 2 ? swing : 0);
    const arp = [0, third, 7, 12, 7, third, 12, 7];
    const inversion = root > 39 ? [-5, 0, third] : [0, third, 7];
    // A quiet sustained chord joins the two halves, with the keyboard
    // alternating between offbeat chords and picked answers.
    if (quiet || mellow || bar % 8 === 4 || bar % 8 === 5) {
      for (const n of inversion)
        note(start, root + 12 + n, 15.95, 0.052, "pad");
    }
    for (const [j, k] of keys.entries()) {
      if (quiet && j % 2 === 0) continue;
      if (song.patch === "harbor" || (!mellow && bar % 4 === 1)) {
        for (const n of inversion)
          note(rhythm(k), root + 24 + n, 1.44, 0.076, "keys");
      } else {
        const n = arp[(j + (bar % 2) * 2 + theme) % 8];
        note(rhythm(k), root + 24 + n, mellow ? 3.85 : 1.93, 0.138, "keys");
      }
    }
    if (victory && bar % 4 === 0) {
      [0, third, 7, 12, 19, 12, 7].forEach((n, j) =>
        note(start + j * 2, root + 24 + n, 1.9, 0.144, "keys"),
      );
    }
    for (const [j, k] of bass.entries()) {
      if (quiet && k !== 0 && k !== 8) continue;
      const duration = quiet
        ? 7.4
        : Math.min((bass[j + 1] ?? 16) - k - 0.24, 4.82);
      const jump = k === 0 ? 0 : k >= 14 ? 12 : j % 2 === 1 ? 7 : 0;
      note(rhythm(k), root + jump, duration, 0.243, "bass");
    }
    if (!quiet || bar === 0) {
      for (const k of kicks)
        hit(start + k, "kick", kit * (k === 0 ? 0.39 : 0.31));
      for (const k of mellow ? [8] : [4, 12])
        hit(start + k, "snare", kit * 0.27);
      for (let k = 0; k < 16; k += 2) {
        if (!refrain && k % 4 === 0) continue;
        hit(rhythm(k), "hat", kit * (k % 4 === 2 ? 0.099 : 0.063));
      }
    } else hit(start, "kick", 0.21);
    if (bar % 8 === 7) {
      for (const k of [11, 13, 14, 15])
        hit(start + k, "snare", kit * (k - 9) * 0.041);
    }
  });
  // Equalise loudness across courses, then round the occasional coincident
  // transient. Low-pass the mix to keep the pulse timbre easy on small speakers.
  let power = 0,
    filtered = 0;
  for (let i = 0; i < length; i++) {
    filtered += (out[i] - filtered) * 0.58;
    out[i] = filtered;
    power += filtered * filtered;
  }
  const trim = 0.191 / Math.sqrt(power / length);
  for (let j = 0; j < length; j++) {
    const v = out[j] * trim;
    out[j] = v / Math.sqrt(1 + v * v);
  }
  return out;
}
export function soundtrack(
  audio,
  index,
  destination = audio.destination,
  tracks = {},
) {
  function makeBuffer(id, victory) {
    const samples = renderSong(id, victory),
      buffer = audio.createBuffer(1, samples.length, 22050);
    buffer.copyToChannel(samples, 0);
    return buffer;
  }
  const { cue, ...player } = loopPlayer(audio, destination);
  cue(tracks[`./soundtrack/${index}.mp3`], () => makeBuffer(index, false));
  return {
    ...player,
    victory() {
      const next = [1, 0, 3, 2][scores[index].theme ?? index];
      const finale = newYork[index] && tracks["./soundtrack/ny-finish.mp3"];
      cue(finale, () => makeBuffer(next, true));
      player.play();
      return finale ? nyVictory : scores[next].title;
    },
  };
}

// Resume on the same beat after a pause, including the menu after a preview.
export function loopPlayer(audio, destination, buffer) {
  let source,
    gain,
    volume = 0.19,
    revision = 0,
    playing = false,
    offset = 0,
    started = 0,
    muted = false;
  // Only the chosen track is decoded. A slow decoder can finish after a
  // preview closes, a race is paused or the cooldown lap has already begun.
  async function cue(url, fallback) {
    const ticket = ++revision;
    pause();
    buffer = null;
    offset = 0;
    if (url) {
      try {
        const response = await fetch(url);
        const bytes = await response.arrayBuffer();
        if (ticket !== revision) return;
        const decoded = await audio.decodeAudioData(bytes);
        if (ticket !== revision) return;
        buffer = decoded;
      } catch (error) {
        if (ticket !== revision) return;
        console.warn("Using the synthesized score", error);
      }
    }
    volume = buffer ? 0.21 : 0.19;
    buffer ??= fallback?.();
    if (playing) play();
  }
  function pause() {
    playing = false;
    if (!source) return;
    offset = (offset + audio.currentTime - started) % buffer.duration;
    gain.gain.setTargetAtTime(0, audio.currentTime, 0.008);
    source.stop(audio.currentTime + 0.05);
    source = null;
  }
  function play() {
    playing = true;
    if (source || !buffer) return;
    // Each playback gets a separate envelope so the previous loop's tail
    // can decay safely while the next song begins.
    const channel = (gain = audio.createGain());
    channel.gain.value = 0;
    channel.gain.setTargetAtTime(muted ? 0 : volume, audio.currentTime, 0.012);
    channel.connect(destination);
    source = audio.createBufferSource();
    source.onended = () => channel.disconnect();
    source.buffer = buffer;
    source.loop = true;
    source.connect(gain);
    started = audio.currentTime;
    source.start(started, offset);
  }
  return {
    cue,
    play,
    pause,
    rewind() {
      pause();
      offset = 0;
    },
    toggle() {
      muted = !muted;
      if (source)
        gain.gain.setTargetAtTime(muted ? 0 : volume, audio.currentTime, 0.025);
      return !muted;
    },
    dispose() {
      revision++;
      pause();
      buffer = null;
    },
  };
}

// A single pair of buses spans menus, races and the cooldown lap. Mutes live
// downstream of the sources, so unmuting never rewinds the arrangement.
export function createMixer(audio, settings = {}) {
  function bus(target) {
    const node = audio.createGain();
    node.connect(target);
    return node;
  }
  const master = bus(audio.destination);
  const music = bus(master),
    menu = bus(music),
    effects = bus(master);
  let motor = null,
    air,
    voicePlayer;
  function set(values, instant = false) {
    function adjust(node, value) {
      if (!Number.isFinite(value)) return;
      const v = Math.max(0, Math.min(value, 1));
      if (instant) node.gain.value = v;
      else node.gain.setTargetAtTime(v, audio.currentTime, 0.018);
    }
    if (values.muted !== undefined) adjust(master, values.muted ? 0 : 1);
    adjust(music, values.music);
    adjust(effects, values.effects);
  }
  set(settings, true);
  function beep(freq = 530, duration = 0.085) {
    if (audio.state === "suspended") audio.resume().catch(() => {});
    if (!Number.isFinite(freq) || freq <= 0 || duration <= 0) return;
    const now = audio.currentTime;
    const gain = bus(effects),
      osc = audio.createOscillator();
    osc.type = "triangle";
    osc.frequency.value = freq;
    gain.gain.value = 0;
    gain.gain.setValueAtTime(0, now);
    gain.gain.linearRampToValueAtTime(0.092, now + 0.004);
    gain.gain.exponentialRampToValueAtTime(
      0.0001,
      now + Math.max(0.01, duration),
    );
    osc.connect(gain);
    osc.onended = () => {
      osc.disconnect();
      gain.disconnect();
    };
    osc.start(now);
    osc.stop(now + Math.max(0.01, duration));
  }
  // Schedule the reel teeth and release phrases on the audio clock. A late
  // render frame can skip a tooth, but never fires a backlog of clicks.
  function itemCue(event, id) {
    const when = audio.currentTime;
    function tone(from, to, duration, volume, delay = 0, wave = "sine") {
      const osc = audio.createOscillator();
      const amp = bus(effects);
      const start = when + delay;
      osc.type = wave;
      osc.frequency.setValueAtTime(from, start);
      osc.frequency.exponentialRampToValueAtTime(to, start + duration * 0.78);
      amp.gain.setValueAtTime(0, start);
      amp.gain.linearRampToValueAtTime(volume, start + 0.004);
      amp.gain.exponentialRampToValueAtTime(0.0001, start + duration);
      osc.connect(amp);
      osc.onended = () => {
        osc.disconnect();
        amp.disconnect();
      };
      osc.start(start);
      osc.stop(start + duration);
    }
    function run(notes, gap, length = 0.22) {
      notes.forEach((pitch, i) =>
        tone(pitch * 0.96, pitch, length, 0.085, i * gap, "triangle"),
      );
    }
    if (event === "spin") {
      tone(760 + id * 29, 375 + id * 23, 0.042, 0.065, 0, "triangle");
      return;
    }
    if (event === "lock") {
      run([659, 988, 1319], 0.039, 0.19);
      return;
    }
    switch (id) {
      case 0: // hay thump
        tone(230, 53, 0.36, 0.21, 0, "triangle");
        tone(460, 90, 0.18, 0.08, 0.058);
        break;
      case 1: // mud bubbles
        [258, 389, 216].forEach((p, i) =>
          tone(p, p * 1.92, 0.13, 0.13, i * 0.067),
        );
        break;
      case 2:
        tone(395, 1235, 0.35, 0.09);
        tone(680, 220, 0.28, 0.08, 0.07);
        break;
      case 3:
        run([330, 494, 659, 988], 0.047);
        break;
      case 4: // two short clucks and a long upward crow
        for (const t of [0, 0.082, 0.18])
          tone(
            620,
            t > 0.1 ? 1300 : 440,
            t > 0.1 ? 0.34 : 0.09,
            0.1,
            t,
            "triangle",
          );
        break;
      case 5:
        run([523, 659, 784, 1047, 1319, 1568, 2093], 0.067, 0.41);
        break;
      case 6: // ringing cowbell partials
        [562, 835, 1331].forEach((p, i) =>
          tone(
            p,
            p * 0.99,
            0.53 - i * 0.09,
            0.096 - i * 0.019,
            0.002 * i,
            "triangle",
          ),
        );
        break;
      case 7:
        [700, 820, 990].forEach((p, i) =>
          tone(p, p * 0.33, 0.17, 0.11, i * 0.052, "triangle"),
        );
        break;
      case 8:
        [220, 280, 340].forEach((p, i) =>
          tone(p, p * 3.4, 0.54, 0.082, i * 0.08),
        );
        break;
      case 9:
        tone(220, 1330, 0.28, 0.138, 0, "triangle");
        break;
      case 10:
        run([987, 740, 554, 740, 987], 0.055);
        break;
      case 11:
        tone(1120, 155, 0.24, 0.09, 0, "triangle");
        tone(680, 880, 0.17, 0.065, 0.08);
        break;
      case 12:
        [0, 0.125, 0.205].forEach((t, i) =>
          tone(340 + i * 50, 110, 0.19, 0.125 - i * 0.026, t),
        );
        break;
    }
  }
  function startMotor() {
    const osc = audio.createOscillator(),
      gain = bus(effects);
    const noise = audio.createBufferSource(),
      filter = audio.createBiquadFilter(),
      tyres = bus(effects);
    gain.gain.value = tyres.gain.value = 0;
    osc.type = "triangle";
    osc.frequency.value = 48;
    osc.connect(gain);
    if (!air) {
      air = audio.createBuffer(1, audio.sampleRate, audio.sampleRate);
      const samples = air.getChannelData(0);
      for (let i = 0; i < samples.length; i++)
        samples[i] = 2 * Math.random() - 1;
    }
    noise.loop = true;
    noise.buffer = air;
    filter.type = "bandpass";
    noise.connect(filter);
    filter.connect(tyres);
    osc.onended = () => {
      osc.disconnect();
      gain.disconnect();
    };
    noise.onended = () => {
      noise.disconnect();
      filter.disconnect();
      tyres.disconnect();
    };
    osc.start();
    noise.start();
    return { osc, gain, noise, filter, tyres };
  }
  function engine(speed, slide = 0, boosting = false, exitPulse = 0) {
    const now = audio.currentTime;
    if (speed === null) {
      if (!motor) return;
      for (const node of [motor.gain, motor.tyres])
        node.gain.setTargetAtTime(0, now, 0.008);
      motor.noise.stop(now + 0.05);
      motor.osc.stop(now + 0.05);
      motor = null;
      return;
    }
    motor ??= startMotor();
    const { osc, gain, filter, tyres } = motor;
    const rpm =
      48 +
      speed * 1.63 +
      slide * 11 +
      exitPulse * 29 +
      Math.sin(now * 17) * 1.8;
    osc.frequency.setTargetAtTime(rpm, now, 0.071);
    gain.gain.setTargetAtTime(0.011 + speed * 0.00041, now, 0.09);
    filter.frequency.setTargetAtTime(
      slide
        ? 610 + slide * 275 + Math.sin(now * 19) * 45
        : 430 + exitPulse * 550,
      now,
      0.041,
    );
    filter.Q.setTargetAtTime(slide ? 5.4 : 0.92, now, 0.045);
    tyres.gain.setTargetAtTime(
      slide ? 0.146 * slide : boosting ? 0.19 + exitPulse * 0.07 : 0,
      now,
      0.036,
    );
  }
  function voice(url) {
    if (voicePlayer?.url !== url) {
      if (voicePlayer) {
        voicePlayer.element.pause();
        voicePlayer.node.disconnect();
      }
      const element = new Audio(url);
      const node = audio.createMediaElementSource(element);
      node.connect(effects);
      voicePlayer = { url, element, node };
    }
    return voicePlayer.element;
  }
  return {
    set,
    beep,
    itemCue,
    engine,
    voice,
    intro: (buffer) => loopPlayer(audio, menu, buffer),
    announce(buffer) {
      const source = audio.createBufferSource();
      source.buffer = buffer;
      const envelope = bus(effects);
      envelope.gain.value = 0.48;
      source.connect(envelope);
      source.onended = () => envelope.disconnect();
      const now = audio.currentTime;
      menu.gain.cancelScheduledValues(now);
      menu.gain.setTargetAtTime(0.34, now, 0.027);
      menu.gain.setTargetAtTime(1, now + buffer.duration - 0.25, 0.12);
      source.start(now);
      return () => {
        const end = audio.currentTime;
        envelope.gain.setTargetAtTime(0, end, 0.008);
        source.stop(end + 0.05);
        menu.gain.cancelScheduledValues(end);
        menu.gain.setTargetAtTime(1, end, 0.055);
      };
    },
    soundtrack: (index, tracks) => soundtrack(audio, index, music, tracks),
  };
}
