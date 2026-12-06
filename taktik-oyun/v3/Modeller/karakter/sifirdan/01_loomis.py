"""Sıfırdan 1 · Loomis kafası ve yüz düzlemleri (videodaki 1:15–2:05).
1a: kafatası küresi (elipsoid), Loomis'in iki yan düz kesiği, boyun silindiri, omuz kaidesi.
1b: yüz düzlemleri. Kaş bloğu, burun kaması, elmacık ve yanak düzlemleri, ağız namlusu, çene kutusu,
    alt çene, göz çukurları, kulak plakası. Her blok anahtar noktalarının dışbükey zarfı; düzlemler keskin kalır
    (Asaro / "Oscar heykeli" görünümü).
Ölçüler (metre, z yukarı, yüz -y): baş tepesi 1,840, çene 1,605 (baş boyu 0,235).
Loomis üçlemesi: saç çizgisi 1,812, kaş 1,742, burun altı 1,672, çene 1,605. Göz çizgisi baş boyunun ortası, 1,7225.
python3 01_loomis.py --asama 1a|1b --voxel 0.0012"""
import argparse, time
import numpy as np
from scipy.spatial import ConvexHull
from skimage import measure

F = np.float32
TOP, CHIN = 1.840, 1.605
HAIR, BROW, NOSE, EYE = 1.812, 1.742, 1.672, 1.7225


def ellipsoid(P, c, r):
    q = (P - F(c)) / F(r); k0 = np.linalg.norm(q, axis=-1); k1 = np.linalg.norm(q / F(r), axis=-1)
    return k0 * (k0 - 1.0) / np.maximum(k1, 1e-9)


def round_cone(P, a, b, r1, r2):
    a, b = np.array(a, F), np.array(b, F); ba = b - a; l2 = float(ba @ ba); rr = r1 - r2; a2 = l2 - rr * rr; il2 = 1.0 / l2
    pa = P - a; y = pa @ ba; z = y - l2; x2v = pa * l2 - y[..., None] * ba; x2 = np.sum(x2v * x2v, axis=-1)
    y2 = y * y * l2; z2 = z * z * l2; k = np.sign(rr) * rr * rr * x2
    out = (np.sqrt(x2 * a2 * il2) + y * rr) * il2 - r1
    m1 = np.sign(z) * a2 * z2 > k; m2 = np.sign(y) * a2 * y2 < k
    out = np.where(m1, np.sqrt(x2 + z2) * il2 - r2, out); out = np.where(m2 & ~m1, np.sqrt(x2 + y2) * il2 - r1, out)
    return out


def hull2(pts):
    """İki ayrı (sol/sağ) dışbükey blok — elmacık, yanak, kulak gibi çift organlar."""
    r = hull(pts, mirror=False); l = hull([(-x, y, z) for x, y, z in pts], mirror=False)
    return lambda Q: np.minimum(r(Q), l(Q))


def hull(pts, mirror=True):
    """Dışbükey zarf → düzlemler; SDF yaklaşık = max(düzlem uzaklıkları). mirror: x>0 noktaları x<0'a yansıtılır."""
    P = np.array(pts, float)
    if mirror:
        P = np.vstack([P, P * np.array([-1, 1, 1])])
    h = ConvexHull(P)
    eq = h.equations  # n·x + d <= 0 içeride
    # eş düzlemleri birleştir
    keep = []
    for e in eq:
        if not any(np.allclose(e, k, atol=1e-6) for k in keep): keep.append(e)
    E = np.array(keep, F)
    def f(Q):
        return np.max(Q @ E[:, :3].T + E[:, 3], axis=-1)
    return f


def smin(a, b, k):
    if k <= 0: return np.minimum(a, b)
    h = np.maximum(k - np.abs(a - b), 0.0) / k; return np.minimum(a, b) - h * h * k * 0.25


def ssub(a, b, k):
    return -smin(-a, b, k)


