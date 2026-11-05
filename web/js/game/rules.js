/** Чистые правила тренировки: их проверяет selftest, их же вызывает игра. */

export const PASS_RATE = 0.6;
export const RATING_K = 32;

export const ASK_LABEL = {
  ch1: "Сжатие",
  ch2: "Раскрытие",
  both: "Связка",
  rest: "Покой",
};

export const ASK_HINT = {
  ch1: "Только сгибатели",
  ch2: "Только разгибатели",
  both: "Обе мышцы вместе",
  rest: "Отпусти обе",
};

export const REASON_TEXT = {
  ok: "Чисто",
  rest: "Покой удержан",
  early: "Рано — дождись знака",
  late: "Поздно",
  mix: "Смешались две мышцы",
  wrong: "Другая искра",
  weak: "Ниже порога",
  false: "Лишнее напряжение",
  spill: "Сила вышла из полосы",
  single: "Нужны обе мышцы",
};

export const MISSION_POOL = [
  {
    id: "clean",
    title: "Чистые искры",
    detail: "8 одиночных попаданий без смешения",
    goal: 8,
    event: "success-single",
  },
  {
    id: "fast",
    title: "Быстрый отклик",
    detail: "5 команд быстрее 700 мс",
    goal: 5,
    event: "fast",
  },
  {
    id: "quiet",
    title: "Тихая ладонь",
    detail: "10 секунд чистого покоя в заданиях",
    goal: 10000,
    event: "rest-ms",
  },
  {
    id: "bowl",
    title: "Ровная чаша",
    detail: "6 секунд силы внутри полосы",
    goal: 6000,
    event: "band-ms",
    needs: 2,
  },
  {
    id: "switch",
    title: "Смена хвата",
    detail: "6 быстрых переключений",
    goal: 6,
    event: "switch",
    needs: 3,
  },
  {
    id: "lowmix",
    title: "Без двойной искры",
    detail: "Пройти уровень не больше чем с одним смешением",
    goal: 1,
    event: "level-lowmix",
  },
  {
    id: "precise",
    title: "Точная сила",
    detail: "3 удержания в узкой полосе",
    goal: 3,
    event: "precise",
    needs: 2,
  },
  {
    id: "combo",
    title: "Серия",
    detail: "5 верных команд подряд",
    goal: 5,
    event: "streak",
  },
  {
    id: "spare",
    title: "Береги культю",
    detail: "Закончить уровень, сохранив больше половины запаса",
    goal: 1,
    event: "level-fresh",
  },
  {
    id: "four",
    title: "Четыре команды",
    detail: "За сессию дать покой, сжатие, раскрытие и связку",
    goal: 4,
    event: "states",
  },
  {
    id: "noearly",
    title: "Не заранее",
    detail: "6 окон без раннего напряжения",
    goal: 6,
    event: "noearly",
  },
  {
    id: "chapter",
    title: "Двор академии",
    detail: "Закрыть любой двор с зачётом",
    goal: 1,
    event: "level-pass",
  },
];

export const ACHIEVEMENTS = [
  { id: "first-rest", title: "Тихая искра", text: "Первый осознанный покой" },
  { id: "first-clean", title: "Одна мышца", text: "Первая чистая изолированная команда" },
  { id: "bowl", title: "Ровная ладонь", text: "Чаша Росы принята" },
  { id: "duel", title: "Быстрее тени", text: "Дуэль теней зачтена" },
  { id: "link", title: "Связка по просьбе", text: "Осознанная команда двумя каналами" },
  { id: "fresh", title: "Без лишнего усилия", text: "Уровень закрыт с запасом сил" },
  { id: "all-levels", title: "Три двора", text: "Пройден основной путь академии" },
  { id: "missions", title: "День ученика", text: "Закрыты цели сессии" },
  { id: "rating", title: "Голос в книге", text: "Рейтинг 1100 или выше" },
  { id: "streak", title: "Пять подряд", text: "Серия из пяти чистых команд" },
];

