import { createAudio } from "./audio.js";
import { createEmgSource } from "./emg/driver.js";
import { createProcessor, latencyBudgetMs } from "./emg/processor.js";
import { createFatigue } from "./game/rules.js";
import { loadProfile, resetProfile, saveProfile } from "./game/profile.js";
import { createRenderer } from "./render.js";
import { createScene } from "./scenes.js";

const MODE_LABEL = {
  rest: "Покой",
  ch1: "Сжатие",
  ch2: "Раскрытие",
  both: "Связка",
};

export function mountGame(nodes) {
  const params = new URLSearchParams(location.search);
  const profile = loadProfile();
  const audio = createAudio();
  const source = createEmgSource();
  source.attach(nodes.emulator);
  const processor = createProcessor(profile.settings, profile.calibration);
  const fatigue = createFatigue();
  const renderer = createRenderer(nodes.canvas);
  const ctx = {
    profile,
    audio,
    processor,
    fatigue,
    root: nodes.root,
    quick: params.get("quick") === "1",
    debug: params.get("debug") === "1",
    board: [],
    streak: 0,
    runGains: [],
    visual: { mood: "title", burst: 0, side: null },
    threshold: () => ctx.profile.settings.threshold,
    save: () => saveProfile(ctx.profile),
    say: (text) => {
      if (nodes.live && nodes.live.textContent !== text) nodes.live.textContent = text;
    },
    flash: () => {
      ctx.visual.burst += 1;
    },
    clearBand: () => setBand(0, 0, 0),
    setBand: (channel, low, high) => setBand(channel, low, high),
    applySettings: () => applySettings(),
    go: (id, sceneParams) => {
      pending = { id, params: sceneParams || {} };
    },
    resetProfile: () => {
      const fresh = resetProfile();
      Object.keys(ctx.profile).forEach((key) => delete ctx.profile[key]);
      Object.assign(ctx.profile, fresh);
      applySettings();
      processor.reset();
      pending = { id: "title", params: {} };
    },
    refreshBoard: async () => {
      const players = await refreshBoard();
      if (players) ctx.board = players;
      return players;
    },
    publishResult: (result) => publishResult(result),
    publishFeedback: () => publishFeedback(),
  };

  source.onActivity = () => audio.unlock();
  applySettings();
  bindEmulatorChrome(nodes.emulator);

  let scene = null;
  let pending = null;
  let last = performance.now();
  let lastIntent = processor.push({ tDeviceMs: 0, ch1: 0, ch2: 0 });
  let saveAt = 0;
  let vitalSign = "";
  let droneOn = null;

  function applySettings() {
    const settings = ctx.profile.settings;
    processor.setConfig({
      threshold: settings.threshold,
      holdMs: settings.holdMs,
      releaseMs: settings.releaseMs,
      deadZone: settings.deadZone,
      smoothTauMs: settings.smoothTauMs,
      maxSlewPerMs: settings.maxSlewPerMs,
      hysteresis: settings.hysteresis,
    });
    processor.setCalibration(ctx.profile.calibration);
    source.noise = settings.emulatorNoise || 0;
    audio.setVolume(settings.volume);
    ctx.save();
  }

  function setBand(channel, low, high) {
    nodes.meters?.querySelectorAll(".band").forEach((band, index) => {
      const active = channel === index + 1 && high > low;
      band.hidden = !active;
      if (active) {
        band.style.bottom = `${low * 100}%`;
        band.style.height = `${(high - low) * 100}%`;
      }
    });
  }

  function switchTo(next) {
    scene?.destroy?.();
    ctx.clearBand();
    ctx.visual.side = null;
    ctx.root.innerHTML = "";
    scene = createScene(next.id, ctx, next.params || {});
  }

  function frame(now) {
    requestAnimationFrame(frame);
    if (document.hidden) {
      last = now;
      return;
    }
    const dt = Math.min(48, Math.max(0, now - last));
    last = now;
    const sample = source.read();
    const intent = processor.push(sample);
    lastIntent = intent;
    paintMeters(intent);
    paintVital(intent);
    paintReadout(sample, intent);
    try {
      scene?.update(dt, intent);
    } catch (error) {
      showFatal(error);
      return;
    }
    if (scene?.critical) ctx.profile.timeCriticalMs += dt;
    else ctx.profile.timeOtherMs += dt;
    const resting = intent.mode === "rest" && intent.ch1 < 0.12 && intent.ch2 < 0.12;
    fatigue.push(intent.ch1, intent.ch2, dt, resting);
    const wantDrone = !scene?.critical && (scene?.id === "title" || scene?.id === "hub");
    if (wantDrone !== droneOn) {
      droneOn = wantDrone;
      audio.setDrone(wantDrone);
    }
    renderer.draw(now, intent, ctx.visual);
    saveAt += dt;
    if (saveAt > 5000) {
      ctx.save();
      saveAt = 0;
    }
    if (pending) {
      const next = pending;
      pending = null;
      switchTo(next);
    }
  }

  function paintMeters(intent) {
    const threshold = ctx.profile.settings.threshold;
    nodes.meters?.querySelectorAll(".meter").forEach((meter, index) => {
      const value = index === 0 ? intent.ch1 : intent.ch2;
      const fill = meter.querySelector(".fill");
      const tick = meter.querySelector(".tick");
      if (fill) fill.style.transform = `scaleY(${Math.max(0.02, value)})`;
      if (tick) tick.style.bottom = `${threshold * 100}%`;
      meter.classList.toggle("is-hot", (index === 0 && (intent.mode === "ch1" || intent.mode === "both")) || (index === 1 && (intent.mode === "ch2" || intent.mode === "both")));
    });
  }

  function paintVital(intent) {
    if (!nodes.vital) return;
    const label = intent.arming && intent.mode === "rest" ? "Слышу…" : MODE_LABEL[intent.mode];
    const reserve = Math.round((1 - fatigue.value) * 5);
    const latency = ctx.profile.settings.showLatency
      ? ` · тракт ${Math.round(latencyBudgetMs(ctx.profile.settings))} мс`
      : "";
    const sign = `${label}|${reserve}|${latency}`;
    if (sign === vitalSign) return;
    vitalSign = sign;
    const pips = Array.from({ length: 5 }, (_, index) => `<i class="${index < reserve ? "is-on" : ""}"></i>`).join("");
    nodes.vital.innerHTML = `<span>${label}</span><span class="pips" title="Запас культи">${pips}</span>${latency ? `<span class="latency">${latency}</span>` : ""}`;
  }

  function paintReadout(sample, intent) {
    const node = nodes.emulator?.querySelector("#emu-readout");
    if (!node) return;
    node.textContent = `вход ${sample.ch1.toFixed(2)} / ${sample.ch2.toFixed(2)} · тракт ${intent.ch1.toFixed(2)} / ${intent.ch2.toFixed(2)} · ${MODE_LABEL[intent.mode]}`;
  }

  function showFatal(error) {
    console.error(error);
    ctx.root.innerHTML = `<section class="panel"><h1>Тракт остановился</h1><p class="prose">${escapeHtml(error?.message || "Неизвестная ошибка")}</p><p class="quiet">Обнови страницу. Прогресс в браузере сохранён.</p></section>`;
  }

  window.__spellhand = {
    setChannels(ch1, ch2) {
      source.setOverride({ ch1, ch2 });
    },
    release() {
      source.setOverride(null);
    },
    getState() {
      const total = ctx.profile.timeCriticalMs + ctx.profile.timeOtherMs;
      return {
        scene: scene?.id || null,
        critical: Boolean(scene?.critical),
        mode: lastIntent.mode,
        ch1: lastIntent.ch1,
        ch2: lastIntent.ch2,
        raw1: lastIntent.raw1,
        tDeviceMs: lastIntent.tDeviceMs,
        arming: lastIntent.arming,
        tutorialDone: ctx.profile.tutorialDone,
        rating: ctx.profile.rating,
        sparks: ctx.profile.sparks,
        fatigue: fatigue.value,
        ratio: total > 0 ? ctx.profile.timeCriticalMs / total : null,
        levels: ctx.profile.levels,
        missions: ctx.profile.missions,
      };
    },
  };

  window.addEventListener("message", (event) => {
    const data = event.data;
    if (!data || data.type !== "spellhand-emg" || !data.sample) return;
    const ch1 = Number(data.sample.ch1);
    const ch2 = Number(data.sample.ch2);
    if (!Number.isFinite(ch1) || !Number.isFinite(ch2)) return;
    source.setOverride({ ch1, ch2 });
  });

  switchTo({ id: "title", params: {} });
  requestAnimationFrame(frame);
}

