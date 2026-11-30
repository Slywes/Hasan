"""
İstanbul Gölgeleri · v2 bina üreticisi: her bina ayrı bir tip, gerçek pencere oyukları.

Tipler:
  osmanli   · ahşap Osmanlı evi: taş zemin kat, ahşap kaplı üst katlar sokağa çıkma yapar (konsollu), geniş saçak, cumba, kafes kepenk
  han       · taş han: kalın taş duvar, kemerli pencere ve kapı, demir parmaklık, büyük kemerli kapı
  levanten  · Galata Levanten apartmanı: rustik taş zemin kat, pilastrlar, alınlıklı uzun pencereler, demir balkonlar, dişli korniş
  dukkan    · dükkân sırası: zemin kat boydan boya dükkân, renkli tenteler, tabelalar
  kucuk     · küçük sıvalı ev
Cephe: duvar pencere ve kapıların çevresinde parçalara bölünür (gerçek delik), oyuğun yan yüzleri, içeri gömük cam ve denizlik vardır.
"""
import math, random


def make(meshes, Mesh, name, x0, z0, x1, z1, kind, floors, y0=0.0, front="S", mat=None, doors="S", seed=0, lit=0.25, roof=None, roofm=None):
    """roof: None (arketipe göre rastgele) | "kirma" | "besik" | "teras"; roofm: çatı malzemesini zorla (komşu kısıtı için)."""
    rnd = random.Random(seed or (hash(name) & 0xffffff))
    m = Mesh("Bina_" + name)
    B = _Builder(m, rnd, name, x0, z0, x1, z1, kind, floors, y0, front, mat, doors, lit)
    if roof: B.rooftype = roof
    if roofm: B.roofm = roofm
    B.build()
    meshes.append(m)
    return m


def street_only_skip(key, front):
    return False


