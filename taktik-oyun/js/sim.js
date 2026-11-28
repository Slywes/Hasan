// ============================================================
//  Simülasyon: durum, karakterler, düşman yapay zekâsı
//  Tüm durum düz JSON — hızlı kayıt = JSON.stringify(state)
// ============================================================

const EVENTS = [];   // arayüz için bildirimler (kayda dahil değil)
function emit(text, kind) { EVENTS.push({ text, kind: kind || 'info' }); }

function createState() {
  const m = buildMap();
  const s = {
    W: m.W, H: m.H, grid: m.grid,
    tick: 0, time: 0, seed: 1337,
    chars: [], enemies: [], bodies: [], effects: [],
    alarm: { active: false, timer: 0, x: 0, y: 0 },
    alerted: false, hasDoc: false, outcome: null, exitWarned: false,
    stats: { kills: 0, alarms: 0, saves: 0, loads: 0, shots: 0 },
  };
  for (const c of LEVEL.chars) {
    const d = CHAR_DEFS[c.id];
    s.chars.push({
      id: c.id, x: c.x, y: c.y, face: DIR.N, hp: d.hp, maxHp: d.hp,
      crouched: false, order: null, action: null, path: null, carrying: null,
      cd: { q: 0, w: 0 }, ammo: d.q.ammo || 0, dead: false,
    });
  }
  for (const e of LEVEL.enemies) {
    const first = e.type === 'patrol' ? e.wps[0] : e;
    const face = e.type === 'patrol' ? (e.wps[0].looks || [0])[0] : e.looks[0];
    s.enemies.push({
      id: e.id, kind: e.type, elite: !!e.elite,
      x: first.x, y: first.y, face, wantFace: face,
      post: { x: first.x, y: first.y }, looks: e.looks || null, hold: e.hold || 3,
      wps: e.wps || null, wpi: 0,
      state: e.type, path: null, timer: e.type === 'post' ? (e.hold || 3) : 0.01, lookIdx: 0,
      progress: 0, seeing: null, seeingKind: null, aim: 0, dead: false,
      focus: null, target: null, lastKnown: null, arrived: false, baseFace: face,
    });
  }
  return s;
}

const charById = (s, id) => s.chars.find(c => c.id === id);
const enemyById = (s, id) => s.enemies.find(e => e.id === id);
const bodyById = (s, id) => s.bodies.find(b => b.id === id);
const bodyHidden = (s, b) => !b.carriedBy && tileAt(s, b.x, b.y) === '*';

// Karakter görünürlük açısından çömelmiş sayılır mı? (saldırırken ayağa kalkar)
function visCrouched(c) {
  if (!c.crouched) return false;
  if (c.action && c.action.type !== 'pick') return false;
  return true;
}

function charSpeed(c) {
  const d = CHAR_DEFS[c.id];
  let v = c.crouched ? d.crouchSpeed : d.speed;
  if (c.carrying && !d.carryFast) v *= 0.55;
  return v;
}

function followPath(ent, speed, dt) {
  if (!ent.path || ent.path.length === 0) return true;
  let move = speed * dt;
  while (move > 0 && ent.path.length) {
    const p = ent.path[0];
    const dx = p.x - ent.x, dy = p.y - ent.y, d = Math.hypot(dx, dy);
    if (d < 1e-6) { ent.path.shift(); continue; }
    ent.wantFace = Math.atan2(dy, dx);
    if (d <= move) { ent.x = p.x; ent.y = p.y; ent.path.shift(); move -= d; }
    else { ent.x += dx / d * move; ent.y += dy / d * move; move = 0; }
  }
  return ent.path.length === 0;
}

// ------------------------------------------------------------
//  Komutlar (arayüzden ya da Plan Modu kuyruğundan gelir)
// ------------------------------------------------------------
function validateOrder(s, c, o) {
  const d = CHAR_DEFS[c.id];
  if (c.dead) return 'Bu karakter düştü';
  if (c.action) return 'Meşgul';
  switch (o.type) {
    case 'move': return null;
    case 'melee': {
      if (c.carrying) return 'Ceset taşırken saldıramaz';
      const e = enemyById(s, o.target);
      if (!e || e.dead) return 'Hedef yok';
      if (e.elite && !d.q.elite) return 'Elit muhafıza işlemez — Demir lazım';
      return null;
    }
    case 'shoot': {
      if (c.carrying) return 'Ceset taşırken ateş edemez';
      const e = enemyById(s, o.target);
      if (!e || e.dead) return 'Hedef yok';
      if (e.elite) return 'Elit muhafız zırhlı — tüfek işlemez';
      if (c.ammo <= 0) return 'Mermi bitti';
      if (c.cd.q > 0) return 'Yeniden dolduruyor';
      if (dist(c, e) > d.q.range) return 'Menzil dışı';
      if (!clearShot(s, c, e)) return 'Atış hattı kapalı';
      return null;
    }
    case 'throw':
      if (c.carrying) return 'Ceset taşırken atamaz';
      return c.cd.w > 0 ? 'Hazır değil' : null;
    case 'whistle':
      return c.cd.w > 0 ? 'Hazır değil' : null;
    case 'pick':
      return tileAt(s, o.dx, o.dy) === 'L' ? null : 'Burada kilitli kapı yok';
  }
  return 'Bilinmeyen komut';
}

