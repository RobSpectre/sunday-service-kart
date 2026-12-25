export function createMixer(audio, settings = {}) {
  function bus(target) {
    const node = audio.createGain();
    node.connect(target);
    return node;
  }
  const master = bus(audio.destination);
  const music = bus(master);
  const effects = bus(master);
  let motor = null, air;
  function set(values, instant = false) {
    function adjust(node, value) {
      if (!Number.isFinite(value)) return;
      const v = Math.max(0, Math.min(value, 1));
      if (instant) node.gain.value = v;
      else node.gain.setTargetAtTime(v, audio.currentTime, 0.018);
    }
    if (values.muted !== undefined) adjust(master, values.muted ? 0 : 1);
    adjust(effects, values.effects);
    adjust(music, values.music);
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
  return { set, beep, engine, music, effects };
}
