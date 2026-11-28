// ============================================================
//  Girdi, arayüz, oyun döngüsü, hızlı kayıt
// ============================================================

let S = createState();
const UI = {
  started: false, selected: 'demir', targeting: null, targetInfo: null,
  plan: false, queue: {}, pinned: [], hover: null, hoverEnemy: null,
  showAllCones: true, highlight: [], slowmo: false,
  save: null, saveTime: null, endShown: false, overlay: 'start',
};
const mouse = { sx: 0, sy: 0, gx: 0, gy: 0, rdown: false, rdrag: false, lx: 0, ly: 0 };
const keys = new Set();
const canvas = document.getElementById('game');
const $ = (id) => document.getElementById(id);

// ------------------------------------------------------------
//  Kamera
// ------------------------------------------------------------
function centerOn(x, y) { const p = iso(x, y); VIEW.cam.x = p.x; VIEW.cam.y = p.y; }
function centerOnSelected() { const c = charById(S, UI.selected); if (c) centerOn(c.x, c.y); }

// ------------------------------------------------------------
//  Seçim / hedefleme
// ------------------------------------------------------------
function select(id) {
  const c = charById(S, id);
  if (!c || c.dead) return;
  UI.selected = id; UI.targeting = null;
}

function startTargeting(slot) {
  const c = charById(S, UI.selected);
  if (!c || c.dead) return;
  const ab = CHAR_DEFS[c.id][slot];
  if (UI.targeting && UI.targeting.slot === slot && ab.type === 'whistle') {
    giveOrder(c.id, { type: 'whistle' }); UI.targeting = null; return;
  }
  UI.targeting = { char: c.id, slot };
}

function pickUnit(sx, sy) {
  const z = VIEW.cam.zoom;
  let best = null, bd = -1e9;
  const test = (kind, u) => {
    const p = gridToScreen(u.x, u.y, 0);
    const top = p.y - (u.crouched ? 34 : 46) * z;
    if (sx >= p.x - 13 * z && sx <= p.x + 13 * z && sy >= top && sy <= p.y + 7 * z) {
      const d = u.x + u.y;
      if (d > bd) { bd = d; best = { kind, id: u.id }; }
    }
  };
  for (const c of S.chars) if (!c.dead) test('char', c);
  for (const e of S.enemies) if (!e.dead) test('enemy', e);
  return best;
}

function computeTargetInfo() {
  const t = UI.targeting;
  if (!t) return null;
  const c = charById(S, t.char);
  const ab = CHAR_DEFS[t.char][t.slot];
  const info = { valid: false, reason: '', circle: null, enemy: null, line: null, rangeCircle: null, affected: [] };
  const hovE = UI.hover && UI.hover.kind === 'enemy' ? enemyById(S, UI.hover.id) : null;
  switch (ab.type) {
    case 'melee':
      if (!hovE) { info.reason = 'Saldırmak için bir muhafıza tıkla'; break; }
      info.enemy = hovE.id;
      info.reason = validateOrder(S, c, { type: 'melee', target: hovE.id }); info.valid = !info.reason;
      info.circle = { x: hovE.x, y: hovE.y, r: ab.noise };
      break;
    case 'shoot':
      info.rangeCircle = { x: c.x, y: c.y, r: ab.range };
      info.circle = { x: c.x, y: c.y, r: ab.noise };
      if (!hovE) { info.reason = 'Ateş etmek için bir muhafıza tıkla'; break; }
      info.enemy = hovE.id;
      info.line = { x: c.x, y: c.y, x2: hovE.x, y2: hovE.y };
      info.reason = validateOrder(S, c, { type: 'shoot', target: hovE.id }); info.valid = !info.reason;
      break;
    case 'throw': {
      const p = { x: mouse.gx, y: mouse.gy };
      info.rangeCircle = { x: c.x, y: c.y, r: ab.range };
      info.circle = { x: p.x, y: p.y, r: ab.radius };
      info.reason = validateOrder(S, c, { type: 'throw', x: p.x, y: p.y }); info.valid = !info.reason;
      info.line = { x: c.x, y: c.y, x2: p.x, y2: p.y };
      if (info.valid && dist(c, p) > ab.range) info.reason = 'Menzile kadar yürüyecek';
      break;
    }
    case 'whistle':
      info.circle = { x: c.x, y: c.y, r: ab.radius };
      info.reason = validateOrder(S, c, { type: 'whistle' }) || 'Onaylamak için tıkla ya da W';
      info.valid = !validateOrder(S, c, { type: 'whistle' });
      break;
    case 'pick': {
      const tx = Math.floor(mouse.gx), ty = Math.floor(mouse.gy);
      info.valid = tileAt(S, tx, ty) === 'L';
      info.reason = info.valid ? 'Kapıyı aç' : 'Kilitli bir kapıya tıkla';
      break;
    }
  }
  if (info.circle) {
    for (const e of S.enemies) {
      if (e.dead || e.id === info.enemy && ab.type === 'melee') continue;
      if (ab.type === 'throw' && e.elite) continue;
      if (Math.hypot(e.x - info.circle.x, e.y - info.circle.y) <= info.circle.r) info.affected.push(e.id);
    }
  }
  return info;
}