function issueOrder(s, id, o) {
  const c = charById(s, id);
  const err = validateOrder(s, c, o);
  if (err) return err;
  c.path = null;
  switch (o.type) {
    case 'move': {
      const p = findPath(s, c.x, c.y, o.x, o.y);
      if (!p) return 'Oraya yol yok';
      c.path = p; c.order = { type: 'move' };
      break;
    }
    case 'melee': c.order = { type: 'melee', target: o.target, repath: 0 }; break;
    case 'shoot': c.order = { type: 'shoot', target: o.target }; break;
    case 'throw': c.order = { type: 'throw', x: o.x, y: o.y }; break;
    case 'whistle': c.order = { type: 'whistle' }; break;
    case 'pick': {
      let best = null;
      for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) {
        if (!dx && !dy) continue;
        const ax = o.dx + dx, ay = o.dy + dy;
        if (!walkable(s, ax + 0.5, ay + 0.5)) continue;
        const p = findPath(s, c.x, c.y, ax + 0.5, ay + 0.5);
        if (!p) continue;
        let len = 0, prev = c;
        for (const q of p) { len += dist(prev, q); prev = q; }
        if (!best || len < best.len) best = { p, len };
      }
      if (!best) return 'Kapıya ulaşılamıyor';
      c.path = best.p; c.order = { type: 'pick', dx: o.dx, dy: o.dy };
      break;
    }
  }
  return null;
}

function toggleCrouch(s, id) {
  const c = charById(s, id);
  if (c && !c.dead) c.crouched = !c.crouched;
}

function toggleCarry(s, id) {
  const c = charById(s, id);
  if (!c || c.dead || c.action) return;
  if (c.carrying) {
    const b = bodyById(s, c.carrying);
    b.carriedBy = null; b.x = c.x; b.y = c.y; c.carrying = null;
    emit(bodyHidden(s, b) ? 'Ceset çalıya saklandı' : 'Ceset bırakıldı');
    return;
  }
  let best = null, bd = 1.4;
  for (const b of s.bodies) {
    if (b.carriedBy) continue;
    const d = dist(c, b);
    if (d < bd) { bd = d; best = b; }
  }
  if (!best) { emit('Yakında ceset yok', 'warn'); return; }
  best.carriedBy = c.id; c.carrying = best.id;
}

// ------------------------------------------------------------
//  Ses / gürültü
// ------------------------------------------------------------
function emitNoise(s, x, y, r, kind) {
  s.effects.push({ type: 'ring', x, y, r, t: 0, dur: 0.9, kind });
  for (const e of s.enemies) {
    if (e.dead) continue;
    if (Math.hypot(e.x - x, e.y - y) > r) continue;
    if (e.state === 'alarm') {
      if (kind !== 'stone') { e.lastKnown = { x, y }; e.path = findPath(s, e.x, e.y, x, y) || []; }
      continue;
    }
    if (kind === 'stone') {
      if (e.elite) continue;
      e.state = 'distracted'; e.focus = { x, y }; e.timer = 4.5; e.path = null;
    } else if (kind === 'whistle' && e.elite) {
      e.state = 'distracted'; e.focus = { x, y }; e.timer = 2; e.path = null;
    } else {
      e.state = 'investigate'; e.target = { x, y };
      e.path = findPath(s, e.x, e.y, x, y) || []; e.arrived = false; e.timer = 0;
    }
  }
}

function resume(e) {
  e.state = e.kind; e.path = null; e.timer = e.kind === 'post' ? e.hold : 0.01;
  e.arrived = false; e.focus = null; e.aim = 0;
  if (e.kind === 'patrol') e.timer = 0;
}

