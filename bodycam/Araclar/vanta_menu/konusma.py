"""Taranmış kafalara çene ('CeneAc') şekil anahtarı + konuşma animasyonu.
Ağız yeri geometriden: yüzün en ön noktası (burun ucu) ve öndeki bandın en altı (çene ucu) → ağız hattı aralarında.
Çene, kulak önündeki eksen etrafında döner (alt dudak + çene ucu + çene altı; yanak/kulağa doğru yumuşak sönüm).
Konuşma: replik zamanlarına hece temposunda (≈5 Hz) açılıp kapanan, kelime aralarında kapanan çene eğrisi."""
import bpy, math, random
from mathutils import Vector, Matrix

def _yum(a, b, x):
    t = min(1.0, max(0.0, (x - a) / (b - a))); return t * t * (3 - 2 * t)

def cene_ekle(ARM, on_derece, aci=22.0):
    """ARM'a bağlı KAFA_ meshlerine CeneAc ekler; eklenen meshleri döndürür."""
    kafa = [o for o in bpy.data.objects if o.parent is ARM and o.type == "MESH" and o.name.startswith("KAFA_") and "Bogazlik" not in o.name]
    if not kafa: return []
    ana = max(kafa, key=lambda o: len(o.data.vertices))
    # yüz yönü pozda bilinir (on_derece); burun ve çene köşeleri pozdan seçilir, dinlenme pozundaki karşılıklarıyla ağız ekseni kurulur
    fy_p = Vector((math.cos(math.radians(on_derece)), math.sin(math.radians(on_derece)), 0))
    dg = bpy.context.evaluated_depsgraph_get(); e = ana.evaluated_get(dg); me = e.to_mesh(); Pp = [e.matrix_world @ v.co for v in me.vertices]; e.to_mesh_clear()
    P = [ana.matrix_world @ v.co for v in ana.data.vertices]
    if len(Pp) != len(P): Pp = P
    fmax_p = max(p.dot(fy_p) for p in Pp); ib = max(range(len(Pp)), key=lambda i: Pp[i].dot(fy_p))
    onb = [i for i in range(len(Pp)) if Pp[i].dot(fy_p) > fmax_p - 0.035 and Pp[i].z < Pp[ib].z]
    ic = min(onb, key=lambda i: Pp[i].z) if onb else ib
    merk = sum(P, Vector()) / len(P); burun, cene = P[ib], P[ic]
    fy = Vector((burun.x - merk.x, burun.y - merk.y, 0)).normalized(); upv = Vector((0, 0, 1)); yan = upv.cross(fy).normalized()
    fmax = burun.dot(fy)
    mz = burun.z - 0.5 * (burun.z - cene.z); mlat = burun.dot(yan); mfront = fmax - 0.014
    piv = fy * (mfront - 0.09) + yan * mlat; piv.z = mz + 0.018
    eklenen = []
    for o in kafa:
        if not o.data.shape_keys: o.shape_key_add(name="Temel")
        if "CeneAc" in o.data.shape_keys.key_blocks: continue
        k = o.shape_key_add(name="CeneAc"); M = o.matrix_world; Mi = M.inverted(); n = 0
        for i, v in enumerate(o.data.vertices):
            p = M @ v.co
            w = _yum(mz + 0.002, mz - 0.010, p.z) * (1 - _yum(0.045, 0.085, abs(p.dot(yan) - mlat))) * (1 - _yum(0.075, 0.115, mfront - p.dot(fy)))
            if w > 0:
                k.data[i].co = Mi @ (piv + (Matrix.Rotation(math.radians(aci * w), 4, yan) @ (p - piv))); n += 1
        eklenen.append(o)
    print("@@CENE", ARM.name, "ağız_z", round(mz, 3), "burun-çene", round(burun.z - cene.z, 3), "ön", tuple(round(c, 2) for c in fy), [o.name for o in eklenen])
    return eklenen

def konus(objs, satirlar, fps=24, kare0=1, tohum=3):
    """satirlar: [(bas_sn, son_sn), ...] → CeneAc eğrisi (her 2 karede anahtar)."""
    rng = random.Random(tohum)
    kb_list = [o.data.shape_keys.key_blocks["CeneAc"] for o in objs]
    def anahtar(f, v):
        for kb in kb_list: kb.value = v; kb.keyframe_insert("value", frame=f)
    anahtar(kare0, 0.0)
    for (a, b) in satirlar:
        f0, f1 = kare0 + int(a * fps), kare0 + int(b * fps)
        anahtar(max(kare0, f0 - 2), 0.0)
        t = f0; hece = 0
        while t < f1 - 2:
            uz = rng.choice((4, 5, 5, 6))                    # hece süresi (kare)
            ac = 0.0 if rng.random() < 0.12 else rng.uniform(0.25, 0.6)   # ara sıra kelime arası kapanma
            anahtar(t + uz // 2, ac); anahtar(t + uz, ac * 0.25)
            t += uz; hece += 1
        anahtar(f1, 0.0)
    for o in objs:
        ad = o.data.shape_keys.animation_data
        if ad and ad.action:
            for fc in _fcurves(ad.action):
                for kp in fc.keyframe_points: kp.interpolation = "BEZIER"; kp.handle_left_type = kp.handle_right_type = "AUTO_CLAMPED"

def _fcurves(act):
    if hasattr(act, "fcurves") and act.fcurves: return list(act.fcurves)
    out = []
    for ly in getattr(act, "layers", []):
        for st in ly.strips:
            for cb in st.channelbags: out += list(cb.fcurves)
    return out

# brifing 1-1: konuşanlar ve yüz yönleri (sinematik_brifing.py KADRO yönleri: 90 → +X, -90 → -X)
BRIFING = {"LEO": ("ARM_leo", 180), "SELİN": ("ARM_selin", 0), "MARCUS": ("ARM_marcus", 0), "KENAN": ("ARM_kenan", 180)}

def konus_zarf(objs, satirlar, fps=24, kare0=1):
    """satirlar: [(bas_sn, zarf24), ...] → gerçek ses genliğinden çene (yumuşatılmış)."""
    kbs = [o.data.shape_keys.key_blocks["CeneAc"] for o in objs]
    def anahtar(f, v):
        for kb in kbs: kb.value = v; kb.keyframe_insert("value", frame=f)
    anahtar(kare0, 0.0)
    for bas, z in satirlar:
        z = [(z[max(0, j - 1)] + 2 * z[j] + z[min(len(z) - 1, j + 1)]) / 4 for j in range(len(z))]
        f0 = kare0 + int(bas * fps); anahtar(max(kare0, f0 - 2), 0.0)
        for j, v in enumerate(z): anahtar(f0 + j, min(0.6, (v ** 0.7) * 0.55) if v > 0.06 else 0.0)
        anahtar(f0 + len(z) + 2, 0.0)

def brifing_agizlar(altyazi_json, zarf_json=None):
    import json, os
    V = json.load(open(altyazi_json)); satir = {}; zarf = {}
    Z = json.load(open(zarf_json)) if zarf_json and os.path.exists(zarf_json) else None
    for i, (a, b, kim, _) in enumerate(V["altyazi"]):
        satir.setdefault(kim, []).append((a, b))
        if Z and i < len(Z): zarf.setdefault(kim, []).append((a, Z[i]["zarf24"]))
    for kim, (arm, yon) in BRIFING.items():
        ARM = bpy.data.objects.get(arm)
        if not ARM or kim not in satir: continue
        objs = cene_ekle(ARM, yon)
        if objs and kim in zarf: konus_zarf(objs, zarf[kim])
        elif objs: konus(objs, satir[kim], tohum=hash(kim) % 97)