function giveOrder(id, order) {
  const c = charById(S, id);
  if (UI.plan) {
    const err = validateOrder(S, c, order);
    if (err) { toast(err, 'warn'); return; }
    UI.queue[id] = order;
    toast(CHAR_DEFS[id].name + ': plana eklendi');
    return;
  }
  const err = issueOrder(S, id, order);
  if (err) toast(err, 'warn');
}

function togglePlan() {
  if (!UI.started || S.outcome) return;
  if (!UI.plan) { UI.plan = true; UI.targeting = null; return; }
  UI.plan = false;
  for (const id of CHAR_ORDER) {
    const o = UI.queue[id];
    if (!o) continue;
    const err = issueOrder(S, id, o);
    if (err) toast(CHAR_DEFS[id].name + ': ' + err, 'warn');
  }
  UI.queue = {};
}

function onLeftClick() {
  if (!UI.started || S.outcome) return;
  const hov = UI.hover;
  if (UI.targeting) {
    const t = UI.targeting, ab = CHAR_DEFS[t.char][t.slot];
    let order = null;
    if ((ab.type === 'melee' || ab.type === 'shoot') && hov && hov.kind === 'enemy') order = { type: ab.type, target: hov.id };
    else if (ab.type === 'throw') order = { type: 'throw', x: mouse.gx, y: mouse.gy };
    else if (ab.type === 'whistle') order = { type: 'whistle' };
    else if (ab.type === 'pick') {
      const tx = Math.floor(mouse.gx), ty = Math.floor(mouse.gy);
      if (tileAt(S, tx, ty) === 'L') order = { type: 'pick', dx: tx, dy: ty };
    }
    if (!order) { toast((UI.targetInfo && UI.targetInfo.reason) || 'Geçersiz hedef', 'warn'); return; }
    giveOrder(t.char, order);
    UI.targeting = null;
    return;
  }
  if (hov && hov.kind === 'char') { select(hov.id); return; }
  if (hov && hov.kind === 'enemy') {
    const i = UI.pinned.indexOf(hov.id);
    if (i >= 0) UI.pinned.splice(i, 1); else UI.pinned.push(hov.id);
    return;
  }
  giveOrder(UI.selected, { type: 'move', x: mouse.gx, y: mouse.gy });
}

