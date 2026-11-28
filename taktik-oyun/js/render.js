// ============================================================
//  İzometrik çizim (Canvas 2D)
// ============================================================

const VIEW = { cw: 800, ch: 600, dpr: 1, cam: { x: 0, y: 300, zoom: 1 } };
let ctx = null;
let stripe = { calm: null, warn: null, alarm: null };

function iso(gx, gy) { return { x: (gx - gy) * TILE_W / 2, y: (gx + gy) * TILE_H / 2 }; }
function screenToWorld(sx, sy) {
  const c = VIEW.cam;
  return { x: (sx - VIEW.cw / 2) / c.zoom + c.x, y: (sy - VIEW.ch / 2) / c.zoom + c.y };
}
function worldToGrid(wx, wy) {
  const a = wx / (TILE_W / 2), b = wy / (TILE_H / 2);
  return { x: (a + b) / 2, y: (b - a) / 2 };
}
function gridToScreen(gx, gy, h) {
  const p = iso(gx, gy), c = VIEW.cam;
  return { x: (p.x - c.x) * c.zoom + VIEW.cw / 2, y: (p.y - (h || 0) - c.y) * c.zoom + VIEW.ch / 2 };
}

function makeStripe(color) {
  const cv = document.createElement('canvas');
  cv.width = cv.height = 10;
  const g = cv.getContext('2d');
  g.strokeStyle = color; g.lineWidth = 2.2;
  g.beginPath(); g.moveTo(-2, 12); g.lineTo(12, -2); g.moveTo(-2, 2); g.lineTo(2, -2); g.moveTo(8, 12); g.lineTo(12, 8); g.stroke();
  return ctx.createPattern(cv, 'repeat');
}

function initRender(canvas) {
  ctx = canvas.getContext('2d');
  stripe.calm = makeStripe('rgba(110,220,170,0.55)');
  stripe.warn = makeStripe('rgba(250,190,70,0.6)');
  stripe.alarm = makeStripe('rgba(240,80,70,0.6)');
}

function resizeCanvas(canvas) {
  VIEW.dpr = window.devicePixelRatio || 1;
  VIEW.cw = window.innerWidth; VIEW.ch = window.innerHeight;
  canvas.width = Math.round(VIEW.cw * VIEW.dpr); canvas.height = Math.round(VIEW.ch * VIEW.dpr);
  canvas.style.width = VIEW.cw + 'px'; canvas.style.height = VIEW.ch + 'px';
}

function hash(x, y) { let h = x * 374761393 + y * 668265263; h = (h ^ (h >>> 13)) * 1274126177; return ((h ^ (h >>> 16)) >>> 0) / 4294967296; }

function diamond(gx, gy, lift) {
  const a = iso(gx, gy), b = iso(gx + 1, gy), c = iso(gx + 1, gy + 1), d = iso(gx, gy + 1);
  ctx.beginPath();
  ctx.moveTo(a.x, a.y - lift); ctx.lineTo(b.x, b.y - lift); ctx.lineTo(c.x, c.y - lift); ctx.lineTo(d.x, d.y - lift);
  ctx.closePath();
}

function drawGround(s, t) {
  for (let y = 0; y < s.H; y++) for (let x = 0; x < s.W; x++) {
    const tl = s.grid[y * s.W + x];
    const n = hash(x, y);
    let col;
    if (tl === '~') {
      const w = Math.sin(t * 1.5 + x * 0.7 + y * 0.4) * 6;
      col = `rgb(${46 + w},${104 + w},${140 + w})`;
    } else if (tl === '*') col = `rgb(${92 + n * 12},${118 + n * 14},${66})`;
    else if (tl === 'X') col = `rgb(${120 + n * 10},${170 + n * 10},${110})`;
    else if (tl === 'O') col = '#8a6a48';
    else {
      const k = n * 14;
      col = (x + y) % 2 ? `rgb(${196 + k},${176 + k},${136 + k})` : `rgb(${188 + k},${168 + k},${128 + k})`;
    }
    diamond(x, y, 0);
    ctx.fillStyle = col; ctx.fill();
    if (tl === 'X') { ctx.strokeStyle = 'rgba(230,255,200,0.6)'; ctx.lineWidth = 1.5; ctx.stroke(); }
  }
}

