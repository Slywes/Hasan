"""Atölye eşyaları (Blender 5.3, sıfırdan kodla): her eşya ayrı FBX → Assets/Bodycam/Modeller/<ad>.fbx
Ölçüler gerçek (metre). UV: kutu izdüşümü, 1 UV birimi = 1 metre (Unity'de malzeme döşemesi metreye göre ayarlanır).
Malzeme adları Unity tarafında CC0 dokulara eşlenir (M_Ahsap, M_Metal, M_MetalBoyali, M_Makine, M_Kumas*, M_Kapi, M_Karton, M_Cam, M_Floresan, M_Plastik).
blender -b -P esyalar.py -- --cikti <klasor> [--onizleme onizleme.png]"""
import bpy, bmesh, sys, os, math, argparse
from mathutils import Vector, Matrix

a = argparse.ArgumentParser(); a.add_argument("--cikti"); a.add_argument("--onizleme", default=None)
args = a.parse_args(sys.argv[sys.argv.index("--") + 1:])
bpy.ops.wm.read_factory_settings(use_empty=True)
RENK = {"M_Ahsap": (0.45, 0.32, 0.2), "M_AhsapKoyu": (0.25, 0.15, 0.09), "M_Metal": (0.6, 0.6, 0.62), "M_MetalBoyali": (0.25, 0.32, 0.27),
        "M_Makine": (0.75, 0.72, 0.62), "M_KumasKot": (0.15, 0.22, 0.4), "M_KumasDesen": (0.6, 0.25, 0.2), "M_KumasGri": (0.5, 0.5, 0.5),
        "M_Kapi": (0.55, 0.6, 0.55), "M_Karton": (0.55, 0.42, 0.28), "M_Cam": (0.8, 0.85, 0.85), "M_Floresan": (1, 1, 1), "M_Plastik": (0.05, 0.05, 0.05)}
MATS = {}
def mat(ad):
    if ad not in MATS:
        m = bpy.data.materials.new(ad); b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        b.inputs["Base Color"].default_value = (*RENK.get(ad, (0.5, 0.5, 0.5)), 1)
        if ad == "M_Floresan": b.inputs["Emission Color"].default_value = (1, 1, 1, 1); b.inputs["Emission Strength"].default_value = 5
        MATS[ad] = m
    return MATS[ad]


class Parca:
    """Bir eşyanın parçalarını tek bmesh'te toplar; her parça kendi malzeme yuvasıyla."""
    def __init__(self, ad):
        self.ad = ad; self.bm = bmesh.new(); self.slots = []
    def _slot(self, m):
        if m not in self.slots: self.slots.append(m)
        return self.slots.index(m)
    def _ekle(self, geom_bm, m, M):
        idx = self._slot(m)
        geom_bm.transform(M)
        tmp = bpy.data.meshes.new("tmp"); geom_bm.to_mesh(tmp); geom_bm.free()
        for p in tmp.polygons: p.material_index = idx
        self.bm.from_mesh(tmp); bpy.data.meshes.remove(tmp)
    def kutu(self, boyut, konum, m, pah=0.0, don=(0, 0, 0)):
        b = bmesh.new(); bmesh.ops.create_cube(b, size=1.0)
        bmesh.ops.scale(b, vec=boyut, verts=b.verts)
        if pah > 0:
            bmesh.ops.bevel(b, geom=list(b.edges), offset=min(pah, min(boyut) * 0.45), segments=2, affect="EDGES", profile=0.5)
        M = Matrix.Translation(konum) @ Matrix.Rotation(don[2], 4, "Z") @ Matrix.Rotation(don[1], 4, "Y") @ Matrix.Rotation(don[0], 4, "X")
        self._ekle(b, m, M)
    def silindir(self, r, boy, konum, m, eksen="Z", seg=24, r2=None, don=None):
        b = bmesh.new(); bmesh.ops.create_cone(b, cap_ends=True, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=boy)
        R = {"Z": Matrix.Identity(4), "X": Matrix.Rotation(math.pi / 2, 4, "Y"), "Y": Matrix.Rotation(math.pi / 2, 4, "X")}[eksen]
        if don is not None: R = don @ R
        self._ekle(b, m, Matrix.Translation(konum) @ R)
    def boru(self, a_, b_, r, m, seg=12):
        a_, b_ = Vector(a_), Vector(b_); d = b_ - a_
        q = d.to_track_quat("Z", "Y").to_matrix().to_4x4()
        self.silindir(r, d.length, (a_ + b_) / 2, m, "Z", seg, don=q)
    def bitir(self, koleksiyon=None):
        me = bpy.data.meshes.new(self.ad); self.bm.to_mesh(me); self.bm.free()
        for m in self.slots: me.materials.append(mat(m))
        # kutu UV: baskın eksene göre düzlem izdüşümü, 1 birim = 1 m
        uv = me.uv_layers.new(name="UVMap")
        for p in me.polygons:
            n = p.normal; ax = max(range(3), key=lambda i: abs(n[i]))
            for li in p.loop_indices:
                co = me.vertices[me.loops[li].vertex_index].co
                uv.data[li].uv = (co.y, co.z) if ax == 0 else ((co.x, co.z) if ax == 1 else (co.x, co.y))
        for p in me.polygons: p.use_smooth = False
        o = bpy.data.objects.new(self.ad, me); bpy.context.scene.collection.objects.link(o)
        mod = o.modifiers.new("Duz", "WEIGHTED_NORMAL") if hasattr(bpy.types, "WeightedNormalModifier") else None
        return o