export const ACADEMY_RIVALS = [
  { name: "Новичок Рим", rating: 900, isolation: 0.62, medianRt: 900 },
  { name: "Ученица Нора", rating: 1000, isolation: 0.74, medianRt: 720 },
  { name: "Страж Порога", rating: 1150, isolation: 0.82, medianRt: 560 },
  { name: "Садовница Чаши", rating: 1300, isolation: 0.88, medianRt: 480 },
  { name: "Тень Элари", rating: 1500, isolation: 0.93, medianRt: 390 },
];

const THRESHOLD_PATTERNS = {
  1: ["ch1", "ch1", "ch2", "ch2", "rest", "ch1", "ch2", "rest", "ch1", "ch2"],
  2: ["ch1", "ch2", "ch1", "rest", "ch2", "ch2", "ch1", "rest", "ch2", "ch1"],
  3: ["ch1", "ch2", "rest", "ch1", "ch2", "both", "ch2", "ch1", "rest", "ch1"],
  4: ["ch2", "ch1", "ch2", "both", "rest", "ch1", "ch2", "ch1", "ch2", "rest"],
  5: ["ch1", "both", "ch2", "ch1", "rest", "ch2", "ch1", "both", "ch2", "rest"],
};

const DUEL_PATTERNS = {
  1: ["ch1", "ch2", "ch1", "rest", "ch2", "ch1", "ch2", "rest", "ch1", "ch2", "both"],
  2: ["ch1", "ch2", "ch2", "rest", "ch1", "ch2", "ch1", "rest", "ch2", "ch1", "both"],
  3: ["ch1", "ch1", "ch2", "rest", "ch2", "ch1", "both", "ch2", "rest", "ch1", "both"],
  4: ["ch2", "ch2", "ch1", "rest", "ch1", "ch1", "ch2", "rest", "both", "ch2", "both"],
  5: ["ch1", "ch2", "ch2", "ch1", "rest", "both", "ch1", "ch2", "rest", "ch2", "both"],
};

export function clamp(value, min, max) {
  return Math.min(max, Math.max(min, value));
}

export function difficultyIndex(difficulty) {
  return clamp(Math.round(difficulty || 1), 1, 5);
}

export function trialTiming(difficulty) {
  const index = difficultyIndex(difficulty) - 1;
  return {
    telegraphMs: [650, 560, 480, 420, 360][index],
    windowMs: [1900, 1650, 1400, 1200, 1050][index],
    feedbackMs: 780,
  };
}

export function bowlPlan(difficulty) {
  const index = difficultyIndex(difficulty) - 1;
  const half = [0.16, 0.14, 0.12, 0.1, 0.08][index];
  const needMs = [2000, 2300, 2600, 3000, 3400][index];
  const center = 0.55;
  const band = (channel, scale) => ({
    channel,
    low: center - half * scale,
    high: center + half * scale,
    needMs,
    limitMs: Math.round(needMs * 2.4),
  });
  return [band(1, 1), band(2, 1), band(1, 0.85)];
}

export function buildThresholdAsks(difficulty) {
  return THRESHOLD_PATTERNS[difficultyIndex(difficulty)].slice();
}

export function buildDuelAsks(difficulty) {
  return DUEL_PATTERNS[difficultyIndex(difficulty)].slice();
}

export function isolationScore(ask, ch1, ch2) {
  if (ask === "rest") return 1;
  if (ask === "both") {
    const hi = Math.max(ch1, ch2, 0.001);
    return clamp(Math.min(ch1, ch2) / hi, 0, 1);
  }
  const primary = ask === "ch1" ? ch1 : ch2;
  const other = ask === "ch1" ? ch2 : ch1;
  if (primary < 0.05) return 0;
  return clamp(1 - other / primary, 0, 1);
}

