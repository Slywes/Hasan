"""Görüş modeli: eldivenli eller + ceket kolları (MPFB anatomisi, parmaklar kavrama pozunda) ve tabanca (sıfırdan modelleme).
Çıktı: Assets/Bodycam/Modeller/Eller.fbx, Tabanca.fbx (Sürgü, Gövde, Şarjör ayrı nesneler — Unity'de tepme ve şarjör değiştirme için).
Eksenler (Unity'de): +Z namlu yönü (ileri), +Y yukarı, +X sağ. Orijin: tabanca kabzasının ortası.
blender -b -P eller_tabanca.py -- --cikti Assets/Bodycam/Modeller [--onizleme Logs/eller.png]"""
import bpy, bmesh, sys, os, math, argparse
import numpy as np
from mathutils import Vector, Matrix, Quaternion

a = argparse.ArgumentParser(); a.add_argument("--cikti"); a.add_argument("--onizleme", default=None)
args = a.parse_args(sys.argv[sys.argv.index("--") + 1:])
bpy.ops.wm.read_factory_settings(use_empty=True)
from bl_ext.user_default.mpfb.services.humanservice import HumanService

# ======================= TABANCA (Blender: +X namlu, +Z yukarı, +Y sol) =======================
MATS = {}
def mat(ad, renk):
    if ad not in MATS:
        m = bpy.data.materials.new(ad); b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*renk, 1); MATS[ad] = m
    return MATS[ad]

def kutu(bm, boyut, konum, pah=0.0, don=None):
    g = bmesh.ops.create_cube(bm, size=1.0)["verts"]
    bmesh.ops.scale(bm, vec=boyut, verts=g)
    if don is not None: bmesh.ops.rotate(bm, verts=g, cent=(0, 0, 0), matrix=don)
    bmesh.ops.translate(bm, vec=konum, verts=g)
    if pah > 0:
        ed = list({e for v in g for e in v.link_edges})
        bmesh.ops.bevel(bm, geom=ed, offset=pah, segments=2, affect="EDGES", profile=0.5)
    return g

def silindir(bm, r, boy, konum, eksen="X", seg=24):
    g = bmesh.ops.create_cone(bm, cap_ends=True, segments=seg, radius1=r, radius2=r, depth=boy)["verts"]
    R = {"X": Matrix.Rotation(math.pi / 2, 3, "Y"), "Y": Matrix.Rotation(math.pi / 2, 3, "X"), "Z": Matrix.Identity(3)}[eksen]
    bmesh.ops.rotate(bm, verts=g, cent=(0, 0, 0), matrix=R); bmesh.ops.translate(bm, vec=konum, verts=g)
    return g

def nesne(ad, bm, m):
    me = bpy.data.meshes.new(ad); bm.to_mesh(me); bm.free()
    me.materials.append(m)
    uv = me.uv_layers.new(name="UVMap")
    for p in me.polygons:
        n = p.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            uv.data[li].uv = (co.y, co.z) if ax == 0 else ((co.x, co.z) if ax == 1 else (co.x, co.y))
    o = bpy.data.objects.new(ad, me); bpy.context.scene.collection.objects.link(o)
    for p in me.polygons: p.use_smooth = True
    me.set_sharp_from_angle(angle=math.radians(35)) if hasattr(me, "set_sharp_from_angle") else None
    return o

metal = mat("M_SilahMetal", (0.04, 0.04, 0.045)); poli = mat("M_SilahPolimer", (0.03, 0.03, 0.03))
GA = math.radians(18)                                                   # kabza eğimi
# sürgü
bm = bmesh.new()
kutu(bm, (0.186, 0.026, 0.031), (0.030, 0, 0.060), 0.003)
for i in range(7):                                                      # arka tırtıklar
    kutu(bm, (0.0018, 0.0275, 0.024), (-0.050 + i * 0.0045, 0, 0.058), 0.0)
kutu(bm, (0.035, 0.010, 0.010), (0.045, -0.009, 0.072), 0.0)            # kovan çıkış penceresi (koyu çıkıntı)
kutu(bm, (0.006, 0.004, 0.006), (0.118, 0, 0.0785), 0.001)              # arpacık
kutu(bm, (0.010, 0.020, 0.007), (-0.058, 0, 0.079), 0.001)              # gez
kutu(bm, (0.003, 0.006, 0.004), (-0.058, 0, 0.0835), 0.0)               # gez yuvası
silindir(bm, 0.0068, 0.012, (0.121, 0, 0.060), "X")                     # namlu ucu
surgu = nesne("Surgu", bm, metal)
# gövde (çerçeve, toz kapağı, tetik korkuluğu, kabza)
bm = bmesh.new()
kutu(bm, (0.165, 0.024, 0.020), (0.030, 0, 0.036), 0.003)               # çerçeve rayı
kutu(bm, (0.055, 0.022, 0.016), (0.087, 0, 0.030), 0.003)               # toz kapağı
for x0, x1, z0, z1 in ((0.010, 0.065, 0.000, 0.006), (0.060, 0.066, 0.000, 0.027)):   # tetik korkuluğu alt kol + ön kol
    kutu(bm, (x1 - x0, 0.012, z1 - z0), ((x0 + x1) / 2, 0, (z0 + z1) / 2), 0.002)