// --- Görüş konisi geometrisi
function computeCone(s, e) {
  const range = e.elite ? ELITE_RANGE : RANGE;
  const N = 48, rays = [];
  for (let i = 0; i <= N; i++) {
    const a = e.face - FOV / 2 + FOV * i / N;
    const r = castRay(s, e.x, e.y, a, range);
    const bright = Math.min(NEAR, r.low, r.high);
    rays.push({ a, bright, far: r.high });
  }
  return rays;
}

function conePoint(e, a, r) { return iso(e.x + Math.cos(a) * r, e.y + Math.sin(a) * r); }

function drawCone(s, e, strong) {
  const rays = computeCone(s, e);
  const st = e.state === 'alarm' ? 'alarm' : (e.state === 'investigate' || e.state === 'distracted') ? 'warn' : 'calm';
  const fill = { calm: 'rgba(90,210,160,', warn: 'rgba(250,180,60,', alarm: 'rgba(235,70,60,' }[st];
  const k = strong ? 1 : 0.65;
  const eye = iso(e.x, e.y);
  // parlak bölge
  ctx.beginPath(); ctx.moveTo(eye.x, eye.y);
  for (const r of rays) { const p = conePoint(e, r.a, r.bright); ctx.lineTo(p.x, p.y); }
  ctx.closePath(); ctx.fillStyle = fill + (0.32 * k) + ')'; ctx.fill();
  // çizgili bölge (çömelen görünmez)
  ctx.beginPath();
  rays.forEach((r, i) => { const p = conePoint(e, r.a, r.far); i ? ctx.lineTo(p.x, p.y) : ctx.moveTo(p.x, p.y); });
  for (let i = rays.length - 1; i >= 0; i--) { const p = conePoint(e, rays[i].a, rays[i].bright); ctx.lineTo(p.x, p.y); }
  ctx.closePath();
  ctx.globalAlpha = k; ctx.fillStyle = stripe[st]; ctx.fill();
  ctx.fillStyle = fill + (0.08 * k) + ')'; ctx.fill(); ctx.globalAlpha = 1;
  // dış kenar
  ctx.beginPath(); ctx.moveTo(eye.x, eye.y);
  for (const r of rays) { const p = conePoint(e, r.a, r.far); ctx.lineTo(p.x, p.y); }
  ctx.closePath(); ctx.strokeStyle = fill + (0.55 * k) + ')'; ctx.lineWidth = 1.2; ctx.stroke();
  // sarı tespit dolumu
  if (e.progress > 0.01 && e.state !== 'alarm') {
    ctx.beginPath(); ctx.moveTo(eye.x, eye.y);
    for (const r of rays) { const p = conePoint(e, r.a, Math.min(e.progress, r.far)); ctx.lineTo(p.x, p.y); }
    ctx.closePath(); ctx.fillStyle = 'rgba(255,214,40,0.6)'; ctx.fill();
  }
}

function isoEllipse(gx, gy, r) {
  const p = iso(gx, gy);
  ctx.beginPath();
  ctx.ellipse(p.x, p.y, r * TILE_W / 2 * Math.SQRT2, r * TILE_H / 2 * Math.SQRT2, 0, 0, Math.PI * 2);
}

// --- Bloklar
function drawBlock(x, y, h, top, left, right) {
  const a = iso(x, y), b = iso(x + 1, y), c = iso(x + 1, y + 1), d = iso(x, y + 1);
  ctx.beginPath(); ctx.moveTo(d.x, d.y); ctx.lineTo(c.x, c.y); ctx.lineTo(c.x, c.y - h); ctx.lineTo(d.x, d.y - h); ctx.closePath();
  ctx.fillStyle = left; ctx.fill();
  ctx.beginPath(); ctx.moveTo(c.x, c.y); ctx.lineTo(b.x, b.y); ctx.lineTo(b.x, b.y - h); ctx.lineTo(c.x, c.y - h); ctx.closePath();
  ctx.fillStyle = right; ctx.fill();
  ctx.beginPath(); ctx.moveTo(a.x, a.y - h); ctx.lineTo(b.x, b.y - h); ctx.lineTo(c.x, c.y - h); ctx.lineTo(d.x, d.y - h); ctx.closePath();
  ctx.fillStyle = top; ctx.fill();
  ctx.strokeStyle = 'rgba(0,0,0,0.18)'; ctx.lineWidth = 1; ctx.stroke();
}