export function evaluateWindow({ ask, mode, ch1, ch2, threshold }) {
  const otherHigh =
    (ask === "ch1" && ch2 >= threshold) || (ask === "ch2" && ch1 >= threshold);
  const isolation = isolationScore(ask, ch1, ch2);
  if (ask === "rest") {
    if (mode === "rest") return { success: true, reason: "rest", mix: false, isolation: 1 };
    return { success: false, reason: "false", mix: mode === "both", isolation: 0 };
  }
  if (otherHigh && ask !== "both") {
    return { success: false, reason: "mix", mix: true, isolation };
  }
  if (mode === ask) return { success: true, reason: "ok", mix: false, isolation };
  if (mode === "rest") return { success: false, reason: "weak", mix: false, isolation: 0 };
  return { success: false, reason: "wrong", mix: mode === "both", isolation };
}

export function median(values) {
  if (!values.length) return null;
  const sorted = values.slice().sort((a, b) => a - b);
  const mid = Math.floor(sorted.length / 2);
  return sorted.length % 2 ? sorted[mid] : (sorted[mid - 1] + sorted[mid]) / 2;
}

export function average(values) {
  if (!values.length) return null;
  return values.reduce((sum, value) => sum + value, 0) / values.length;
}

export function sparksForTrial(trial, windowMs) {
  if (!trial.success) return 0;
  if (trial.ask === "rest") return 70;
  const speed =
    trial.reactionMs == null || !windowMs
      ? 0.7
      : 0.45 + 0.55 * clamp(1 - trial.reactionMs / windowMs, 0, 1);
  return Math.round(80 + 50 * (trial.isolation || 0) * speed);
}

export function summarizeTrials(results, { level, difficulty, fatigue, windowMs }) {
  const successes = results.filter((trial) => trial.success);
  const successRate = results.length ? successes.length / results.length : 0;
  const isolations = successes
    .map((trial) => trial.isolation)
    .filter((value) => value != null);
  const reactions = successes
    .filter((trial) => trial.ask !== "rest" && trial.reactionMs != null)
    .map((trial) => trial.reactionMs);
  const sparks = results.reduce((sum, trial) => sum + sparksForTrial(trial, windowMs), 0);
  const fatigueFactor = 1 - 0.25 * clamp(fatigue || 0, 0, 1);
  return {
    level,
    difficulty,
    trials: results.length,
    successes: successes.length,
    successRate,
    isolation: average(isolations),
    medianRt: median(reactions),
    mix: results.filter((trial) => trial.reason === "mix").length,
    early: results.filter((trial) => trial.reason === "early").length,
    late: results.filter((trial) => trial.reason === "late").length,
    wrong: results.filter((trial) => trial.reason === "wrong").length,
    weak: results.filter((trial) => trial.reason === "weak").length,
    falseTriggers: results.filter((trial) => trial.reason === "false").length,
    fatigue: fatigue || 0,
    sparks: Math.round(sparks * fatigueFactor),
    passed: results.length > 0 && successRate >= PASS_RATE,
  };
}

export function nextDifficulty(current, successRate) {
  let difficulty = difficultyIndex(current);
  if (successRate >= 0.85) difficulty += 1;
  else if (successRate < 0.5) difficulty -= 1;
  return difficultyIndex(difficulty);
}

export function applyFeedbackDifficulty(current, feedback) {
  let difficulty = difficultyIndex(current);
  if (feedback === "easy") difficulty += 1;
  if (feedback === "hard") difficulty -= 1;
  return difficultyIndex(difficulty);
}

export function expectedScore(player, opponent) {
  return 1 / (1 + 10 ** ((opponent - player) / 400));
}

export function updateRating(player, opponent, performance) {
  const expected = expectedScore(player, opponent);
  return Math.round(player + RATING_K * (performance - expected));
}

export function performanceAgainst(result, rival) {
  if (!result.passed) return 0.35;
  const isoOk = result.isolation == null ? true : result.isolation >= rival.isolation - 0.001;
  const rtOk = result.medianRt == null ? true : result.medianRt <= rival.medianRt;
  if (isoOk && rtOk) return clamp(0.82 + 0.18 * result.successRate, 0, 1);
  if (isoOk || rtOk) return 0.62;
  return 0.55;
}

