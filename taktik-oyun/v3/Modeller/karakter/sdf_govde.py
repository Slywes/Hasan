"""
Kerem · anatomik taban gövde (işaretli uzaklık alanı → marching cubes → OBJ).
  python3 sdf_govde.py [--voxel 0.002] [--out kerem_govde.obj]
Eksenler: metre, Z yukarı, yüz -Y'ye bakar, ayaklar z = 0'da, X = 0 simetri. A-poz (kollar ~42° aşağı).
Oranlar: boy 1,84 m ≈ 7,6 baş (baş 0,242 m). Kemik referansları: omuz başı z 1,50, kasık 0,86, diz 0,50, ayak bileği 0,085.
Yüzey: kemik ve kas hacimleri (elipsoid, yuvarlak koni) yumuşak birleşimle (polinom smooth-min, Quilez) tek gövde.
"""
import argparse, math, time
import numpy as np
from skimage import measure

F = np.float32


# ---------------- uzaklık fonksiyonları (Inigo Quilez) ----------------
def ellipsoid(P, c, r):
    q = (P - F(c)) / F(r)
    k0 = np.linalg.norm(q, axis=-1)
    k1 = np.linalg.norm(q / F(r), axis=-1)
    return k0 * (k0 - 1.0) / np.maximum(k1, 1e-6)


def round_cone(P, a, b, r1, r2):
    a, b = np.array(a, F), np.array(b, F)
    ba = b - a; l2 = float(ba @ ba); rr = r1 - r2; a2 = l2 - rr * rr; il2 = 1.0 / l2
    pa = P - a
    y = pa @ ba
    z = y - l2
    x2v = pa * l2 - y[..., None] * ba
    x2 = np.sum(x2v * x2v, axis=-1)
    y2 = y * y * l2; z2 = z * z * l2
    k = math.copysign(1.0, rr) * rr * rr * x2
    out = (np.sqrt(x2 * a2 * il2) + y * rr) * il2 - r1
    m1 = np.sign(z) * a2 * z2 > k
    m2 = np.sign(y) * a2 * y2 < k
    out = np.where(m1, np.sqrt(x2 + z2) * il2 - r2, out)
    out = np.where(m2 & ~m1, np.sqrt(x2 + y2) * il2 - r1, out)
    return out


def rounded_box(P, c, half, r, R=None):
    q = P - F(c)
    if R is not None: q = q @ np.array(R, F)
    q = np.abs(q) - F(half) + r
    return np.linalg.norm(np.maximum(q, 0), axis=-1) + np.minimum(np.max(q, axis=-1), 0) - r


def smin(a, b, k):
    h = np.maximum(k - np.abs(a - b), 0.0) / k
    return np.minimum(a, b) - h * h * k * 0.25


def ssub(a, b, k):      # a'dan b'yi yumuşak çıkar
    return -smin(-a, b, k)


# ---------------- iskelet ölçüleri ----------------
H = 1.84
SHO = np.array([0.185, 0.005, 1.455], F)       # omuz eklemi (sağ, +x)
ARM_DOWN = math.radians(42)                     # A-poz
UPPER, FORE, HAND = 0.295, 0.265, 0.19
def arm_points(side):
    s = 1.0 if side > 0 else -1.0
    sh = SHO * np.array([s, 1, 1], F)
    d1 = np.array([s * math.sin(ARM_DOWN), -0.02, -math.cos(ARM_DOWN)], F); d1 /= np.linalg.norm(d1)
    el = sh + d1 * UPPER
    d2 = np.array([s * math.sin(ARM_DOWN - math.radians(6)), -0.10, -math.cos(ARM_DOWN - math.radians(6))], F); d2 /= np.linalg.norm(d2)
    wr = el + d2 * FORE
    return sh, el, wr, d2


def rot_frame(x_axis, z_hint):
    x = x_axis / np.linalg.norm(x_axis)
    y = np.cross(z_hint, x); y /= np.linalg.norm(y)
    z = np.cross(x, y)
    return np.stack([x, y, z], axis=1)          # sütunlar: yerel x, y, z → dünya


