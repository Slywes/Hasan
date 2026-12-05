# Rocketbox (Bip01) animasyonunu kadro karakterinin iskeletine aktarır (retarget) ve eylem (action) olarak kaydeder.
#  · kemikler ortak adlara çevrilir: Bip01 / mixamorig (SWAT, ECHO timi) / Character3_ (Ozan)
#  · her karede kaynak kemiğin dünya dönüşü, dinlenme pozuna göre fark olarak hedefe uygulanır (iskelet eksenlerinden bağımsız)
#  · kalça yer değişimi kalça yüksekliği oranında ölçeklenir (oturma/yürüme)
#  · kaynak 30 fps → hedef 24 fps (zaman ölçeklenir)
#  · kaynak dinlenme pozu = Rocketbox avatar T-pozu (RB_REF ile değiştirilebilir)
# blender -b --factory-startup -P animasyon.py -- <karakter.blend> <anim.fbx> <cikti.blend> <kaynak_bas_kare> <hedef_kare_sayisi> [eylem_adi]
import bpy, re, sys, os
from mathutils import Matrix, Vector
A = sys.argv[sys.argv.index("--") + 1:]
KAR, FBX, CIK, BAS, N = A[0], A[1], A[2], float(A[3]), int(A[4]); AD = A[5] if len(A) > 5 else os.path.basename(FBX)[:-4]
bpy.ops.wm.open_mainfile(filepath=KAR); sc = bpy.context.scene
hedef = next(o for o in sc.objects if o.type == "ARMATURE" and not o.name.startswith("Bip01_kaynak"))
for o in list(sc.objects):
    if o.type != "ARMATURE": bpy.data.objects.remove(o)
once = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=FBX)
yeni = [o for o in bpy.data.objects if o not in once]; kaynak = next(o for o in yeni if o.type == "ARMATURE")
for o in yeni:
    if o is not kaynak: bpy.data.objects.remove(o)
UST = os.environ.get("UST_FBX"); UST_BAS = float(os.environ.get("UST_BAS", "1"))   # üst gövde katmanı (otururken konuşma jestleri)
ust_kaynak = None
if UST:
    once = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=UST)
    yeni = [o for o in bpy.data.objects if o not in once]; ust_kaynak = next(o for o in yeni if o.type == "ARMATURE")
    for o in yeni:
        if o is not ust_kaynak: bpy.data.objects.remove(o)
    ust_kaynak.name = "UstKaynak"
UST_KEMIK = {"spine1", "spine2", "neck", "head"} | {f"{t}_{p}" for t in "lr" for p in ("clav", "upper", "fore", "hand")} | {f"{t}_{f}{i}" for t in "lr" for f in ("thumb", "index", "middle", "ring", "pinky") for i in (1, 2, 3)}

PARCA = {"Pelvis": "hips", "Spine": "spine", "Spine1": "spine1", "Spine2": "spine2", "Neck": "neck", "Head": "head"}
YAN = {"Clavicle": "clav", "UpperArm": "upper", "Forearm": "fore", "Hand": "hand", "Thigh": "thigh", "Calf": "calf", "Foot": "foot", "Toe0": "toe"}
MIX = {"Hips": "hips", "Spine": "spine", "Spine1": "spine1", "Spine2": "spine2", "Neck": "neck", "Head": "head",
       "Shoulder": "clav", "Arm": "upper", "ForeArm": "fore", "Hand": "hand", "UpLeg": "thigh", "Leg": "calf", "Foot": "foot", "ToeBase": "toe"}
PARMAK = ["thumb", "index", "middle", "ring", "pinky"]
def kanonik(ad):
    m = re.fullmatch(r"Bip01 (\w+)", ad)
    if m and m.group(1) in PARCA: return PARCA[m.group(1)]
    m = re.fullmatch(r"Bip01 ([LR]) (\w+)", ad)
    if m:
        t = m.group(1).lower(); p = m.group(2)
        if p in YAN: return f"{t}_{YAN[p]}"
        f = re.fullmatch(r"Finger(\d)(\d?)", p)
        if f: return f"{t}_{PARMAK[int(f.group(1))]}{int(f.group(2) or 0) + 1}"
        return None
    m = re.fullmatch(r"mixamorig:(\w+)", ad) or re.fullmatch(r"Character3_([A-Za-z]+\d?)_\d+", ad)
    if m:
        p = m.group(1); t = None
        for on, k in (("Left", "l"), ("Right", "r")):
            if p.startswith(on): t, p = k, p[len(on):]
        if p.startswith("Hand") and p != "Hand":
            f = re.fullmatch(r"Hand(Thumb|Index|Middle|Ring|Pinky)(\d)", p)
            return f"{t}_{f.group(1).lower()}{f.group(2)}" if (f and t and int(f.group(2)) <= 3) else None
        if p in MIX: return (f"{t}_{MIX[p]}" if t else MIX[p]) if (t is not None) == (MIX[p] not in PARCA.values()) else None
    return None