function raiseAlarm(s, x, y, spotter) {
  if (!s.alarm.active) { s.stats.alarms++; emit('ALARM!', 'alarm'); }
  s.alarm.active = true; s.alarm.timer = ALARM_TIME; s.alarm.x = x; s.alarm.y = y;
  s.alerted = true;
  for (const e of s.enemies) {
    if (e.dead) continue;
    if (e === spotter) {
      e.state = 'alarm'; e.lastKnown = { x, y }; e.path = null; e.timer = 0; e.aim = 0;
      continue;
    }
    if (e.state === 'alarm') { e.lastKnown = { x, y }; continue; }
    e.state = 'alarm'; e.aim = 0; e.timer = 0;
    if (Math.hypot(e.x - x, e.y - y) <= 14) {
      e.lastKnown = { x, y }; e.path = findPath(s, e.x, e.y, x, y) || [];
    } else {
      e.lastKnown = { x: e.x, y: e.y }; e.path = []; e.timer = 999;
    }
  }
}

function killEnemy(s, e) {
  e.dead = true; e.state = 'dead'; e.path = null; e.progress = 0;
  s.bodies.push({ id: e.id, x: e.x, y: e.y, elite: e.elite, face: e.face, carriedBy: null, discovered: false });
  s.stats.kills++;
}

function shootAt(s, e, c) {
  c.hp -= 1;
  s.effects.push({ type: 'tracer', x: e.x, y: e.y, x2: c.x, y2: c.y, t: 0, dur: 0.25 });
  emit(CHAR_DEFS[c.id].name + ' vuruldu!', 'alarm');
  for (const o of s.enemies) {
    if (!o.dead && o !== e && Math.hypot(o.x - e.x, o.y - e.y) < 10) {
      if (o.state !== 'alarm') { o.state = 'alarm'; o.aim = 0; }
      o.lastKnown = { x: c.x, y: c.y }; o.path = findPath(s, o.x, o.y, c.x, c.y) || [];
    }
  }
  if (c.hp <= 0) {
    c.dead = true; c.order = null; c.action = null; c.path = null;
    if (c.carrying) { const b = bodyById(s, c.carrying); b.carriedBy = null; b.x = c.x; b.y = c.y; c.carrying = null; }
    s.outcome = 'lose'; s.loser = c.id;
  }
}

// ------------------------------------------------------------
//  Karakter güncellemesi
// ------------------------------------------------------------
function finishAction(s, c, a) {
  const d = CHAR_DEFS[c.id];
  switch (a.type) {
    case 'melee': {
      const e = enemyById(s, a.target);
      if (e && !e.dead && dist(c, e) <= 1.7) { killEnemy(s, e); emitNoise(s, e.x, e.y, d.q.noise, 'kill'); }
      break;
    }
    case 'shoot': {
      const e = enemyById(s, a.target);
      c.ammo--; c.cd.q = d.q.cd; s.stats.shots++;
      if (e && !e.dead && clearShot(s, c, e)) {
        s.effects.push({ type: 'tracer', x: c.x, y: c.y, x2: e.x, y2: e.y, t: 0, dur: 0.25, mine: true });
        killEnemy(s, e);
      }
      emitNoise(s, c.x, c.y, d.q.noise, 'shot');
      break;
    }
    case 'throw':
      c.cd.w = d.w.cd;
      s.effects.push({ type: 'stone', x: c.x, y: c.y, x2: a.x, y2: a.y, t: 0, dur: 0.35 });
      emitNoise(s, a.x, a.y, d.w.radius, 'stone');
      break;
    case 'whistle':
      c.cd.w = d.w.cd;
      emitNoise(s, c.x, c.y, d.w.radius, 'whistle');
      break;
    case 'pick':
      setTile(s, a.dx, a.dy, 'O');
      emit('Kapı açıldı');
      break;
  }
}

