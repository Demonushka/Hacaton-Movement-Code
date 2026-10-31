import { DEFAULT_CONFIG } from "../emg/processor.js";
import {
  applyFeedbackDifficulty,
  canPlay,
  hashString,
  highestPlayable,
  localDay,
  mulberry32,
  nextDifficulty,
  performanceAgainst,
  pushLearn,
  rollMissions,
  syncAchievements,
  updateRating,
} from "./rules.js";

const KEY = "spellhand-profile-v1";

export function defaultStats() {
  return {
    trials: 0,
    successes: 0,
    isolated: 0,
    rests: 0,
    boths: 0,
    mix: 0,
    early: 0,
    late: 0,
    wrong: 0,
    weak: 0,
    falseTriggers: 0,
    streakBest: 0,
    freshClears: 0,
  };
}

export function defaultSettings() {
  return {
    threshold: DEFAULT_CONFIG.threshold,
    holdMs: DEFAULT_CONFIG.holdMs,
    releaseMs: DEFAULT_CONFIG.releaseMs,
    deadZone: DEFAULT_CONFIG.deadZone,
    smoothTauMs: DEFAULT_CONFIG.smoothTauMs,
    maxSlewPerMs: DEFAULT_CONFIG.maxSlewPerMs,
    hysteresis: DEFAULT_CONFIG.hysteresis,
    volume: 0.4,
    emulatorNoise: 0,
    showLatency: false,
  };
}

export function defaultProfile() {
  return {
    v: 1,
    id: createId(),
    name: `Искра-${1000 + Math.floor(Math.random() * 9000)}`,
    created: Date.now(),
    tutorialDone: false,
    memoryOnly: false,
    calibration: { baseline: [0, 0], mvc: [1, 1], ready: false },
    settings: defaultSettings(),
    levels: {
      1: { clears: 0, best: 0, difficulty: 1 },
      2: { clears: 0, best: 0, difficulty: 1 },
      3: { clears: 0, best: 0, difficulty: 1 },
    },
    sparks: 0,
    rating: 1000,
    achievements: [],
    days: [],
    missions: null,
    history: [],
    feedback: [],
    challenge: null,
    timeCriticalMs: 0,
    timeOtherMs: 0,
    learn: { isolation: [], reaction: [], holdErr: [], switchMs: [] },
    stats: defaultStats(),
  };
}

export function loadProfile() {
  try {
    const raw = localStorage.getItem(KEY);
    if (!raw) return defaultProfile();
    return normalizeProfile(JSON.parse(raw));
  } catch {
    const profile = defaultProfile();
    profile.memoryOnly = true;
    return profile;
  }
}

export function saveProfile(profile) {
  if (profile.memoryOnly) return;
  try {
    localStorage.setItem(KEY, JSON.stringify(profile));
  } catch {
    profile.memoryOnly = true;
  }
}

export function resetProfile() {
  const fresh = defaultProfile();
  fresh.memoryOnly = false;
  try {
    localStorage.removeItem(KEY);
  } catch {
    fresh.memoryOnly = true;
  }
  return fresh;
}

export function ensureSession(profile) {
  const today = localDay();
  const unlocked = Math.max(1, highestPlayable(profile));
  if (!profile.missions || profile.missions.day !== today) {
    const seed = hashString(`${profile.id}:${today}`);
    profile.missions = {
      day: today,
      items: rollMissions(unlocked, mulberry32(seed), 2),
    };
    if (!profile.days.includes(today)) profile.days.push(today);
  }
  return profile.missions;
}

export function rerollSession(profile) {
  const seed = hashString(`${profile.id}:${localDay()}:${Date.now()}`);
  profile.missions = {
    day: localDay(),
    items: rollMissions(Math.max(1, highestPlayable(profile)), mulberry32(seed), 2),
  };
}

