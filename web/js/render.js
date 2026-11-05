const MOODS = {
  title: ["#14101f", "#24324a", "#c9843a"],
  tutorial: ["#1a140f", "#3a2a22", "#e0a15a"],
  hub: ["#10151f", "#243044", "#d7b56a"],
  threshold: ["#140f18", "#3a2a22", "#e0a15a"],
  bowl: ["#0e1c1c", "#1d3a38", "#3ec7b0"],
  duel: ["#160f16", "#3a2230", "#d35d6e"],
  results: ["#12151c", "#2a3142", "#e4b15a"],
};

export function createRenderer(canvas) {
  const ctx = canvas.getContext("2d");
  const dust = Array.from({ length: 48 }, () => spawnDust(1));
  let sparks = [];
  let lastBurst = 0;
  let width = 1;
  let height = 1;

  function resize() {
    const dpr = Math.min(2, window.devicePixelRatio || 1);
    width = window.innerWidth;
    height = window.innerHeight;
    canvas.width = Math.floor(width * dpr);
    canvas.height = Math.floor(height * dpr);
    canvas.style.width = `${width}px`;
    canvas.style.height = `${height}px`;
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
  }

  resize();
  window.addEventListener("resize", resize);

  function draw(now, intent, visual) {
    const mood = MOODS[visual.mood] || MOODS.hub;
    const sky = ctx.createLinearGradient(0, 0, 0, height);
    sky.addColorStop(0, mood[0]);
    sky.addColorStop(0.55, mood[1]);
    sky.addColorStop(1, "#07080d");
    ctx.fillStyle = sky;
    ctx.fillRect(0, 0, width, height);

    const glowX = width > 1100 ? 210 : width * 0.5;
    const glowY = width > 1100 ? height * 0.62 : 78;
    const glow = ctx.createRadialGradient(glowX, glowY, 20, glowX, glowY, width * 0.4);
    glow.addColorStop(0, hexAlpha(mood[2], 0.2));
    glow.addColorStop(1, "rgba(0,0,0,0)");
    ctx.fillStyle = glow;
    ctx.fillRect(0, 0, width, height);

    const wide = width > 1100;
    const hx = wide ? 210 : width * 0.5;
    const hy = wide ? height * 0.62 : 78;
    const hand = wide ? Math.min(width, height) * 0.26 : 64;
    drawArches(ctx, width, height, mood[2], now, wide ? { x: hx, y: hy } : null);
    drawDust(ctx, dust, width, height, now);
    drawRune(ctx, hx, hy, hand * 0.55, now, intent, mood[2]);
    drawHand(ctx, hx, hy, hand, now, intent);
    if (visual.side) drawShadow(ctx, width, height, visual.side, now, mood[2]);
    if (visual.burst && visual.burst !== lastBurst) {
      lastBurst = visual.burst;
      sparks = sparks.concat(spawnSparks(width * 0.5, height * 0.58, mood[2]));
    }
    sparks = sparks.filter((spark) => spark.life > 0);
    for (const spark of sparks) {
      spark.life -= 0.016;
      spark.x += spark.vx;
      spark.y += spark.vy;
      spark.vy += 0.02;
      ctx.globalAlpha = Math.max(0, spark.life);
      ctx.fillStyle = spark.color;
      ctx.beginPath();
      ctx.arc(spark.x, spark.y, spark.r, 0, Math.PI * 2);
      ctx.fill();
    }
    ctx.globalAlpha = 1;
    const vignette = ctx.createRadialGradient(width * 0.5, height * 0.35, width * 0.2, width * 0.5, height * 0.4, width * 0.75);
    vignette.addColorStop(0, "rgba(0,0,0,0)");
    vignette.addColorStop(1, "rgba(0,0,0,0.45)");
    ctx.fillStyle = vignette;
    ctx.fillRect(0, 0, width, height);
  }

  return { draw };
}

function drawArches(ctx, width, height, color, now, anchor) {
  ctx.save();
  ctx.translate(anchor?.x ?? width * 0.5, anchor?.y ?? height * 0.72);
  ctx.strokeStyle = hexAlpha(color, 0.35);
  ctx.lineWidth = 2;
  for (let i = 3; i >= 1; i -= 1) {
    const sway = Math.sin(now / 1800 + i) * 6;
    ctx.beginPath();
    ctx.moveTo(-90 * i + sway, 40);
    ctx.quadraticCurveTo(0, -70 * i, 90 * i + sway, 40);
    ctx.stroke();
  }
  ctx.restore();
}

function drawRune(ctx, x, y, radius, now, intent, color) {
  ctx.save();
  ctx.translate(x, y);
  ctx.rotate(now / 8000);
  ctx.strokeStyle = hexAlpha(color, 0.45 + intent.coactivation * 0.4);
  ctx.lineWidth = 1.5;
  ctx.beginPath();
  ctx.arc(0, 0, radius, 0, Math.PI * 2);
  ctx.stroke();
  for (let i = 0; i < 8; i += 1) {
    const angle = (i / 8) * Math.PI * 2;
    ctx.beginPath();
    ctx.moveTo(Math.cos(angle) * (radius - 8), Math.sin(angle) * (radius - 8));
    ctx.lineTo(Math.cos(angle) * (radius + 6), Math.sin(angle) * (radius + 6));
    ctx.stroke();
  }
  ctx.restore();
}

