"""
v2.1 · Kit binası: Quaternius Medieval Village MegaKit parçalarıyla (CC0) bina kurar.
binalar.make ile aynı imza ve aynı yerel çerçeve (x cephe boyunca, z derinlik; front "S" yüzü -z'ye, sokağa bakar).
Çıktı: Mesh (invisible) — görünmez çarpışma kutusu (Bina_<ad>, NavMesh / görüş / kamera saydamlaştırma için) + parça yerleşimleri.
Parça yerleşimi: [parça, x, y, z, yaw_derece, sx, sy, sz]; yaw Unity kuralıyla (Y ekseni, yukarıdan saat yönü).
Parçaların kendi ekseni: duvarlar x -1..1 (2 m), dış yüz +z, kat 3 m; çatı merkezde, mahya z boyunca.
"""
import math, random, zlib

G = 2.0          # ızgara
KAT = 3.0        # kat yüksekliği
ROOFS = {(4, 4), (4, 6), (4, 8), (6, 4), (6, 6), (6, 8), (6, 10), (6, 12), (6, 14), (8, 8), (8, 10), (8, 12), (8, 14)}
SIDE_YAW = {"S": 180.0, "N": 0.0, "W": 270.0, "E": 90.0}      # duvarın dış yüzü (+z) o yöne baksın


def split_len(W, L):
    """Uzun damı kit çatı boylarına böl (her parça ROOFS'ta olmalı): [boy, boy, ...]; olmazsa []."""
    avail = sorted(l for (w_, l) in ROOFS if w_ == W)
    if not avail or L < avail[0]: return []
    if (W, L) in ROOFS: return [L]
    best = None
    for n in range(2, 6):
        base = L / n
        for a in avail:
            rest = L - a * (n - 1)
            if rest in avail and abs(a - base) <= 4:
                cand = [a] * (n - 1) + [rest]
                if best is None or max(cand) - min(cand) < max(best) - min(best): best = cand
        if best: return best
    return []


def snap(v, lo=2.0):
    return max(lo, round(v / G) * G)


