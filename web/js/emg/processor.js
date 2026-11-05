import { clamp01, sanitizeSample } from "./contract.js";

/** Параметры тракта. На них держится требование «не дольше 100 мс». */
export const DEFAULT_CONFIG = Object.freeze({
  threshold: 0.32,
  holdMs: 45,
  releaseMs: 70,
  deadZone: 0.06,
  smoothTauMs: 28,
  maxSlewPerMs: 0.03,
  hysteresis: 0.72,
});

export const DEFAULT_CALIBRATION = Object.freeze({
  baseline: Object.freeze([0, 0]),
  mvc: Object.freeze([1, 1]),
});

/**
 * Консервативная оценка задержки: сглаживание + окно подтверждения + кадр.
 * Реальный отклик на ступеньку измеряет measureStepLatency.
 */
export function latencyBudgetMs(config) {
  const cfg = { ...DEFAULT_CONFIG, ...config };
  return cfg.smoothTauMs + cfg.holdMs + 16;
}

function normalizeChannel(raw, baseline, mvc, deadZone) {
  const span = Math.max(0.08, mvc - baseline);
  let x = (raw - baseline) / span;
  x = clamp01(x);
  if (x < deadZone) return 0;
  return x;
}

function toward(current, target, maxDelta) {
  const delta = target - current;
  if (Math.abs(delta) <= maxDelta) return target;
  return current + Math.sign(delta) * maxDelta;
}

function rank(mode) {
  if (mode === "both") return 2;
  if (mode === "ch1" || mode === "ch2") return 1;
  return 0;
}

/**
 * Тракт протеза: мёртвая зона, ограничение скачка, сглаживание,
 * гистерезис, подавление коротких ложных всплесков.
 * Решение о команде принимается в конце окна, поэтому
 * одновременное сокращение не превращается в одиночный канал.
 */
export function createProcessor(config = {}, calibration = DEFAULT_CALIBRATION) {
  let cfg = { ...DEFAULT_CONFIG, ...config };
  let cal = {
    baseline: [...(calibration.baseline || [0, 0])],
    mvc: [...(calibration.mvc || [1, 1])],
  };
  const st = emptyState();

  function emptyState() {
    return {
      slew1: 0,
      slew2: 0,
      e1: 0,
      e2: 0,
      mode: "rest",
      on1: false,
      on2: false,
      pendingMode: null,
      pendingSince: null,
      lastT: null,
      gateMs: null,
    };
  }

  function schmitt(prevOn, value) {
    const off = cfg.threshold * cfg.hysteresis;
    if (prevOn) return value >= off;
    return value >= cfg.threshold;
  }

  function snapshot(raw1 = 0, raw2 = 0, changed = false) {
    const hi = Math.max(st.e1, st.e2, 0.001);
    return {
      mode: st.mode,
      ch1: st.e1,
      ch2: st.e2,
      raw1,
      raw2,
      coactivation: Math.min(st.e1, st.e2) / hi,
      gateMs: st.gateMs,
      arming: st.pendingMode != null,
      changed,
      tDeviceMs: st.lastT,
    };
  }

  function push(sample) {
    const clean = sanitizeSample(sample);
    if (!clean) return snapshot();

    const n1 = normalizeChannel(clean.ch1, cal.baseline[0], cal.mvc[0], cfg.deadZone);
    const n2 = normalizeChannel(clean.ch2, cal.baseline[1], cal.mvc[1], cfg.deadZone);

    let dt = st.lastT == null ? 16 : clean.tDeviceMs - st.lastT;
    if (!Number.isFinite(dt) || dt < 0) return snapshot(clean.ch1, clean.ch2);

    if (dt > 200) {
      st.slew1 *= 0.25;
      st.slew2 *= 0.25;
      st.e1 *= 0.25;
      st.e2 *= 0.25;
      st.mode = "rest";
      st.on1 = false;
      st.on2 = false;
      st.pendingMode = null;
      st.pendingSince = null;
      dt = 16;
    }

    st.lastT = clean.tDeviceMs;
    const step = Math.min(dt, 100);
    const slew = cfg.maxSlewPerMs * step;
    st.slew1 = toward(st.slew1, n1, slew);
    st.slew2 = toward(st.slew2, n2, slew);
    const alpha = 1 - Math.exp(-step / Math.max(1, cfg.smoothTauMs));
    st.e1 += alpha * (st.slew1 - st.e1);
    st.e2 += alpha * (st.slew2 - st.e2);
    if (!Number.isFinite(st.e1)) st.e1 = 0;
    if (!Number.isFinite(st.e2)) st.e2 = 0;

    const c1 = schmitt(st.on1, st.e1);
    const c2 = schmitt(st.on2, st.e2);
    let candidate = "rest";
    if (c1 && c2) candidate = "both";
    else if (c1) candidate = "ch1";
    else if (c2) candidate = "ch2";

    let changed = false;
    if (candidate === st.mode) {
      st.pendingMode = null;
      st.pendingSince = null;
    } else {
      if (st.pendingMode !== candidate) {
        st.pendingMode = candidate;
        st.pendingSince = clean.tDeviceMs;
      }
      const lateral = rank(candidate) === rank(st.mode);
      const rising = rank(candidate) > rank(st.mode) || lateral;
      const need = rising ? cfg.holdMs : cfg.releaseMs;
      if (clean.tDeviceMs - st.pendingSince >= need) {
        st.mode = candidate;
        st.on1 = candidate === "ch1" || candidate === "both";
        st.on2 = candidate === "ch2" || candidate === "both";
        st.gateMs = clean.tDeviceMs - st.pendingSince;
        st.pendingMode = null;
        st.pendingSince = null;
        changed = true;
      }
    }

    return snapshot(clean.ch1, clean.ch2, changed);
  }

  return {
    push,
    reset() {
      const next = emptyState();
      Object.assign(st, next);
    },
    setConfig(next) {
      cfg = { ...cfg, ...next };
    },
    setCalibration(next) {
      cal = {
        baseline: [...(next.baseline || cal.baseline)],
        mvc: [...(next.mvc || cal.mvc)],
      };
    },
    getConfig() {
      return { ...cfg };
    },
  };
}

/** Время от ступеньки полного сжатия до первой команды канала 1. */
export function measureStepLatency(config = DEFAULT_CONFIG) {
  const processor = createProcessor(config, DEFAULT_CALIBRATION);
  const startedAt = 30;
  for (let t = 0; t <= 400; t += 5) {
    const out = processor.push({
      tDeviceMs: t,
      ch1: t >= startedAt ? 1 : 0,
      ch2: 0,
    });
    if (t >= startedAt && out.mode === "ch1") return t - startedAt;
  }
  return null;
}
