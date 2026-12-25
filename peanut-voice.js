// Use the same effects bus as the other race sounds, including in the offline HTML.
let audio, output, clip;
export async function loadPeanutVoice(context, effects, call) {
  if (!context.decodeAudioData || !effects) return;
  try {
    const bytes = await (await fetch(call)).arrayBuffer();
    clip = await context.decodeAudioData(bytes);
    audio = context;
    output = effects;
  } catch {
    // The caption and landing rings also warn racers on silent devices.
  }
}

export function shoutPeanut() {
  if (!clip || audio.state !== "running") return;
  const source = audio.createBufferSource();
  source.buffer = clip;
  source.connect(output);
  source.onended = () => source.disconnect();
  source.start();
}
