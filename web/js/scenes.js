import { latencyBudgetMs, measureStepLatency } from "./emg/processor.js";
import {
  ACADEMY_RIVALS,
  ASK_HINT,
  ASK_LABEL,
  REASON_TEXT,
  bowlPlan,
  buildDuelAsks,
  buildThresholdAsks,
  canPlay,
  fatigueLabel,
  formatMs,
  formatPct,
  isolationScore,
  learnSummary,
  missionDef,
  pickRival,
  rankTitle,
  summarizeTrials,
  trialTiming,
} from "./game/rules.js";
import {
  achievementTitle,
  missionLine,
  recordBand,
  recordLevel,
  recordPrecise,
  recordSwitch,
  recordTrial,
} from "./game/session.js";
import { applyLoadFeedback, commitLevel, ensureSession, rerollSession } from "./game/profile.js";
import { createList, createPulse, createTrialRunner } from "./game/trials.js";
import { CODEX, EPILOGUE, GAME_TITLE, LEVELS, TRANSFER, TUTORIAL_TALKS, codexUnlocked } from "./game/story.js";

const RING = 2 * Math.PI * 52;

export function createScene(id, ctx, params = {}) {
  const scenes = {
    title: createTitle,
    hub: createHub,
    settings: createSettings,
    codex: createCodex,
    arena: createArena,
    tutorial: createTutorial,
    threshold: createThreshold,
    bowl: createBowl,
    duel: createDuel,
    results: createResults,
  };
  const scene = scenes[id](ctx, params);
  scene.enter?.();
  return scene;
}

function createTitle(ctx) {
  const items = () => [
    {
      id: "enter",
      label: ctx.profile.tutorialDone ? "Вернуться во двор" : "Начать урок",
    },
    { id: "settings", label: "Настройки стенда" },
    { id: "codex", label: "Как устроены команды" },
  ];
  const list = createList(items());
  let signature = "";
  return {
    id: "title",
    critical: false,
    enter() {
      ctx.visual.mood = "title";
      ctx.visual.side = null;
      ctx.clearBand();
    },
    update(_dt, intent) {
      const pulse = list.update(intent.mode);
      if (pulse === "next") ctx.audio.play("next");
      if (pulse === "confirm") {
        ctx.audio.play("confirm");
        const item = items()[list.index];
        if (item.id === "enter") ctx.go(ctx.profile.tutorialDone ? "hub" : "tutorial");
        if (item.id === "settings") ctx.go("settings", { back: "title" });
        if (item.id === "codex") ctx.go("codex", { back: "title" });
      }
      const sign = `${list.index}|${list.needsRelease}|${ctx.profile.tutorialDone}`;
      if (sign === signature) return;
      signature = sign;
      ctx.root.innerHTML = panel(`
        <p class="kicker">Академия Каналов</p>
        <h1>${GAME_TITLE}</h1>
        <p class="lead">Две мышцы спорят — протез молчит. Одна говорит ясно — открывается двор.</p>
        ${menu(items(), list.index)}
        ${foot("Сжатие — выбор. Раскрытие — дальше.", list.needsRelease)}
        <p class="quiet">Тренажёр команд бионического протеза. Не медицинское изделие и не замена реабилитации.</p>
        ${ctx.profile.memoryOnly ? `<p class="quiet">Прогресс этой вкладки не сохранится.</p>` : ""}
      `);
      ctx.say(`${GAME_TITLE}. ${items()[list.index].label}`);
    },
  };
}

function createHub(ctx) {
  const items = () => {
    const levels = [1, 2, 3].map((level) => {
      const open = canPlay(level, ctx.profile);
      const slot = ctx.profile.levels[level];
      return {
        id: `l${level}`,
        label: LEVELS[level].title,
        note: open ? `сложность ${slot.difficulty} · зачётов ${slot.clears}` : "следующий двор",
        disabled: !open,
        level,
      };
    });
    return [
      ...levels,
      { id: "codex", label: "Кодекс" },
      { id: "arena", label: "Книга искр" },
      { id: "settings", label: "Настройки" },
      { id: "session", label: "Новая сессия" },
      { id: "tutorial", label: "Повторить урок" },
    ];
  };
  const list = createList(items());
  let signature = "";
  return {
    id: "hub",
    critical: false,
    enter() {
      ctx.visual.mood = "hub";
      ctx.visual.side = null;
      ctx.clearBand();
      ensureSession(ctx.profile);
      ctx.save();
    },
    update(_dt, intent) {
      const pulse = list.update(intent.mode);
      if (pulse === "next") ctx.audio.play("next");
      if (pulse === "back") ctx.go("title");
      if (pulse === "confirm") {
        ctx.audio.play("confirm");
        const item = items()[list.index];
        if (item.disabled) ctx.say("Этот двор откроется после предыдущей печати.");
        else if (item.level === 1) ctx.go("threshold");
        else if (item.level === 2) ctx.go("bowl");
        else if (item.level === 3) ctx.go("duel");
        else if (item.id === "codex") ctx.go("codex", { back: "hub" });
        else if (item.id === "arena") ctx.go("arena");
        else if (item.id === "settings") ctx.go("settings", { back: "hub" });
        else if (item.id === "tutorial") ctx.go("tutorial");
        else if (item.id === "session") {
          rerollSession(ctx.profile);
          ctx.save();
          signature = "";
          ctx.say("Новые цели сессии.");
        }
      }
      const sign = `${list.index}|${list.needsRelease}|${ctx.profile.sparks}|${ctx.profile.rating}|${missionLine(ctx.profile)}`;
      if (sign === signature) return;
      signature = sign;
      const learn = learnSummary(ctx.profile);
      ctx.root.innerHTML = panel(`
        <p class="kicker">${esc(rankTitle(ctx.profile.rating))} · ${ctx.profile.rating}</p>
        <h1>Двор академии</h1>
        <p class="lead">${esc(ctx.profile.name)} · искры ${ctx.profile.sparks} · дней ${ctx.profile.days.length}</p>
        <p class="mission">${esc(missionLine(ctx.profile))}</p>
        <p class="quiet">Изоляция ${esc(formatPct(learn.isolation))} · реакция ${esc(formatMs(learn.reaction))} · ошибка силы ${esc(formatPct(learn.holdErr))}</p>
        ${menu(items(), list.index)}
        ${foot("Сжатие — войти. Раскрытие — дальше. Связка — к воротам.", list.needsRelease)}
      `);
      ctx.say(items()[list.index].label);
    },
  };
}

