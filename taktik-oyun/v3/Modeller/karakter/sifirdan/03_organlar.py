"""Sıfırdan 3 · Organlar tek tek (videodaki 2:05–2:40: dudak, burun, göz, kulak, ağız köşesi).
2. adımın yumuşatılmış hacmi (Gauss) üstüne, yumuşatmadan SONRA, keskin organ hacimleri eklenir:
  göz   : göz küresi yuvası + 2 mm kalın kapak kabuğu + badem açıklık (vesica; dış köşe 4° yukarı)
  dudak : üst dudak (Cupid yayı, tüberkül), filtrum sütunları, alt dudak iki yastık, ağız yarığı, köşe çukurları
  burun : sırt, uç lobları, kanatlar, kolumella, burun delikleri
  kulak : helix, antihelix, concha çanağı, tragus, kulak memesi
python3 03_organlar.py --voxel 0.0008 --out kafa3.obj"""
import argparse, time, importlib.util, os, math
import numpy as np
from skimage import measure
from scipy.ndimage import gaussian_filter

spec = importlib.util.spec_from_file_location("loomis", os.path.join(os.path.dirname(os.path.abspath(__file__)), "01_loomis.py"))
Lm = importlib.util.module_from_spec(spec); spec.loader.exec_module(Lm)
F = np.float32
ellipsoid, round_cone, smin, ssub, hull, hull2 = Lm.ellipsoid, Lm.round_cone, Lm.smin, Lm.ssub, Lm.hull, Lm.hull2
EYE = Lm.EYE
E = (0.031, -0.071, EYE); R = 0.0122


def sphere(P, c, r): return np.linalg.norm(P - F(c), axis=-1) - r


def tube(P, pts, r0, r1=None):
    """Yuvarlak koni zinciri (eğri boyunca tüp)."""
    r1 = r0 if r1 is None else r1; n = len(pts); d = None
    for i in range(n - 1):
        ra = r0 + (r1 - r0) * i / (n - 1); rb = r0 + (r1 - r0) * (i + 1) / (n - 1)
        x = round_cone(P, pts[i], pts[i + 1], ra, rb); d = x if d is None else np.minimum(d, x)
    return d


def base_no_organs(P):
    """2. adımın hacmi, eski kapalı kapak ve kulak plakası olmadan."""
    d = smin(Lm.cranium(P), Lm.neck_base(P), 0.02)
    f = Lm.FACE_MASS(P)
    for c in Lm.CUTS: f = ssub(f, c(P), 0.0015)
    for a_ in Lm.ADDS[:5]: f = smin(f, a_(P), 0.002)          # kulak plakası (ADDS[5]) hariç
    return smin(d, f, 0.018)


# ---------------- göz ----------------
def almond(P, s):
    """Önden bakışta badem açıklık: iki daire kesişimi (vesica), y boyunca prizma. s: taraf (+1 sol göz x>0)."""
    w, h = 0.0150, 0.0058
    r = (w * w + h * h) / (2 * h); c = r - h
    ex, ez = s * E[0], E[2]
    tilt = math.radians(4) * s                         # dış köşe yukarı
    x = P[..., 0] - ex; z = P[..., 2] - ez
    xr = x * math.cos(tilt) + z * math.sin(tilt); zr = -x * math.sin(tilt) + z * math.cos(tilt)
    xr = xr - s * 0.0015 * (zr > 0)                    # üst kapak tepe noktası hafif içe (medial)
    up = np.sqrt(xr ** 2 + (zr + c) ** 2) - r          # üst kapak yayı (merkez aşağıda)
    lo = np.sqrt(xr ** 2 + (zr - c * 1.15) ** 2) - r * 1.12   # alt kapak daha düz
    d2 = np.maximum(up, lo)
    front = P[..., 1] - (E[1] + 0.002)                 # yalnız göz merkezinin önü
    return np.maximum(d2, front)


