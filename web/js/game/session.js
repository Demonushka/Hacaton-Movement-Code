import { ACHIEVEMENTS, applyMissionEvent, missionDef, noteTrial, syncAchievements } from "./rules.js";

export function recordTrial(ctx, trial) {
  ctx.profile.stats = noteTrial(ctx.profile.stats, trial);
  if (trial.success) ctx.streak += 1;
  else ctx.streak = 0;
  ctx.profile.stats.streakBest = Math.max(ctx.profile.stats.streakBest || 0, ctx.streak);
  send(ctx, { type: "trial", ...trial });
  send(ctx, { type: "streak", value: ctx.streak });
  remember(ctx, syncAchievements(ctx.profile));
}

export function recordSwitch(ctx) {
  send(ctx, { type: "switch" });
}

export function recordBand(ctx, ms) {
  send(ctx, { type: "band", ms });
}

export function recordPrecise(ctx) {
  send(ctx, { type: "precise" });
}

export function recordLevel(ctx, result) {
  send(ctx, {
    type: "level",
    passed: result.passed,
    mix: result.mix,
    fatigue: result.fatigue,
    level: result.level,
  });
  remember(ctx, syncAchievements(ctx.profile));
}

export function missionLine(profile) {
  const items = profile.missions?.items || [];
  if (!items.length) return "Цели сессии появятся в дворе академии.";
  return items
    .map((item) => {
      const def = missionDef(item.id);
      if (!def) return "";
      const mark = item.done ? "готово" : progressText(item, def);
      return `${def.title}: ${mark}`;
    })
    .filter(Boolean)
    .join(" · ");
}

export function achievementTitle(id) {
  return ACHIEVEMENTS.find((item) => item.id === id)?.title || id;
}

function progressText(item, def) {
  if (def.goal >= 1000) {
    return `${(item.progress / 1000).toFixed(1)} / ${(def.goal / 1000).toFixed(0)} с`;
  }
  return `${Math.min(def.goal, Math.round(item.progress))} / ${def.goal}`;
}

function send(ctx, event) {
  if (!ctx.profile.missions?.items) return;
  ctx.profile.missions.items = applyMissionEvent(ctx.profile.missions.items, event);
}

function remember(ctx, gained) {
  for (const id of gained) {
    if (!ctx.runGains.includes(id)) ctx.runGains.push(id);
  }
}