export function commitLevel(profile, result, rival) {
  const before = profile.rating;
  const performance = performanceAgainst(result, rival);
  profile.rating = Math.max(600, updateRating(profile.rating, rival.rating, performance));
  profile.sparks += result.sparks;
  const slot = profile.levels[result.level];
  if (result.passed) slot.clears += 1;
  slot.best = Math.max(slot.best || 0, result.sparks);
  slot.difficulty = nextDifficulty(slot.difficulty, result.successRate, null);
  if (result.passed && result.fatigue < 0.5) profile.stats.freshClears += 1;
  pushLearn(profile, {
    isolation: result.isolation,
    reaction: result.medianRt,
    holdErr: result.holdErr,
    switchMs: result.switchMs,
  });
  profile.history.push({
    at: Date.now(),
    level: result.level,
    passed: result.passed,
    successRate: result.successRate,
    isolation: result.isolation,
    medianRt: result.medianRt,
    sparks: result.sparks,
    fatigue: result.fatigue,
    difficulty: result.difficulty,
  });
  if (profile.history.length > 40) profile.history.shift();
  profile.challenge = null;
  const gained = syncAchievements(profile);
  return { before, after: profile.rating, performance, gained, rival };
}

export function applyLoadFeedback(profile, level, load) {
  const slot = profile.levels[level];
  if (!slot) return;
  slot.difficulty = applyFeedbackDifficulty(slot.difficulty, load);
}

export function normalizeProfile(data) {
  const base = defaultProfile();
  if (!data || typeof data !== "object") return base;
  base.id = typeof data.id === "string" ? data.id.slice(0, 64) : base.id;
  base.name = typeof data.name === "string" && data.name.trim() ? data.name.slice(0, 32) : base.name;
  base.created = Number.isFinite(data.created) ? data.created : base.created;
  base.tutorialDone = Boolean(data.tutorialDone);
  base.sparks = Number.isFinite(data.sparks) ? data.sparks : 0;
  base.rating = Number.isFinite(data.rating) ? data.rating : 1000;
  base.achievements = Array.isArray(data.achievements) ? data.achievements.filter((id) => typeof id === "string") : [];
  base.days = Array.isArray(data.days) ? data.days.filter((day) => typeof day === "string") : [];
  base.history = Array.isArray(data.history) ? data.history.slice(-40) : [];
  base.feedback = Array.isArray(data.feedback) ? data.feedback.slice(-100) : [];
  base.timeCriticalMs = Number.isFinite(data.timeCriticalMs) ? data.timeCriticalMs : 0;
  base.timeOtherMs = Number.isFinite(data.timeOtherMs) ? data.timeOtherMs : 0;
  base.challenge = data.challenge || null;
  base.missions = data.missions || null;
  base.settings = { ...base.settings, ...(data.settings || {}) };
  base.calibration = {
    baseline: pair(data.calibration?.baseline, [0, 0]),
    mvc: pair(data.calibration?.mvc, [1, 1]),
    ready: Boolean(data.calibration?.ready),
  };
  base.learn = {
    isolation: numList(data.learn?.isolation),
    reaction: numList(data.learn?.reaction),
    holdErr: numList(data.learn?.holdErr),
    switchMs: numList(data.learn?.switchMs),
  };
  base.stats = { ...base.stats, ...(data.stats || {}) };
  for (const level of [1, 2, 3]) {
    base.levels[level] = { ...base.levels[level], ...(data.levels?.[level] || {}) };
  }
  return base;
}

function pair(value, fallback) {
  if (!Array.isArray(value) || value.length < 2) return fallback.slice();
  return [Number(value[0]) || 0, Number(value[1]) || 0];
}

function numList(value) {
  if (!Array.isArray(value)) return [];
  return value.filter((item) => Number.isFinite(item)).slice(-30);
}

function createId() {
  if (globalThis.crypto?.randomUUID) return crypto.randomUUID();
  return `spark-${Date.now()}-${Math.floor(Math.random() * 1e6)}`;
}

export { canPlay };