function drawTileObject(s, x, y, tl) {
  if (tl === '#') {
    const border = x === 0 || y === 0 || x === s.W - 1 || y === s.H - 1;
    if (border) drawBlock(x, y, 22, '#6b5a48', '#857058', '#6f5d49');
    else drawBlock(x, y, WALL_H, '#9a5b3e', '#e2cfaa', '#c4ad86');
  } else if (tl === 'L') {
    drawBlock(x, y, WALL_H, '#9a5b3e', '#5a3a22', '#4a2f1b');
    const c = iso(x + 0.5, y + 1);
    ctx.fillStyle = '#e6c25a'; ctx.beginPath(); ctx.arc(c.x - 8, c.y - 22, 3, 0, Math.PI * 2); ctx.fill();
  } else if (tl === '=') {
    drawBlock(x, y, CRATE_H, '#b98a52', '#9a6e3c', '#835c31');
    const t = iso(x + 0.5, y + 0.5);
    ctx.strokeStyle = 'rgba(60,35,15,0.5)'; ctx.beginPath(); ctx.moveTo(t.x - 16, t.y - CRATE_H); ctx.lineTo(t.x + 16, t.y - CRATE_H); ctx.stroke();
  } else if (tl === '*') {
    const c = iso(x + 0.5, y + 0.5);
    const blobs = [[-12, -4, 11], [10, -3, 10], [0, -10, 12], [-3, 2, 9], [6, 4, 8]];
    for (const [dx, dy, r] of blobs) {
      ctx.beginPath(); ctx.arc(c.x + dx, c.y + dy - 6, r, 0, Math.PI * 2);
      ctx.fillStyle = '#4f7a34'; ctx.fill();
    }
    for (const [dx, dy, r] of blobs) {
      ctx.beginPath(); ctx.arc(c.x + dx - 2, c.y + dy - 9, r * 0.6, 0, Math.PI * 2);
      ctx.fillStyle = '#679a44'; ctx.fill();
    }
  } else if (tl === 'D') {
    const c = iso(x + 0.5, y + 0.5);
    const bob = Math.sin(performance.now() / 300) * 3;
    ctx.save(); ctx.translate(c.x, c.y - 18 + bob);
    ctx.shadowColor = '#ffe680'; ctx.shadowBlur = 16;
    ctx.fillStyle = '#f5ecd0'; ctx.fillRect(-8, -10, 16, 20);
    ctx.shadowBlur = 0; ctx.fillStyle = '#b43c2e'; ctx.fillRect(-8, -2, 16, 4);
    ctx.restore();
  } else if (tl === 'O') {
    const a = iso(x, y), b = iso(x + 1, y);
    ctx.strokeStyle = '#4a2f1b'; ctx.lineWidth = 4;
    ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(a.x, a.y - WALL_H); ctx.lineTo(b.x, b.y - WALL_H); ctx.lineTo(b.x, b.y); ctx.stroke();
  }
}

// --- Birimler
function drawFigure(p, o) {
  // o: {color, crouched, elite, face, selected, alpha, outline}
  const h = o.crouched ? 18 : 30;
  ctx.globalAlpha = o.alpha == null ? 1 : o.alpha;
  if (!o.outline) {
    ctx.fillStyle = 'rgba(0,0,0,0.28)';
    ctx.beginPath(); ctx.ellipse(p.x, p.y, 11, 5.5, 0, 0, Math.PI * 2); ctx.fill();
  }
  // gövde
  ctx.fillStyle = o.color;
  ctx.beginPath();
  if (o.elite) {
    ctx.moveTo(p.x - 10, p.y - 1); ctx.lineTo(p.x + 10, p.y - 1); ctx.lineTo(p.x + 7, p.y - h); ctx.lineTo(p.x - 7, p.y - h);
  } else {
    ctx.roundRect(p.x - 7, p.y - h, 14, h - 1, 5);
  }
  ctx.closePath(); ctx.fill();
  if (o.trim) { ctx.strokeStyle = o.trim; ctx.lineWidth = 1.5; ctx.stroke(); }
  // baş
  ctx.fillStyle = o.skin || '#e8c39e';
  ctx.beginPath(); ctx.arc(p.x, p.y - h - 5, 6, 0, Math.PI * 2); ctx.fill();
  if (o.hat) {
    ctx.fillStyle = o.hat;
    ctx.beginPath(); ctx.ellipse(p.x, p.y - h - 8, 10, 3.5, 0, 0, Math.PI * 2); ctx.fill();
    ctx.fillRect(p.x - 5, p.y - h - 15, 10, 7);
  }
  // bakış yönü
  if (o.face != null) {
    const d = iso(Math.cos(o.face), Math.sin(o.face));
    const l = Math.hypot(d.x, d.y) || 1;
    ctx.fillStyle = '#222';
    ctx.beginPath(); ctx.arc(p.x + d.x / l * 4, p.y - h - 5 + d.y / l * 2.5, 1.8, 0, Math.PI * 2); ctx.fill();
  }
  ctx.globalAlpha = 1;
}