function updateChar(s, c, dt) {
  if (c.dead) return;
  c.cd.q = Math.max(0, c.cd.q - dt);
  c.cd.w = Math.max(0, c.cd.w - dt);
  if (c.action) {
    c.action.t -= dt;
    if (c.action.t <= 0) { const a = c.action; c.action = null; finishAction(s, c, a); }
    return;
  }
  const o = c.order;
  if (o) {
    const d = CHAR_DEFS[c.id];
    switch (o.type) {
      case 'move':
        if (followPath(c, charSpeed(c), dt)) c.order = null;
        break;
      case 'melee': {
        const e = enemyById(s, o.target);
        if (!e || e.dead) { c.order = null; c.path = null; break; }
        if (dist(c, e) <= 1.05) {
          c.action = { type: 'melee', t: d.q.time, total: d.q.time, target: e.id };
          c.wantFace = Math.atan2(e.y - c.y, e.x - c.x);
          c.order = null; c.path = null;
        } else {
          o.repath -= dt;
          if (o.repath <= 0 || !c.path || !c.path.length) {
            c.path = findPath(s, c.x, c.y, e.x, e.y); o.repath = 0.25;
            if (!c.path) { c.order = null; emit('Hedefe ulaşılamıyor', 'warn'); break; }
          }
          followPath(c, charSpeed(c), dt);
        }
        break;
      }
      case 'shoot': {
        const e = enemyById(s, o.target);
        c.order = null;
        if (e && !e.dead) {
          c.action = { type: 'shoot', t: 0.35, total: 0.35, target: e.id };
          c.wantFace = Math.atan2(e.y - c.y, e.x - c.x);
        }
        break;
      }
      case 'throw': {
        if (dist(c, o) <= d.w.range) {
          c.action = { type: 'throw', t: 0.35, total: 0.35, x: o.x, y: o.y };
          c.wantFace = Math.atan2(o.y - c.y, o.x - c.x);
          c.order = null; c.path = null;
        } else {
          if (!c.path || !c.path.length) c.path = findPath(s, c.x, c.y, o.x, o.y);
          if (!c.path) { c.order = null; break; }
          followPath(c, charSpeed(c), dt);
        }
        break;
      }
      case 'whistle':
        c.action = { type: 'whistle', t: 0.3, total: 0.3 };
        c.order = null;
        break;
      case 'pick': {
        const door = { x: o.dx + 0.5, y: o.dy + 0.5 };
        if (dist(c, door) <= 1.6) {
          c.action = { type: 'pick', t: d.w.time, total: d.w.time, dx: o.dx, dy: o.dy };
          c.wantFace = Math.atan2(door.y - c.y, door.x - c.x);
          c.order = null; c.path = null;
        } else if (followPath(c, charSpeed(c), dt)) {
          if (dist(c, door) > 1.6) { c.order = null; emit('Kapıya ulaşılamadı', 'warn'); }
        }
        break;
      }
    }
  }
  if (c.wantFace !== undefined) c.face = c.wantFace;
  if (tileAt(s, c.x, c.y) === 'D') {
    setTile(s, c.x, c.y, '.'); s.hasDoc = true;
    emit(CHAR_DEFS[c.id].name + ' belgeyi aldı! Şimdi çıkışa.', 'good');
  }
}

// ------------------------------------------------------------
//  Düşman algısı ve davranışı
// ------------------------------------------------------------
function perceive(s, e, dt) {
  let best = null, bd = 1e9;
  for (const c of s.chars) {
    if (c.dead) continue;
    const cr = visCrouched(c);
    if (canSee(s, e, c.x, c.y, cr, tileAt(s, c.x, c.y) === '*', cr)) {
      const d = dist(e, c);
      if (d < bd) { bd = d; best = c; }
    }
  }
  if (best) {
    e.seeing = best.id; e.seeingKind = 'char';
    if (e.state === 'alarm') {
      e.lastKnown = { x: best.x, y: best.y };
      s.alarm.timer = ALARM_TIME; s.alarm.x = best.x; s.alarm.y = best.y;
      e.progress = bd;
      return;
    }
    let rate = DETECT_RATE;
    if (s.alerted) rate *= 1.35;
    if (e.elite) rate *= 1.2;
    if (e.state === 'investigate') rate *= 1.3;
    e.progress = Math.min(e.progress + rate * dt, 20);
    if (e.progress >= bd) raiseAlarm(s, best.x, best.y, e);
    return;
  }
  if (e.state !== 'alarm') {
    let bb = null; bd = 1e9;
    for (const b of s.bodies) {
      if (b.carriedBy || b.discovered || bodyHidden(s, b)) continue;
      if (canSee(s, e, b.x, b.y, false, false, true)) {
        const d = dist(e, b);
        if (d < bd) { bd = d; bb = b; }
      }
    }
    if (bb) {
      e.seeing = bb.id; e.seeingKind = 'body';
      e.progress = Math.min(e.progress + DETECT_RATE * dt, 20);
      if (e.progress >= bd) {
        bb.discovered = true;
        emit('Bir muhafız ceset buldu!', 'alarm');
        raiseAlarm(s, bb.x, bb.y, null);
        e.lastKnown = { x: bb.x, y: bb.y }; e.path = findPath(s, e.x, e.y, bb.x, bb.y) || [];
      }
      return;
    }
  }
  e.seeing = null; e.seeingKind = null;
  e.progress = Math.max(0, e.progress - DETECT_DECAY * dt);
}

