export function createAudio() {
  let context = null;
  let volume = 0.4;
  let droneGain = null;
  let droneOn = false;

  function ctx() {
    if (!context) context = new AudioContext();
    return context;
  }

  function unlock() {
    try {
      const audio = ctx();
      if (audio.state === "suspended") audio.resume();
    } catch {
      /* без звука игра остаётся рабочей */
    }
  }

  function tone(freq, duration, type, gainValue, delay = 0) {
    if (volume <= 0) return;
    try {
      const audio = ctx();
      const now = audio.currentTime + delay;
      const osc = audio.createOscillator();
      const gain = audio.createGain();
      osc.type = type;
      osc.frequency.value = freq;
      const level = gainValue * volume;
      gain.gain.setValueAtTime(0.0001, now);
      gain.gain.exponentialRampToValueAtTime(Math.max(0.0001, level), now + 0.02);
      gain.gain.exponentialRampToValueAtTime(0.0001, now + duration);
      osc.connect(gain);
      gain.connect(audio.destination);
      osc.start(now);
      osc.stop(now + duration + 0.02);
    } catch {
      /* автовоспроизведение может быть закрыто до первого жеста */
    }
  }

  function play(name) {
    if (name === "next") tone(392, 0.07, "sine", 0.03);
    if (name === "confirm") tone(523, 0.09, "triangle", 0.04);
    if (name === "ok") {
      tone(523, 0.09, "sine", 0.045);
      tone(659, 0.12, "sine", 0.04, 0.08);
    }
    if (name === "bad") tone(146, 0.12, "triangle", 0.03);
    if (name === "rest") tone(784, 0.1, "sine", 0.025);
    if (name === "band") tone(494, 0.08, "sine", 0.03);
  }

  function setDrone(on) {
    droneOn = on && volume > 0;
    try {
      const audio = ctx();
      if (!droneGain) {
        droneGain = audio.createGain();
        droneGain.gain.value = 0;
        droneGain.connect(audio.destination);
        for (const freq of [196, 294]) {
          const osc = audio.createOscillator();
          osc.type = "sine";
          osc.frequency.value = freq;
          const voice = audio.createGain();
          voice.gain.value = 0.18;
          osc.connect(voice);
          voice.connect(droneGain);
          osc.start();
        }
      }
      const target = droneOn ? 0.012 * volume : 0;
      droneGain.gain.cancelScheduledValues(audio.currentTime);
      droneGain.gain.linearRampToValueAtTime(target, audio.currentTime + 0.4);
    } catch {
      /* тишина допустима */
    }
  }

  return {
    unlock,
    play,
    setDrone,
    setVolume(next) {
      volume = Math.min(1, Math.max(0, Number(next) || 0));
      setDrone(droneOn);
    },
  };
}