def hand_sdf(P, side):
    """El: avuç (yuvarlak kutu) + beş parmak (üçer boğum) yerel çerçevede. Yerel +x el boyu, +z başparmak tarafı, -y avuç içi."""
    s = 1.0 if side > 0 else -1.0
    sh, el, wr, d2 = arm_points(side)
    fwd = np.array([0, -1, 0], F)
    R = rot_frame(d2, fwd * s * 0 + np.array([0, -1, 0], F))     # başparmak öne (-y)
    q = (P - wr) @ R                                              # dünya → yerel
    if s < 0: q = q * np.array([1, 1, 1], F)
    d = rounded_box(q, (0.050, 0.0, 0.0), (0.050, 0.015, 0.043), 0.012)
    # parmaklar: (z konumu, uzunluk çarpanı)
    fingers = [(0.031, 0.92), (0.011, 1.0), (-0.009, 0.96), (-0.028, 0.82)]
    for (fz, L) in fingers:
        base = np.array([0.098, -0.002, fz], F)
        segs = [0.044 * L, 0.028 * L, 0.022 * L]
        p0 = base; ang = 0.0
        for k, sl in enumerate(segs):
            ang += math.radians(12 + 6 * k)               # hafif bükük, rahat el
            dirv = np.array([math.cos(ang), -math.sin(ang), 0], F)
            p1 = p0 + dirv * sl
            r0 = 0.0095 - 0.0012 * k; r1 = r0 - 0.0010
            d = smin(d, round_cone(q, p0, p1, r0, r1), 0.006)
            p0 = p1
    # başparmak: avucun önünden, avuç içine doğru dönük
    t0 = np.array([0.012, -0.012, 0.040], F); t1 = t0 + np.array([0.040, -0.016, 0.022], F); t2 = t1 + np.array([0.030, -0.014, 0.006], F); t3 = t2 + np.array([0.024, -0.010, -0.002], F)
    d = smin(d, round_cone(q, t0, t1, 0.017, 0.012), 0.012)
    d = smin(d, round_cone(q, t1, t2, 0.0115, 0.0105), 0.006)
    d = smin(d, round_cone(q, t2, t3, 0.0105, 0.0090), 0.005)
    return d