ESYA = {}
def esya(f): ESYA[f.__name__] = f; return f

@esya
def DikisMasasi():
    p = Parca("DikisMasasi")
    H = 0.75
    p.kutu((1.20, 0.55, 0.035), (0, 0, H), "M_AhsapKoyu", 0.004)                       # tezgâh üstü
    for x in (-0.55, 0.55):
        for y in (-0.22, 0.22):
            p.kutu((0.035, 0.035, H - 0.02), (x, y, (H - 0.02) / 2), "M_MetalBoyali", 0.003)   # ayaklar
        p.kutu((0.035, 0.44, 0.03), (x, 0, 0.12), "M_MetalBoyali", 0.003)                      # alt kiriş
    p.kutu((1.10, 0.03, 0.03), (0, 0.22, 0.12), "M_MetalBoyali", 0.003)
    p.kutu((0.40, 0.45, 0.10), (-0.32, 0, H - 0.08), "M_AhsapKoyu", 0.004)               # çekmece
    p.kutu((0.08, 0.015, 0.015), (-0.32, -0.23, H - 0.08), "M_Metal", 0.003)             # çekmece kolu
    # makine: taban plakası, sütun, kol, kafa
    p.kutu((0.48, 0.18, 0.05), (0.02, -0.02, H + 0.035), "M_Makine", 0.01)
    p.kutu((0.10, 0.13, 0.26), (0.20, -0.02, H + 0.19), "M_Makine", 0.02)
    p.kutu((0.40, 0.09, 0.10), (0.03, -0.02, H + 0.27), "M_Makine", 0.025)
    p.kutu((0.09, 0.10, 0.18), (-0.17, -0.02, H + 0.20), "M_Makine", 0.02)
    p.silindir(0.004, 0.06, (-0.19, -0.05, H + 0.09), "M_Metal", seg=8)                   # iğne mili
    p.kutu((0.05, 0.05, 0.01), (-0.19, -0.05, H + 0.062), "M_Metal", 0.002)               # baskı ayağı
    p.silindir(0.062, 0.03, (0.27, -0.02, H + 0.22), "M_Metal", "X", 32)                  # volan
    p.silindir(0.02, 0.035, (0.29, -0.02, H + 0.22), "M_Plastik", "X", 16)
    p.kutu((0.06, 0.02, 0.04), (0.05, -0.075, H + 0.30), "M_Plastik", 0.004)              # dikiş uzunluğu düğmesi
    p.boru((0.30, 0.20, H), (0.30, 0.20, H + 0.55), 0.006, "M_Metal")                     # iplik çubuğu
    p.boru((0.22, 0.20, H + 0.55), (0.38, 0.20, H + 0.55), 0.005, "M_Metal")
    for x in (0.25, 0.34):
        p.silindir(0.028, 0.07, (x, 0.20, H + 0.05), "M_KumasGri", seg=16)                # iplik makaraları
    p.kutu((0.22, 0.16, 0.16), (0.35, -0.02, H - 0.13), "M_MetalBoyali", 0.01)            # motor
    p.kutu((0.30, 0.22, 0.03), (0.2, -0.05, 0.04), "M_MetalBoyali", 0.005, don=(0.25, 0, 0))   # pedal
    p.boru((0.25, -0.03, 0.08), (0.33, -0.02, H - 0.2), 0.004, "M_Metal")                 # pedal bağlantısı
    return p.bitir()