function createSettings(ctx, params) {
  const specs = [
    ["threshold", "Порог", 0.15, 0.7, 0.02, formatPct],
    ["holdMs", "Подтверждение", 30, 120, 5, (value) => `${Math.round(value)} мс`],
    ["releaseMs", "Отпускание", 40, 180, 10, (value) => `${Math.round(value)} мс`],
    ["deadZone", "Мёртвая зона", 0, 0.2, 0.01, formatPct],
    ["smoothTauMs", "Сглаживание", 12, 80, 4, (value) => `${Math.round(value)} мс`],
    ["maxSlewPerMs", "Предел скачка", 0.01, 0.08, 0.005, (value) => Number(value).toFixed(3)],
    ["volume", "Громкость", 0, 1, 0.05, formatPct],
    ["emulatorNoise", "Шум стенда", 0, 0.08, 0.01, (value) => Number(value).toFixed(2)],
  ];
  const rows = [
    ...specs.map(([id, label, min, max, step, format]) => ({ id, label, min, max, step, format, kind: "num" })),
    { id: "latency", label: "Показать задержку", kind: "toggle" },
    { id: "calibrate", label: "Калибровка заново", kind: "act" },
    { id: "export", label: "Журнал отзывов", kind: "act" },
    { id: "reset", label: "Сбросить прогресс", kind: "act" },
    { id: "exit", label: "Выйти", kind: "act" },
  ];
  let index = 0;
  let armed = false;
  let last = "rest";
  let armReset = false;
  let dump = "";
  let signature = "";
  const scene = {
    id: "settings",
    critical: false,
    enter() {
      ctx.visual.mood = "hub";
      ctx.visual.side = null;
      ctx.clearBand();
    },
    update(_dt, intent) {
      if (intent.mode === "rest") armed = true;
      let pulse = null;
      if (armed && intent.mode !== last && intent.mode !== "rest") pulse = intent.mode;
      if (intent.mode === "rest" || pulse) last = intent.mode;
      const row = rows[index];
      if (pulse === "ch2") {
        index = (index + 1) % rows.length;
        armReset = false;
        ctx.audio.play("next");
      }
      if (pulse === "ch1" && row.kind === "num") bump(row, 1);
      if (pulse === "both" && row.kind === "num") bump(row, -1);
      if (pulse === "ch1" && row.kind === "toggle") {
        ctx.profile.settings.showLatency = !ctx.profile.settings.showLatency;
        ctx.applySettings();
      }
      if (pulse === "ch1" && row.id === "calibrate") {
        if (!ctx.profile.tutorialDone) ctx.say("Сначала пройди урок: калибровка внутри него.");
        else ctx.go("tutorial", { calibrate: true, back: "settings" });
      }
      if (pulse === "ch1" && row.id === "export") {
        dump = JSON.stringify(
          {
            name: ctx.profile.name,
            rating: ctx.profile.rating,
            feedback: ctx.profile.feedback,
            ratio: timeRatio(ctx.profile),
            history: ctx.profile.history,
          },
          null,
          2,
        );
        ctx.publishFeedback?.();
        navigator.clipboard?.writeText(dump).catch(() => {});
      }
      if (pulse === "ch1" && row.id === "reset") {
        if (!armReset) {
          armReset = true;
          ctx.say("Ещё одно сжатие сотрёт прогресс. Связка отменяет.");
        } else {
          ctx.resetProfile();
          return;
        }
      }
      if (pulse === "both" && row.id === "reset") armReset = false;
      if (pulse === "ch1" && row.id === "exit") ctx.go(params.back || "hub");
      const latency = measureStepLatency(processorConfig(ctx));
      const budget = latencyBudgetMs(processorConfig(ctx));
      const settings = ctx.profile.settings;
      const sign = `${index}|${armed}|${armReset}|${dump.length}|${JSON.stringify(settings)}|${latency}`;
      if (sign === signature) return;
      signature = sign;
      const current = rows[index];
      ctx.root.innerHTML = panel(`
        <p class="kicker">Стенд и тракт</p>
        <h1>Настройки</h1>
        <p class="lead">${esc(current.label)}: ${esc(describe(current, settings, latency, budget))}</p>
        ${menu(rows.map((item) => ({ label: item.label, note: describe(item, settings, latency, budget) })), index)}
        ${budget >= 100 || (latency != null && latency > 100) ? `<p class="warn">Тракт дольше 100 мс. Для потока ЭМГ это уже вне требования.</p>` : `<p class="quiet">Отклик тракта на ступеньку: ${latency == null ? "нет" : `${latency} мс`}. Бюджет ${Math.round(budget)} мс.</p>`}
        <p class="quiet">Доля времени в упражнениях: ${esc(formatPct(timeRatio(ctx.profile)))}.</p>
        ${dump ? `<pre class="dump">${esc(dump)}</pre>` : ""}
        ${foot(
          armReset
            ? "Ещё раз сжатие — стереть. Связка — отменить."
            : "Сжатие увеличивает или подтверждает. Связка уменьшает число. Раскрытие — дальше.",
          !armed,
        )}
      `);
    },
  };

  function bump(row, direction) {
    const settings = ctx.profile.settings;
    const next = snap(settings[row.id] + direction * row.step, row.step);
    settings[row.id] = Math.min(row.max, Math.max(row.min, next));
    ctx.applySettings();
    ctx.audio.play("confirm");
  }

  return scene;
}