export function pickRival(playerRating, rivals) {
  if (!rivals.length) return null;
  const sorted = rivals.slice().sort((a, b) => a.rating - b.rating);
  return sorted.find((rival) => rival.rating >= playerRating) || sorted[sorted.length - 1];
}

export function rankTitle(rating) {
  if (rating >= 1800) return "Наследник Элари";
  if (rating >= 1600) return "Дуэлянт теней";
  if (rating >= 1400) return "Мастер чаши";
  if (rating >= 1200) return "Хранитель порога";
  if (rating >= 1050) return "Ученик каналов";
  return "Новая искра";
}

export function highestPlayable(profile) {
  if (!profile.tutorialDone) return 0;
  if (profile.levels[2]?.clears > 0) return 3;
  if (profile.levels[1]?.clears > 0) return 2;
  return 1;
}

export function canPlay(level, profile) {
  if (!profile.tutorialDone) return false;
  if (level === 1) return true;
  return (profile.levels[level - 1]?.clears || 0) > 0;
}

export function rollMissions(unlockedLevel, rng, count = 2) {
  const level = Math.max(1, unlockedLevel || 1);
  const pool = MISSION_POOL.filter((mission) => (mission.needs || 1) <= level);
  const bag = pool.slice();
  for (let i = bag.length - 1; i > 0; i -= 1) {
    const j = Math.floor(rng() * (i + 1));
    [bag[i], bag[j]] = [bag[j], bag[i]];
  }
  return bag.slice(0, Math.min(count, bag.length)).map((mission) => ({
    id: mission.id,
    progress: 0,
    done: false,
    seen: [],
  }));
}

export function missionDef(id) {
  return MISSION_POOL.find((mission) => mission.id === id);
}

export function applyMissionEvent(items, event) {
  return items.map((item) => {
    if (item.done) return item;
    const def = missionDef(item.id);
    if (!def) return item;
    const next = { ...item, seen: item.seen ? item.seen.slice() : [] };
    let progress = next.progress;
    switch (def.event) {
      case "success-single":
        if (
          event.type === "trial" &&
          event.success &&
          (event.ask === "ch1" || event.ask === "ch2") &&
          !event.mix
        ) {
          progress += 1;
        }
        break;
      case "fast":
        if (
          event.type === "trial" &&
          event.success &&
          event.ask !== "rest" &&
          event.reactionMs != null &&
          event.reactionMs < 700
        ) {
          progress += 1;
        }
        break;
      case "rest-ms":
        if (event.type === "trial" && event.ask === "rest" && event.success) {
          progress += event.windowMs || 0;
        }
        break;
      case "band-ms":
        if (event.type === "band") progress += event.ms || 0;
        break;
      case "switch":
        if (event.type === "switch") progress += 1;
        break;
      case "level-lowmix":
        if (event.type === "level" && event.passed && event.mix <= 1) progress = 1;
        break;
      case "precise":
        if (event.type === "precise") progress += 1;
        break;
      case "streak":
        if (event.type === "streak") progress = Math.max(progress, event.value || 0);
        break;
      case "level-fresh":
        if (event.type === "level" && event.passed && event.fatigue < 0.5) progress = 1;
        break;
      case "states":
        if (
          event.type === "trial" &&
          event.success &&
          ["rest", "ch1", "ch2", "both"].includes(event.ask) &&
          !next.seen.includes(event.ask)
        ) {
          next.seen.push(event.ask);
          progress = next.seen.length;
        }
        break;
      case "noearly":
        if (event.type === "trial" && !event.early) progress += 1;
        break;
      case "level-pass":
        if (event.type === "level" && event.passed) progress = 1;
        break;
      default:
        break;
    }
    next.progress = Math.min(def.goal, progress);
    next.done = next.progress >= def.goal;
    return next;
  });
}