@esya
def Tezgah():
    """Makinesiz sanayi dikiş tezgâhı (üstüne taranmış JUKI makinesi oturur)."""
    p = Parca("Tezgah")
    H = 0.75
    p.kutu((1.20, 0.55, 0.035), (0, 0, H), "M_AhsapKoyu", 0.004)
    for x in (-0.55, 0.55):
        for y in (-0.22, 0.22):
            p.kutu((0.035, 0.035, H - 0.02), (x, y, (H - 0.02) / 2), "M_MetalBoyali", 0.003)
        p.kutu((0.035, 0.44, 0.03), (x, 0, 0.12), "M_MetalBoyali", 0.003)
    p.kutu((1.10, 0.03, 0.03), (0, 0.22, 0.12), "M_MetalBoyali", 0.003)
    p.kutu((0.40, 0.45, 0.10), (-0.32, 0, H - 0.08), "M_AhsapKoyu", 0.004)
    p.kutu((0.08, 0.015, 0.015), (-0.32, -0.23, H - 0.08), "M_Metal", 0.003)
    p.kutu((0.22, 0.16, 0.16), (0.35, -0.02, H - 0.13), "M_MetalBoyali", 0.01)          # motor
    p.kutu((0.30, 0.22, 0.03), (0.2, -0.05, 0.04), "M_MetalBoyali", 0.005, don=(0.25, 0, 0))
    p.boru((0.25, -0.03, 0.08), (0.33, -0.02, H - 0.2), 0.004, "M_Metal")
    p.boru((0.30, 0.20, H), (0.30, 0.20, H + 0.55), 0.006, "M_Metal")
    p.boru((0.22, 0.20, H + 0.55), (0.38, 0.20, H + 0.55), 0.005, "M_Metal")
    for x in (0.25, 0.34):
        p.silindir(0.028, 0.07, (x, 0.20, H + 0.05), "M_KumasGri", seg=16)
    return p.bitir()

@esya
def Tabure():
    p = Parca("Tabure")
    p.silindir(0.17, 0.04, (0, 0, 0.60), "M_AhsapKoyu", seg=32)
    for i in range(4):
        a = i * math.pi / 2 + math.pi / 4
        p.boru((0.11 * math.cos(a), 0.11 * math.sin(a), 0.58), (0.19 * math.cos(a), 0.19 * math.sin(a), 0.0), 0.012, "M_MetalBoyali")
    for i in range(4):
        a1 = i * math.pi / 2 + math.pi / 4; a2 = a1 + math.pi / 2; r = 0.165
        p.boru((r * math.cos(a1), r * math.sin(a1), 0.2), (r * math.cos(a2), r * math.sin(a2), 0.2), 0.008, "M_MetalBoyali")
    return p.bitir()