// ------------------------------------------------------------
//  Hızlı kayıt / yükleme
// ------------------------------------------------------------
function quickSave() {
  if (!UI.started || S.outcome) return;
  S.stats.saves++;
  UI.save = JSON.stringify(S);
  UI.saveTime = performance.now();
  try { localStorage.setItem('golge-cetesi-save', UI.save); } catch (e) { /* yoksay */ }
  toast('Hızlı kayıt alındı', 'good');
}
function quickLoad() {
  let data = UI.save;
  if (!data) { try { data = localStorage.getItem('golge-cetesi-save'); } catch (e) { data = null; } }
  if (!data) { toast('Henüz kayıt yok', 'warn'); return; }
  const loads = S.stats.loads + 1;
  S = JSON.parse(data);
  S.stats.loads = loads;
  UI.save = data;
  if (!UI.saveTime) UI.saveTime = performance.now();
  UI.queue = {}; UI.targeting = null; UI.plan = false; UI.endShown = false;
  if (!charById(S, UI.selected) || charById(S, UI.selected).dead) UI.selected = S.chars.find(c => !c.dead).id;
  hideOverlay(); UI.started = true;
  EVENTS.length = 0;
  toast('Kayıt yüklendi');
}
function restart() {
  S = createState();
  UI.queue = {}; UI.targeting = null; UI.plan = false; UI.endShown = false; UI.pinned = [];
  UI.selected = 'demir'; EVENTS.length = 0;
  centerOn(8, 22);
  hideOverlay(); UI.started = true;
}

// ------------------------------------------------------------
//  Girdi
// ------------------------------------------------------------
canvas.addEventListener('mousemove', (ev) => {
  mouse.sx = ev.clientX; mouse.sy = ev.clientY;
  if (mouse.rdown) {
    const dx = ev.clientX - mouse.lx, dy = ev.clientY - mouse.ly;
    if (Math.abs(dx) + Math.abs(dy) > 2) mouse.rdrag = true;
    if (mouse.rdrag) { VIEW.cam.x -= dx / VIEW.cam.zoom; VIEW.cam.y -= dy / VIEW.cam.zoom; }
    mouse.lx = ev.clientX; mouse.ly = ev.clientY;
  }
});
canvas.addEventListener('mousedown', (ev) => {
  mouse.sx = ev.clientX; mouse.sy = ev.clientY;
  if (ev.button === 0) onLeftClick();
  if (ev.button === 2 || ev.button === 1) { mouse.rdown = true; mouse.rdrag = false; mouse.lx = ev.clientX; mouse.ly = ev.clientY; }
});
window.addEventListener('mouseup', (ev) => {
  if (ev.button === 2 || ev.button === 1) {
    if (!mouse.rdrag) UI.targeting = null;
    mouse.rdown = false;
  }
});
canvas.addEventListener('contextmenu', (ev) => ev.preventDefault());
canvas.addEventListener('wheel', (ev) => {
  ev.preventDefault();
  const before = screenToWorld(ev.clientX, ev.clientY);
  VIEW.cam.zoom = Math.max(0.5, Math.min(2.2, VIEW.cam.zoom * (ev.deltaY < 0 ? 1.1 : 1 / 1.1)));
  const after = screenToWorld(ev.clientX, ev.clientY);
  VIEW.cam.x += before.x - after.x; VIEW.cam.y += before.y - after.y;
}, { passive: false });

window.addEventListener('keydown', (ev) => {
  const k = ev.key.toLowerCase();
  if (k === 'f5' || k === 'f9' || k === ' ' || k.startsWith('arrow') || k === 'tab') ev.preventDefault();
  keys.add(k);
  if (ev.repeat) return;
  if (UI.overlay === 'start') { if (k === 'enter' || k === ' ') startGame(); return; }
  if (UI.overlay === 'help') { if (k === 'h' || k === 'escape') hideOverlay(); return; }
  if (k === 'f9' || k === 'l') { quickLoad(); return; }
  if (UI.overlay === 'end') { if (k === 'r') restart(); return; }
  switch (k) {
    case '1': case '2': case '3': select(CHAR_ORDER[+k - 1]); break;
    case 'tab': {
      const alive = CHAR_ORDER.filter(id => !charById(S, id).dead);
      select(alive[(alive.indexOf(UI.selected) + 1) % alive.length]);
      break;
    }
    case 'q': startTargeting('q'); break;
    case 'w': startTargeting('w'); break;
    case 'e': toggleCarry(S, UI.selected); break;
    case 'c': toggleCrouch(S, UI.selected); break;
    case ' ': togglePlan(); break;
    case 'f5': case 'k': quickSave(); break;
    case 'v': UI.showAllCones = !UI.showAllCones; toast(UI.showAllCones ? 'Tüm koniler açık' : 'Sadece seçili koniler'); break;
    case 'h': showOverlay('help'); break;
    case 'f': centerOnSelected(); break;
    case 'escape': UI.targeting = null; break;
  }
});
window.addEventListener('keyup', (ev) => keys.delete(ev.key.toLowerCase()));
window.addEventListener('blur', () => keys.clear());
window.addEventListener('resize', () => resizeCanvas(canvas));