export function noteTrial(stats, trial) {
  const next = { ...stats };
  next.trials += 1;
  if (trial.success) next.successes += 1;
  if (trial.success && (trial.ask === "ch1" || trial.ask === "ch2") && !trial.mix) {
    next.isolated += 1;
  }
  if (trial.success && trial.ask === "rest") next.rests += 1;
  if (trial.success && trial.ask === "both") next.boths += 1;
  if (trial.reason === "mix") next.mix += 1;
  if (trial.reason === "early") next.early += 1;
  if (trial.reason === "late") next.late += 1;
  if (trial.reason === "wrong") next.wrong += 1;
  if (trial.reason === "weak") next.weak += 1;
  if (trial.reason === "false") next.falseTriggers += 1;
  return next;
}

export function syncAchievements(profile) {
  const checks = [
    ["first-rest", profile.stats.rests > 0],
    ["first-clean", profile.stats.isolated > 0],
    ["bowl", profile.levels[2]?.clears > 0],
    ["duel", profile.levels[3]?.clears > 0],
    ["link", profile.stats.boths > 0],
    ["fresh", profile.stats.freshClears > 0],
    [
      "all-levels",
      profile.levels[1]?.clears > 0 &&
        profile.levels[2]?.clears > 0 &&
        profile.levels[3]?.clears > 0,
    ],
    [
      "missions",
      Boolean(profile.missions?.items?.length) &&
        profile.missions.items.every((item) => item.done),
    ],
    ["rating", profile.rating >= 1100],
    ["streak", profile.stats.streakBest >= 5],
  ];
  const gained = [];
  for (const [id, ok] of checks) {
    if (ok && !profile.achievements.includes(id)) {
      profile.achievements.push(id);
      gained.push(id);
    }
  }
  return gained;
}

export function createFatigue() {
  let value = 0;
  return {
    get value() {
      return value;
    },
    push(ch1, ch2, dtMs, resting) {
      const load = (ch1 + ch2) * 0.000045 * dtMs;
      const recover = (resting ? 0.00011 : 0.000025) * dtMs;
      value = clamp(value + load - recover, 0, 1);
      return value;
    },
    reset() {
      value = 0;
    },
  };
}

export function learnSummary(profile) {
  const avg = (list) => (list && list.length ? average(list) : null);
  return {
    isolation: avg(profile.learn.isolation),
    reaction: avg(profile.learn.reaction),
    holdErr: avg(profile.learn.holdErr),
    switchMs: avg(profile.learn.switchMs),
  };
}

export function pushLearn(profile, sample) {
  const cap = (list, value) => {
    if (value == null || !Number.isFinite(value)) return;
    list.push(value);
    while (list.length > 30) list.shift();
  };
  cap(profile.learn.isolation, sample.isolation);
  cap(profile.learn.reaction, sample.reaction);
  cap(profile.learn.holdErr, sample.holdErr);
  cap(profile.learn.switchMs, sample.switchMs);
}

export function localDay(date = new Date()) {
  const month = String(date.getMonth() + 1).padStart(2, "0");
  const day = String(date.getDate()).padStart(2, "0");
  return `${date.getFullYear()}-${month}-${day}`;
}

export function mulberry32(seed) {
  let state = seed >>> 0;
  return function rng() {
    state = (state + 0x6d2b79f5) >>> 0;
    let t = Math.imul(state ^ (state >>> 15), 1 | state);
    t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
    return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
  };
}

export function hashString(text) {
  let hash = 2166136261;
  for (let i = 0; i < text.length; i += 1) {
    hash ^= text.charCodeAt(i);
    hash = Math.imul(hash, 16777619);
  }
  return hash >>> 0;
}

export function formatPct(value) {
  if (value == null || !Number.isFinite(value)) return "—";
  return `${Math.round(value * 100)}%`;
}

export function formatMs(value) {
  if (value == null || !Number.isFinite(value)) return "—";
  return `${Math.round(value)} мс`;
}

export function fatigueLabel(value) {
  if (value < 0.34) return "ровный";
  if (value < 0.62) return "есть усталость";
  return "мало";
}