function createCodex(ctx, params) {
  let mode = "list";
  let opened = null;
  const list = createList(entries());
  let signature = "";
  function entries() {
    return CODEX.map((entry) => ({
      id: entry.id,
      label: entry.title,
      note: codexUnlocked(entry, ctx.profile) ? "" : "закрыто",
      disabled: !codexUnlocked(entry, ctx.profile),
      entry,
    }));
  }
  return {
    id: "codex",
    critical: false,
    enter() {
      ctx.visual.mood = "hub";
      ctx.visual.side = null;
      list.setItems(entries());
    },
    update(_dt, intent) {
      if (mode === "entry") {
        const pulse = createEntryPulse(this, intent.mode);
        if (pulse === "ch1" || pulse === "both") {
          mode = "list";
          signature = "";
          this.entryPulse = null;
        }
      } else {
        const pulse = list.update(intent.mode);
        if (pulse === "next") ctx.audio.play("next");
        if (pulse === "back") ctx.go(params.back || "hub");
        if (pulse === "confirm") {
          const item = entries()[list.index];
          if (item.disabled) ctx.say("Запись откроется, когда двор будет зачтён.");
          else {
            mode = "entry";
            opened = item.entry;
            this.entryPulse = createPulse();
            signature = "";
            ctx.audio.play("confirm");
          }
        }
      }
      const sign = `${mode}|${list.index}|${opened?.id}|${list.needsRelease}`;
      if (sign === signature) return;
      signature = sign;
      if (mode === "entry" && opened) {
        ctx.root.innerHTML = panel(`
          <p class="kicker">Кодекс</p>
          <h1>${esc(opened.title)}</h1>
          <p class="prose">${esc(opened.body)}</p>
          ${foot("Сжатие или связка — к списку.", this.entryPulse?.needsRelease)}
        `);
        ctx.say(opened.title);
        return;
      }
      ctx.root.innerHTML = panel(`
        <p class="kicker">Кодекс</p>
        <h1>Что слышит длань</h1>
        ${menu(entries(), list.index)}
        ${foot("Сжатие — читать. Связка — назад.", list.needsRelease)}
      `);
      ctx.say(entries()[list.index].label);
    },
  };
}

function createEntryPulse(scene, mode) {
  if (!scene.entryPulse) scene.entryPulse = createPulse();
  return scene.entryPulse.update(mode);
}

function createArena(ctx) {
  let rivals = ACADEMY_RIVALS.map((rival) => ({ ...rival, live: false }));
  let status = "Ищу книгу академии…";
  const list = createList(rows());
  let signature = "";
  function rows() {
    const rated = rivals.slice().sort((a, b) => b.rating - a.rating);
    return [
      {
        id: "self",
        label: `Ты · ${ctx.profile.name}`,
        note: `${ctx.profile.rating} · ${rankTitle(ctx.profile.rating)}`,
        disabled: true,
      },
      ...rated.map((rival, index) => ({
        id: `r${index}`,
        label: rival.name,
        note: `${rival.rating}${rival.live ? " · в сети" : ""}`,
        rival,
      })),
      { id: "clear", label: "Снять вызов" },
      { id: "back", label: "Назад во двор" },
    ];
  }
  return {
    id: "arena",
    critical: false,
    enter() {
      ctx.visual.mood = "duel";
      ctx.visual.side = null;
      ctx.refreshBoard().then((board) => {
        status = board ? "Книга видна другим на этом сервере." : "Сервер молчит. В книге только академия и это устройство.";
        const remote = (board || []).filter((item) => item.id !== ctx.profile.id);
        rivals = [
          ...ACADEMY_RIVALS.map((rival) => ({ ...rival, live: false })),
          ...remote.map((item) => ({
            name: item.name,
            rating: item.rating,
            isolation: item.isolation,
            medianRt: item.medianRt,
            live: true,
          })),
        ];
        list.setItems(rows());
        signature = "";
      });
    },
    update(_dt, intent) {
      const view = rows();
      list.setItems(view);
      const pulse = list.update(intent.mode);
      if (pulse === "next") ctx.audio.play("next");
      if (pulse === "back") ctx.go("hub");
      if (pulse === "confirm") {
        const item = view[list.index];
        if (!item || item.disabled) ctx.say("Это твоя строка.");
        else if (item.id === "back") ctx.go("hub");
        else if (item.id === "clear") {
          ctx.profile.challenge = null;
          ctx.save();
          ctx.say("Дальше сравним с ближайшим по книге.");
        } else if (item.rival) {
          ctx.profile.challenge = {
            name: item.rival.name,
            rating: item.rival.rating,
            isolation: item.rival.isolation ?? 0.75,
            medianRt: item.rival.medianRt ?? 700,
          };
          ctx.save();
          ctx.audio.play("confirm");
          ctx.say(`Следующий двор сравнится с ${item.rival.name}.`);
        }
      }
      const sign = `${list.index}|${status}|${ctx.profile.challenge?.name || ""}|${rivals.length}|${list.needsRelease}`;
      if (sign === signature) return;
      signature = sign;
      const challenge = ctx.profile.challenge
        ? `Вызов: ${ctx.profile.challenge.name}`
        : "Вызов не выбран — возьмём ближайшего.";
      ctx.root.innerHTML = panel(`
        <p class="kicker">Книга искр</p>
        <h1>С кем сравниваешься</h1>
        <p class="lead">${esc(challenge)}</p>
        <p class="quiet">${esc(status)}</p>
        ${menu(view, list.index)}
        ${foot("Сжатие — выбрать соперника. Связка — назад.", list.needsRelease)}
      `);
    },
  };
}

