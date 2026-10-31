/**
 * Контракт потока 1 — конвенциональная ЭМГ, два канала.
 * Драйвер реального микроконтроллера обязан отдавать тот же объект.
 * tDeviceMs — монотонные миллисекунды источника, не часы телефона.
 *
 * @typedef {Object} EmgSample
 * @property {number} tDeviceMs
 * @property {number} ch1 Сгибатели, амплитуда 0..1
 * @property {number} ch2 Разгибатели, амплитуда 0..1
 */

export const EMG_SAMPLE_KEYS = Object.freeze(["tDeviceMs", "ch1", "ch2"]);

export const COMMANDS = Object.freeze({
  rest: "rest",
  ch1: "ch1",
  ch2: "ch2",
  both: "both",
});

/**
 * @param {unknown} sample
 * @returns {EmgSample | null}
 */
export function sanitizeSample(sample) {
  if (!sample || typeof sample !== "object") return null;
  const tDeviceMs = Number(sample.tDeviceMs);
  if (!Number.isFinite(tDeviceMs)) return null;
  return {
    tDeviceMs,
    ch1: clamp01(sample.ch1),
    ch2: clamp01(sample.ch2),
  };
}

export function clamp01(value) {
  const n = Number(value);
  if (!Number.isFinite(n) || n <= 0) return 0;
  if (n >= 1) return 1;
  return n;
}