# ---------------- 1a: Loomis küresi ----------------
CRAN_C, CRAN_R = (0.0, 0.012, 1.752), (0.077, 0.099, 0.090)
def cranium(P):
    d = ellipsoid(P, CRAN_C, CRAN_R)
    side = np.abs(P[..., 0]) - 0.066           # Loomis yan kesikleri (kulağın oturduğu düz daire)
    return np.maximum(d, side)


def neck_base(P):
    d = round_cone(P, (0, 0.020, 1.500), (0, 0.006, 1.655), 0.066, 0.057)              # kalın boyun (eski dalgıç)
    d = smin(d, ellipsoid(P, (0, 0.015, 1.455), (0.21, 0.115, 0.055)), 0.035)          # omuz kaidesi (büst)
    for s in (1, -1):                                                                   # trapez eğimi
        d = smin(d, round_cone(P, (s * 0.03, 0.04, 1.56), (s * 0.16, 0.03, 1.475), 0.035, 0.030), 0.03)
    return d


# yüz kütlesi: tek dışbükey blok (alın, kaş, elmacık, üst çene, ağız, çene, çene açısı) — kafatasına gömülü
FACE_MASS = hull([(0.0, -0.084, 1.785), (0.040, -0.066, 1.782), (0.0, -0.093, 1.746), (0.052, -0.074, 1.746),
                  (0.064, -0.030, 1.716), (0.050, -0.070, 1.706), (0.036, -0.088, 1.674), (0.0, -0.101, 1.672),
                  (0.030, -0.088, 1.658), (0.0, -0.099, 1.655), (0.016, -0.092, 1.613), (0.0, -0.094, 1.607),
                  (0.040, -0.062, 1.617), (0.057, -0.004, 1.637), (0.062, 0.012, 1.702), (0.04, 0.03, 1.76), (0.0, 0.03, 1.62)])
# yüz düzlemleri: kütleden kesilen yarım uzaylar / kamalar
CUTS = [
    hull2([(0.046, -0.100, 1.734), (0.016, -0.106, 1.736), (0.048, -0.098, 1.712), (0.018, -0.104, 1.713),   # göz çukuru
           (0.044, -0.064, 1.731), (0.020, -0.068, 1.732), (0.044, -0.064, 1.713), (0.020, -0.068, 1.714)]),
    hull2([(0.080, -0.060, 1.790), (0.080, 0.020, 1.790), (0.080, -0.060, 1.725), (0.080, 0.020, 1.725),     # şakak düzlemi
           (0.062, -0.055, 1.785), (0.066, 0.020, 1.785), (0.060, -0.050, 1.735), (0.066, 0.020, 1.735)]),
    hull([(0.030, -0.120, 1.6445), (0.030, -0.120, 1.6375), (0.0, -0.120, 1.6445), (0.0, -0.120, 1.6375),     # dudak altı oluğu
          (0.030, -0.093, 1.6445), (0.030, -0.093, 1.6375), (0.0, -0.0945, 1.6445), (0.0, -0.0945, 1.6375)]),
]
ADDS = [
    hull([(0.008, -0.091, 1.734), (0.0, -0.094, 1.734), (0.009, -0.103, 1.706), (0.0, -0.107, 1.707),        # burun kaması
          (0.010, -0.116, 1.682), (0.0, -0.120, 1.684), (0.018, -0.101, 1.676), (0.017, -0.096, 1.688),
          (0.011, -0.109, 1.672), (0.0, -0.113, 1.673), (0.016, -0.084, 1.700), (0.0, -0.084, 1.676)]),
    hull([(0.054, -0.073, 1.751), (0.050, -0.068, 1.736), (0.016, -0.096, 1.752), (0.016, -0.093, 1.738),     # kaş kemeri
          (0.0, -0.097, 1.747), (0.050, -0.050, 1.752), (0.050, -0.050, 1.734)]),
    hull2([(0.064, -0.030, 1.718), (0.058, -0.058, 1.714), (0.040, -0.082, 1.712), (0.052, -0.066, 1.698),   # elmacık
           (0.062, -0.010, 1.722), (0.050, -0.030, 1.700)]),
    hull([(0.027, -0.093, 1.676), (0.0, -0.104, 1.676), (0.030, -0.089, 1.646), (0.0, -0.103, 1.666),         # ağız namlusu + dudaklar
          (0.0, -0.101, 1.6555), (0.0, -0.098, 1.645), (0.020, -0.099, 1.662), (0.022, -0.096, 1.652),
          (0.03, -0.05, 1.67), (0.03, -0.05, 1.64)]),
    hull([(0.013, -0.096, 1.630), (0.013, -0.094, 1.611), (0.0, -0.099, 1.628), (0.0, -0.096, 1.608),         # çene ucu
          (0.02, -0.06, 1.62), (0.0, -0.06, 1.607)]),
    hull2([(0.066, 0.004, 1.748), (0.066, 0.032, 1.744), (0.066, 0.004, 1.690), (0.066, 0.026, 1.688),       # kulak plakası (eğik)
           (0.080, 0.014, 1.745), (0.082, 0.040, 1.738), (0.077, 0.012, 1.694), (0.079, 0.032, 1.692)]),
]
EYE_C = (0.031, -0.071, EYE)