function createTutorial(ctx, params) {
  const quick = Boolean(ctx.quick);
  const calibrateOnly = Boolean(params.calibrate);
  const steps = calibrateOnly ? calibrateSteps(quick) : tutorialSteps(quick);
  const state = {
    index: 0,
    stepT: 0,
    successes: 0,
    runner: null,
    talk: null,
    holdAcc: 0,
    holdOutside: 0,
    seq: "rest",
    restFor: 0,
    mvcAcc: 0,
    mvcSamples: [],
    restSamples: [[], []],
    entered: false,
    closed: false,
    painted: "",
  };
  return {
    id: "tutorial",
    get critical() {
      return steps[state.index]?.kind !== "talk";
    },
    enter() {
      ctx.visual.mood = "tutorial";
      ctx.visual.side = null;
      ctx.streak = 0;
      ctx.runGains = [];
      if (!calibrateOnly) ensureSession(ctx.profile);
      begin();
    },
    destroy() {
      ctx.clearBand();
    },
    update(dt, intent) {
      if (state.closed) return;
      let step = steps[state.index];
      if (!step) return;
      state.stepT += dt;
      if (step.kind === "talk") {
        ctx.clearBand();
        if (!state.talk) state.talk = createPulse();
        const pulse = state.talk.update(intent.mode);
        if (pulse === "ch1") {
          ctx.audio.play("confirm");
          advance();
        }
      } else if (step.kind === "baseline") {
        collectBaseline(dt, intent, step.ms);
      } else if (step.kind === "mvc") {
        collectMvc(dt, intent, step);
      } else if (step.kind === "drill") {
        runDrill(dt, intent, step);
      } else if (step.kind === "hold") {
        runHold(dt, intent, step);
      } else if (step.kind === "sequence") {
        runSequence(dt, intent);
      }
      step = steps[state.index];
      if (step && !state.closed) paintTutorial(step);
    },
  };

  function begin() {
    const step = steps[state.index];
    state.stepT = 0;
    state.successes = 0;
    state.talk = step?.kind === "talk" ? createPulse() : null;
    state.holdAcc = 0;
    state.holdOutside = 0;
    state.seq = "rest";
    state.restFor = 0;
    state.mvcAcc = 0;
    state.mvcSamples = [];
    state.restSamples = [[], []];
    state.entered = false;
    state.runner = null;
    if (step?.kind === "drill") state.runner = makeDrill(step);
    ctx.clearBand();
  }

  function advance() {
    state.index += 1;
    if (state.index >= steps.length) finish();
    else begin();
  }

  function finish() {
    if (state.closed) return;
    state.closed = true;
    ctx.profile.calibration.ready = true;
    if (!calibrateOnly) ctx.profile.tutorialDone = true;
    ctx.save();
    ctx.clearBand();
    ctx.go(calibrateOnly ? params.back || "settings" : "hub");
  }

  function collectBaseline(dt, intent, ms) {
    const quiet = intent.raw1 < 0.08 && intent.raw2 < 0.08;
    if (quiet) {
      state.restFor += dt;
      state.restSamples[0].push(intent.raw1);
      state.restSamples[1].push(intent.raw2);
    } else state.restFor = 0;
    if (state.restFor >= ms || state.stepT > 10000) {
      const base = ctx.profile.calibration.baseline.slice();
      if (state.restSamples[0].length) base[0] = average(state.restSamples[0]);
      if (state.restSamples[1].length) base[1] = average(state.restSamples[1]);
      ctx.profile.calibration.baseline = base;
      ctx.processor.setCalibration(ctx.profile.calibration);
      ctx.processor.reset();
      ctx.audio.play("rest");
      advance();
    }
  }

  function collectMvc(dt, intent, step) {
    const index = step.channel - 1;
    const raw = index === 0 ? intent.raw1 : intent.raw2;
    const other = index === 0 ? intent.raw2 : intent.raw1;
    const baseline = ctx.profile.calibration.baseline[index] || 0;
    const clean = raw > baseline + 0.18 && other < (ctx.profile.calibration.baseline[index === 0 ? 1 : 0] || 0) + 0.12;
    if (clean) {
      state.mvcAcc += dt;
      state.mvcSamples.push(raw);
    } else state.mvcAcc = Math.max(0, state.mvcAcc - dt * 0.35);
    if (state.mvcAcc >= step.ms || (state.stepT > 12000 && state.mvcSamples.length)) {
      const mvc = ctx.profile.calibration.mvc.slice();
      mvc[index] = Math.max(baseline + 0.25, average(state.mvcSamples.length ? state.mvcSamples : [raw]));
      ctx.profile.calibration.mvc = mvc;
      ctx.processor.setCalibration(ctx.profile.calibration);
      ctx.processor.reset();
      ctx.audio.play("ok");
      advance();
    }
  }

  function runDrill(dt, intent, step) {
    if (!state.runner || state.runner.finished) {
      if (state.successes >= step.need) {
        advance();
        return;
      }
      state.runner = makeDrill(step);
    }
    const trial = state.runner.update(dt, intent);
    if (!trial) return;
    recordTrial(ctx, trial);
    if (trial.success) {
      state.successes += 1;
      ctx.audio.play(trial.ask === "rest" ? "rest" : "ok");
      ctx.flash();
    } else ctx.audio.play("bad");
  }

  function runHold(dt, intent, step) {
    const ask = step.channel === 1 ? "ch1" : "ch2";
    const value = step.channel === 1 ? intent.ch1 : intent.ch2;
    const other = step.channel === 1 ? intent.ch2 : intent.ch1;
    const inside = value >= step.low && value <= step.high && other < ctx.threshold();
    ctx.setBand(step.channel, step.low, step.high);
    if (inside) {
      if (!state.entered) ctx.audio.play("band");
      state.entered = true;
      state.holdAcc += dt;
      state.holdOutside = 0;
    } else state.holdOutside += dt;
    if (state.holdAcc >= step.ms) {
      recordTrial(ctx, {
        ask,
        success: true,
        reason: "ok",
        early: false,
        mix: false,
        isolation: isolationScore(ask, intent.ch1, intent.ch2),
        reactionMs: state.stepT,
        windowMs: step.ms,
      });
      ctx.audio.play("ok");
      ctx.flash();
      advance();
    }
  }

  function runSequence(dt, intent) {
    if (state.stepT > 16000) {
      state.stepT = 0;
      state.seq = "rest";
      ctx.audio.play("bad");
      return;
    }
    if (state.seq === "rest" && intent.mode === "rest") state.seq = "ch1";
    else if (state.seq === "ch1" && intent.mode === "ch1") state.seq = "release";
    else if (state.seq === "release" && intent.mode === "rest") state.seq = "ch2";
    else if (state.seq === "ch2" && intent.mode === "ch2") {
      recordTrial(ctx, {
        ask: "ch1",
        success: true,
        reason: "ok",
        early: false,
        mix: false,
        isolation: 1,
        reactionMs: state.stepT,
        windowMs: 2500,
      });
      recordSwitch(ctx);
      ctx.audio.play("ok");
      ctx.flash();
      advance();
    }
  }

  function paintTutorial(step) {
    const prompt = tutorialPrompt(step, state);
    const sign = `${state.index}|${prompt.title}|${prompt.hint}|${prompt.feedback}|${state.talk?.needsRelease}|${step.kind}`;
    if (sign === state.painted) return;
    state.painted = sign;
    ctx.root.innerHTML = panel(`
      <p class="kicker">${calibrateOnly ? "Калибровка" : "Урок Элари"} · ${state.index + 1} / ${steps.length}</p>
      <h1>${esc(prompt.title)}</h1>
      <p class="hint">${esc(prompt.hint)}</p>
      ${prompt.bar ? guideBar(prompt.fill, prompt.low, prompt.high) : ""}
      <p class="feedback">${esc(prompt.feedback)}</p>
      ${foot(prompt.foot, Boolean(state.talk?.needsRelease && step.kind === "talk"))}
    `);
    ctx.say(prompt.title);
  }

  function makeDrill(step) {
    const timing = {
      telegraphMs: quick ? 280 : 620,
      windowMs: step.windowMs || (quick ? 900 : 2000),
      feedbackMs: quick ? 320 : 760,
    };
    return createTrialRunner({
      asks: [step.ask],
      timing,
      threshold: () => ctx.threshold(),
    });
  }
}

