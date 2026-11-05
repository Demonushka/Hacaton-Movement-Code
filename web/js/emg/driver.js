import { EmgEmulator } from "./emulator.js";

/**
 * Точка замены эмулятора на драйвер протеза.
 * Класс источника должен реализовать read(): { tDeviceMs, ch1, ch2 } | null.
 *
 * Пример будущей замены — одна строка:
 *   return new ProsthesisDriver();
 */
export function createEmgSource(options = {}) {
  if (options.source) return options.source;
  return new EmgEmulator();
}