def face(P, planes=True):
    d = FACE_MASS(P)
    if not planes: return d
    for c in CUTS: d = ssub(d, c(P), 0.0015)
    for a_ in ADDS: d = smin(d, a_(P), 0.002)
    for s in (1, -1):   # videodaki gibi: bu aşamada göz = kapalı kapak kütlesi (oval), çukurun içinde
        d = smin(d, ellipsoid(P, (s * 0.031, -0.080, EYE + 0.0005), (0.0165, 0.0095, 0.0105)), 0.002)
    slit = hull([(0.023, -0.130, 1.6612), (0.023, -0.130, 1.6602), (0.023, -0.085, 1.6612), (0.023, -0.085, 1.6602)])
    return ssub(d, slit(P), 0.0005)


def sdf(P, asama):
    d = smin(cranium(P), neck_base(P), 0.02)
    return smin(d, face(P, asama == "1b"), 0.018)


def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--asama", default="1b"); ap.add_argument("--voxel", type=float, default=0.0012)
    ap.add_argument("--out", default=None)
    ap.add_argument("--blur", type=float, default=0.0, help="hacim Gauss yumuşatma sigma (m) — 2. adım")
    a = ap.parse_args(); v = a.voxel
    lo = np.array([-0.23, -0.15, 1.395]); hi = np.array([0.23, 0.14, 1.855])
    n = np.ceil((hi - lo) / v).astype(int) + 1
    xs, ys, zs = [(lo[i] + np.arange(n[i]) * v).astype(F) for i in range(3)]
    vol = np.empty(n, F); t = time.time()
    for k0 in range(0, n[2], 16):
        k1 = min(n[2], k0 + 16)
        X, Y, Z = np.meshgrid(xs, ys, zs[k0:k1], indexing="ij")
        vol[:, :, k0:k1] = sdf(np.stack([X, Y, Z], -1), a.asama)
    if a.blur > 0:
        from scipy.ndimage import gaussian_filter
        vol = gaussian_filter(vol, sigma=a.blur / v)
    verts, faces, _, _ = measure.marching_cubes(vol, 0.0, spacing=(v, v, v)); verts += lo
    out = a.out or "loomis_%s.obj" % a.asama
    with open(out, "w") as f:
        f.write("".join("v %.5f %.5f %.5f\n" % tuple(p) for p in verts))
        f.write("".join("f %d %d %d\n" % (t_[0] + 1, t_[2] + 1, t_[1] + 1) for t_ in faces))
    print(out, "köşe", len(verts), "üçgen", len(faces), round(time.time() - t, 1), "sn")


if __name__ == "__main__":
    main()