def eyes(d, P):
    for s in (1, -1):
        c = (s * E[0], E[1], E[2])
        d = ssub(d, sphere(P, c, R + 0.0006), 0.0008)                      # göz küresi yuvası
        shell = np.maximum(sphere(P, c, R + 0.0026), -sphere(P, c, R + 0.0004))
        shell = np.maximum(shell, P[..., 1] - (E[1] + 0.003))
        shell = ssub(shell, almond(P, s), 0.0007)                          # badem açıklık → kapak kenarları
        d = smin(d, shell, 0.0025)
        # üst kapak kıvrımı: açıklığın 7 mm üstünde sığ oluk
        crease = tube(P, [(s * (E[0] + dx), E[1] - 0.0115 + 0.004 * (dx / 0.016) ** 2, E[2] + 0.0090 - 0.002 * (dx / 0.016) ** 2)
                          for dx in np.linspace(-0.014, 0.016, 7) * s], 0.0010)
        d = ssub(d, crease, 0.0012)
        # iç köşe gözyaşı kesesi (caruncula)
        d = smin(d, ellipsoid(P, (s * (E[0] - 0.0135), E[1] - 0.0082, E[2] - 0.0004), (0.0016, 0.0016, 0.0018)), 0.0008)
    return d


# ---------------- dudaklar ----------------
MZ = 1.6608
def lips(d, P):
    up = ellipsoid(P, (0, -0.0965, MZ + 0.0048), (0.0235, 0.0080, 0.0050))
    up = smin(up, ellipsoid(P, (0, -0.1012, MZ + 0.0040), (0.0060, 0.0040, 0.0032)), 0.003)       # tüberkül
    for s in (1, -1):
        up = smin(up, ellipsoid(P, (s * 0.011, -0.0985, MZ + 0.0046), (0.0105, 0.0060, 0.0042)), 0.003)
        up = smin(up, round_cone(P, (s * 0.0048, -0.1040, 1.6772), (s * 0.0058, -0.1018, MZ + 0.0085), 0.0021, 0.0024), 0.003)   # filtrum sütunu
    lo = ellipsoid(P, (0, -0.0955, MZ - 0.0052), (0.0205, 0.0082, 0.0058))
    for s in (1, -1):
        lo = smin(lo, ellipsoid(P, (s * 0.0072, -0.0978, MZ - 0.0050), (0.0105, 0.0072, 0.0058)), 0.004)   # iki yastık
    d = smin(d, up, 0.004); d = smin(d, lo, 0.0045)
    # ağız yarığı: hafif yay (köşeler aşağı), içe 9 mm
    x = P[..., 0]; zline = MZ - 0.0016 * (x / 0.024) ** 2 + 0.0004 * np.exp(-(x / 0.006) ** 2)
    slit = np.maximum(np.abs(P[..., 2] - zline) - 0.00035, np.maximum(np.abs(x) - 0.0235, -(P[..., 1] + 0.088)))
    d = ssub(d, slit, 0.0006)
    for s in (1, -1):
        d = ssub(d, ellipsoid(P, (s * 0.0240, -0.0905, MZ - 0.0004), (0.0018, 0.0022, 0.0020)), 0.0012)   # ağız köşesi
    return d


# ---------------- burun ----------------
def nose(d, P):
    n = round_cone(P, (0, -0.0905, 1.7330), (0, -0.1085, 1.6950), 0.0060, 0.0072)                  # burun sırtı
    for s in (1, -1):
        n = smin(n, ellipsoid(P, (s * 0.0042, -0.1145, 1.6830), (0.0058, 0.0060, 0.0062)), 0.003)  # uç lobları
        n = smin(n, ellipsoid(P, (s * 0.0150, -0.1010, 1.6790), (0.0072, 0.0088, 0.0066)), 0.003)  # kanatlar
    n = smin(n, round_cone(P, (0, -0.1120, 1.6770), (0, -0.1040, 1.6745), 0.0030, 0.0028), 0.002)    # kolumella
    d = smin(d, n, 0.004)
    for s in (1, -1):
        d = ssub(d, ellipsoid(P, (s * 0.0078, -0.1065, 1.6738), (0.0040, 0.0058, 0.0024)), 0.0010)   # burun delikleri
        # kanat oluğu: kanadı yanaktan ayıran yay
        d = ssub(d, tube(P, [(s * 0.0130, -0.1000, 1.6880), (s * 0.0205, -0.0960, 1.6835), (s * 0.0222, -0.0945, 1.6780),
                             (s * 0.0190, -0.0960, 1.6730)], 0.0011), 0.0010)
    return d