def body_sdf(P):
    d = np.full(P.shape[:-1], 10.0, F)
    def U(v, k):
        nonlocal d; d = smin(d, v, k)
    # gövde: göğüs kafesi, karın, leğen, sırt
    U(ellipsoid(P, (0, 0.004, 1.335), (0.150, 0.108, 0.180)), 0.05)
    U(ellipsoid(P, (0, 0.000, 1.135), (0.133, 0.098, 0.150)), 0.07)
    U(ellipsoid(P, (0, 0.012, 0.955), (0.162, 0.105, 0.115)), 0.07)
    U(ellipsoid(P, (0, 0.040, 1.300), (0.165, 0.075, 0.165)), 0.06)       # sırt kasları (latissimus)
    for s in (1, -1):
        U(ellipsoid(P, (s * 0.074, -0.068, 1.365), (0.086, 0.042, 0.062)), 0.035)   # göğüs kası
        U(ellipsoid(P, (s * 0.072, 0.070, 0.915), (0.088, 0.070, 0.092)), 0.04)     # kalça (gluteus)
        U(round_cone(P, (s * 0.04, 0.03, 1.56), (s * 0.17, 0.02, 1.49), 0.045, 0.035), 0.05)   # trapez
        U(ellipsoid(P, (s * 0.135, 0.020, 0.985), (0.050, 0.075, 0.080)), 0.05)     # yan kalça
        U(ellipsoid(P, (s * 0.110, -0.040, 1.110), (0.040, 0.060, 0.090)), 0.05)    # oblik
    U(ellipsoid(P, (0, -0.082, 1.130), (0.070, 0.030, 0.120)), 0.03)       # karın kası (rectus)
    # boyun
    U(round_cone(P, (0, 0.012, 1.465), (0, 0.004, 1.625), 0.060, 0.052), 0.04)
    for s in (1, -1):
        U(round_cone(P, (s * 0.022, -0.038, 1.495), (s * 0.040, 0.002, 1.610), 0.014, 0.012), 0.02)   # göğüs-köprücük-meme kası
    # kollar
    for s in (1, -1):
        sh, el, wr, d2 = arm_points(s)
        U(ellipsoid(P, sh + np.array([s * 0.022, 0, 0.012], F), (0.060, 0.064, 0.074)), 0.035)    # deltoid
        U(round_cone(P, sh, el, 0.049, 0.038), 0.03)
        mid = sh + (el - sh) * 0.45
        U(ellipsoid(P, mid + np.array([s * 0.0, -0.026, 0], F), (0.036, 0.030, 0.075)), 0.02)       # pazı
        U(ellipsoid(P, mid + np.array([s * 0.006, 0.026, 0.01], F), (0.036, 0.030, 0.085)), 0.02)   # arka kol
        U(round_cone(P, el, wr, 0.042, 0.026), 0.025)
        U(ellipsoid(P, el + (wr - el) * 0.28 + np.array([0, -0.006, 0], F), (0.040, 0.034, 0.075)), 0.02)   # ön kol kasları
        U(hand_sdf(P, s), 0.012)
    # bacaklar
    for s in (1, -1):
        hip = np.array([s * 0.092, 0.0, 0.925], F); knee = np.array([s * 0.104, -0.008, 0.500], F); ank = np.array([s * 0.108, 0.020, 0.085], F)
        U(round_cone(P, hip, knee, 0.088, 0.054), 0.05)
        U(ellipsoid(P, hip + (knee - hip) * 0.45 + np.array([0, -0.030, 0], F), (0.060, 0.050, 0.150)), 0.03)   # ön uyluk
        U(ellipsoid(P, hip + (knee - hip) * 0.40 + np.array([-s * 0.035, 0.010, 0], F), (0.045, 0.055, 0.140)), 0.03)  # iç uyluk
        U(ellipsoid(P, knee + np.array([0, -0.030, 0.0], F), (0.040, 0.028, 0.040)), 0.02)                       # diz kapağı
        U(round_cone(P, knee, ank, 0.050, 0.032), 0.03)
        U(ellipsoid(P, knee + (ank - knee) * 0.30 + np.array([s * 0.0, 0.030, 0], F), (0.048, 0.045, 0.110)), 0.03)   # baldır
        # ayak: topuk, taban, parmaklar
        U(ellipsoid(P, ank + np.array([0, 0.015, -0.040], F), (0.035, 0.045, 0.045)), 0.02)
        U(rounded_box(P, ank + np.array([s * 0.004, -0.085, -0.050], F), (0.045, 0.110, 0.032), 0.025), 0.035)
        U(ellipsoid(P, ank + np.array([s * 0.002, -0.185, -0.062], F), (0.046, 0.040, 0.022)), 0.02)
    return d