R = Matrix.Rotation(GA, 3, "Y")
kutu(bm, (0.050, 0.030, 0.110), (-0.035, 0, -0.025), 0.006, don=R)      # kabza
for k in range(5):                                                       # kabza parmak oyukları (ön yüzde hafif çıkıntı)
    kutu(bm, (0.006, 0.028, 0.010), (-0.008 - k * 0.0035, 0, 0.012 - k * 0.019), 0.003, don=R)
kutu(bm, (0.010, 0.026, 0.020), (-0.062, 0, 0.034), 0.004)              # kuyruk (beavertail)
kutu(bm, (0.008, 0.004, 0.008), (0.010, -0.014, 0.030), 0.001)          # şarjör düğmesi
kutu(bm, (0.020, 0.003, 0.004), (0.020, -0.0135, 0.046), 0.001)         # sürgü kilidi
govde = nesne("Govde", bm, poli)
# tetik (ayrı: atışta geri çekilir; pivotu üst ucunda)
bm = bmesh.new()
kutu(bm, (0.005, 0.0065, 0.021), (0.030, 0, 0.0165), 0.0012, don=Matrix.Rotation(-0.25, 3, "Y"))
kutu(bm, (0.0025, 0.0028, 0.010), (0.0315, 0, 0.018), 0.0005, don=Matrix.Rotation(-0.25, 3, "Y"))   # tetik emniyeti
tetik = nesne("Tetik", bm, poli)
# şarjör (kabzanın içinde, tabanı dışarıda)
bm = bmesh.new()
kutu(bm, (0.032, 0.022, 0.110), (-0.032, 0, -0.030), 0.002, don=R)
kutu(bm, (0.040, 0.030, 0.010), (-0.050, 0, -0.082), 0.003, don=R)      # taban plakası
# şarjör ağzındaki mermi (pirinç kovan + bakır uç)
pirinc = mat("M_Pirinc", (0.75, 0.55, 0.25))
sarjor = nesne("Sarjor", bm, metal)
bm = bmesh.new()
silindir(bm, 0.0049, 0.019, (0.0, 0, 0.0), "X", 16)
g = bmesh.ops.create_cone(bm, cap_ends=True, segments=16, radius1=0.0045, radius2=0.0018, depth=0.010)["verts"]
bmesh.ops.rotate(bm, verts=g, cent=(0, 0, 0), matrix=Matrix.Rotation(math.pi / 2, 3, "Y")); bmesh.ops.translate(bm, vec=(0.0145, 0, 0), verts=g)
mermi = nesne("Mermi", bm, pirinc)
mermi.location = (-0.030, 0, 0.032); mermi.rotation_euler = (0, -0.06, 0)
mermi.parent = sarjor
# boş kovan (ayrı FBX: atışta fırlatılır)
bm = bmesh.new(); silindir(bm, 0.0049, 0.019, (0, 0, 0), "X", 16); silindir(bm, 0.0051, 0.0012, (-0.009, 0, 0), "X", 16)
kovan = nesne("Kovan", bm, pirinc)
kovan.location = (0.3, 0.3, 0)
tabanca = [surgu, govde, tetik, sarjor, mermi]
GRIP_C = Vector((-0.033, 0, -0.012))                                    # kabza ortası (el kavrama merkezi)
GRIP_AX = Vector((math.sin(GA), 0, -math.cos(GA)))                      # kabza ekseni (yukarıdan aşağı, geriye eğik)

# ======================= ELLER (MPFB) =======================
macro = {"gender": 1.0, "age": 0.55, "muscle": 0.75, "weight": 0.55, "proportions": 0.8, "height": 0.7, "cupsize": 0.5, "firmness": 0.5,
         "race": {"caucasian": 0.8, "asian": 0.1, "african": 0.1}}
body = HumanService.create_human(macro_detail_dict=macro, scale=0.1)
rig = HumanService.add_builtin_rig(body, "default")
pb = rig.pose.bones
bpy.context.view_layer.update()

def W(b): return rig.matrix_world @ rig.data.bones[b].head_local
def Wt(b): return rig.matrix_world @ rig.data.bones[b].tail_local
def Wp(b): return rig.matrix_world @ pb[b].head            # pozlu (bükülmüş) konum