function tutorialPrompt(step, state) {
  if (step.kind === "talk") {
    return { title: "Элари", hint: step.text, feedback: "", foot: "Сжатие — дальше.", bar: false };
  }
  if (step.kind === "baseline") {
    return {
      title: "Покой",
      hint: "Отпусти обе мышцы и подержи тишину. Так длань запоминает ноль.",
      feedback: state.restFor > 0 ? "Слушаю тишину" : "Пока есть напряжение",
      foot: "Ничего не сжимай.",
      bar: false,
    };
  }
  if (step.kind === "mvc") {
    const name = step.channel === 1 ? "Сжатие" : "Раскрытие";
    return {
      title: name,
      hint: `Держи только ${step.channel === 1 ? "сгибатели" : "разгибатели"} — уверенно, как мягкий хлеб.`,
      feedback: state.mvcAcc > 0 ? "Есть чистая сила" : "Жду одну мышцу",
      foot: "Вторая мышца молчит.",
      bar: false,
    };
  }
  if (step.kind === "drill") {
    const runner = state.runner;
    const phase = runner?.phase || "release";
    return {
      title: phase === "release" ? "Отпусти" : ASK_LABEL[step.ask],
      hint: phase === "telegraph" ? "Жди знак" : phase === "window" ? "Сейчас" : ASK_HINT[step.ask],
      feedback:
        phase === "feedback" && runner.results.at(-1)
          ? `${REASON_TEXT[runner.results.at(-1).reason] || ""} · ${state.successes} / ${step.need}`
          : `${state.successes} / ${step.need}`,
      foot: "Сначала знак, потом мышца.",
      bar: false,
    };
  }
  if (step.kind === "hold") {
    return {
      title: step.channel === 1 ? "Середина сжатия" : "Середина раскрытия",
      hint: "Держи силу в полосе на боковой шкале. Полный ход клавиши — это максимум: для середины опусти ползунок или силу W/S.",
      feedback: state.entered ? `В полосе ${Math.floor(state.holdAcc / 100) * 100} / ${step.ms}` : "Войди в полосу",
      foot: "Вторая мышца молчит.",
      bar: false,
    };
  }
  const seqText = {
    rest: "Сначала отпусти",
    ch1: "Теперь сжатие",
    release: "Отпусти",
    ch2: "Теперь раскрытие",
  };
  return {
    title: "Смена хвата",
    hint: seqText[state.seq] || "",
    feedback: "Сжал — тишина — раскрыл",
    foot: "Не смешивай каналы.",
    bar: false,
  };
}

function createThreshold(ctx) {
  return createSeal(ctx, {
    id: "threshold",
    level: 1,
    mood: "threshold",
    build: buildThresholdAsks,
    switches: false,
  });
}

function createDuel(ctx) {
  return createSeal(ctx, {
    id: "duel",
    level: 3,
    mood: "duel",
    build: buildDuelAsks,
    switches: true,
  });
}