ks = {kanonik(b.name): b.name for b in kaynak.data.bones if kanonik(b.name)}
hs = {}
for b in hedef.data.bones:
    k = kanonik(b.name)
    if k and k not in hs: hs[k] = b.name
esle = [(k, ks[k], hs[k]) for k in hs if k in ks]
print("@@ESLE", len(esle), "eksik:", sorted(set(hs) - set(ks))[:10])
sira = {b.name: len(b.parent_recursive) for b in hedef.data.bones}
esle.sort(key=lambda e: sira[e[2]])
mwS = kaynak.matrix_world.copy(); mwT = hedef.matrix_world.copy(); qT = mwT.to_quaternion()
# kaynak dinlenme pozu: animasyon FBX'inin "rest"i animasyonun ilk karesidir → aynı iskeletli Rocketbox avatarının T-pozu kullanılır
REF = os.environ.get("RB_REF") or ("Business_Female_02" if os.path.basename(FBX).startswith("f_") else "Business_Male_02")
once2 = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f"/home/user/Hasan/bodycam/Assets/Fab/Rocketbox/{REF}/{REF}_facial.fbx")
yeni2 = [o for o in bpy.data.objects if o not in once2]; ref = next(o for o in yeni2 if o.type == "ARMATURE")
dinS = {sb: ref.matrix_world @ ref.data.bones[sb].matrix_local for (_, sb, _) in esle}
for o in yeni2: bpy.data.objects.remove(o)
dinT = {tb: mwT @ hedef.data.bones[tb].matrix_local for (_, _, tb) in esle}
kalca = next((e for e in esle if e[0] == "hips"), None)
oran = (dinT[kalca[2]].translation.z / max(dinS[kalca[1]].translation.z, 1e-4)) if kalca else 1.0
for pb in hedef.pose.bones: pb.rotation_mode = "QUATERNION"
eylem = bpy.data.actions.new(AD); hedef.animation_data_create(); hedef.animation_data.action = eylem
def _aralik(o):
    ad = o.animation_data.action if o and o.animation_data else None
    return (ad.frame_range[0], ad.frame_range[1]) if ad else (1, 1e9)
def _kare(bas, i, ar):   # kaynak bitince ileri-geri döner (donma/sıçrama yok)
    a, b = ar; t = bas + i * 30 / 24; L = max(1.0, b - a)
    if t <= b: return int(t)
    u = (t - a) % (2 * L); return int(a + (u if u <= L else 2 * L - u))
AR_K = _aralik(kaynak); AR_U = _aralik(ust_kaynak) if ust_kaynak else None
for i in range(N):
    kare = i + 1
    # iki kaynağın pozu: ana (bacak/kalça) ve üst gövde katmanı; kare her biri için ayrı ayarlanır, dünya matrisleri saklanır
    sc.frame_set(_kare(BAS, i, AR_K)); ana_P = {sb: mwS @ kaynak.pose.bones[sb].matrix for (_, sb, _) in esle}
    ust_P = {}
    if ust_kaynak:
        sc.frame_set(_kare(UST_BAS, i, AR_U)); mwU = ust_kaynak.matrix_world
        ust_P = {sb: mwU @ ust_kaynak.pose.bones[sb].matrix for (k, sb, _) in esle if k in UST_KEMIK}
    for (k, sb, tb) in esle:
        Ps = ust_P.get(sb, ana_P[sb])
        q = (Ps.to_quaternion() @ dinS[sb].to_quaternion().inverted()) @ dinT[tb].to_quaternion()
        pb = hedef.pose.bones[tb]; cur = pb.matrix.copy()
        loc = cur.translation
        if k == "hips":
            w = dinT[tb].translation + (Ps.translation - dinS[sb].translation) * oran
            loc = mwT.inverted() @ w
        pb.matrix = Matrix.LocRotScale(loc, qT.inverted() @ q, cur.to_scale()); bpy.context.view_layer.update()
    for (k, sb, tb) in esle:
        pb = hedef.pose.bones[tb]; pb.keyframe_insert("rotation_quaternion", frame=kare)
        if k == "hips": pb.keyframe_insert("location", frame=kare)
eylem.use_fake_user = True
bpy.data.libraries.write(CIK, {eylem}, fake_user=True); print("@@KAYIT", CIK, AD, N, "kare, kalça oranı", round(oran, 3))