def make(meshes, Mesh, name, x0, z0, x1, z1, kind, floors, y0=0.0, front="S", mat=None, doors="S", seed=0, lit=0.25, roof=None, roofm=None, hamam=False):
    rnd = random.Random(seed or (zlib.crc32(("kit:" + name).encode()) & 0xffffff))
    w, d = snap(x1 - x0), snap(z1 - z0)
    floors = max(1, int(floors))
    top = y0 + floors * KAT
    # Mesh: görünmez çarpışma kutusu (Unity'de collider, görüntü kit parçalarından); .kit = parça yerleşimleri (xform ile birlikte döner)
    m = Mesh("Bina_" + name, collide=True); m.invisible = True; m.kit = []
    P = m.kit

    # ---- çatı biçimi: mahya hangi yönde, kit boyu var mı
    rt = roof or rnd.choices(["besik", "besik_dik", "teras"], {"osmanli": [5, 3, 0], "han": [3, 1, 3], "levanten": [3, 2, 3], "dukkan": [3, 3, 1], "kucuk": [4, 3, 0]}.get(kind, [4, 3, 1]))[0]
    if rt in ("kirma", "tek", "kubbe"): rt = "besik"
    # sokağa bakan cephe x mi z mi (front S/N: x boyunca; W/E: z boyunca)
    fw, fd = (w, d) if front in "SN" else (d, w)
    ridge = None
    def fits(W, L):          # bu genişlikte, gerekirse birkaç parçaya bölünerek bu boyda çatı kurulur mu
        return W in (4, 6, 8) and len(split_len(W, L)) > 0
    if rt != "teras":
        want_gable_front = rt == "besik_dik"         # alınlık sokağa
        opts = []
        if fits(int(fw), int(fd)): opts.append(("gable_front", int(fw), int(fd)))
        if fits(int(fd), int(fw)): opts.append(("gable_side", int(fd), int(fw)))
        if opts:
            pick = [o for o in opts if (o[0] == "gable_front") == want_gable_front] or opts
            ridge = pick[0]
        else:
            rt = "teras"
    # yerel dünya: x ekseni boyunca w, z boyunca d. Mahya yönü: gable_front ise sokak cephesine dik
    cx, cz = x0 + w / 2, z0 + d / 2

    # ---- cephe malzemesi (kat kat)
    stone_ground = kind in ("osmanli", "kucuk", "han") or rnd.random() < 0.4
    wood_upper = kind == "osmanli" or (kind == "kucuk" and rnd.random() < 0.5)
    jetty = kind == "osmanli" and floors >= 2 and front in "SNWE"

    def wall_piece(f, is_front, slot, nslots, side):
        ground = f == 0
        door = ground and is_front and side in doors and slot == nslots // 2
        if ground:
            fam = "UnevenBrick" if stone_ground else "Plaster"
            if door: return ("Wall_%s_Door_Flat" % fam if kind != "han" else "Wall_%s_Door_Round" % fam), "door"
            if kind == "dukkan" and is_front: return "Wall_Plaster_Door_RoundInset", "shop"
            r = rnd.random()
            if r < 0.45: return "Wall_%s_Window_Thin_Round" % fam, "thin"
            if r < 0.6 and fam == "Plaster": return "Wall_Plaster_Straight_Base", None
            return ("Wall_UnevenBrick_Straight" if fam == "UnevenBrick" else "Wall_Plaster_Straight_Base"), None
        if wood_upper:
            r = rnd.random()
            if r < 0.5: return "Wall_Plaster_Window_Wide_Flat", "wide"
            if r < 0.75: return "Wall_Plaster_WoodGrid", None
            return "Wall_Plaster_Window_Thin_Round", "thin"
        r = rnd.random()
        if r < 0.55: return ("Wall_Plaster_Window_Wide_Round" if kind in ("levanten", "han") else "Wall_Plaster_Window_Wide_Flat"), "wide"
        if r < 0.8: return "Wall_Plaster_Window_Thin_Round", "thin"
        return "Wall_Plaster_Straight", None

    def put(piece, lx, ly, lz, yaw, s=(1.0, 1.0, 1.0)):
        P.append([piece, round(lx, 3), round(ly, 3), round(lz, 3), round(yaw % 360, 1), s[0], s[1], s[2]])

    def side_slots(side):
        """(merkez x, merkez z) listesi, duvarın dış yüzü bu yana bakar."""
        if side == "S": return [(x0 + G * (i + 0.5), z0) for i in range(int(w / G))]
        if side == "N": return [(x0 + G * (i + 0.5), z0 + d) for i in range(int(w / G))]
        if side == "W": return [(x0, z0 + G * (j + 0.5)) for j in range(int(d / G))]
        return [(x0 + w, z0 + G * (j + 0.5)) for j in range(int(d / G))]

    def outward(side):
        return {"S": (0, -1), "N": (0, 1), "W": (-1, 0), "E": (1, 0)}[side]

    for f in range(floors):
        y = y0 + f * KAT
        for side in "SNWE":
            slots = side_slots(side); yaw = SIDE_YAW[side]; is_front = side == front
            ox, oz = outward(side)
            jet = jetty and is_front and f >= 1
            for k, (sx, sz) in enumerate(slots):
                if jet:
                    put("Overhang_Plaster_Short", sx, y, sz, yaw)
                    if rnd.random() < 0.5: put("Window_Wide_Flat1", sx + ox * 1.0, y, sz + oz * 1.0, yaw)
                    continue
                piece, opening = wall_piece(f, is_front, k, len(slots), side)
                put(piece, sx, y, sz, yaw)
                if opening == "wide":
                    put("Window_Wide_Round1" if "Round" in piece else "Window_Wide_Flat1", sx, y, sz, yaw)
                    if rnd.random() < 0.55: put(rnd.choice(["WindowShutters_Wide_Flat_Open", "WindowShutters_Wide_Flat_Closed"]) if "Flat" in piece else rnd.choice(["WindowShutters_Wide_Round_Open", "WindowShutters_Wide_Round_Closed"]), sx, y, sz, yaw)
                elif opening == "thin":
                    put("Window_Thin_Round1", sx, y, sz, yaw)
                    if rnd.random() < 0.4: put(rnd.choice(["WindowShutters_Thin_Round_Open", "WindowShutters_Thin_Round_Closed"]), sx, y, sz, yaw)
                elif opening == "door":
                    # kapı kanadı menteşeden döner; Unity'de parça ekseni glTF'e göre x'te aynalı: kanat -1,07..0,05 → merkez için +0,51
                    hx, hz = (0.51, 0.0)
                    c, s_ = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
                    put(rnd.choice(["Door_1_Flat", "Door_2_Flat", "Door_4_Flat", "Door_8_Flat"]) if "Flat" in piece else rnd.choice(["Door_1_Round", "Door_4_Round"]),
                        sx + hx * c + hz * s_, y, sz - hx * s_ + hz * c, yaw)
                # balkon: Levanten ve hanların sokak cephesinde ikinci katta
                if is_front and f == 1 and kind in ("levanten", "han") and opening == "wide" and rnd.random() < 0.45:
                    put("Floor_WoodDark_Half3", sx, y + 0.02, sz, (yaw + 180) % 360)
                    put("Balcony_Simple_Straight", sx, y, sz, yaw)
            if jet and len(slots) > 0 and f == 1:
                # cumba yan kapakları (iki kat boyu)
                (ax, az), (bx, bz) = slots[0], slots[-1]
                put("Overhang_Side_Plaster_Short_L" if side in "SE" else "Overhang_Side_Plaster_Short_R", ax, y, az, yaw)
                put("Overhang_Side_Plaster_Short_R" if side in "SE" else "Overhang_Side_Plaster_Short_L", bx, y, bz, yaw)
        # köşeler
        for (kx, kz, yaw) in ((x0, z0, 180), (x0 + w, z0, 90), (x0 + w, z0 + d, 0), (x0, z0 + d, 270)):
            put("Corner_Exterior_Brick" if (f == 0 and stone_ground) else "Corner_Exterior_Wood", kx, y, kz, yaw)

    # ---- çatı
    if rt == "teras":
        for i in range(int(w / G)):
            for j in range(int(d / G)):
                put("Floor_Brick", x0 + G * (i + 0.5), top + 0.02, z0 + G * (j + 0.5), 0)
        for side in "SNWE":
            for (sx, sz) in side_slots(side):
                put("Wall_Plaster_Straight", sx, top, sz, SIDE_YAW[side], (1.0, 0.36, 1.0))   # korkuluk (1,1 m)
    else:
        kind_r, W, L = ridge
        # gable_front: mahya sokak cephesine dik (alınlık sokağa); gable_side: mahya cepheye paralel
        if front in "SN":
            yaw_r = 0.0 if kind_r == "gable_front" else 90.0
        else:
            yaw_r = 90.0 if kind_r == "gable_front" else 0.0
        segs = split_len(W, L); acc = -L / 2
        for sl in segs:                                   # uzun dam: mahya boyunca birkaç çatı parçası
            mid = acc + sl / 2; acc += sl
            if yaw_r == 0.0: put("Roof_RoundTiles_%dx%d" % (W, sl), cx, top, cz + mid, yaw_r)
            else: put("Roof_RoundTiles_%dx%d" % (W, sl), cx + mid, top, cz, yaw_r)
        # alınlık duvarları (üçgen) mahyanın iki ucunda
        gname = "Roof_Front_Brick%d" % W if W in (4, 6, 8) else None
        if gname:
            if yaw_r == 0.0:
                put(gname, cx, top, z0, 180); put(gname, cx, top, z0 + d, 0)
            else:
                put(gname, x0, top, cz, 270); put(gname, x0 + w, top, cz, 90)
        if rnd.random() < 0.7:
            put(rnd.choice(["Prop_Chimney", "Prop_Chimney2"]), x0 + w * rnd.uniform(0.25, 0.75), top, z0 + d * rnd.uniform(0.3, 0.7), rnd.choice([0, 90, 180, 270]))
    # sarmaşık: arka ya da yan duvarlarda ara sıra
    if rnd.random() < 0.35:
        side = rnd.choice("NWE"); sl = side_slots(side)
        if sl:
            sx, sz = rnd.choice(sl); put(rnd.choice(["Prop_Vine1", "Prop_Vine2"]), sx, y0 + KAT * min(floors, 2) - 0.2, sz, SIDE_YAW[side])

    # ---- çarpışma kutusu (görünmez): duvarlar + çatı hacmi, NavMesh ve görüş için
    hgt = floors * KAT
    m.box(x0, y0, z0, x0 + w, y0 + hgt, z0 + d, "Tas")
    if rt != "teras":
        kind_r, W, L = ridge
        rh = {4: 3.0, 6: 4.2, 8: 5.2}[W]
        along_z = (front in "SN") == (kind_r == "gable_front")
        if along_z:
            m.poly([(x0, top, z0), (x0 + w, top, z0), (cx, top + rh, z0)], "Tas", (0, 0, -1))
            m.poly([(x0 + w, top, z0 + d), (x0, top, z0 + d), (cx, top + rh, z0 + d)], "Tas", (0, 0, 1))
            m.quad((x0, top, z0), (cx, top + rh, z0), (cx, top + rh, z0 + d), (x0, top, z0 + d), "Tas", (-1, 1, 0))
            m.quad((x0 + w, top, z0), (x0 + w, top, z0 + d), (cx, top + rh, z0 + d), (cx, top + rh, z0), "Tas", (1, 1, 0))
        else:
            m.poly([(x0, top, z0 + d), (x0, top, z0), (x0, top + rh, cz)], "Tas", (-1, 0, 0))
            m.poly([(x0 + w, top, z0), (x0 + w, top, z0 + d), (x0 + w, top + rh, cz)], "Tas", (1, 0, 0))
            m.quad((x0, top, z0), (x0 + w, top, z0), (x0 + w, top + rh, cz), (x0, top + rh, cz), "Tas", (0, 1, -1))
            m.quad((x0 + w, top, z0 + d), (x0, top, z0 + d), (x0, top + rh, cz), (x0 + w, top + rh, cz), "Tas", (0, 1, 1))
    else:
        m.box(x0, top, z0, x0 + w, top + 1.12, z0 + 0.3, "Tas"); m.box(x0, top, z0 + d - 0.3, x0 + w, top + 1.12, z0 + d, "Tas")
        m.box(x0, top, z0, x0 + 0.3, top + 1.12, z0 + d, "Tas"); m.box(x0 + w - 0.3, top, z0, x0 + w, top + 1.12, z0 + d, "Tas")

    # çatı yolu üreticisi için (binalar.make ile aynı alanlar)
    # renk: cephe sıvası ve kiremit tonu (Unity'de malzeme çeşitlemesi; Galata'nın renkli cepheleri)
    m.kit_renk = {"siva": rnd.randrange(7), "kiremit": rnd.randrange(4), "ahsap": rnd.randrange(3)}
    m.roofmeta = {"type": rt, "y": top, "y0": y0, "base": (x0, z0, x0 + w, z0 + d), "roof": (x0, z0, x0 + w, z0 + d), "name": name, "laundry": [], "loft": None}
    meshes.append(m)
    return m