# ---------------- kulak ----------------
def ear(d, P):
    for s in (1, -1):
        def X(y):  # kulak kafadan arkaya doğru açılır
            return s * (0.0665 + 0.010 * max(y - 0.004, 0) / 0.032)
        body = ellipsoid(P, (s * 0.0720, 0.0205, 1.7215), (0.0045, 0.0145, 0.0270))
        helix = tube(P, [(X(0.010), 0.010, 1.7355), (X(0.014), 0.014, 1.7485), (X(0.022), 0.022, 1.7525), (X(0.031), 0.031, 1.7465),
                         (X(0.036), 0.036, 1.7320), (X(0.035), 0.035, 1.7150), (X(0.030), 0.030, 1.7010)], 0.0032, 0.0026)
        anti = tube(P, [(X(0.020) - s * 0.001, 0.020, 1.7430), (X(0.026) - s * 0.001, 0.026, 1.7300),
                        (X(0.026) - s * 0.001, 0.026, 1.7180), (X(0.021) - s * 0.001, 0.021, 1.7060)], 0.0024, 0.0020)
        lobe = ellipsoid(P, (X(0.022), 0.0215, 1.6955), (0.0040, 0.0085, 0.0080))
        e = smin(smin(smin(body, helix, 0.003), anti, 0.002), lobe, 0.004)
        e = ssub(e, ellipsoid(P, (X(0.017) + s * 0.002, 0.0170, 1.7180), (0.0045, 0.0070, 0.0095)), 0.0018)   # concha çanağı
        e = ssub(e, ellipsoid(P, (X(0.024) + s * 0.002, 0.0245, 1.7420), (0.0030, 0.0055, 0.0050)), 0.0012)   # üst çukur (fossa)
        e = smin(e, ellipsoid(P, (s * 0.0700, 0.0062, 1.7175), (0.0030, 0.0035, 0.0048)), 0.0015)            # tragus
        d = smin(d, e, 0.003)
    return d


def sdf_grid(xs, ys, zs, blur, v):
    n = (len(xs), len(ys), len(zs)); vol = np.empty(n, F)
    for k0 in range(0, n[2], 16):
        k1 = min(n[2], k0 + 16); X, Y, Z = np.meshgrid(xs, ys, zs[k0:k1], indexing="ij")
        vol[:, :, k0:k1] = base_no_organs(np.stack([X, Y, Z], -1))
    vol = gaussian_filter(vol, sigma=blur / v)
    for k0 in range(0, n[2], 16):
        k1 = min(n[2], k0 + 16); X, Y, Z = np.meshgrid(xs, ys, zs[k0:k1], indexing="ij")
        P = np.stack([X, Y, Z], -1); d = vol[:, :, k0:k1]
        if zs[k1 - 1] > 1.60 and zs[k0] < 1.78:
            d = eyes(d, P); d = lips(d, P); d = nose(d, P); d = ear(d, P)
        vol[:, :, k0:k1] = d
    return vol


def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--voxel", type=float, default=0.0008); ap.add_argument("--blur", type=float, default=0.0035)
    ap.add_argument("--out", default="kafa3.obj"); ap.add_argument("--goz", default="gozler.obj")
    a = ap.parse_args(); v = a.voxel; t = time.time()
    lo = np.array([-0.13, -0.15, 1.455]); hi = np.array([0.13, 0.13, 1.855])     # büst: kafa + boyun
    n = np.ceil((hi - lo) / v).astype(int) + 1
    xs, ys, zs = [(lo[i] + np.arange(n[i]) * v).astype(F) for i in range(3)]
    vol = sdf_grid(xs, ys, zs, a.blur, v)
    verts, faces, _, _ = measure.marching_cubes(vol, 0.0, spacing=(v, v, v)); verts += lo
    with open(a.out, "w") as f:
        f.write("".join("v %.5f %.5f %.5f\n" % tuple(p) for p in verts))
        f.write("".join("f %d %d %d\n" % (t_[0] + 1, t_[2] + 1, t_[1] + 1) for t_ in faces))
    with open(a.goz, "w") as f:      # göz küresi merkezleri ve yarıçapı (Blender'da ayrı nesne olarak kurulur)
        f.write("# goz %f %f %f %f\n" % (E[0], E[1], E[2], R))
    print(a.out, "köşe", len(verts), round(time.time() - t, 1), "sn")


if __name__ == "__main__":
    main()
