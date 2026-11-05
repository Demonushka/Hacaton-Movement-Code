/**
 * Эмулятор двух каналов ЭМГ.
 * Клавиатура, ползунки, удержание пальцем и триггеры геймпада
 * подменяют сгибатели и разгибатели. Это стенд, не интерфейс игры.
 */
export class EmgEmulator {
  constructor() {
    this.t0 = performance.now();
    this.slider1 = 0;
    this.slider2 = 0;
    this.key1 = false;
    this.key2 = false;
    this.pointer1 = false;
    this.pointer2 = false;
    this.effort = 0.82;
    this.noise = 0;
    this.override = null;
    this.onActivity = null;
    this._onKeyDown = (event) => this._key(event, true);
    this._onKeyUp = (event) => this._key(event, false);
    this._onBlur = () => {
      this.key1 = false;
      this.key2 = false;
      this.pointer1 = false;
      this.pointer2 = false;
    };
    window.addEventListener("keydown", this._onKeyDown);
    window.addEventListener("keyup", this._onKeyUp);
    window.addEventListener("blur", this._onBlur);
  }

  attach(root) {
    if (!root) return;
    const ch1 = root.querySelector("#ch1");
    const ch2 = root.querySelector("#ch2");
    const hold1 = root.querySelector("#hold1");
    const hold2 = root.querySelector("#hold2");
    const effort = root.querySelector("#effort");
    ch1?.addEventListener("input", () => {
      this.slider1 = numberOrZero(ch1.value);
    });
    ch2?.addEventListener("input", () => {
      this.slider2 = numberOrZero(ch2.value);
    });
    if (effort) {
      effort.value = String(this.effort);
      effort.addEventListener("input", () => {
        this.effort = clampEffort(effort.value);
      });
    }
    this._bindHold(hold1, "pointer1");
    this._bindHold(hold2, "pointer2");
    this.root = root;
    this._syncEffortLabel();
  }

  destroy() {
    window.removeEventListener("keydown", this._onKeyDown);
    window.removeEventListener("keyup", this._onKeyUp);
    window.removeEventListener("blur", this._onBlur);
  }

  /**
   * Подмена входа для проверки. null возвращает стенд.
   * @param {{ch1:number, ch2:number} | null} value
   */
  setOverride(value) {
    this.override = value;
  }

  read() {
    let ch1;
    let ch2;
    if (this.override) {
      ch1 = clamp01(this.override.ch1);
      ch2 = clamp01(this.override.ch2);
    } else {
      const pad = readGamepad();
      const keyAmp = this.effort;
      ch1 = Math.max(this.slider1, this.key1 || this.pointer1 ? keyAmp : 0, pad.ch1);
      ch2 = Math.max(this.slider2, this.key2 || this.pointer2 ? keyAmp : 0, pad.ch2);
    }
    if (this.noise > 0) {
      ch1 = clamp01(ch1 + (Math.random() * 2 - 1) * this.noise);
      ch2 = clamp01(ch2 + (Math.random() * 2 - 1) * this.noise);
    }
    return {
      tDeviceMs: performance.now() - this.t0,
      ch1,
      ch2,
    };
  }

  _bindHold(node, flag) {
    if (!node) return;
    const down = (event) => {
      event.preventDefault();
      this[flag] = true;
      this.onActivity?.();
      node.setPointerCapture?.(event.pointerId);
    };
    const up = () => {
      this[flag] = false;
    };
    node.addEventListener("pointerdown", down);
    node.addEventListener("pointerup", up);
    node.addEventListener("pointercancel", up);
    node.addEventListener("lostpointercapture", up);
  }

  _key(event, down) {
    const code = event.code;
    const handled =
      code === "KeyA" ||
      code === "KeyL" ||
      code === "KeyW" ||
      code === "KeyS" ||
      code === "ArrowUp" ||
      code === "ArrowDown";
    if (!handled) return;
    event.preventDefault();
    if (down) this.onActivity?.();
    if (code === "KeyA") this.key1 = down;
    if (code === "KeyL") this.key2 = down;
    if (down && (code === "KeyW" || code === "ArrowUp")) {
      this.effort = clampEffort(this.effort + 0.05);
      this._syncEffortLabel();
    }
    if (down && (code === "KeyS" || code === "ArrowDown")) {
      this.effort = clampEffort(this.effort - 0.05);
      this._syncEffortLabel();
    }
  }

  _syncEffortLabel() {
    const effort = this.root?.querySelector("#effort");
    const label = this.root?.querySelector("#effort-label");
    if (effort && document.activeElement !== effort) effort.value = String(this.effort);
    if (label) label.textContent = `${Math.round(this.effort * 100)}%`;
  }
}

function readGamepad() {
  const pads = navigator.getGamepads ? navigator.getGamepads() : [];
  let ch1 = 0;
  let ch2 = 0;
  for (const pad of pads) {
    if (!pad) continue;
    const left = pad.buttons[6]?.value || 0;
    const right = pad.buttons[7]?.value || 0;
    ch1 = Math.max(ch1, left);
    ch2 = Math.max(ch2, right);
  }
  return { ch1, ch2 };
}

function numberOrZero(value) {
  const n = Number(value);
  return Number.isFinite(n) ? clamp01(n) : 0;
}

function clampEffort(value) {
  const n = Number(value);
  if (!Number.isFinite(n)) return 0.82;
  return Math.min(1, Math.max(0.2, Math.round(n * 100) / 100));
}

function clamp01(value) {
  if (value <= 0) return 0;
  if (value >= 1) return 1;
  return value;
}