function drawHand(ctx, x, y, size, now, intent) {
  const flex = clamp(intent.ch1 * 0.95 - intent.ch2 * 0.2);
  const spread = clamp(intent.ch2 * 0.65);
  const idle = intent.ch1 < 0.08 && intent.ch2 < 0.08 ? Math.sin(now / 900) * 0.05 : 0;
  const curl = flex * 1.15 + idle;
  const shake = intent.ch1 > 0.4 && intent.ch2 > 0.4 ? Math.sin(now / 42) * 3 : 0;
  ctx.save();
  ctx.translate(x + shake, y);
  ctx.lineCap = "round";
  ctx.lineJoin = "round";
  ctx.strokeStyle = "#f0d7a2";
  ctx.fillStyle = "rgba(46, 34, 24, 0.96)";
  ctx.lineWidth = Math.max(5, size * 0.048);
  ctx.shadowColor = "rgba(228, 177, 90, 0.4)";
  ctx.shadowBlur = 18;

  roundRect(ctx, -size * 0.17, size * 0.14, size * 0.34, size * 0.16, 8);
  ctx.fill();
  ctx.stroke();

  ctx.beginPath();
  ctx.moveTo(-size * 0.2, size * 0.12);
  ctx.quadraticCurveTo(-size * 0.28, -size * 0.02, -size * 0.1, -size * 0.1);
  ctx.lineTo(size * 0.16, -size * 0.08);
  ctx.quadraticCurveTo(size * 0.28, 0.02, size * 0.2, size * 0.16);
  ctx.closePath();
  ctx.fill();
  ctx.stroke();

  [-0.12, -0.04, 0.04, 0.12].forEach((offset, index) => {
    const length = size * (0.36 - index * 0.025);
    const rootX = offset * size * (1 + spread * 0.35);
    const rootY = -size * 0.02;
    const mid = -0.12 + curl * 0.85 + index * 0.03;
    const tip = mid + curl * 0.7;
    const midX = rootX + Math.sin(mid) * length * 0.55;
    const midY = rootY - Math.cos(mid) * length * 0.55;
    const tipX = midX + Math.sin(tip) * length * 0.45;
    const tipY = midY - Math.cos(tip) * length * 0.45;
    ctx.beginPath();
    ctx.moveTo(rootX, rootY);
    ctx.lineTo(midX, midY);
    ctx.lineTo(tipX, tipY);
    ctx.stroke();
    ctx.beginPath();
    ctx.arc(midX, midY, size * 0.03, 0, Math.PI * 2);
    ctx.fill();
  });

  const thumb = 2.45 - spread * 0.9 + flex * 0.3;
  ctx.beginPath();
  ctx.moveTo(-size * 0.16, size * 0.04);
  ctx.quadraticCurveTo(
    -size * 0.42,
    -size * 0.04,
    -size * 0.14 + Math.cos(thumb) * size * 0.32,
    size * 0.04 + Math.sin(thumb) * size * 0.18,
  );
  ctx.stroke();

  ctx.shadowBlur = 0;
  ctx.fillStyle = intent.mode === "ch2" || intent.mode === "both" ? "#8ef0de" : "#f2c56a";
  ctx.beginPath();
  ctx.arc(size * 0.02, size * 0.06, size * 0.048, 0, Math.PI * 2);
  ctx.fill();
  ctx.restore();
}

function roundRect(ctx, x, y, w, h, r) {
  ctx.beginPath();
  ctx.moveTo(x + r, y);
  ctx.arcTo(x + w, y, x + w, y + h, r);
  ctx.arcTo(x + w, y + h, x, y + h, r);
  ctx.arcTo(x, y + h, x, y, r);
  ctx.arcTo(x, y, x + w, y, r);
  ctx.closePath();
}

function drawShadow(ctx, width, height, side, now, color) {
  const places = side === "both" ? ["left", "right"] : [side];
  for (const place of places) {
    if (place === "none") continue;
    const x = place === "left" ? width * 0.2 : width * 0.8;
    ctx.save();
    ctx.translate(x, height * 0.62 + Math.sin(now / 500) * 6);
    ctx.fillStyle = hexAlpha(color, 0.16);
    ctx.beginPath();
    ctx.ellipse(0, 0, 36, 70, 0, 0, Math.PI * 2);
    ctx.fill();
    ctx.restore();
  }
}

function drawDust(ctx, dust, width, height, now) {
  for (const mote of dust) {
    const x = ((mote.x + now * mote.speed) % (width + 40)) - 20;
    const y = mote.y * height;
    ctx.fillStyle = `rgba(244, 232, 210, ${mote.alpha})`;
    ctx.fillRect(x, y, mote.size, mote.size);
  }
}

function spawnDust() {
  return {
    x: Math.random() * 1400,
    y: Math.random(),
    speed: 0.01 + Math.random() * 0.03,
    alpha: 0.15 + Math.random() * 0.45,
    size: 1 + Math.random() * 2,
  };
}

function spawnSparks(x, y, color) {
  return Array.from({ length: 14 }, () => ({
    x,
    y,
    vx: (Math.random() - 0.5) * 3.4,
    vy: -1.2 - Math.random() * 2.4,
    r: 1.5 + Math.random() * 2.5,
    life: 0.7 + Math.random() * 0.4,
    color,
  }));
}

function hexAlpha(hex, alpha) {
  const value = hex.replace("#", "");
  const r = parseInt(value.slice(0, 2), 16);
  const g = parseInt(value.slice(2, 4), 16);
  const b = parseInt(value.slice(4, 6), 16);
  return `rgba(${r}, ${g}, ${b}, ${alpha})`;
}

function clamp(value) {
  return Math.min(1, Math.max(0, value));
}