// ------------------------------------------------------------
//  HUD
// ------------------------------------------------------------
function buildHud() {
  const hud = $('hud');
  hud.innerHTML = '';
  CHAR_ORDER.forEach((id, i) => {
    const d = CHAR_DEFS[id];
    const el = document.createElement('div');
    el.className = 'card'; el.dataset.id = id;
    el.style.setProperty('--c', d.color);
    el.innerHTML = `
      <div class="portrait"><span class="key">${i + 1}</span><span class="initial">${d.name[0]}</span></div>
      <div class="info">
        <div class="name">${d.name} <small>${d.role}</small></div>
        <div class="hp"></div>
        <div class="abilities">
          <button class="ab" data-slot="q" title="${d.q.desc}"><kbd>Q</kbd>${d.q.name}<span class="cd"></span></button>
          <button class="ab" data-slot="w" title="${d.w.desc}"><kbd>W</kbd>${d.w.name}<span class="cd"></span></button>
          <button class="ab" data-act="crouch" title="Çömel / kalk. Çizgili bölgede ve sandık arkasında çömelen görünmez."><kbd>C</kbd>Çömel</button>
          <button class="ab" data-act="carry" title="Yakındaki cesedi taşı / bırak. Çalıya bırakılan ceset gizlenir."><kbd>E</kbd>Taşı</button>
        </div>
      </div>`;
    el.querySelector('.portrait').addEventListener('click', () => select(id));
    el.querySelector('.portrait').addEventListener('dblclick', () => { select(id); centerOnSelected(); });
    el.querySelectorAll('.ab').forEach(b => b.addEventListener('click', (ev) => {
      ev.stopPropagation();
      select(id);
      if (b.dataset.slot) startTargeting(b.dataset.slot);
      else if (b.dataset.act === 'crouch') toggleCrouch(S, id);
      else if (b.dataset.act === 'carry') toggleCarry(S, id);
    }));
    hud.appendChild(el);
  });
}

function fmtTime(t) { const m = Math.floor(t / 60), s = Math.floor(t % 60); return m + ':' + String(s).padStart(2, '0'); }