function createSeal(ctx, spec) {
  const level = ctx.profile.levels[spec.level];
  const timing = trialTiming(level.difficulty);
  const asks = spec.build(level.difficulty);
  let runner = null;
  let started = false;
  let intro = createPulse();
  let breaking = false;
  let didBreak = false;
  let breakT = 0;
  let restAccum = 0;
  let closed = false;
  let introSign = "";
  let previousAsk = null;
  let switchTimes = [];
  let painted = "";
  const rival = rivalFor(ctx);
  return {
    id: spec.id,
    get critical() {
      return started;
    },
    enter() {
      ctx.visual.mood = spec.mood;
      ctx.visual.side = null;
      ctx.streak = 0;
      ctx.runGains = [];
      ctx.clearBand();
    },
    destroy() {
      ctx.visual.side = null;
    },
    update(dt, intent) {
      if (closed) return;
      if (!started) {
        const pulse = intro.update(intent.mode);
        if (pulse === "ch1") {
          started = true;
          runner = createTrialRunner({ asks, timing, threshold: () => ctx.threshold() });
          ctx.audio.play("confirm");
        }
        paintIntro();
        return;
      }
      if (!breaking && runner.phase === "release" && ctx.fatigue.value > 0.82 && !didBreak) {
        breaking = true;
        breakT = 0;
        restAccum = 0;
      }
      if (breaking) {
        breakT += dt;
        if (intent.mode === "rest") restAccum += dt;
        if (restAccum > 3000 || breakT > 8000) breaking = false;
        didBreak = breaking ? didBreak : true;
        paintTrial(intent, "Культя устала. Отпусти руку.");
        return;
      }
      const trial = runner.update(dt, intent);
      if (trial) {
        recordTrial(ctx, trial);
        if (trial.success && (trial.ask === "ch1" || trial.ask === "ch2") && spec.switches) {
          if (previousAsk && previousAsk !== trial.ask) {
            recordSwitch(ctx);
            if (trial.reactionMs != null) switchTimes.push(trial.reactionMs);
          }
          previousAsk = trial.ask;
        } else if (trial.ask === "ch1" || trial.ask === "ch2") previousAsk = trial.success ? trial.ask : null;
        else previousAsk = null;
        if (trial.success) {
          ctx.audio.play(trial.ask === "rest" ? "rest" : "ok");
          ctx.flash();
        } else ctx.audio.play("bad");
      }
      if (runner.finished) {
        finish();
        return;
      }
      const side = runner.ask === "ch1" ? "left" : runner.ask === "ch2" ? "right" : runner.ask === "both" ? "both" : null;
      ctx.visual.side = side;
      paintTrial(intent, "");
    },
  };

  function finish() {
    if (closed) return;
    closed = true;
    const result = summarizeTrials(runner.results, {
      level: spec.level,
      difficulty: level.difficulty,
      fatigue: ctx.fatigue.value,
      windowMs: timing.windowMs,
    });
    result.switchMs = switchTimes.length ? switchTimes.reduce((a, b) => a + b, 0) / switchTimes.length : null;
    const difficultyBefore = level.difficulty;
    recordLevel(ctx, result);
    const rating = commitLevel(ctx.profile, result, rival);
    ctx.save();
    ctx.publishResult?.(result);
    ctx.go("results", {
      result,
      rating,
      difficultyBefore,
      gained: [...new Set([...ctx.runGains, ...rating.gained])],
      retry: spec.id,
    });
  }

  function paintIntro() {
    const sign = String(intro.needsRelease);
    if (sign === introSign) return;
    introSign = sign;
    const meta = LEVELS[spec.level];
    ctx.root.innerHTML = panel(`
      <p class="kicker">${esc(meta.kicker)} · сложность ${level.difficulty}</p>
      <h1>${esc(meta.title)}</h1>
      <p class="prose">${esc(meta.intro)}</p>
      <p class="quiet">Сравнение: ${esc(rival.name)}, рейтинг ${rival.rating}.</p>
      ${foot("Сжатие — начать, когда рука спокойна.", intro.needsRelease)}
    `);
    ctx.say(meta.title);
  }

  function paintTrial(_intent, breakText) {
    const phase = breaking ? "break" : runner.phase;
    const last = runner.results.at(-1);
    const feedback = breakText || (phase === "feedback" && last ? REASON_TEXT[last.reason] || "" : "");
    const title = phase === "release" || phase === "break" ? "Отпусти" : ASK_LABEL[runner.ask] || "";
    const hint =
      phase === "telegraph" ? "Жди" : phase === "window" ? "Сейчас" : phase === "break" ? "Покой лечит культю" : ASK_HINT[runner.ask] || "";
    const frac =
      phase === "telegraph"
        ? Math.min(1, runner.phaseT / timing.telegraphMs)
        : phase === "window"
          ? Math.max(0, 1 - runner.phaseT / timing.windowMs)
          : 0;
    const sign = `${runner.index}|${phase}|${feedback}|${ctx.streak}|${breakText}`;
    if (sign !== painted) {
      painted = sign;
      ctx.root.innerHTML = panel(`
        <p class="kicker">${esc(LEVELS[spec.level].title)} · ${Math.min(runner.total, runner.index + 1)} / ${runner.total}</p>
        <div class="trial">
          ${ring(frac, phase)}
          <div>
            <h1>${esc(title)}</h1>
            <p class="hint">${esc(hint)}</p>
            <p class="feedback ${last?.success === false && phase === "feedback" ? "is-bad" : ""}">${esc(feedback)}</p>
            <p class="quiet">${ctx.streak >= 2 ? `Серия ${ctx.streak}. ` : ""}${esc(missionLine(ctx.profile))}</p>
          </div>
        </div>
      `);
      ctx.say(`${title}. ${hint}`);
    } else {
      const fg = ctx.root.querySelector(".ring-fg");
      if (fg) fg.style.strokeDashoffset = String(RING * (1 - frac));
    }
  }
}

