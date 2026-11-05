import { DEFAULT_CONFIG, createProcessor, latencyBudgetMs, measureStepLatency } from "./emg/processor.js";
import { defaultProfile } from "./game/profile.js";
import {
  applyFeedbackDifficulty,
  applyMissionEvent,
  buildDuelAsks,
  buildThresholdAsks,
  canPlay,
  evaluateWindow,
  expectedScore,
  missionDef,
  mulberry32,
  nextDifficulty,
  rollMissions,
  summarizeTrials,
  syncAchievements,
  updateRating,
} from "./game/rules.js";
import { createTrialRunner } from "./game/trials.js";

const checks = [];

function check(name, ok) {
  checks.push({ name, ok: Boolean(ok) });
}

const step = measureStepLatency(DEFAULT_CONFIG);
check("ступенька укладывается в 100 мс", step != null && step <= 100 && step >= DEFAULT_CONFIG.holdMs);
check("бюджет по умолчанию меньше 100 мс", latencyBudgetMs(DEFAULT_CONFIG) < 100);

{
  const processor = createProcessor();
  let latched = false;
  for (let t = 0; t <= 220; t += 5) {
    const on = t >= 20 && t < 40;
    const out = processor.push({ tDeviceMs: t, ch1: on ? 1 : 0, ch2: 0 });
    if (out.mode !== "rest") latched = true;
  }
  check("всплеск короче окна не становится командой", !latched);
}

{
  const processor = createProcessor();
  let sawSingle = false;
  let sawBoth = false;
  let bothAt = null;
  for (let t = 0; t <= 220; t += 5) {
    const out = processor.push({ tDeviceMs: t, ch1: 1, ch2: 1 });
    if (out.mode === "ch1" || out.mode === "ch2") sawSingle = true;
    if (out.mode === "both" && bothAt == null) bothAt = t;
    if (out.mode === "both") sawBoth = true;
  }
  check("связка не проходит через одиночный канал", sawBoth && !sawSingle);
  check("связка тоже быстрее 100 мс", bothAt != null && bothAt <= 100);
}

{
  const processor = createProcessor();
  let max = 0;
  for (let t = 0; t <= 300; t += 10) {
    const out = processor.push({ tDeviceMs: t, ch1: 0.04, ch2: 0 });
    max = Math.max(max, out.ch1);
  }
  check("мёртвая зона гасит слабый шум", max === 0);
}

{
  const processor = createProcessor();
  let t = 0;
  let latched = null;
  for (; t <= 300; t += 5) {
    const out = processor.push({ tDeviceMs: t, ch1: 1, ch2: 0 });
    if (out.mode === "ch1") {
      latched = out;
      break;
    }
  }
  const late = processor.push({ tDeviceMs: t + 250, ch1: 1, ch2: 0 });
  check("после паузы дольше 200 мс команда отпускается", latched && late.mode === "rest" && late.ch1 < 0.5);
}

check(
  "чистый канал засчитывается",
  evaluateWindow({ ask: "ch1", mode: "ch1", ch1: 0.8, ch2: 0.05, threshold: 0.32 }).success,
);
check(
  "смешение не засчитывается",
  evaluateWindow({ ask: "ch1", mode: "ch1", ch1: 0.8, ch2: 0.4, threshold: 0.32 }).reason === "mix",
);
check("равные рейтинги делят ожидание пополам", Math.abs(expectedScore(1000, 1000) - 0.5) < 1e-9);
check("победа над равным даёт +16", updateRating(1000, 1000, 1) === 1016);

{
  const first = rollMissions(1, mulberry32(7), 2).map((item) => item.id);
  const second = rollMissions(1, mulberry32(7), 2).map((item) => item.id);
  check("цели сессии устойчивы к обновлению страницы", first.join() === second.join());
  check(
    "в первом дворе нет целей чаши и дуэли",
    first.every((id) => !["bowl", "switch", "precise"].includes(id)),
  );
}

{
  let items = [{ id: "clean", progress: 0, done: false, seen: [] }];
  items = applyMissionEvent(items, { type: "trial", success: true, ask: "ch1", mix: false, early: false });
  check("чистая искра двигает миссию", items[0].progress === 1 && missionDef("clean"));
}

{
  const results = Array.from({ length: 10 }, (_, index) => ({
    success: index < 6,
    ask: "ch1",
    isolation: 0.9,
    reactionMs: 400,
    reason: index < 6 ? "ok" : "late",
    early: false,
    mix: false,
  }));
  const summary = summarizeTrials(results, { level: 1, difficulty: 1, fatigue: 0.2, windowMs: 1900 });
  check("шесть из десяти открывают печать", summary.passed && summary.successes === 6);
  const fail = summarizeTrials(results.slice(0, 5).map((item, index) => ({ ...item, success: index < 2 })), {
    level: 1,
    difficulty: 1,
    fatigue: 0,
    windowMs: 1900,
  });
  check("меньше шести печатей двор не сдан", fail.passed === false);
}

check("уровень 1 закрыт до урока", canPlay(1, { tutorialDone: false, levels: { 1: { clears: 0 } } }) === false);
check("после урока открыт первый двор", canPlay(1, { tutorialDone: true, levels: { 1: { clears: 0 }, 2: { clears: 0 } } }));
check("второй двор ждёт зачёт первого", canPlay(2, { tutorialDone: true, levels: { 1: { clears: 0 } } }) === false);
check("удачная серия повышает сложность", nextDifficulty(1, 0.9) === 2);
check("срыв на лёгком не опускает ниже единицы", nextDifficulty(1, 0.2) === 1);
check("оценка «тяжело» снижает сложность", applyFeedbackDifficulty(3, "hard") === 2);
check("в первом дворе нет связки", !buildThresholdAsks(1).includes("both") && buildThresholdAsks(1).includes("rest"));
check("дуэль заканчивается связкой", buildDuelAsks(1).at(-1) === "both");

{
  const runner = createTrialRunner({
    asks: ["ch1"],
    timing: { telegraphMs: 100, windowMs: 400, feedbackMs: 40 },
    threshold: () => 0.32,
  });
  runner.update(16, { mode: "rest", ch1: 0, ch2: 0 });
  runner.update(100, { mode: "rest", ch1: 0, ch2: 0 });
  const trial = runner.update(40, { mode: "ch1", ch1: 0.8, ch2: 0.04 });
  check("окно принимает изолированное сжатие", trial?.success && trial.reason === "ok");
}

{
  const runner = createTrialRunner({
    asks: ["ch2"],
    timing: { telegraphMs: 100, windowMs: 400, feedbackMs: 40 },
    threshold: () => 0.32,
  });
  runner.update(16, { mode: "rest", ch1: 0, ch2: 0 });
  runner.update(40, { mode: "ch1", ch1: 0.8, ch2: 0 });
  const trial = runner.update(70, { mode: "ch1", ch1: 0.8, ch2: 0 });
  check("раннее напряжение срывает печать", trial?.reason === "early");
}

{
  const profile = defaultProfile();
  profile.stats.rests = 1;
  const gained = syncAchievements(profile);
  check("покой открывает отличие", gained.includes("first-rest"));
}

const failed = checks.filter((item) => !item.ok);
const root = document.querySelector("#out");
if (root) {
  root.innerHTML = checks
    .map((item) => `<li class="${item.ok ? "ok" : "bad"}">${item.ok ? "да" : "нет"} — ${item.name}</li>`)
    .join("");
}
document.title = failed.length ? `SELFTEST FAIL ${failed.length}` : "SELFTEST PASS";
const summary = document.querySelector("#summary");
if (summary) summary.textContent = document.title;
