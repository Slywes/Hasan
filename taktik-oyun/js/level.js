// ============================================================
//  Gölge Çetesi — seviye ve karakter tanımları
// ============================================================

const TILE_W = 64;
const TILE_H = 32;
const WALL_H = 44;
const CRATE_H = 16;

const DIR = { E: 0, S: Math.PI / 2, W: Math.PI, N: -Math.PI / 2 };

/*
  Karo tipleri
  .  zemin            #  bina / yüksek duvar (hareketi + görüşü keser)
  =  sandık / alçak   *  çalı (içinde çömelen görünmez)
  ~  su               L  kilitli kapı (Kartal açar)
  O  açık kapı        D  belge (görev eşyası)
  X  çıkış bölgesi
*/
function buildMap() {
  const W = 36, H = 28;
  const g = [];
  for (let y = 0; y < H; y++) {
    for (let x = 0; x < W; x++) {
      g.push(x === 0 || y === 0 || x === W - 1 || y === H - 1 ? '#' : '.');
    }
  }
  const set = (x, y, c) => { g[y * W + x] = c; };
  const rect = (x0, y0, x1, y1, c) => {
    for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) set(x, y, c);
  };

  // Kanal ve köprüler
  rect(1, 5, 34, 6, '~');
  rect(8, 5, 9, 6, '.');
  rect(27, 5, 28, 6, '.');

  // Çıkış
  rect(30, 1, 33, 2, 'X');

  // Binalar
  rect(3, 9, 8, 13, '#');     // batı evi
  rect(28, 10, 32, 15, '#');  // doğu evi
  rect(13, 22, 17, 25, '#');  // güney evi

  // Depo (içi boş, güneyde kilitli kapı)
  rect(15, 11, 24, 18, '#');
  rect(16, 12, 23, 17, '.');
  set(19, 18, 'L');
  set(19, 13, 'D');
  set(17, 15, '=');
  set(22, 14, '=');

  // Sandıklar
  [[11, 15], [12, 15], [11, 16], [25, 21], [26, 21], [6, 18], [7, 18],
   [20, 22], [21, 22], [5, 3], [6, 3], [14, 2], [14, 3], [22, 8], [23, 8],
   [29, 21], [9, 19]]
    .forEach(([x, y]) => set(x, y, '='));

  // Çalılar
  rect(2, 15, 3, 16, '*');
  rect(1, 21, 2, 22, '*');
  [[12, 19], [12, 20], [13, 20]].forEach(([x, y]) => set(x, y, '*'));
  rect(25, 8, 26, 9, '*');
  rect(30, 18, 31, 19, '*');
  [[9, 24], [10, 24], [10, 23]].forEach(([x, y]) => set(x, y, '*'));
  [[19, 8], [20, 8]].forEach(([x, y]) => set(x, y, '*'));
  rect(17, 1, 18, 3, '*');
  [[25, 3], [26, 3]].forEach(([x, y]) => set(x, y, '*'));
  [[26, 13], [26, 14], [34, 18], [34, 19]].forEach(([x, y]) => set(x, y, '*'));

  return { W, H, grid: g };
}

const CHAR_DEFS = {
  demir: {
    name: 'Demir', role: 'Kas · Öncü', color: '#e07b39', hp: 4,
    speed: 2.6, crouchSpeed: 1.5, carryFast: true,
    q: { name: 'Balta', type: 'melee', time: 0.8, noise: 2.5, elite: true,
         desc: 'Yakın dövüş öldürme. Elit muhafızları da indirebilen tek kişi.' },
    w: { name: 'Islık', type: 'whistle', radius: 6, cd: 6,
         desc: 'Menzildeki muhafızları ıslık çaldığın noktaya çeker.' },
  },
  nazli: {
    name: 'Nazlı', role: 'Gölge · Sızmacı', color: '#b264d8', hp: 2,
    speed: 3.2, crouchSpeed: 2.0, carryFast: false,
    q: { name: 'Bıçak', type: 'melee', time: 0.45, noise: 1.2, elite: false,
         desc: 'Hızlı ve sessiz öldürme. Elitlere işlemez.' },
    w: { name: 'Taş At', type: 'throw', range: 9, radius: 3.5, cd: 8,
         desc: 'Taşın düştüğü yere bakmalarını sağlar. Yerlerinden ayrılmazlar.' },
  },
  kartal: {
    name: 'Kartal', role: 'Nişancı · Teknisyen', color: '#36b3a8', hp: 3,
    speed: 2.8, crouchSpeed: 1.7, carryFast: false,
    q: { name: 'Tüfek', type: 'shoot', range: 11, ammo: 3, noise: 6, cd: 2,
         desc: 'Uzak mesafeden öldürür. 3 mermi, çok gürültülü. Elitlere işlemez.' },
    w: { name: 'Maymuncuk', type: 'pick', time: 2,
         desc: 'Kilitli kapıları açar (kapının yanına gider).' },
  },
};

const CHAR_ORDER = ['demir', 'nazli', 'kartal'];

const LEVEL = {
  name: 'Liman Deposu',
  brief: 'Depodaki belgeyi al ve üç kişi birlikte kuzeydoğudaki çıkışa ulaşın.',
  chars: [
    { id: 'demir', x: 2.5, y: 25.5 },
    { id: 'nazli', x: 3.5, y: 26.5 },
    { id: 'kartal', x: 2.5, y: 26.5 },
  ],
  enemies: [
    { id: 'g1', type: 'patrol', wps: [
      { x: 14.5, y: 20.5, wait: 2.5, looks: [DIR.S, DIR.W] },
      { x: 25.5, y: 20.5, wait: 2.5, looks: [DIR.E, DIR.S] } ] },
    { id: 'e1', type: 'post', elite: true, x: 19.5, y: 19.5,
      looks: [DIR.S - 0.5, DIR.S + 0.5], hold: 3 },
    { id: 'g2', type: 'post', x: 10.5, y: 10.5, looks: [0.35, 1.35], hold: 3.5 },
    { id: 'g3', type: 'patrol', wps: [
      { x: 13.5, y: 8.5, wait: 2, looks: [DIR.W, DIR.S] },
      { x: 13.5, y: 19.5, wait: 2, looks: [DIR.E, DIR.N] } ] },
    { id: 'g4', type: 'post', x: 27.5, y: 7.5, looks: [DIR.S - 0.3, DIR.S + 0.6], hold: 3 },
    { id: 'g5', type: 'patrol', wps: [
      { x: 3.5, y: 2.5, wait: 2, looks: [DIR.E, DIR.S] },
      { x: 12.5, y: 2.5, wait: 1.5, looks: [DIR.S] },
      { x: 22.5, y: 1.5, wait: 2, looks: [DIR.E, DIR.S] } ] },
    { id: 'g6', type: 'post', x: 29.5, y: 3.5, looks: [DIR.W, DIR.W - 0.6], hold: 3 },
    { id: 'g9', type: 'post', x: 23.5, y: 3.5, looks: [DIR.E, DIR.E + 0.6], hold: 3 },
    { id: 'g7', type: 'patrol', wps: [
      { x: 33.5, y: 8.5, wait: 2, looks: [DIR.S, DIR.W] },
      { x: 33.5, y: 25.5, wait: 2, looks: [DIR.N, DIR.W] } ] },
    { id: 'g8', type: 'patrol', wps: [
      { x: 16.5, y: 16.5, wait: 2, looks: [DIR.N, DIR.E] },
      { x: 23.5, y: 16.5, wait: 2, looks: [DIR.N, DIR.W] } ] },
  ],
};