function updateHud() {
  for (const el of document.querySelectorAll('.card')) {
    const c = charById(S, el.dataset.id), d = CHAR_DEFS[c.id];
    el.classList.toggle('selected', UI.selected === c.id);
    el.classList.toggle('dead', c.dead);
    el.classList.toggle('queued', !!UI.queue[c.id]);
    el.querySelector('.hp').innerHTML = Array.from({ length: c.maxHp }, (_, i) => `<i class="${i < c.hp ? 'on' : ''}"></i>`).join('');
    const q = el.querySelector('[data-slot="q"] .cd'), w = el.querySelector('[data-slot="w"] .cd');
    q.textContent = d.q.type === 'shoot' ? (c.cd.q > 0 ? Math.ceil(c.cd.q) + 's · ' : '') + c.ammo + '/' + d.q.ammo : '';
    w.textContent = c.cd.w > 0 ? Math.ceil(c.cd.w) + 's' : '';
    el.querySelector('[data-slot="q"]').classList.toggle('active', !!UI.targeting && UI.targeting.char === c.id && UI.targeting.slot === 'q');
    el.querySelector('[data-slot="w"]').classList.toggle('active', !!UI.targeting && UI.targeting.char === c.id && UI.targeting.slot === 'w');
    el.querySelector('[data-slot="w"]').classList.toggle('cooling', c.cd.w > 0);
    el.querySelector('[data-act="crouch"]').classList.toggle('on', c.crouched);
    el.querySelector('[data-act="carry"]').classList.toggle('on', !!c.carrying);
  }
  $('objText').innerHTML = S.hasDoc
    ? '✔ Belge alındı. <b>Üç kişi birlikte</b> kuzeydoğudaki yeşil çıkışa ulaşın.'
    : 'Depodaki <b>belgeyi</b> al. Kapı kilitli: <b>Kartal</b> açabilir. Kapıyı elit muhafız bekliyor.';
  const ab = $('alarmBadge');
  if (S.alarm.active) { ab.textContent = 'ALARM ' + Math.ceil(S.alarm.timer) + ' sn'; ab.className = 'badge alarm'; }
  else if (S.alerted) { ab.textContent = 'Muhafızlar tetikte'; ab.className = 'badge warn'; }
  else { ab.textContent = 'Fark edilmedin'; ab.className = 'badge calm'; }
  $('planBadge').style.display = UI.plan ? '' : 'none';
  $('clock').textContent = fmtTime(S.time);
  const si = $('saveInfo');
  if (!UI.saveTime) { si.textContent = 'Henüz kayıt yok'; si.className = 'warn'; }
  else {
    const sec = Math.floor((performance.now() - UI.saveTime) / 1000);
    si.textContent = 'Son kayıt: ' + (sec < 60 ? sec + ' sn' : Math.floor(sec / 60) + ' dk') + ' önce';
    si.className = sec > 60 ? 'warn' : '';
  }
  const hint = $('hint');
  if (UI.targetInfo) { hint.textContent = UI.targetInfo.reason || 'Hedefe tıkla · Sağ tık / Esc: iptal'; hint.className = UI.targetInfo.valid ? 'ok' : 'bad'; hint.style.display = ''; }
  else if (UI.plan) { hint.textContent = 'Plan Modu: her karaktere bir emir ver, Space ile hepsi aynı anda başlasın'; hint.className = 'ok'; hint.style.display = ''; }
  else hint.style.display = 'none';
}

function toast(text, kind) {
  const box = $('toasts');
  const el = document.createElement('div');
  el.className = 'toast ' + (kind || 'info');
  el.textContent = text;
  box.appendChild(el);
  while (box.children.length > 5) box.firstChild.remove();
  setTimeout(() => el.classList.add('fade'), 2200);
  setTimeout(() => el.remove(), 2800);
}

// ------------------------------------------------------------
//  Kaplamalar (başlangıç / yardım / bitiş)
// ------------------------------------------------------------
function showOverlay(name) {
  UI.overlay = name;
  $('overlay').style.display = 'flex';
  for (const p of document.querySelectorAll('.panel')) p.style.display = p.id === 'panel-' + name ? '' : 'none';
}
function hideOverlay() { UI.overlay = null; $('overlay').style.display = 'none'; }
function startGame() { hideOverlay(); UI.started = true; centerOn(8, 22); }