def kivir(side, acilar_parmak, aci_bas):
    s = side
    # avuç normali: işaret–serçe taban çizgisi × orta parmak yönü; başparmak ucunun bulunduğu tarafa çevrilir
    idx, pnk, mid = W("finger2-1." + s), W("finger5-1." + s), W("finger3-1." + s)
    ileri = (Wt("finger3-1." + s) - mid).normalized()
    n = (pnk - idx).cross(ileri).normalized()
    tb = Wt("finger1-3." + s)
    if (tb - mid).dot(n) < 0: n = -n
    for f in range(2, 6):
        for j, ang in zip((1, 2, 3), acilar_parmak):
            bn = f"finger{f}-{j}.{s}"
            b = rig.data.bones[bn]; d = (b.tail_local - b.head_local).normalized()
            eks_w = d.cross(n).normalized()                              # d'yi n'ye doğru döndüren eksen
            eks_l = b.matrix_local.to_3x3().inverted() @ eks_w
            pb[bn].rotation_mode = "QUATERNION"; pb[bn].rotation_quaternion = Quaternion(eks_l, math.radians(ang * (1 - 0.06 * (f - 2))))
    for j, ang in zip((1, 2, 3), aci_bas):                               # başparmak: avuç ortasına doğru
        bn = f"finger1-{j}.{s}"
        b = rig.data.bones[bn]; d = (b.tail_local - b.head_local).normalized()
        hedef = ((idx + pnk) / 2 + n * 0.02 - W(bn)).normalized()
        eks_w = d.cross(hedef).normalized() if d.cross(hedef).length > 1e-4 else Vector((0, 0, 1))
        eks_l = b.matrix_local.to_3x3().inverted() @ eks_w
        pb[bn].rotation_mode = "QUATERNION"; pb[bn].rotation_quaternion = Quaternion(eks_l, math.radians(ang))
    return n

nR = kivir("R", (68, 80, 50), (15, 20, 10))      # sağ el: kabzayı tam kavrar
nL = kivir("L", (60, 72, 45), (10, 12, 8))       # sol el: sağın üstüne sarar
bpy.context.view_layer.update()

def kavrama(side):
    """Kavrama merkezi (bükülmüş orta boğumların ortalaması), kabza ekseni (işaret→serçe), ileri (bilekten parmaklara)."""
    pts = [Wp(f"finger{f}-2.{side}") for f in range(2, 6)]
    c = sum(pts, Vector()) / 4
    ax = (Wp(f"finger5-1.{side}") - Wp(f"finger2-1.{side}")).normalized()
    ileri = (Wp(f"finger3-1.{side}") - Wp(f"wrist.{side}")); ileri = (ileri - ileri.dot(ax) * ax).normalized()
    return c, ax, ileri
KAV = {s_: kavrama(s_) for s_ in ("R", "L")}
BILEK = {s_: (Wp("wrist." + s_), (Wt("wrist." + s_) - W("wrist." + s_)).normalized()) for s_ in ("R", "L")}

# pozu ağa uygula, yalnız önkol + el kalsın, sol ve sağ ayrı nesne
dg = bpy.context.evaluated_depsgraph_get()
ev = body.evaluated_get(dg); me_ev = bpy.data.meshes.new_from_object(ev, preserve_all_data_layers=True, depsgraph=dg)
def bolge(side):
    me = me_ev.copy(); o = bpy.data.objects.new("El_" + side, me); bpy.context.scene.collection.objects.link(o)
    o.matrix_world = body.matrix_world.copy()
    names = [g.name for g in body.vertex_groups]
    keep = {i for i, nme in enumerate(names) if nme in (f"lowerarm01.{side}", f"lowerarm02.{side}", f"wrist.{side}") or
            (nme.startswith("finger") or nme.startswith("metacarpal")) and nme.endswith("." + side)}
    bm = bmesh.new(); bm.from_mesh(me); dl = bm.verts.layers.deform.active
    bm.verts.ensure_lookup_table()
    sil = [v for v in bm.verts if sum(w for gi, w in v[dl].items() if gi in keep) < 0.5]
    bmesh.ops.delete(bm, geom=sil, context="VERTS"); bm.to_mesh(me); bm.free()
    return o
elR, elL = bolge("R"), bolge("L")
helper_mask_ok = True

