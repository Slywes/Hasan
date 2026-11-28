// ============================================================
//  Çekirdek: sabitler, deterministik RNG, grid, A*, görüş
// ============================================================

const STEP = 1 / 30;          // sabit simülasyon adımı (deterministik)
const FOV = 1.4;              // ~80 derece
const RANGE = 9;              // normal görüş menzili (karo)
const ELITE_RANGE = 10;
const NEAR = 4.5;             // bu mesafeden sonrası "çizgili" bölge: çömelen görünmez
const DETECT_RATE = 3.2;      // sarı dolum hızı (karo/sn)
const DETECT_DECAY = 3.0;
const ALARM_TIME = 20;

const MOVE_BLOCK = new Set(['#', '=', '~', 'L']);
const SIGHT_BLOCK = new Set(['#', 'L']);
const LOW_BLOCK = new Set(['=']);

// --- deterministik RNG (durum içinde saklanır, kayıtla birlikte gelir)
function rand(s) {
  let t = (s.seed = (s.seed + 0x6D2B79F5) | 0);
  t = Math.imul(t ^ (t >>> 15), t | 1);
  t ^= t + Math.imul(t ^ (t >>> 7), t | 61);
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
}

function angDiff(a, b) {
  let d = (a - b) % (Math.PI * 2);
  if (d > Math.PI) d -= Math.PI * 2;
  if (d < -Math.PI) d += Math.PI * 2;
  return d;
}
function dist(a, b) { return Math.hypot(a.x - b.x, a.y - b.y); }

function tileAt(s, x, y) {
  x = Math.floor(x); y = Math.floor(y);
  if (x < 0 || y < 0 || x >= s.W || y >= s.H) return '#';
  return s.grid[y * s.W + x];
}
function setTile(s, x, y, c) { s.grid[Math.floor(y) * s.W + Math.floor(x)] = c; }
function walkable(s, x, y) { return !MOVE_BLOCK.has(tileAt(s, x, y)); }

function nearestWalkable(s, tx, ty) {
  if (walkable(s, tx + 0.5, ty + 0.5)) return [tx, ty];
  for (let r = 1; r <= 6; r++) {
    let best = null, bd = 1e9;
    for (let dy = -r; dy <= r; dy++) for (let dx = -r; dx <= r; dx++) {
      if (Math.max(Math.abs(dx), Math.abs(dy)) !== r) continue;
      const x = tx + dx, y = ty + dy;
      if (walkable(s, x + 0.5, y + 0.5)) {
        const d = dx * dx + dy * dy;
        if (d < bd) { bd = d; best = [x, y]; }
      }
    }
    if (best) return best;
  }
  return null;
}

// Düz çizgide yürünebilir mi (köşe kesmeyi önlemek için iki yanına da bakar)
function lineWalkable(s, a, b) {
  const dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy);
  if (d < 1e-4) return true;
  const nx = -dy / d * 0.3, ny = dx / d * 0.3;
  const steps = Math.ceil(d / 0.1);
  for (let i = 0; i <= steps; i++) {
    const px = a.x + dx * i / steps, py = a.y + dy * i / steps;
    if (!walkable(s, px, py) || !walkable(s, px + nx, py + ny) || !walkable(s, px - nx, py - ny)) return false;
  }
  return true;
}