function drawBody(p, b) {
  ctx.fillStyle = 'rgba(0,0,0,0.25)';
  ctx.beginPath(); ctx.ellipse(p.x, p.y, 16, 6, 0, 0, Math.PI * 2); ctx.fill();
  ctx.fillStyle = b.elite ? '#2b2b33' : '#6d727c';
  ctx.beginPath(); ctx.ellipse(p.x + 2, p.y - 3, 13, 5, -0.25, 0, Math.PI * 2); ctx.fill();
  ctx.fillStyle = '#d2b08c';
  ctx.beginPath(); ctx.arc(p.x - 12, p.y - 1, 4.5, 0, Math.PI * 2); ctx.fill();
}

function enemyLook(e) {
  return e.elite
    ? { color: '#2b2b33', trim: '#c9a227', hat: '#1b1b20', skin: '#d9b48f' }
    : { color: '#6d7d93', hat: '#4b5566', skin: '#e0bb94' };
}

function render(s, ui, t) {
  const c = VIEW.cam;
  ctx.setTransform(1, 0, 0, 1, 0, 0);
  ctx.fillStyle = '#1d1a17'; ctx.fillRect(0, 0, ctx.canvas.width, ctx.canvas.height);
  ctx.setTransform(VIEW.dpr * c.zoom, 0, 0, VIEW.dpr * c.zoom,
    VIEW.dpr * (VIEW.cw / 2 - c.x * c.zoom), VIEW.dpr * (VIEW.ch / 2 - c.y * c.zoom));

  drawGround(s, t);

  // koniler
  for (const e of s.enemies) {
    if (e.dead) continue;
    const strong = ui.hoverEnemy === e.id || ui.pinned.includes(e.id);
    if (ui.showAllCones || strong || e.progress > 0 || e.state === 'alarm') drawCone(s, e, strong || !ui.showAllCones);
  }

  // ses halkaları
  for (const f of s.effects) {
    if (f.type !== 'ring') continue;
    const k = f.t / f.dur;
    isoEllipse(f.x, f.y, f.r * (0.3 + 0.7 * k));
    ctx.strokeStyle = `rgba(110,170,255,${0.8 * (1 - k)})`; ctx.lineWidth = 2.5; ctx.stroke();
  }

  // hedefleme önizlemesi
  const ti = ui.targetInfo;
  if (ti && ti.circle) {
    isoEllipse(ti.circle.x, ti.circle.y, ti.circle.r);
    ctx.fillStyle = 'rgba(90,150,255,0.12)'; ctx.fill();
    ctx.strokeStyle = 'rgba(120,170,255,0.9)'; ctx.lineWidth = 2; ctx.setLineDash([6, 5]); ctx.stroke(); ctx.setLineDash([]);
  }
  if (ti && ti.rangeCircle) {
    isoEllipse(ti.rangeCircle.x, ti.rangeCircle.y, ti.rangeCircle.r);
    ctx.strokeStyle = 'rgba(255,255,255,0.25)'; ctx.lineWidth = 1.5; ctx.setLineDash([3, 6]); ctx.stroke(); ctx.setLineDash([]);
  }
  if (ti && ti.line) {
    const a = iso(ti.line.x, ti.line.y), b = iso(ti.line.x2, ti.line.y2);
    ctx.strokeStyle = ti.valid ? 'rgba(120,255,140,0.9)' : 'rgba(255,90,80,0.9)';
    ctx.lineWidth = 2; ctx.setLineDash([8, 5]);
    ctx.beginPath(); ctx.moveTo(a.x, a.y - 18); ctx.lineTo(b.x, b.y - 18); ctx.stroke(); ctx.setLineDash([]);
  }

  // yol önizlemeleri ve plan kuyruğu
  for (const ch of s.chars) {
    if (ch.dead || !ch.path || !ch.path.length) continue;
    ctx.strokeStyle = CHAR_DEFS[ch.id].color; ctx.globalAlpha = 0.55; ctx.lineWidth = 2; ctx.setLineDash([4, 6]);
    ctx.beginPath(); let p = iso(ch.x, ch.y); ctx.moveTo(p.x, p.y);
    for (const q of ch.path) { p = iso(q.x, q.y); ctx.lineTo(p.x, p.y); }
    ctx.stroke(); ctx.setLineDash([]); ctx.globalAlpha = 1;
  }
  for (const id in ui.queue) {
    const q = ui.queue[id], ch = charById(s, id);
    if (!ch) continue;
    const col = CHAR_DEFS[id].color;
    let tx = q.x, ty = q.y;
    if (q.target) { const e = enemyById(s, q.target); tx = e.x; ty = e.y; }
    if (q.type === 'pick') { tx = q.dx + 0.5; ty = q.dy + 0.5; }
    if (q.type === 'whistle') { tx = ch.x; ty = ch.y; }
    const a = iso(ch.x, ch.y), b = iso(tx, ty);
    ctx.strokeStyle = col; ctx.lineWidth = 3; ctx.setLineDash([10, 6]);
    ctx.beginPath(); ctx.moveTo(a.x, a.y); ctx.lineTo(b.x, b.y); ctx.stroke(); ctx.setLineDash([]);
    ctx.fillStyle = col; ctx.beginPath(); ctx.arc(b.x, b.y, 6, 0, Math.PI * 2); ctx.fill();
    const label = { move: 'Yürü', melee: CHAR_DEFS[id].q.name, shoot: 'Ateş', throw: 'Taş', whistle: 'Islık', pick: 'Aç' }[q.type];
    ctx.font = 'bold 12px system-ui, sans-serif'; ctx.textAlign = 'center';
    ctx.fillStyle = '#000'; ctx.fillText(label, b.x + 1, b.y - 11);
    ctx.fillStyle = '#fff'; ctx.fillText(label, b.x, b.y - 12);
  }

  // seçim halkaları
  for (const ch of s.chars) {
    if (ch.dead) continue;
    if (ui.selected === ch.id) {
      isoEllipse(ch.x, ch.y, 0.5);
      ctx.strokeStyle = CHAR_DEFS[ch.id].color; ctx.lineWidth = 3; ctx.stroke();
    }
  }
  for (const id of ui.highlight || []) {
    const e = enemyById(s, id); if (!e || e.dead) continue;
    isoEllipse(e.x, e.y, 0.55); ctx.strokeStyle = 'rgba(110,170,255,1)'; ctx.lineWidth = 3; ctx.stroke();
  }
  if (ti && ti.enemy) {
    const e = enemyById(s, ti.enemy);
    if (e) { isoEllipse(e.x, e.y, 0.6); ctx.strokeStyle = ti.valid ? '#7dff8c' : '#ff5a50'; ctx.lineWidth = 3; ctx.stroke(); }
  }

  // derinlik sıralı nesneler
  const objs = [];
  for (let y = 0; y < s.H; y++) for (let x = 0; x < s.W; x++) {
    const tl = s.grid[y * s.W + x];
    if (tl === '#' || tl === 'L' || tl === '=' || tl === '*' || tl === 'D' || tl === 'O')
      objs.push({ d: x + y + 1, k: 0, fn: () => drawTileObject(s, x, y, tl) });
  }
  for (const b of s.bodies) {
    if (b.carriedBy) continue;
    objs.push({ d: b.x + b.y - 0.3, k: 1, fn: () => { const p = iso(b.x, b.y); ctx.globalAlpha = bodyHidden(s, b) ? 0.35 : 1; drawBody(p, b); ctx.globalAlpha = 1; } });
  }
  for (const e of s.enemies) {
    if (e.dead) continue;
    objs.push({ d: e.x + e.y, k: 2, fn: () => drawFigure(iso(e.x, e.y), Object.assign({ face: e.face }, enemyLook(e))) });
  }
  for (const ch of s.chars) {
    if (ch.dead) continue;
    objs.push({ d: ch.x + ch.y, k: 2, fn: () => {
      const p = iso(ch.x, ch.y);
      if (ch.carrying) { const b = bodyById(s, ch.carrying); drawBody({ x: p.x + 4, y: p.y - (ch.crouched ? 14 : 24) }, b); }
      drawFigure(p, { color: CHAR_DEFS[ch.id].color, crouched: ch.crouched, face: ch.face });
    } });
  }
  objs.sort((a, b) => a.d - b.d || a.k - b.k);
  for (const o of objs) o.fn();

  // siluetler (duvar arkasındaki kendi adamlarımız)
  for (const ch of s.chars) {
    if (ch.dead) continue;
    drawFigure(iso(ch.x, ch.y), { color: CHAR_DEFS[ch.id].color, crouched: ch.crouched, alpha: 0.28, outline: true });
  }

  // efektler
  for (const f of s.effects) {
    const k = f.t / f.dur;
    if (f.type === 'tracer') {
      const a = iso(f.x, f.y), b = iso(f.x2, f.y2);
      ctx.strokeStyle = `rgba(255,240,180,${1 - k})`; ctx.lineWidth = 2;
      ctx.beginPath(); ctx.moveTo(a.x, a.y - 20); ctx.lineTo(b.x, b.y - 20); ctx.stroke();
    } else if (f.type === 'stone') {
      const x = f.x + (f.x2 - f.x) * k, y = f.y + (f.y2 - f.y) * k;
      const p = iso(x, y), hgt = Math.sin(k * Math.PI) * 60;
      ctx.fillStyle = '#ddd'; ctx.beginPath(); ctx.arc(p.x, p.y - 20 - hgt, 3.5, 0, Math.PI * 2); ctx.fill();
    }
  }

  // eylem ilerlemesi ve durum simgeleri
  ctx.textAlign = 'center';
  for (const ch of s.chars) {
    if (ch.dead || !ch.action) continue;
    const p = iso(ch.x, ch.y), k = 1 - ch.action.t / ch.action.total;
    ctx.fillStyle = 'rgba(0,0,0,0.6)'; ctx.fillRect(p.x - 16, p.y - 52, 32, 5);
    ctx.fillStyle = CHAR_DEFS[ch.id].color; ctx.fillRect(p.x - 16, p.y - 52, 32 * k, 5);
  }
  for (const e of s.enemies) {
    if (e.dead) continue;
    const p = iso(e.x, e.y);
    let icon = null, col = null;
    if (e.state === 'alarm') { icon = '!'; col = '#ff4b3e'; }
    else if (e.state === 'investigate' || e.state === 'distracted') { icon = '?'; col = '#ffc23d'; }
    else if (e.progress > 0) { icon = '?'; col = '#ffe680'; }
    if (icon) {
      ctx.font = 'bold 20px system-ui, sans-serif';
      ctx.fillStyle = '#000'; ctx.fillText(icon, p.x + 1, p.y - 49);
      ctx.fillStyle = col; ctx.fillText(icon, p.x, p.y - 50);
    }
    if (ui.hoverEnemy === e.id) {
      ctx.font = '12px system-ui, sans-serif';
      const name = e.elite ? 'Elit muhafız' : 'Muhafız';
      ctx.fillStyle = '#000'; ctx.fillText(name, p.x + 1, p.y + 19);
      ctx.fillStyle = e.elite ? '#f0cf5a' : '#fff'; ctx.fillText(name, p.x, p.y + 18);
    }
  }

  ctx.setTransform(VIEW.dpr, 0, 0, VIEW.dpr, 0, 0);
  if (ui.plan) {
    ctx.fillStyle = 'rgba(30,60,120,0.18)'; ctx.fillRect(0, 0, VIEW.cw, VIEW.ch);
    ctx.strokeStyle = 'rgba(140,190,255,0.7)'; ctx.lineWidth = 6; ctx.strokeRect(3, 3, VIEW.cw - 6, VIEW.ch - 6);
  }
  if (ui.slowmo) {
    ctx.fillStyle = 'rgba(255,210,40,0.07)'; ctx.fillRect(0, 0, VIEW.cw, VIEW.ch);
  }
}