def head_sdf(P):
    d = ellipsoid(P, (0, 0.010, 1.748), (0.077, 0.097, 0.098))           # kafatası
    d = smin(d, ellipsoid(P, (0, -0.030, 1.700), (0.068, 0.070, 0.060)), 0.03)   # yüz kütlesi
    d = smin(d, ellipsoid(P, (0, -0.042, 1.648), (0.058, 0.055, 0.045)), 0.03)   # alt çene
    d = smin(d, ellipsoid(P, (0, -0.078, 1.622), (0.024, 0.020, 0.018)), 0.02)   # çene ucu
    for s in (1, -1):
        d = smin(d, ellipsoid(P, (s * 0.050, -0.040, 1.640), (0.020, 0.040, 0.030)), 0.03)      # çene köşesi
        d = smin(d, ellipsoid(P, (s * 0.047, -0.060, 1.697), (0.024, 0.022, 0.016)), 0.02)      # elmacık kemiği
        d = smin(d, round_cone(P, (s * 0.012, -0.090, 1.737), (s * 0.052, -0.072, 1.738), 0.010, 0.008), 0.012)   # kaş kemiği
        d = ssub(d, ellipsoid(P, (s * 0.033, -0.088, 1.714), (0.017, 0.013, 0.012)), 0.010)    # göz çukuru
    # burun: kemer, uç, kanatlar
    d = smin(d, round_cone(P, (0, -0.088, 1.728), (0, -0.112, 1.676), 0.0075, 0.010), 0.010)
    d = smin(d, ellipsoid(P, (0, -0.113, 1.670), (0.012, 0.011, 0.010)), 0.006)
    for s in (1, -1):
        d = smin(d, ellipsoid(P, (s * 0.012, -0.102, 1.667), (0.008, 0.009, 0.007)), 0.006)
        d = ssub(d, ellipsoid(P, (s * 0.007, -0.108, 1.661), (0.0035, 0.004, 0.0025)), 0.002)  # burun deliği
    # ağız: dudaklar ve ağız çizgisi
    d = smin(d, ellipsoid(P, (0, -0.094, 1.643), (0.026, 0.010, 0.0065)), 0.006)   # üst dudak
    d = smin(d, ellipsoid(P, (0, -0.091, 1.631), (0.023, 0.011, 0.0070)), 0.006)   # alt dudak
    d = ssub(d, ellipsoid(P, (0, -0.103, 1.6375), (0.024, 0.006, 0.0010)), 0.0015)
    # kulaklar
    for s in (1, -1):
        e = ellipsoid(P, (s * 0.080, 0.008, 1.708), (0.010, 0.020, 0.031))
        e = ssub(e, ellipsoid(P, (s * 0.087, 0.004, 1.708), (0.006, 0.013, 0.021)), 0.003)
        d = smin(d, e, 0.008)
    return d


def sdf(P):
    return smin(body_sdf(P), head_sdf(P), 0.035)


def main():
    ap = argparse.ArgumentParser(); ap.add_argument("--voxel", type=float, default=0.002); ap.add_argument("--out", default="kerem_govde.obj")
    a = ap.parse_args()
    v = a.voxel
    lo = np.array([-0.62, -0.30, -0.01]); hi = np.array([0.62, 0.20, 1.875])
    n = np.ceil((hi - lo) / v).astype(int) + 1
    print("ızgara", n, "nokta", int(np.prod(n)))
    xs = (lo[0] + np.arange(n[0]) * v).astype(F); ys = (lo[1] + np.arange(n[1]) * v).astype(F); zs = (lo[2] + np.arange(n[2]) * v).astype(F)
    vol = np.empty((n[0], n[1], n[2]), F)
    t = time.time(); step = 24
    for k0 in range(0, n[2], step):
        k1 = min(n[2], k0 + step)
        X, Y, Z = np.meshgrid(xs, ys, zs[k0:k1], indexing="ij")
        P = np.stack([X, Y, Z], axis=-1)
        # kafa yalnız üst bölgede hesaplanır (hız)
        if zs[k1 - 1] < 1.56: vol[:, :, k0:k1] = body_sdf(P)
        elif zs[k0] > 1.95: vol[:, :, k0:k1] = 1.0
        else: vol[:, :, k0:k1] = sdf(P)
        if k0 % (step * 10) == 0: print("  z", round(float(zs[k0]), 2), round(time.time() - t, 1), "sn")
    verts, faces, normals, _ = measure.marching_cubes(vol, 0.0, spacing=(v, v, v))
    verts += lo
    print("köşe", len(verts), "üçgen", len(faces), round(time.time() - t, 1), "sn")
    with open(a.out, "w") as f:
        for p in verts: f.write("v %.5f %.5f %.5f\n" % tuple(p))
        for t_ in faces: f.write("f %d %d %d\n" % (t_[0] + 1, t_[2] + 1, t_[1] + 1))
    print("yazıldı", a.out)


if __name__ == "__main__":
    main()