function updateEnemy(s, e, dt) {
  if (e.dead) return;
  perceive(s, e, dt);
  switch (e.state) {
    case 'post': {
      if (e.path && e.path.length) followPath(e, 1.7, dt);
      else if (dist(e, e.post) > 0.3) {
        e.path = findPath(s, e.x, e.y, e.post.x, e.post.y) || [];
        if (!e.path.length) { e.x = e.post.x; e.y = e.post.y; }
      } else {
        e.timer -= dt;
        if (e.timer <= 0) { e.lookIdx = (e.lookIdx + 1) % e.looks.length; e.timer = e.hold; }
        e.wantFace = e.looks[e.lookIdx];
      }
      break;
    }
    case 'patrol': {
      const wp = e.wps[e.wpi];
      if (e.timer > 0) {
        e.timer -= dt;
        const looks = wp.looks || [e.face];
        const ph = 1 - Math.max(0, e.timer) / (wp.wait || 1);
        e.wantFace = looks[Math.min(looks.length - 1, Math.floor(ph * looks.length))];
        if (e.timer <= 0) { e.wpi = (e.wpi + 1) % e.wps.length; e.path = null; }
      } else {
        if (!e.path) e.path = findPath(s, e.x, e.y, wp.x, wp.y) || [];
        if (followPath(e, 1.7, dt)) { e.path = null; e.timer = wp.wait || 0.01; }
      }
      break;
    }
    case 'distracted': {
      e.wantFace = Math.atan2(e.focus.y - e.y, e.focus.x - e.x);
      e.timer -= dt;
      if (e.timer <= 0) resume(e);
      break;
    }
    case 'investigate': {
      if (e.path && e.path.length) followPath(e, 2.4, dt);
      else if (!e.arrived) { e.arrived = true; e.timer = 4; e.baseFace = e.face; }
      else {
        e.timer -= dt;
        const ph = 4 - e.timer;
        e.wantFace = e.baseFace + (ph < 1.3 ? 0 : ph < 2.6 ? 1.4 : -1.4);
        if (e.timer <= 0) resume(e);
      }
      break;
    }
    case 'alarm': {
      const c = e.seeingKind === 'char' ? charById(s, e.seeing) : null;
      if (c && !c.dead) {
        e.path = null;
        e.wantFace = Math.atan2(c.y - e.y, c.x - e.x);
        e.aim += dt;
        if (e.aim >= 0.8) { e.aim = -0.9; shootAt(s, e, c); }
      } else {
        if (e.aim > 0) e.aim = 0;
        if (e.aim < 0) e.aim = Math.min(0, e.aim + dt);
        if (e.path && e.path.length) followPath(e, 2.8, dt);
        else {
          e.timer -= dt;
          e.wantFace += dt * 1.1;
          if (e.timer <= 0 && e.lastKnown) {
            const a = rand(s) * Math.PI * 2, r = 1.5 + rand(s) * 3.5;
            const tx = e.lastKnown.x + Math.cos(a) * r, ty = e.lastKnown.y + Math.sin(a) * r;
            if (walkable(s, tx, ty)) e.path = findPath(s, e.x, e.y, tx, ty) || [];
            e.timer = 2.5;
          }
        }
      }
      break;
    }
  }
  const da = angDiff(e.wantFace, e.face), mt = 3.2 * dt;
  e.face += Math.max(-mt, Math.min(mt, da));
  e.face = angDiff(e.face, 0);
}

// ------------------------------------------------------------
//  Ana adım
// ------------------------------------------------------------
function tick(s) {
  if (s.outcome) return;
  const dt = STEP;
  s.tick++; s.time += dt;
  for (const c of s.chars) updateChar(s, c, dt);
  for (const b of s.bodies) {
    if (b.carriedBy) { const c = charById(s, b.carriedBy); b.x = c.x; b.y = c.y; }
  }
  for (const e of s.enemies) updateEnemy(s, e, dt);
  if (s.alarm.active) {
    s.alarm.timer -= dt;
    if (s.alarm.timer <= 0) {
      s.alarm.active = false;
      for (const e of s.enemies) if (!e.dead && e.state === 'alarm') { resume(e); e.progress = 0; }
      emit('Alarm söndü. Muhafızlar tetikte.', 'good');
    }
  }
  for (const f of s.effects) f.t += dt;
  s.effects = s.effects.filter(f => f.t < f.dur);
  if (s.outcome) return;
  const alive = s.chars.filter(c => !c.dead);
  const allOut = alive.length === s.chars.length && alive.every(c => tileAt(s, c.x, c.y) === 'X');
  if (allOut) {
    if (s.hasDoc) { s.outcome = 'win'; }
    else if (!s.exitWarned) { s.exitWarned = true; emit('Belge olmadan gidemeyiz!', 'warn'); }
  } else s.exitWarned = false;
}