function showEnd() {
  UI.endShown = true;
  const st = S.stats;
  const win = S.outcome === 'win';
  $('endTitle').textContent = win ? 'Görev Tamamlandı' : 'Görev Başarısız';
  $('endTitle').className = win ? 'good' : 'bad';
  let html = '';
  if (!win) html += `<p><b>${CHAR_DEFS[S.loser].name}</b> düştü. Son kayda dönmek için <kbd>F9</kbd> / <kbd>L</kbd>, baştan başlamak için <kbd>R</kbd>.</p>`;
  html += `<div class="stats">
    <div><span>Süre</span><b>${fmtTime(S.time)}</b></div>
    <div><span>Etkisiz</span><b>${st.kills}</b></div>
    <div><span>Alarm</span><b>${st.alarms}</b></div>
    <div><span>Kayıt / Yükleme</span><b>${st.saves} / ${st.loads}</b></div></div>`;
  if (win) {
    const badges = [
      ['Hayalet', 'Hiç alarm çalmadan bitir', st.alarms === 0],
      ['Hızlı Eller', '8 dakikanın altında bitir', S.time < 480],
      ['Merhamet', 'En fazla 4 muhafızı etkisiz bırak', st.kills <= 4],
      ['Tek Seferde', 'Hiç kayıt yüklemeden bitir', st.loads === 0],
      ['Sessiz Namlu', 'Tüfeği hiç kullanmadan bitir', st.shots === 0],
    ];
    html += '<div class="badges">' + badges.map(([n, d, ok]) =>
      `<div class="bdg ${ok ? 'got' : ''}"><b>${ok ? '★' : '☆'} ${n}</b><small>${d}</small></div>`).join('') + '</div>';
  }
  $('endBody').innerHTML = html;
  showOverlay('end');
}

$('btnSave').addEventListener('click', quickSave);
$('btnLoad').addEventListener('click', quickLoad);
$('btnCones').addEventListener('click', () => { UI.showAllCones = !UI.showAllCones; });
$('btnHelp').addEventListener('click', () => showOverlay('help'));
$('btnStart').addEventListener('click', startGame);
$('btnHelpClose').addEventListener('click', hideOverlay);
$('btnRestart').addEventListener('click', restart);
$('btnEndLoad').addEventListener('click', quickLoad);

// ------------------------------------------------------------
//  Döngü
// ------------------------------------------------------------
let last = performance.now(), acc = 0, hudT = 0;
function frame(now) {
  const dt = Math.min(0.1, (now - last) / 1000); last = now;
  const pan = 700 * dt / VIEW.cam.zoom;
  if (keys.has('arrowleft')) VIEW.cam.x -= pan;
  if (keys.has('arrowright')) VIEW.cam.x += pan;
  if (keys.has('arrowup')) VIEW.cam.y -= pan;
  if (keys.has('arrowdown')) VIEW.cam.y += pan;

  const w = screenToWorld(mouse.sx, mouse.sy), g = worldToGrid(w.x, w.y);
  mouse.gx = g.x; mouse.gy = g.y;
  UI.hover = UI.started ? pickUnit(mouse.sx, mouse.sy) : null;
  UI.hoverEnemy = UI.hover && UI.hover.kind === 'enemy' ? UI.hover.id : null;
  canvas.style.cursor = UI.targeting ? 'crosshair' : UI.hover ? 'pointer' : 'default';

  UI.slowmo = S.enemies.some(e => !e.dead && e.state !== 'alarm' && e.seeingKind === 'char' && e.progress > 0);
  if (UI.started && !UI.plan && !S.outcome && !UI.overlay) {
    acc += dt * (UI.slowmo ? 0.4 : 1);
    let n = 0;
    while (acc >= STEP && n < 8) { tick(S); acc -= STEP; n++; }
    if (n >= 8) acc = 0;
  }
  if (UI.targeting && charById(S, UI.targeting.char).dead) UI.targeting = null;
  UI.targetInfo = computeTargetInfo();
  UI.highlight = UI.targetInfo ? UI.targetInfo.affected : [];

  render(S, UI, now / 1000);

  while (EVENTS.length) { const ev = EVENTS.shift(); toast(ev.text, ev.kind); }
  hudT -= dt;
  if (hudT <= 0) { updateHud(); hudT = 0.1; }
  if (S.outcome && !UI.endShown) showEnd();
  requestAnimationFrame(frame);
}

resizeCanvas(canvas);
initRender(canvas);
buildHud();
centerOn(14, 16);
VIEW.cam.zoom = 0.9;
showOverlay('start');
requestAnimationFrame(frame);