async function refreshBoard() {
  try {
    const response = await fetch("/api/board", { signal: AbortSignal.timeout(800) });
    if (!response.ok) return null;
    const data = await response.json();
    return Array.isArray(data.players) ? data.players : [];
  } catch {
    return null;
  }
}

async function publishResult(result) {
  const state = window.__spellhand?.getState?.();
  if (!state) return;
  await postJson("/api/result", {
    id: loadId(),
    name: loadName(),
    rating: state.rating,
    isolation: result.isolation || 0,
    medianRt: result.medianRt || 0,
  });
}

async function publishFeedback() {
  await postJson("/api/feedback", {
    id: loadId(),
    items: loadFeedback(),
  });
}

function loadId() {
  try {
    return JSON.parse(localStorage.getItem("spellhand-profile-v1"))?.id || "local";
  } catch {
    return "local";
  }
}

function loadName() {
  try {
    return JSON.parse(localStorage.getItem("spellhand-profile-v1"))?.name || "Искра";
  } catch {
    return "Искра";
  }
}

function loadFeedback() {
  try {
    return JSON.parse(localStorage.getItem("spellhand-profile-v1"))?.feedback || [];
  } catch {
    return [];
  }
}

async function postJson(url, body) {
  try {
    await fetch(url, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(body),
      signal: AbortSignal.timeout(800),
    });
  } catch {
    /* офлайн-игра остаётся полной */
  }
}

function bindEmulatorChrome(root) {
  const toggle = root?.querySelector("#emu-toggle");
  toggle?.addEventListener("click", () => {
    root.classList.toggle("is-collapsed");
    toggle.textContent = root.classList.contains("is-collapsed") ? "Эмулятор" : "Свернуть";
  });
}

function escapeHtml(value) {
  return String(value)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;");
}