@esya
def KumasTopu():
    p = Parca("KumasTopu")
    p.silindir(0.12, 1.50, (0, 0, 0.12), "M_KumasKot", "X", 40)
    p.silindir(0.032, 1.54, (0, 0, 0.12), "M_Karton", "X", 16)
    return p.bitir()

@esya
def KumasTopuDesen():
    p = Parca("KumasTopuDesen")
    p.silindir(0.10, 1.50, (0, 0, 0.10), "M_KumasDesen", "X", 40)
    p.silindir(0.032, 1.54, (0, 0, 0.10), "M_Karton", "X", 16)
    return p.bitir()

@esya
def Floresan():
    p = Parca("Floresan")
    p.kutu((1.24, 0.14, 0.05), (0, 0, 0.0), "M_MetalBoyali", 0.006)
    p.kutu((1.20, 0.12, 0.004), (0, 0, -0.030), "M_Metal", 0.0)                           # yansıtıcı (gövdeyle çakışmasın)
    for y in (-0.03, 0.03):
        p.silindir(0.013, 1.18, (0, y, -0.04), "M_Floresan", "X", 16)
    for x in (-0.45, 0.45):
        p.boru((x, 0, 0.025), (x, 0, 0.55), 0.003, "M_Metal", 6)                         # askı zinciri (ince çubuk)
    return p.bitir()

@esya
def Raf():
    p = Parca("Raf")
    W, D, H = 1.0, 0.45, 2.0
    for x in (-W / 2, W / 2):
        for y in (-D / 2, D / 2):
            p.kutu((0.035, 0.035, H), (x, y, H / 2), "M_MetalBoyali", 0.002)
    for z in (0.08, 0.5, 0.92, 1.34, 1.76):
        p.kutu((W, D, 0.02), (0, 0, z), "M_MetalBoyali", 0.003)
        p.kutu((W, 0.03, 0.04), (0, -D / 2, z - 0.01), "M_MetalBoyali", 0.003)
    return p.bitir()

@esya
def Koli():
    p = Parca("Koli")
    p.kutu((0.50, 0.36, 0.30), (0, 0, 0.15), "M_Karton", 0.006)
    p.kutu((0.50, 0.10, 0.004), (0, 0.0, 0.302), "M_Plastik", 0.0)                      # bant
    p.kutu((0.25, 0.36, 0.006), (-0.125, 0.0, 0.31), "M_Karton", 0.0, don=(0, 0.25, 0))  # açık kapak
    return p.bitir()

@esya
def Kapi():
    p = Parca("Kapi")
    W, H, T = 0.82, 2.02, 0.04
    # kasa
    p.kutu((0.07, 0.16, H + 0.07), (-W / 2 - 0.035, 0, (H + 0.07) / 2), "M_Kapi", 0.006)
    p.kutu((0.07, 0.16, H + 0.07), (W / 2 + 0.035, 0, (H + 0.07) / 2), "M_Kapi", 0.006)
    p.kutu((W + 0.14, 0.16, 0.07), (0, 0, H + 0.035), "M_Kapi", 0.006)
    # kanat (menteşe sol kenarda, orijine göre ayrı nesne olsun diye ayrı)
    return p.bitir()

@esya
def KapiKanadi():
    p = Parca("KapiKanadi")
    W, H, T = 0.80, 2.0, 0.04
    p.kutu((W, T, H), (W / 2, 0, H / 2), "M_Kapi", 0.004)
    for zc, hh in ((1.45, 0.75), (0.5, 0.65)):                                            # göbekler (çerçeve çıtaları)
        for dx in (-0.25, 0.25):
            pass
        p.kutu((W - 0.18, T + 0.01, 0.025), (W / 2, 0, zc + hh / 2), "M_Kapi", 0.004)
        p.kutu((W - 0.18, T + 0.01, 0.025), (W / 2, 0, zc - hh / 2), "M_Kapi", 0.004)
        p.kutu((0.025, T + 0.01, hh), (0.09, 0, zc), "M_Kapi", 0.004)
        p.kutu((0.025, T + 0.01, hh), (W - 0.09, 0, zc), "M_Kapi", 0.004)
    for s in (-1, 1):
        p.kutu((0.035, 0.008, 0.18), (W - 0.07, s * (T / 2 + 0.004), 1.0), "M_Metal", 0.002)   # kilit plakası
        p.boru((W - 0.07, s * (T / 2 + 0.01), 1.05), (W - 0.07, s * (T / 2 + 0.05), 1.05), 0.008, "M_Metal")
        p.boru((W - 0.07, s * (T / 2 + 0.05), 1.05), (W - 0.19, s * (T / 2 + 0.05), 1.05), 0.008, "M_Metal")   # kol
    return p.bitir()