function createBowl(ctx) {
  const slot = ctx.profile.levels[2];
  const plan = bowlPlan(slot.difficulty);
  const rival = rivalFor(ctx);
  const rounds = [];
  let round = 0;
  let phase = "intro";
  let phaseT = 0;
  let restFor = 0;
  let fill = 0;
  let outside = 0;
  let spills = 0;
  let entered = false;
  let inBand = 0;
  let isol = [];
  let errors = [];
  let mixEvents = 0;
  let mixOpen = false;
  let intro = createPulse();
  let started = false;
  let closed = false;
  let bandEdge = false;
  let bowlKey = "";
  return {
    id: "bowl",
    get critical() {
      return started;
    },
    enter() {
      ctx.visual.mood = "bowl";
      ctx.visual.side = null;
      ctx.streak = 0;
      ctx.runGains = [];
    },
    destroy() {
      ctx.clearBand();
    },
    update(dt, intent) {
      if (closed) return;
      const spec = plan[round];
      if (phase === "intro") {
        const pulse = intro.update(intent.mode);
        if (pulse === "ch1") {
          phase = "rest";
          phaseT = 0;
          restFor = 0;
          started = true;
          ctx.audio.play("confirm");
        }
        ctx.root.innerHTML = panel(`
          <p class="kicker">${esc(LEVELS[2].kicker)} · сложность ${slot.difficulty}</p>
          <h1>${esc(LEVELS[2].title)}</h1>
          <p class="prose">${esc(LEVELS[2].intro)} Смотри боковую шкалу: ползунок или сила клавиши должны сесть в отмеченную полосу, не в потолок.</p>
          <p class="quiet">Сравнение: ${esc(rival.name)}.</p>
          ${foot("Сжатие — начать из покоя.", intro.needsRelease)}
        `);
        return;
      }
      phaseT += dt;
      if (phase === "rest") {
        ctx.clearBand();
        if (intent.mode === "rest") restFor += dt;
        else restFor = 0;
        if (restFor >= 450) {
          phase = "pour";
          phaseT = 0;
          fill = 0;
          outside = 0;
          spills = 0;
          entered = false;
          inBand = 0;
          isol = [];
          errors = [];
          mixOpen = false;
          bandEdge = false;
        }
        paint(spec, "Отпусти, чтобы чаша успокоилась", intent);
        return;
      }
      if (phase === "pour") {
        const value = spec.channel === 1 ? intent.ch1 : intent.ch2;
        const other = spec.channel === 1 ? intent.ch2 : intent.ch1;
        const ask = spec.channel === 1 ? "ch1" : "ch2";
        const inside = value >= spec.low && value <= spec.high && other < ctx.threshold();
        ctx.setBand(spec.channel, spec.low, spec.high);
        if (other >= ctx.threshold()) {
          if (!mixOpen) mixEvents += 1;
          mixOpen = true;
        } else mixOpen = false;
        if (inside) {
          if (!bandEdge) ctx.audio.play("band");
          bandEdge = true;
          entered = true;
          fill += dt;
          inBand += dt;
          outside = 0;
          isol.push(isolationScore(ask, intent.ch1, intent.ch2));
          errors.push(Math.abs(value - (spec.low + spec.high) / 2));
        } else {
          bandEdge = false;
          if (entered) {
            outside += dt;
            if (outside > 380) {
              spills += 1;
              fill = Math.max(0, fill - 420);
              outside = 0;
              ctx.audio.play("bad");
            }
          }
        }
        const success = fill >= spec.needMs;
        const failed = phaseT >= spec.limitMs || spills >= 4;
        if (success || failed) {
          const good = success && spills < 4;
          rounds.push({ good, inBand, isol: isol.slice(), errors: errors.slice() });
          recordBand(ctx, inBand);
          if (good && spills <= 1) recordPrecise(ctx);
          if (good) {
            ctx.audio.play("ok");
            ctx.flash();
          }
          phase = "feedback";
          phaseT = 0;
        }
        paint(spec, success ? "Чаша приняла" : failed ? "Прольётся" : entered ? "Держи середину" : "Войди в полосу", intent);
        return;
      }
      if (phase === "feedback") {
        if (phaseT >= 900) {
          if (round >= plan.length - 1) finish();
          else {
            round += 1;
            phase = "rest";
            phaseT = 0;
            restFor = 0;
          }
        } else paint(spec, rounds.at(-1)?.good ? "Ровно" : "Чаша качнулась", intent);
      }
    },
  };

  function paint(spec, feedback, intent) {
    const value = spec ? (spec.channel === 1 ? intent.ch1 : intent.ch2) : 0;
    const key = `${round}|${phase}|${spec.channel}|${feedback}|${spills}|${Math.round(fill / 100)}`;
    if (key !== bowlKey) {
      bowlKey = key;
      ctx.root.innerHTML = panel(`
        <p class="kicker">Чаша Росы · ${round + 1} / ${plan.length}</p>
        <h1>${spec.channel === 1 ? "Сжатие" : "Раскрытие"}</h1>
        <div class="bowl" aria-hidden="true">
          <i class="bowl-band" style="bottom:${spec.low * 100}%;height:${(spec.high - spec.low) * 100}%"></i>
          <i class="bowl-fill"></i>
        </div>
        <p class="hint">${esc(feedback)}</p>
        <p class="quiet bowl-stat">Капли ${Math.round(fill)} / ${spec.needMs} · проливов ${spills}</p>
        <p class="quiet">${esc(missionLine(ctx.profile))}</p>
      `);
      ctx.say(feedback);
    }
    const fillNode = ctx.root.querySelector(".bowl-fill");
    if (fillNode) fillNode.style.height = `${Math.max(4, value * 100)}%`;
  }

  function finish() {
    if (closed) return;
    closed = true;
    const successes = rounds.filter((item) => item.good).length;
    const isolValues = rounds.flatMap((item) => item.isol);
    const errValues = rounds.flatMap((item) => item.errors);
    const result = {
      level: 2,
      difficulty: slot.difficulty,
      trials: rounds.length,
      successes,
      successRate: rounds.length ? successes / rounds.length : 0,
      isolation: isolValues.length ? average(isolValues) : null,
      medianRt: null,
      mix: mixEvents,
      early: 0,
      late: rounds.filter((item) => !item.good).length,
      wrong: 0,
      weak: 0,
      falseTriggers: 0,
      fatigue: ctx.fatigue.value,
      sparks: successes * 180,
      passed: successes >= 2,
      holdErr: errValues.length ? average(errValues) : null,
      switchMs: null,
    };
    const difficultyBefore = slot.difficulty;
    recordLevel(ctx, result);
    const rating = commitLevel(ctx.profile, result, rival);
    ctx.save();
    ctx.publishResult?.(result);
    ctx.clearBand();
    ctx.go("results", {
      result,
      rating,
      difficultyBefore,
      gained: [...new Set([...ctx.runGains, ...rating.gained])],
      retry: "bowl",
    });
  }
}

function createResults(ctx, params) {
  const { result, rating, difficultyBefore, gained, retry } = params;
  let phase = "load";
  const loads = [
    { id: "hard", label: "Тяжело" },
    { id: "ok", label: "В самый раз" },
    { id: "easy", label: "Легко" },
  ];
  const actions = [
    { id: "hub", label: "Вернуться во двор" },
    { id: "retry", label: "Ещё раз этот двор" },
  ];
  const list = createList(loads);
  let signature = "";
  return {
    id: "results",
    critical: false,
    enter() {
      ctx.visual.mood = "results";
      ctx.visual.side = null;
      ctx.clearBand();
    },
    update(_dt, intent) {
      const pulse = list.update(intent.mode);
      if (pulse === "next") ctx.audio.play("next");
      if (pulse === "confirm") {
        ctx.audio.play("confirm");
        if (phase === "load") {
          const load = loads[list.index].id;
          ctx.profile.feedback.push({
            at: Date.now(),
            level: result.level,
            load,
            passed: result.passed,
            rating: ctx.profile.rating,
          });
          applyLoadFeedback(ctx.profile, result.level, load);
          ctx.save();
          ctx.publishFeedback?.();
          phase = "next";
          list.setItems(actions);
          signature = "";
        } else {
          const action = actions[list.index];
          ctx.go(action.id === "retry" ? retry : "hub");
        }
      }
      const sign = `${phase}|${list.index}|${list.needsRelease}`;
      if (sign === signature) return;
      signature = sign;
      const current = phase === "load" ? loads : actions;
      const harder = ctx.profile.levels[result.level].difficulty > difficultyBefore;
      const easier = ctx.profile.levels[result.level].difficulty < difficultyBefore;
      ctx.root.innerHTML = panel(`
        <p class="kicker">${esc(LEVELS[result.level].title)}</p>
        <h1>${result.passed ? "Печать открыта" : "Печать ещё закрыта"}</h1>
        ${result.level === 3 && result.passed ? `<p class="prose">${esc(EPILOGUE)}</p>` : ""}
        <dl class="metrics">
          ${metric("Верных", `${result.successes} / ${result.trials}`)}
          ${metric("Изоляция", formatPct(result.isolation))}
          ${metric("Задержка", formatMs(result.medianRt))}
          ${metric("Смешения", String(result.mix))}
          ${metric("Ранние", String(result.early))}
          ${metric("Искры", `+${result.sparks}`)}
          ${metric("Запас", fatigueLabel(result.fatigue))}
          ${metric("Рейтинг", `${rating.before} → ${rating.after}`)}
        </dl>
        <p class="prose">${esc(TRANSFER[result.level])}</p>
        ${harder ? `<p class="quiet">Дальше этот двор станет быстрее.</p>` : ""}
        ${easier ? `<p class="quiet">Окно станет чуть спокойнее.</p>` : ""}
        ${gained.length ? `<p class="mission">Новые отличия: ${esc(gained.map(achievementTitle).join(", "))}</p>` : ""}
        <p class="quiet">${esc(missionLine(ctx.profile))}</p>
        <h2>${phase === "load" ? "Как нагрузка?" : "Куда дальше"}</h2>
        ${menu(current, list.index)}
        ${foot("Сжатие — выбрать. Раскрытие — дальше.", list.needsRelease)}
      `);
      ctx.say(result.passed ? "Печать открыта" : "Печать закрыта");
    },
  };
}