class _Builder:
    def __init__(self, m, rnd, name, x0, z0, x1, z1, kind, floors, y0, front, mat, doors, lit):
        self.m, self.rnd, self.name = m, rnd, name
        self.x0, self.z0, self.x1, self.z1, self.kind, self.floors, self.y0 = x0, z0, x1, z1, kind, floors, y0
        self.front, self.doors, self.lit = front, doors, lit
        k = kind
        self.fh = {"osmanli": [3.0] + [2.9] * 4, "han": [3.6] + [3.3] * 4, "levanten": [4.2] + [3.5] * 5,
                   "dukkan": [3.4] + [3.1] * 4, "kucuk": [3.0] * 3}[k][:floors]
        self.H = sum(self.fh)
        WALLS = ["SivaOkra", "SivaGul", "SivaKrem", "SivaGri", "SivaSomon", "SivaSari", "SivaMavi", "SivaBeyaz", "Tugla"]
        self.wall = mat or {"osmanli": rnd.choice(["AhsapKahve", "AhsapEski", "AhsapGriK", "AhsapAsiK", "AhsapSariK"]), "han": "Tas",
                            "levanten": rnd.choice(["SivaOkra", "SivaGul", "SivaKrem", "SivaGri", "SivaSomon", "SivaBeyaz"]),
                            "dukkan": rnd.choice(WALLS), "kucuk": rnd.choice(WALLS)}[k]
        self.roofm = rnd.choice({"han": ["Kursun", "KiremitYosun", "KiremitKoyu"], "osmanli": ["KiremitMarsilya", "KiremitYosun", "KiremitKoyu", "KiremitSolgun"]}.get(k, ["KiremitYeni", "KiremitMarsilya", "KiremitKatran", "Cinko", "Arduvaz", "KiremitSolgun"]))
        # çatı tipi: kırma, beşik (alınlıklı) ya da korkuluklu teras; komşular birbirine benzemesin
        self.rooftype = rnd.choices(["kirma", "besik", "teras"], weights={"osmanli": [7, 3, 0], "han": [4, 0, 6], "levanten": [4, 2, 4],
                                                                          "dukkan": [4, 5, 1], "kucuk": [4, 5, 1]}[k])[0]
        self.ground = {"osmanli": "Tas", "han": "Tas", "levanten": "Tas", "dukkan": self.wall, "kucuk": self.wall}[k]
        self.overhang = 0.55 if k == "osmanli" else 0.0
        self.tent = rnd.choice(["Tente", "Tente2", "Tente3"])

    # ---------------- yardımcılar ----------------
    def floor_y(self, f): return self.y0 + sum(self.fh[:f])

    def sides(self):
        x0, z0, x1, z1 = self.x0, self.z0, self.x1, self.z1
        return {"S": ((x0, z0), (x1, z0), (0, 0, -1)), "N": ((x1, z1), (x0, z1), (0, 0, 1)),
                "W": ((x0, z1), (x0, z0), (-1, 0, 0)), "E": ((x1, z0), (x1, z1), (1, 0, 0))}

    def build(self):
        m = self.m
        for key, (a, b, n) in self.sides().items():
            self.facade(key, a, b, n)
        self.roof()

    def P_for(self, a, b, n, extra=0.0):
        L = math.hypot(b[0] - a[0], b[1] - a[1])
        t = ((b[0] - a[0]) / L, 0.0, (b[1] - a[1]) / L)
        def P(s, y, off=0.0):
            o = off + extra
            return (a[0] + t[0] * s + n[0] * o, y, a[1] + t[2] * s + n[2] * o)
        return P, L, t

    # duvar parçası (cephe düzleminde dikdörtgen)
    def rect(self, P, s0, s1, ya, yb, mat, n, off=0.0):
        if s1 - s0 < 0.01 or yb - ya < 0.01: return
        self.m.quad(P(s0, ya, off), P(s0, yb, off), P(s1, yb, off), P(s1, ya, off), mat, n)

    def wall_with_openings(self, P, n, t, L, ya, yb, mat, openings):
        """Duvarı açıklıkların çevresinde parçala: açıklık aralarında tam boy şeritler, açıklık altı ve üstü."""
        ops = sorted(openings, key=lambda o: o[0])
        s = 0.0
        for (s0, s1, oa, ob) in ops:
            self.rect(P, s, s0, ya, yb, mat, n)
            self.rect(P, s0, s1, ya, oa, mat, n)
            self.rect(P, s0, s1, ob, yb, mat, n)
            s = s1
        self.rect(P, s, L, ya, yb, mat, n)

    def reveal(self, P, n, t, s0, s1, ya, yb, depth, inner_mat, side_mat):
        """Açıklığın yan yüzleri ve içeri gömük yüzey (cam, kapı)."""
        m = self.m
        mt = (-t[0], 0, -t[2]); up = (0, 1, 0); dn = (0, -1, 0)
        m.quad(P(s0, ya, 0), P(s0, yb, 0), P(s0, yb, -depth), P(s0, ya, -depth), side_mat, t)       # sol yan (sağa bakar)
        m.quad(P(s1, ya, -depth), P(s1, yb, -depth), P(s1, yb, 0), P(s1, ya, 0), side_mat, mt)      # sağ yan
        m.quad(P(s0, yb, 0), P(s1, yb, 0), P(s1, yb, -depth), P(s0, yb, -depth), side_mat, dn)      # tavan
        m.quad(P(s0, ya, -depth), P(s1, ya, -depth), P(s1, ya, 0), P(s0, ya, 0), side_mat, up)      # taban
        m.quad(P(s0, ya, -depth), P(s0, yb, -depth), P(s1, yb, -depth), P(s1, ya, -depth), inner_mat, n)

    def bar(self, P, n, s0, s1, ya, yb, off0, off1, mat):
        """Cepheye göre kutu (çerçeve, pilastr, korniş, balkon)."""
        pts = [P(s0, ya, off0), P(s1, ya, off0), P(s0, ya, off1), P(s1, ya, off1)]
        xs = [p[0] for p in pts]; zs = [p[2] for p in pts]
        self.m.box(min(xs), ya, min(zs), max(xs), yb, max(zs), mat)

    # ---------------- cephe ----------------
    def facade(self, key, a, b, n):
        rnd, kind = self.rnd, self.kind
        P0, L, t = self.P_for(a, b, n)
        if L < 2.0: return
        street = key == self.front
        bayw = {"osmanli": 2.3, "han": 3.0, "levanten": 2.6, "dukkan": 3.2, "kucuk": 2.6}[kind]
        bays = max(1, int(L / bayw)); step = L / bays
        door_bays = {bays // 2} if key in self.doors else set()
        for f, h in enumerate(self.fh):
            ya = self.floor_y(f); yb = ya + h
            # çıkma: üst katlar sokak cephesinde dışarı taşar
            off = self.overhang * f if (street and f > 0) else 0.0
            P, _, _ = self.P_for(a, b, n, off)
            mat = self.ground if f == 0 else self.wall
            openings = []; deco = []
            for i in range(bays):
                c = step * (i + 0.5)
                if f == 0 and i in door_bays:
                    w, hh = (2.2, min(h - 0.4, 3.2)) if kind == "han" else (1.25, 2.4)
                    openings.append((c - w / 2, c + w / 2, ya + (0.15 if kind != "han" else 0.0), ya + hh, "kapi"))
                elif f == 0 and kind == "dukkan" and street:
                    w = min(step - 0.5, 2.6)
                    openings.append((c - w / 2, c + w / 2, ya + 0.35, ya + 2.7, "dukkan"))
                elif f == 0 and kind == "han" and street:
                    openings.append((c - 0.9, c + 0.9, ya + 0.0, ya + 2.9, "kemer"))
                else:
                    if kind == "levanten": w, hh, sill = 1.1, 2.2, 0.75
                    elif kind == "han": w, hh, sill = 0.75, 1.1, 1.3
                    elif kind == "osmanli": w, hh, sill = 0.85, 1.35, 0.8
                    else: w, hh, sill = 0.95, 1.4, 0.9
                    if f == 0: sill += 0.2
                    openings.append((c - w / 2, c + w / 2, ya + sill, min(yb - 0.35, ya + sill + hh), "pencere"))
            self.wall_with_openings(P, n, t, L, ya, yb, mat, [(o[0], o[1], o[2], o[3]) for o in openings])
            for (s0, s1, oa, ob, typ) in openings:
                self.opening(P, n, t, s0, s1, oa, ob, typ, f)
            # çıkmanın kapanışı: alt yüz, yanlar, konsollar
            if off > 0:
                self.m.quad(P(0, ya, 0), P(0, ya, -self.overhang), P(L, ya, -self.overhang), P(L, ya, 0), "Ahsap", (0, -1, 0))
                for s in [0.2] + [step * (i + 1) for i in range(bays - 1)] + [L - 0.2]:
                    self.m.quad(P(s - 0.07, ya - 0.55, -self.overhang + 0.02), P(s - 0.07, ya, 0), P(s + 0.07, ya, 0), P(s + 0.07, ya - 0.55, -self.overhang + 0.02),
                                "Ahsap", (n[0] * 0.7, -0.7, n[2] * 0.7))
                # yan kapaklar (çıkma uçları)
                self.m.quad(P(0, ya, -self.overhang), P(0, yb, -self.overhang), P(0, yb, 0), P(0, ya, 0), self.wall, (-t[0], 0, -t[2]))
                self.m.quad(P(L, ya, 0), P(L, yb, 0), P(L, yb, -self.overhang), P(L, ya, -self.overhang), self.wall, t)
            # kat silmesi
            if f > 0:
                self.bar(P, n, -0.1, L + 0.1, ya - 0.1, ya + 0.08, 0.0, 0.14 if kind != "osmanli" else 0.08, "Tas" if kind != "osmanli" else "Ahsap")
            self.decorate(P, n, t, L, f, ya, yb, step, bays, openings, street)
        # kaide
        P, _, _ = self.P_for(a, b, n)
        self.bar(P, n, -0.08, L + 0.08, self.y0, self.y0 + 0.55, 0.0, 0.08, "Tas")
        # köşe taşları: kat boyunca dönüşümlü uzun-kısa bloklar (taş ve sıvalı yapılarda)
        if kind in ("levanten", "han", "kucuk", "dukkan") and not street_only_skip(key, self.front):
            y = self.y0 + 0.55; i = 0
            while y < self.y0 + self.fh[0] + (sum(self.fh[1:]) if kind != "dukkan" else 0) - 0.4:
                bw = 0.55 if i % 2 == 0 else 0.32
                for (s0q, s1q) in ((0.0, bw), (L - bw, L)):
                    self.bar(P, n, s0q - 0.02, s1q, y + 0.02, y + 0.34, 0.0, 0.06, "Tas")
                y += 0.36; i += 1
        # en üst korniş
        top_off = self.overhang * (len(self.fh) - 1) if street else 0.0
        Pt, _, _ = self.P_for(a, b, n, top_off)
        if kind == "levanten":
            self.bar(Pt, n, -0.2, L + 0.2, self.y0 + self.H - 0.45, self.y0 + self.H, 0.0, 0.35, "Tas")
            for i in range(int(L / 0.45)):
                s = 0.2 + i * 0.45
                self.bar(Pt, n, s, s + 0.18, self.y0 + self.H - 0.62, self.y0 + self.H - 0.45, 0.0, 0.18, "Tas")   # dişler
        elif kind == "han":
            self.bar(Pt, n, -0.1, L + 0.1, self.y0 + self.H - 0.3, self.y0 + self.H + 0.5, 0.0, 0.25, "Tas")       # korkuluk duvarı (parapet)

    def opening(self, P, n, t, s0, s1, ya, yb, typ, f):
        rnd, kind, m = self.rnd, self.kind, self.m
        depth = {"han": 0.45, "levanten": 0.3, "osmanli": 0.18, "dukkan": 0.25, "kucuk": 0.22}[kind]
        if typ == "kapi":
            self.reveal(P, n, t, s0, s1, ya, yb, depth, "Ahsap", self.ground)
            self.bar(P, n, s0 - 0.15, s1 + 0.15, yb, yb + 0.18, 0.0, 0.1, "Tas")
            self.bar(P, n, s0 - 0.3, s1 + 0.3, self.floor_y(f), self.floor_y(f) + 0.14, 0.0, 0.5, "Tas")             # basamak
            if kind == "osmanli" or kind == "kucuk":
                m.quad(P(s0 - 0.35, yb + 0.35, 0.75), P(s0 - 0.35, yb + 0.6, 0.0), P(s1 + 0.35, yb + 0.6, 0.0), P(s1 + 0.35, yb + 0.35, 0.75), self.roofm)  # kapı saçağı
            if kind == "han": self.arch(P, n, s0, s1, yb, 0.0)
            return
        if typ == "kemer":
            self.reveal(P, n, t, s0, s1, ya, yb, 0.6, "Cam", self.ground)
            self.arch(P, n, s0, s1, yb, 0.0)
            return
        if typ == "dukkan":
            self.reveal(P, n, t, s0, s1, ya, yb, depth, "Cam", self.ground)
            # yarı inik kepenk ve tezgâh tahtası
            self.rect(P, s0, s1, yb - (yb - ya) * 0.4, yb, "Kepenk", n, -depth + 0.06)
            self.bar(P, n, s0, s1, ya - 0.05, ya + 0.05, 0.0, 0.55, "Ahsap")
            # tente ve tabela
            col = self.tent
            m.quad(P(s0 - 0.15, yb + 0.05, 0.0), P(s0 - 0.15, yb + 0.05, 0.0), P(s1 + 0.15, yb + 0.05, 0.0), P(s1 + 0.15, yb + 0.05, 0.0), col)
            m.quad(P(s0 - 0.15, yb - 0.55, 1.4), P(s0 - 0.15, yb + 0.12, 0.0), P(s1 + 0.15, yb + 0.12, 0.0), P(s1 + 0.15, yb - 0.55, 1.4), col, (n[0], 0.9, n[2]))
            m.quad(P(s1 + 0.15, yb - 0.55, 1.4), P(s1 + 0.15, yb + 0.12, 0.0), P(s0 - 0.15, yb + 0.12, 0.0), P(s0 - 0.15, yb - 0.55, 1.4), col, (-n[0], -0.9, -n[2]))
            self.bar(P, n, s0 + 0.2, s1 - 0.2, yb + 0.25, yb + 0.7, 0.0, 0.05, "Tabela")
            self.tent = rnd.choice(["Tente", "Tente2", "Tente3"])
            return
        # pencere: ayrı 3B nesne (oyuk, kasa, kayıtlar, denizlik, lento, söve, panjur, parmaklık)
        lit = rnd.random() < self.lit
        glass = "CamIsik" if lit else "Cam"
        self.reveal(P, n, t, s0, s1, ya, yb, depth, glass, "Tas" if kind in ("han", "levanten") else self.wall)
        d = -depth
        c = (s0 + s1) / 2; w = s1 - s0; h = yb - ya
        fw = 0.065
        frame_mat = "Ahsap" if kind in ("osmanli", "kucuk", "dukkan") else "AhsapBoya"
        # kasa
        self.bar(P, n, s0, s0 + fw, ya, yb, d, d + 0.08, frame_mat); self.bar(P, n, s1 - fw, s1, ya, yb, d, d + 0.08, frame_mat)
        self.bar(P, n, s0, s1, yb - fw, yb, d, d + 0.08, frame_mat); self.bar(P, n, s0, s1, ya, ya + fw, d, d + 0.08, frame_mat)
        # kayıtlar (kanat bölmeleri)
        self.bar(P, n, c - 0.025, c + 0.025, ya, yb, d + 0.01, d + 0.06, frame_mat)
        rows = 3 if h > 1.8 else 2
        for r in range(1, rows):
            yy = ya + h * r / rows
            self.bar(P, n, s0, s1, yy - 0.02, yy + 0.02, d + 0.01, d + 0.06, frame_mat)
        # taş denizlik (dışarı taşar, gölge düşürür) ve lento
        self.bar(P, n, s0 - 0.12, s1 + 0.12, ya - 0.09, ya, -0.02, 0.17, "Tas")
        if kind != "osmanli":
            self.bar(P, n, s0 - 0.14, s1 + 0.14, yb, yb + 0.2, -0.02, 0.07, "Tas")
        else:
            self.bar(P, n, s0 - 0.1, s1 + 0.1, yb, yb + 0.1, -0.02, 0.06, "Ahsap")
        if kind == "levanten":
            # söve, alınlık
            self.bar(P, n, s0 - 0.13, s0, ya, yb, -0.02, 0.06, "Tas"); self.bar(P, n, s1, s1 + 0.13, ya, yb, -0.02, 0.06, "Tas")
            if f % 2 == 1:
                m.poly([P(s0 - 0.28, yb + 0.22, 0.12), P(c, yb + 0.62, 0.12), P(s1 + 0.28, yb + 0.22, 0.12)], "Tas", n)
                self.bar(P, n, s0 - 0.28, s1 + 0.28, yb + 0.18, yb + 0.26, -0.02, 0.14, "Tas")
            else:
                self.bar(P, n, s0 - 0.22, s1 + 0.22, yb + 0.2, yb + 0.34, -0.02, 0.18, "Tas")
            # Fransız balkonu (demir korkuluk) bazı üst kat pencerelerinde
            if f >= 2 and rnd.random() < 0.35:
                self.bar(P, n, s0 - 0.05, s1 + 0.05, ya - 0.05, ya + 0.02, 0.0, 0.32, "Tas")
                for k in range(int(w / 0.11) + 2):
                    s = s0 - 0.03 + k * 0.11
                    self.bar(P, n, s - 0.01, s + 0.01, ya, ya + 0.85, 0.28, 0.3, "Demir")
                self.bar(P, n, s0 - 0.05, s1 + 0.05, ya + 0.82, ya + 0.87, 0.26, 0.32, "Demir")
        elif kind == "han":
            self.arch(P, n, s0, s1, yb, 0.0, small=True)
            for k in range(1, 5):  # demir parmaklık
                s = s0 + w * k / 5
                self.bar(P, n, s - 0.015, s + 0.015, ya, yb, d * 0.4 - 0.015, d * 0.4 + 0.015, "Demir")
            for k in range(1, 3):
                yy = ya + h * k / 3
                self.bar(P, n, s0, s1, yy - 0.012, yy + 0.012, d * 0.4 - 0.015, d * 0.4 + 0.015, "Demir")
        elif f == 0 and kind in ("kucuk", "dukkan") and rnd.random() < 0.6:
            for k in range(1, 5):
                s = s0 + w * k / 5
                self.bar(P, n, s - 0.012, s + 0.012, ya, yb, 0.02, 0.05, "Demir")
        # çıtalı ahşap panjurlar
        if kind != "han" and rnd.random() < (0.8 if kind == "osmanli" else 0.6):
            state = rnd.choice(["acik", "acik", "aralik", "kapali"])
            pm = rnd.choice(["Kepenk", "Kepenk2", "Kepenk3"]) if kind != "osmanli" else "Kepenk3"
            leaf = w / 2
            for side in (-1, 1):
                if state == "kapali":
                    a0 = c if side > 0 else s0; a1 = s1 if side > 0 else c
                    self.louver(P, n, a0, a1, ya, yb, -0.03, pm)
                elif state == "acik":
                    a0 = s1 + 0.04 if side > 0 else s0 - 0.04 - leaf; a1 = a0 + leaf
                    self.louver(P, n, a0, a1, ya, yb, 0.03, pm)
                else:  # yarı açık: duvara 45 derece
                    hinge = s1 if side > 0 else s0
                    self.louver_angled(P, n, t, hinge, side, leaf, ya, yb, pm)

    def louver(self, P, n, s0, s1, ya, yb, off, mat):
        """Düz panjur kanadı: çerçeve + yatay çıtalar (gölgeli)."""
        self.bar(P, n, s0, s1, ya, yb, off, off + 0.03, mat)
        k = 0
        y = ya + 0.08
        while y < yb - 0.08:
            self.bar(P, n, s0 + 0.04, s1 - 0.04, y, y + 0.035, off + 0.03, off + 0.05, mat)
            y += 0.1
        self.bar(P, n, s0, s0 + 0.05, ya, yb, off + 0.03, off + 0.055, mat); self.bar(P, n, s1 - 0.05, s1, ya, yb, off + 0.03, off + 0.055, mat)

    def louver_angled(self, P, n, t, hinge, side, leaf, ya, yb, mat):
        """Yarı açık panjur: menteşeden duvara 45 derece açılmış kanat."""
        ang = math.radians(45)
        dir_s = side * math.cos(ang); dir_o = math.sin(ang)
        def Q(u, y, o=0.0):
            return P(hinge + dir_s * u - side * math.sin(ang) * o * 0, y, 0.02 + dir_o * u + math.cos(ang) * o)
        p0, p1, p2, p3 = Q(0, ya), Q(leaf, ya), Q(leaf, yb), Q(0, yb)
        nn = (n[0] * math.cos(ang) - side * t[0] * math.sin(ang), 0, n[2] * math.cos(ang) - side * t[2] * math.sin(ang))
        self.m.poly([p0, p3, p2, p1], mat, nn); self.m.poly([p1, p2, p3, p0], mat, (-nn[0], 0, -nn[2]))
        y = ya + 0.08
        while y < yb - 0.08:
            q0, q1, q2, q3 = Q(0.04, y, 0.02), Q(leaf - 0.04, y, 0.02), Q(leaf - 0.04, y + 0.035, 0.02), Q(0.04, y + 0.035, 0.02)
            self.m.poly([q0, q3, q2, q1], mat, nn)
            y += 0.1

    def arch(self, P, n, s0, s1, yb, off, small=False):
        """Kemer taşları: açıklığın üstünde yarım daire halka."""
        c = (s0 + s1) / 2; r0 = (s1 - s0) / 2; r1 = r0 + (0.22 if not small else 0.15)
        seg = 8
        for i in range(seg):
            a0, a1 = math.pi * i / seg, math.pi * (i + 1) / seg
            p = lambda a, r: P(c - math.cos(a) * r, yb + math.sin(a) * r * 0.55, off + 0.06)
            self.m.poly([p(a0, r0), p(a0, r1), p(a1, r1), p(a1, r0)], "Tas", n)

    def decorate(self, P, n, t, L, f, ya, yb, step, bays, openings, street):
        kind, m = self.kind, self.m
        if kind == "levanten":
            # pilastrlar
            for i in range(bays + 1):
                s = i * step
                self.bar(P, n, s - 0.17, s + 0.17, ya + (0.0 if f else 0.55), yb - 0.1, 0.0, 0.1, "Tas" if f == 0 else self.wall)
            # rustik zemin kat: yatay derzler
            if f == 0:
                for k in range(1, 5):
                    yy = ya + 0.55 + k * (yb - ya - 0.6) / 5
                    self.bar(P, n, 0, L, yy - 0.02, yy + 0.02, 0.0, 0.03, "TasDuvar")
            # balkon: 2. kat ortası, demir korkuluk
            if f == 1 and street:
                mid = [o for o in openings if abs((o[0] + o[1]) / 2 - L / 2) < step * 0.8]
                for (s0, s1, oa, ob, typ) in mid[:1]:
                    self.bar(P, n, s0 - 0.6, s1 + 0.6, ya - 0.05, ya + 0.1, 0.0, 1.0, "Tas")
                    for k in range(int((s1 - s0 + 1.2) / 0.12) + 1):
                        s = s0 - 0.6 + k * 0.12
                        self.bar(P, n, s - 0.012, s + 0.012, ya + 0.1, ya + 1.0, 0.95, 0.98, "Demir")
                    self.bar(P, n, s0 - 0.6, s1 + 0.6, ya + 0.98, ya + 1.04, 0.0, 1.0, "Demir")
        if kind == "osmanli" and f == len(self.fh) - 1:
            pass

    # ---------------- çatı ----------------
    def roof(self):
        k = self.kind; m = self.m
        ov = {"osmanli": 1.1, "kucuk": 0.6, "dukkan": 0.5, "levanten": 0.35, "han": 0.2}[k]
        extra = self.overhang * (len(self.fh) - 1)
        x0, z0, x1, z1 = self.x0 - ov, self.z0 - ov, self.x1 + ov, self.z1 + ov
        # sokak cephesinde çıkma kadar uzat
        if self.front == "S": z0 -= extra
        if self.front == "N": z1 += extra
        if self.front == "W": x0 -= extra
        if self.front == "E": x1 += extra
        y = self.y0 + self.H + (0.5 if k == "han" else 0.0)
        w, d = x1 - x0, z1 - z0
        pitch = {"osmanli": 0.24, "kucuk": 0.3, "dukkan": 0.3, "levanten": 0.22, "han": 0.18}[k]
        rh = min(w, d) * pitch
        if self.rooftype == "teras":
            return self.roof_flat()
        if self.rooftype == "besik":
            rh *= 1.25
        m.quad((x0, y, z0), (x1, y, z0), (x1, y, z1), (x0, y, z1), "Ahsap", (0, -1, 0))
        # saçak alnı
        for (a, b2, nn) in (((x0, z0), (x1, z0), (0, 0, -1)), ((x1, z1), (x0, z1), (0, 0, 1)), ((x0, z1), (x0, z0), (-1, 0, 0)), ((x1, z0), (x1, z1), (1, 0, 0))):
            m.quad((a[0], y - 0.18, a[1]), (a[0], y, a[1]), (b2[0], y, b2[1]), (b2[0], y - 0.18, b2[1]), "Ahsap", nn)
        if self.rooftype == "besik":
            ridge = self.roof_gable(x0, z0, x1, z1, y, rh, w >= d)
        elif w >= d:
            r0 = (x0 + d / 2, y + rh, (z0 + z1) / 2); r1 = (x1 - d / 2, y + rh, (z0 + z1) / 2)
            m.poly([(x0, y, z0), r0, r1, (x1, y, z0)], self.roofm); m.poly([(x1, y, z1), r1, r0, (x0, y, z1)], self.roofm)
            m.poly([(x0, y, z1), r0, (x0, y, z0)], self.roofm); m.poly([(x1, y, z0), r1, (x1, y, z1)], self.roofm)
            ridge = (r0, r1)
        else:
            r0 = ((x0 + x1) / 2, y + rh, z0 + w / 2); r1 = ((x0 + x1) / 2, y + rh, z1 - w / 2)
            m.poly([(x0, y, z1), r1, r0, (x0, y, z0)], self.roofm); m.poly([(x1, y, z0), r0, r1, (x1, y, z1)], self.roofm)
            m.poly([(x0, y, z0), r0, (x1, y, z0)], self.roofm); m.poly([(x1, y, z1), r1, (x0, y, z1)], self.roofm)
            ridge = (r0, r1)
        self.chimneys_and_ridge(ridge, y, rh)

    def chimneys_and_ridge(self, ridge, y, rh):
        m = self.m
        # mahya (sırt) kiremitleri
        a, b2 = ridge
        m.box(min(a[0], b2[0]) - 0.1, a[1] - 0.05, min(a[2], b2[2]) - 0.1, max(a[0], b2[0]) + 0.1, a[1] + 0.12, max(a[2], b2[2]) + 0.1, self.roofm)
        # bacalar (1-3)
        for i in range(self.rnd.choice([1, 2, 2, 3])):
            cx = self.x0 + (self.x1 - self.x0) * self.rnd.uniform(0.2, 0.8); cz = self.z0 + (self.z1 - self.z0) * self.rnd.uniform(0.25, 0.75)
            m.box(cx - 0.28, y, cz - 0.28, cx + 0.28, y + rh + 1.0, cz + 0.28, "TasDuvar")
            m.box(cx - 0.36, y + rh + 1.0, cz - 0.36, cx + 0.36, y + rh + 1.1, cz + 0.36, "Tas")

    def roof_gable(self, x0, z0, x1, z1, y, rh, along_x):
        """Beşik çatı: iki eğimli yüzey, uçlarda duvar malzemesinden üçgen alınlık ve saçak tahtası."""
        m = self.m; rm = self.roofm
        if along_x:
            zc = (z0 + z1) / 2; r0 = (x0, y + rh, zc); r1 = (x1, y + rh, zc)
            m.poly([(x0, y, z0), r0, r1, (x1, y, z0)], rm); m.poly([(x1, y, z1), r1, r0, (x0, y, z1)], rm)
            for xx, nx in ((self.x0, -1), (self.x1, 1)):   # alınlık üçgenleri bina duvarının hizasında
                tri = [(xx, y, self.z0), (xx, y + rh * (self.z1 - self.z0) / (z1 - z0), zc), (xx, y, self.z1)]
                m.poly(tri if nx < 0 else tri[::-1], self.wall, (nx, 0, 0))
            return (r0, r1)
        xc = (x0 + x1) / 2; r0 = (xc, y + rh, z0); r1 = (xc, y + rh, z1)
        m.poly([(x0, y, z1), r1, r0, (x0, y, z0)], rm); m.poly([(x1, y, z0), r0, r1, (x1, y, z1)], rm)
        for zz, nz in ((self.z0, -1), (self.z1, 1)):
            tri = [(self.x0, y, zz), (xc, y + rh * (self.x1 - self.x0) / (x1 - x0), zz), (self.x1, y, zz)]
            m.poly(tri[::-1] if nz < 0 else tri, self.wall, (0, 0, nz))
        return (r0, r1)

    def roof_flat(self):
        """Teras çatı: kurşun/çinko kaplı düz dam, duvar malzemesinden korkuluk, taş harpuşta ve saçak silmesi."""
        m = self.m
        x0, z0, x1, z1 = self.x0, self.z0, self.x1, self.z1
        ext = self.overhang * (len(self.fh) - 1)
        if self.front == "S": z0 -= ext
        if self.front == "N": z1 += ext
        if self.front == "W": x0 -= ext
        if self.front == "E": x1 += ext
        y = self.y0 + self.H
        top = "Kursun" if self.rnd.random() < 0.5 else "Tas"
        m.quad((x0, y + 0.05, z0), (x0, y + 0.05, z1), (x1, y + 0.05, z1), (x1, y + 0.05, z0), top, (0, 1, 0))
        # saçak silmesi (dışa taşan kalın korniş)
        m.box(x0 - 0.3, y - 0.35, z0 - 0.3, x1 + 0.3, y, z1 + 0.3, "Tas")
        ph = 0.9; t = 0.25
        for bx in ((x0, z0, x1, z0 + t), (x0, z1 - t, x1, z1), (x0, z0, x0 + t, z1), (x1 - t, z0, x1, z1)):
            m.box(bx[0], y, bx[1], bx[2], y + ph, bx[3], self.wall if self.kind != "han" else "Tas")
            m.box(bx[0] - 0.05, y + ph, bx[1] - 0.05, bx[2] + 0.05, y + ph + 0.1, bx[3] + 0.05, "Tas")
        # dam üstü: çatı kapısı kulübesi, su deposu ya da çamaşır ipi direkleri
        cx = x0 + (x1 - x0) * self.rnd.uniform(0.25, 0.6); cz = z0 + (z1 - z0) * self.rnd.uniform(0.3, 0.6)
        if self.rnd.random() < 0.6:
            m.box(cx, y, cz, cx + 2.0, y + 2.3, cz + 1.8, self.wall)
            m.box(cx - 0.15, y + 2.3, cz - 0.15, cx + 2.15, y + 2.45, cz + 1.95, "Tas")
        for i in range(self.rnd.choice([1, 2])):
            bx = x0 + (x1 - x0) * self.rnd.uniform(0.15, 0.85); bz = z0 + (z1 - z0) * self.rnd.uniform(0.15, 0.85)
            m.box(bx - 0.3, y, bz - 0.3, bx + 0.3, y + 1.4, bz + 0.3, "TasDuvar")
