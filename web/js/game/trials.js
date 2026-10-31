import { evaluateWindow } from "./rules.js";

/**
 * Один прогон печатей: отпустить → ждать знак → окно → короткая обратная связь.
 * Раннее напряжение срывает печать ещё до окна.
 */
export function createTrialRunner({ asks, timing, threshold }) {
  let index = 0;
  let phase = "release";
  let phaseT = 0;
  let early = false;
  let bothSince = null;
  const results = [];

  function ask() {
    return asks[index];
  }

  function commit(partial) {
    const trial = {
      ask: ask(),
      early: partial.reason === "early",
      windowMs: timing.windowMs,
      mix: false,
      isolation: 0,
      reactionMs: null,
      success: false,
      ...partial,
    };
    results.push(trial);
    phase = "feedback";
    phaseT = 0;
    bothSince = null;
    early = false;
    return trial;
  }

  return {
    get phase() {
      return phase;
    },
    get phaseT() {
      return phaseT;
    },
    get index() {
      return index;
    },
    get total() {
      return asks.length;
    },
    get ask() {
      return asks[index] || null;
    },
    get results() {
      return results;
    },
    get finished() {
      return phase === "done";
    },
    timing,
    update(dt, intent) {
      if (phase === "done") return null;
      phaseT += dt;
      if (phase === "release") {
        if (intent.mode === "rest") {
          phase = "telegraph";
          phaseT = 0;
          early = false;
        } else if (phaseT > 1500) {
          phase = "telegraph";
          phaseT = 0;
          early = intent.mode !== "rest";
        }
        return null;
      }
      if (phase === "telegraph") {
        if (intent.mode !== "rest") early = true;
        if (phaseT >= timing.telegraphMs) {
          if (early || intent.mode !== "rest") {
            return commit({
              success: false,
              reason: "early",
              reactionMs: null,
              mix: intent.mode === "both",
              isolation: 0,
            });
          }
          phase = "window";
          phaseT = 0;
          bothSince = null;
        }
        return null;
      }
      if (phase === "window") {
        const current = ask();
        if (current === "rest") {
          if (intent.mode !== "rest") {
            const verdict = evaluateWindow({
              ask: current,
              mode: intent.mode,
              ch1: intent.ch1,
              ch2: intent.ch2,
              threshold: threshold(),
            });
            return commit({ ...verdict, reactionMs: phaseT });
          }
          if (phaseT >= timing.windowMs) {
            return commit({
              success: true,
              reason: "rest",
              reactionMs: phaseT,
              mix: false,
              isolation: 1,
            });
          }
          return null;
        }
        if (phaseT >= timing.windowMs) {
          const tried = current === "ch2" ? intent.ch2 > 0.12 : intent.ch1 > 0.12 || intent.ch2 > 0.12;
          return commit({
            success: false,
            reason: tried ? "weak" : "late",
            reactionMs: phaseT,
            mix: false,
            isolation: 0,
          });
        }
        if (intent.mode === "rest") {
          bothSince = null;
          return null;
        }
        if (current === "both" && (intent.mode === "ch1" || intent.mode === "ch2")) {
          if (bothSince == null) bothSince = phaseT;
          if (phaseT - bothSince < 180) return null;
          return commit({
            success: false,
            reason: "single",
            reactionMs: phaseT,
            mix: false,
            isolation: 0,
          });
        }
        const verdict = evaluateWindow({
          ask: current,
          mode: intent.mode,
          ch1: intent.ch1,
          ch2: intent.ch2,
          threshold: threshold(),
        });
        return commit({ ...verdict, reactionMs: phaseT });
      }
      if (phase === "feedback" && phaseT >= timing.feedbackMs) {
        index += 1;
        if (index >= asks.length) phase = "done";
        else {
          phase = "release";
          phaseT = 0;
        }
      }
      return null;
    },
  };
}

export function createList(initial) {
  let items = initial.slice();
  let index = 0;
  let armed = false;
  let last = "rest";
  return {
    get index() {
      return index;
    },
    get needsRelease() {
      return !armed;
    },
    setItems(next) {
      items = next.slice();
      if (index >= items.length) index = Math.max(0, items.length - 1);
    },
    update(mode) {
      if (mode === "rest") armed = true;
      if (!armed) {
        last = mode;
        return null;
      }
      if (mode === last) return null;
      last = mode;
      if (mode === "rest") return null;
      if (mode === "ch2" && items.length) {
        index = (index + 1) % items.length;
        return "next";
      }
      if (mode === "ch1") return "confirm";
      if (mode === "both") return "back";
      return null;
    },
  };
}

export function createPulse() {
  let armed = false;
  let last = "rest";
  return {
    get needsRelease() {
      return !armed;
    },
    update(mode) {
      if (mode === "rest") armed = true;
      if (!armed) {
        last = mode;
        return null;
      }
      if (mode === last) return null;
      const previous = last;
      last = mode;
      if (mode === "rest" || mode === previous) return null;
      return mode;
    },
  };
}