# eldiven (el) ve kol (önkol) malzemesi: bileğe göre ayır; kolu 5 mm şişir (ceket kolu)
eld = mat("M_Eldiven", (0.02, 0.02, 0.022)); kol = mat("M_CeketKolu", (0.05, 0.055, 0.06))
def giydir(o, side):
    me = o.data; me.materials.clear(); me.materials.append(eld); me.materials.append(kol)
    wr = o.matrix_world.inverted() @ BILEK[side][0]; el_yon = (o.matrix_world.inverted().to_3x3() @ BILEK[side][1]).normalized()
    for p in me.polygons:
        c = p.center; t = (c - wr).dot(el_yon)
        p.material_index = 0 if t > -0.025 else 1
    bm = bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bm.normal_update()
    for v in bm.verts:
        t = (v.co - wr).dot(el_yon)
        if t < -0.03: v.co += v.normal * 0.006                           # kol kumaşı kalınlığı
        elif t > -0.01: v.co += v.normal * 0.0012                        # eldiven kalınlığı
    bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
giydir(elR, "R"); giydir(elL, "L")
bpy.data.objects.remove(body); bpy.data.objects.remove(rig)

# ======================= HİZALAMA: tabancayı sağ elin kavrama merkezine, sol eli sağın üstüne =======================
cR, axR, fwR = KAV['R']
cR = cR + nR * 0.012
# hedef çerçeve: kabza ekseni GRIP_AX, namlu yönü +X (Blender tabanca), avuç normali tabancanın sağdan soluna (+Y)
def cerceve(ax, fw):
    z = ax.normalized(); x = (fw - fw.dot(z) * z).normalized(); y = z.cross(x)
    return Matrix((x, y, z)).transposed()
hedef_ax = GRIP_AX.normalized(); hedef_fw = Vector((1, 0, 0)) - Vector((1, 0, 0)).dot(hedef_ax) * hedef_ax
Fh = cerceve(axR, fwR)
# kollar V şeklinde birleşsin: sağ elin ileri yönü sola (+Y), sol elinki sağa (-Y) 22° döner (kabza ekseni etrafında)
FgR = cerceve(hedef_ax, Matrix.Rotation(math.radians(-22), 3, hedef_ax) @ hedef_fw)
FgL = cerceve(hedef_ax, Matrix.Rotation(math.radians(-6), 3, hedef_ax) @ hedef_fw)
Fg = FgR
Rot = (Fg @ Fh.inverted()).to_4x4()
T = Matrix.Translation(GRIP_C) @ Rot @ Matrix.Translation(-cR)
elR.matrix_world = T @ elR.matrix_world
# sol el: aynı kabza eksenine hizala, sağ parmakların önüne (–Y tarafı? avuç sağ elin parmaklarına bakar) ve biraz aşağı
cL, axL, fwL = KAV["L"]
FhL = cerceve(axL, fwL)
RotL = (FgL @ FhL.inverted()).to_4x4()
sol_konum = GRIP_C + Vector((0.004, 0.032, -0.010))
TL = Matrix.Translation(sol_konum) @ RotL @ Matrix.Translation(-(cL + nL * 0.012))
elL.matrix_world = TL @ elL.matrix_world
for o in (elR, elL):
    bpy.context.view_layer.update()
    me = o.data; me.transform(o.matrix_world); o.matrix_world = Matrix.Identity(4)

# ======================= DIŞA AKTAR =======================
os.makedirs(args.cikti, exist_ok=True)
def disa(objs, ad):
    for x in bpy.context.scene.objects: x.select_set(False)
    for o in objs: o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(args.cikti, ad + ".fbx"), use_selection=True, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-X", axis_up="Z", bake_space_transform=True,
                             mesh_smooth_type="FACE", add_leaf_bones=False)
    print("FBX", ad, [o.name for o in objs])
disa(tabanca, "Tabanca"); disa([elR, elL], "Eller"); disa([kovan], "Kovan")

if args.onizleme:
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 32; sc.cycles.use_denoising = True
    sc.render.resolution_x = 1200; sc.render.resolution_y = 800
    w = bpy.data.worlds.new("W"); sc.world = w; w.node_tree.nodes["Background"].inputs[1].default_value = 0.6
    for nm, loc, e in (("A", (-0.6, -0.8, 0.9), 40), ("B", (0.5, 0.6, 0.6), 15)):
        L = bpy.data.lights.new(nm, "AREA"); L.energy = e; L.size = 0.6; lo = bpy.data.objects.new(nm, L); sc.collection.objects.link(lo)
        lo.location = loc; lo.rotation_euler = (Vector((0, 0, 0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam; cam.data.lens = 50
    for i, (ad, loc) in enumerate((("yan", (0.05, -0.75, 0.05)), ("arka", (-0.55, -0.25, 0.25)), ("ust", (0.0, -0.15, 0.7)))):
        cam.location = loc; cam.rotation_euler = (Vector((-0.02, 0.0, 0.0)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = args.onizleme.replace(".png", f"_{ad}.png"); bpy.ops.render.render(write_still=True)
    print("ONIZLEME tamam")