function tutorialSteps(quick) {
  const need = (count) => (quick ? 1 : count);
  const hold = quick ? 420 : 1400;
  return [
    { kind: "talk", text: TUTORIAL_TALKS.open },
    { kind: "talk", text: TUTORIAL_TALKS.channels },
    { kind: "talk", text: TUTORIAL_TALKS.rest },
    { kind: "baseline", ms: quick ? 350 : 1500 },
    { kind: "drill", ask: "rest", need: need(2) },
    { kind: "talk", text: TUTORIAL_TALKS.afterRest },
    { kind: "mvc", channel: 1, ms: quick ? 400 : 1400 },
    { kind: "drill", ask: "ch1", need: need(3) },
    { kind: "talk", text: TUTORIAL_TALKS.afterCh1 },
    { kind: "mvc", channel: 2, ms: quick ? 400 : 1400 },
    { kind: "drill", ask: "ch2", need: need(3) },
    { kind: "talk", text: TUTORIAL_TALKS.mix },
    { kind: "drill", ask: "ch1", need: need(2) },
    { kind: "drill", ask: "ch2", need: need(2) },
    { kind: "talk", text: TUTORIAL_TALKS.afterMix },
    { kind: "hold", channel: 1, ms: hold, low: 0.38, high: 0.82 },
    { kind: "talk", text: TUTORIAL_TALKS.afterHold },
    { kind: "hold", channel: 2, ms: hold, low: 0.34, high: 0.64 },
    { kind: "talk", text: TUTORIAL_TALKS.afterProp },
    { kind: "sequence" },
    { kind: "talk", text: TUTORIAL_TALKS.both },
    { kind: "drill", ask: "both", need: 1, windowMs: quick ? 1100 : 2300 },
    { kind: "talk", text: TUTORIAL_TALKS.end },
  ];
}

function calibrateSteps(quick) {
  return [
    { kind: "talk", text: "Заново снимем ноль и удобную силу каждой мышцы. Между шагами отпускай руку." },
    { kind: "baseline", ms: quick ? 350 : 1500 },
    { kind: "mvc", channel: 1, ms: quick ? 400 : 1400 },
    { kind: "mvc", channel: 2, ms: quick ? 400 : 1400 },
    { kind: "talk", text: "Калибровка записана. Порог считается от твоей силы, не от чужой." },
  ];
}

function rivalFor(ctx) {
  if (ctx.profile.challenge?.name) return ctx.profile.challenge;
  return (
    pickRival(ctx.profile.rating, ACADEMY_RIVALS.concat(ctx.board || [])) || {
      name: "Ученица Нора",
      rating: 1000,
      isolation: 0.74,
      medianRt: 720,
    }
  );
}

function processorConfig(ctx) {
  const settings = ctx.profile.settings;
  return {
    threshold: settings.threshold,
    holdMs: settings.holdMs,
    releaseMs: settings.releaseMs,
    deadZone: settings.deadZone,
    smoothTauMs: settings.smoothTauMs,
    maxSlewPerMs: settings.maxSlewPerMs,
    hysteresis: settings.hysteresis,
  };
}

function describe(row, settings, latency, budget) {
  if (row.kind === "num") return row.format(settings[row.id]);
  if (row.id === "latency") return settings.showLatency ? "да" : "нет";
  if (row.id === "export") return "показать";
  if (row.id === "reset") return "два сжатия";
  if (row.id === "calibrate") return "урок";
  if (row.id === "exit") return `${latency ?? "—"} / ${Math.round(budget)} мс`;
  return "";
}

function timeRatio(profile) {
  const total = profile.timeCriticalMs + profile.timeOtherMs;
  if (total < 1000) return null;
  return profile.timeCriticalMs / total;
}

function average(values) {
  if (!values.length) return 0;
  return values.reduce((sum, value) => sum + value, 0) / values.length;
}

function snap(value, step) {
  const digits = step < 0.01 ? 3 : step < 0.1 ? 2 : 0;
  const next = Math.round(value / step) * step;
  return Number(next.toFixed(digits));
}

function panel(inner) {
  return `<section class="panel">${inner}</section>`;
}

function menu(items, index) {
  return `<ul class="menu">${items
    .map(
      (item, itemIndex) =>
        `<li class="${itemIndex === index ? "is-on" : ""} ${item.disabled ? "is-locked" : ""}"><span>${esc(item.label)}</span>${
          item.note ? `<small>${esc(item.note)}</small>` : ""
        }</li>`,
    )
    .join("")}</ul>`;
}

function foot(text, needsRelease) {
  return `<p class="foot">${esc(text)}${needsRelease ? " Сначала отпусти руку." : ""}</p>`;
}

function metric(label, value) {
  return `<div><dt>${esc(label)}</dt><dd>${esc(value)}</dd></div>`;
}

function ring(frac, phase) {
  return `<svg class="ring" viewBox="0 0 120 120" aria-hidden="true">
    <circle class="ring-bg" cx="60" cy="60" r="52"></circle>
    <circle class="ring-fg" data-phase="${esc(phase)}" cx="60" cy="60" r="52" style="stroke-dasharray:${RING};stroke-dashoffset:${RING * (1 - frac)}"></circle>
  </svg>`;
}

function guideBar() {
  return `<div class="guide" aria-hidden="true"><i></i></div>`;
}

function esc(value) {
  return String(value ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}