// A* (8 yön, köşe kesme yok) + yol düzleştirme
function findPath(s, sx, sy, tx, ty) {
  const W = s.W, H = s.H;
  let st = nearestWalkable(s, Math.floor(sx), Math.floor(sy));
  let gl = [Math.floor(tx), Math.floor(ty)];
  let exact = true;
  if (!walkable(s, gl[0] + 0.5, gl[1] + 0.5)) { gl = nearestWalkable(s, gl[0], gl[1]); exact = false; }
  if (!st || !gl) return null;
  const si = st[1] * W + st[0], gi = gl[1] * W + gl[0];
  const N = W * H;
  const gs = new Float32Array(N).fill(Infinity);
  const came = new Int32Array(N).fill(-1);
  const closed = new Uint8Array(N);
  const heap = [];
  const push = (f, i) => {
    heap.push([f, i]); let k = heap.length - 1;
    while (k > 0) { const p = (k - 1) >> 1; if (heap[p][0] <= heap[k][0]) break; [heap[p], heap[k]] = [heap[k], heap[p]]; k = p; }
  };
  const pop = () => {
    const top = heap[0], last = heap.pop();
    if (heap.length) {
      heap[0] = last; let k = 0;
      for (;;) {
        const l = 2 * k + 1, r = l + 1; let m = k;
        if (l < heap.length && heap[l][0] < heap[m][0]) m = l;
        if (r < heap.length && heap[r][0] < heap[m][0]) m = r;
        if (m === k) break; [heap[m], heap[k]] = [heap[k], heap[m]]; k = m;
      }
    }
    return top;
  };
  const h = (i) => {
    const x = i % W, y = (i / W) | 0;
    const dx = Math.abs(x - gl[0]), dy = Math.abs(y - gl[1]);
    return Math.max(dx, dy) + 0.414 * Math.min(dx, dy);
  };
  const ok = (x, y) => x >= 0 && y >= 0 && x < W && y < H && !MOVE_BLOCK.has(s.grid[y * W + x]);
  gs[si] = 0; push(h(si), si);
  let found = false;
  while (heap.length) {
    const [, cur] = pop();
    if (closed[cur]) continue;
    if (cur === gi) { found = true; break; }
    closed[cur] = 1;
    const cx = cur % W, cy = (cur / W) | 0;
    for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) {
      if (!dx && !dy) continue;
      const nx = cx + dx, ny = cy + dy;
      if (!ok(nx, ny)) continue;
      if (dx && dy && (!ok(cx + dx, cy) || !ok(cx, cy + dy))) continue;
      const ni = ny * W + nx;
      if (closed[ni]) continue;
      const ng = gs[cur] + (dx && dy ? 1.414 : 1);
      if (ng < gs[ni]) { gs[ni] = ng; came[ni] = cur; push(ng + h(ni), ni); }
    }
  }
  if (!found) return null;
  const tiles = [];
  for (let i = gi; i !== -1 && i !== si; i = came[i]) tiles.push(i);
  tiles.reverse();
  const pts = [{ x: sx, y: sy }];
  for (const i of tiles) pts.push({ x: (i % W) + 0.5, y: ((i / W) | 0) + 0.5 });
  if (exact && tiles.length) pts[pts.length - 1] = { x: tx, y: ty };
  if (!tiles.length) pts.push(exact ? { x: tx, y: ty } : { x: gl[0] + 0.5, y: gl[1] + 0.5 });
  // düzleştir
  const out = [];
  let i = 0;
  while (i < pts.length - 1) {
    let j = pts.length - 1;
    while (j > i + 1 && !lineWalkable(s, pts[i], pts[j])) j--;
    out.push(pts[j]); i = j;
  }
  return out;
}

// Görüş ışını: alçak engel ve yüksek engel mesafesi
function castRay(s, x, y, ang, maxD) {
  const dx = Math.cos(ang), dy = Math.sin(ang);
  let low = Infinity;
  for (let d = 0.3; d <= maxD; d += 0.08) {
    const t = tileAt(s, x + dx * d, y + dy * d);
    if (SIGHT_BLOCK.has(t)) return { low: Math.min(low, d), high: d };
    if (low === Infinity && LOW_BLOCK.has(t)) low = d;
  }
  return { low, high: maxD };
}

// Düşman bir noktayı görebiliyor mu?
//  crouched: hedef çömelmiş mi (çizgili bölgede ve alçak engel arkasında gizlenir)
//  inBush:   çalı içinde çömelen her zaman görünmez
//  lowBlocks: alçak engeller görüşü kessin mi (yerdeki cesetler için)
function canSee(s, e, tx, ty, crouched, inBush, lowBlocks) {
  const dx = tx - e.x, dy = ty - e.y, d = Math.hypot(dx, dy);
  const range = e.elite ? ELITE_RANGE : RANGE;
  if (d > range) return false;
  if (d > 0.05 && Math.abs(angDiff(Math.atan2(dy, dx), e.face)) > FOV / 2) return false;
  if (crouched && (inBush || d > NEAR)) return false;
  const steps = Math.ceil(d / 0.08);
  for (let i = 1; i < steps; i++) {
    if (d * i / steps < 0.3) continue;
    const t = tileAt(s, e.x + dx * i / steps, e.y + dy * i / steps);
    if (SIGHT_BLOCK.has(t)) return false;
    if ((crouched || lowBlocks) && LOW_BLOCK.has(t)) return false;
  }
  return true;
}

// Atış hattı (yüksek engeller keser, sandıklar kesmez)
function clearShot(s, a, b) {
  const dx = b.x - a.x, dy = b.y - a.y, d = Math.hypot(dx, dy);
  const steps = Math.ceil(d / 0.08);
  for (let i = 1; i < steps; i++) {
    if (SIGHT_BLOCK.has(tileAt(s, a.x + dx * i / steps, a.y + dy * i / steps))) return false;
  }
  return true;
}