@esya
def Pencere():
    p = Parca("Pencere")
    W, H = 1.20, 1.40
    for x in (-W / 2, 0, W / 2):
        p.kutu((0.06, 0.08, H), (x, 0, H / 2), "M_Kapi", 0.005)
    for z in (0, H, H * 0.72):
        p.kutu((W + 0.06, 0.08, 0.06), (0, 0, z), "M_Kapi", 0.005)
    p.kutu((W, 0.006, H), (0, 0, H / 2), "M_Cam", 0.0)
    for i in range(10):                                                                   # demir parmaklık (dışarıda)
        x = -W / 2 + 0.06 + i * (W - 0.12) / 9
        p.boru((x, 0.10, -0.02), (x, 0.10, H + 0.02), 0.008, "M_MetalBoyali", 8)
    for z in (0.35, 1.05):
        p.kutu((W, 0.012, 0.03), (0, 0.10, z), "M_MetalBoyali", 0.0)
    return p.bitir()

@esya
def ElektrikPanosu():
    p = Parca("ElektrikPanosu")
    p.kutu((0.40, 0.12, 0.55), (0, 0, 0.275), "M_MetalBoyali", 0.008)
    p.kutu((0.37, 0.01, 0.52), (0, -0.065, 0.275), "M_MetalBoyali", 0.004)
    p.kutu((0.02, 0.02, 0.06), (0.15, -0.075, 0.28), "M_Plastik", 0.003)
    p.boru((0.0, 0.0, 0.55), (0.0, 0.0, 1.4), 0.012, "M_Plastik")                         # kablo kanalı
    return p.bitir()

os.makedirs(args.cikti, exist_ok=True)
objs = {}
for ad, f in ESYA.items():
    o = f(); objs[ad] = o
    for x in bpy.context.selected_objects: x.select_set(False)
    o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=os.path.join(args.cikti, ad + ".fbx"), use_selection=True, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             mesh_smooth_type="FACE", use_mesh_modifiers=True, add_leaf_bones=False)
    print("FBX", ad, len(o.data.polygons), "yüz")

if args.onizleme:
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 24; sc.cycles.use_denoising = True
    sc.render.resolution_x = 1600; sc.render.resolution_y = 900
    x = 0.0
    for ad, o in objs.items():
        o.location.x = x; x += max(o.dimensions.x, 0.5) + 0.35
    w = bpy.data.worlds.new("W"); sc.world = w; w.node_tree.nodes["Background"].inputs[1].default_value = 0.8
    L = bpy.data.lights.new("G", "SUN"); L.energy = 3; lo = bpy.data.objects.new("G", L); sc.collection.objects.link(lo); lo.rotation_euler = (0.9, 0.2, 0.6)
    cam = bpy.data.objects.new("C", bpy.data.cameras.new("C")); sc.collection.objects.link(cam); sc.camera = cam
    cx = x / 2; cam.location = (cx, -x * 0.62, 2.2); cam.rotation_euler = (Vector((cx, 0, 0.6)) - cam.location).to_track_quat("-Z", "Y").to_euler()
    cam.data.lens = 40
    sc.render.filepath = args.onizleme; bpy.ops.render.render(write_still=True)
    print("ONIZLEME", args.onizleme)
