"""Açılış sinematiği — SORGU ODASI seti + Çekim 1 (lamba, masa, kelepçe, "TERION INTERACTIVE presents").
Süre müziğe bağlı: çekim 1, müziğin davul girişine (9.756 sn ≈ kare 234) kadar sürer.
blender -b --factory-startup -P sorgu_odasi.py -- <cikti.blend> [ornek=64]"""
import bpy, sys, math, json
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]; OUT = A[0]; ORNEK = int(A[1]) if len(A) > 1 else 64
KOK = "/home/user/Hasan/bodycam/"; DOK = KOK + "Assets/Bodycam/Dokular/"; FPS = 24
MH = json.load(open(KOK + "Assets/Vanta/Muzik/manhattan_shadows_harita.json")); OLCU = 4 * MH["vurus_sn"]
DAVUL = 9.756; SON = int(round(DAVUL * FPS))                         # çekim 1 son karesi = davulun girdiği an
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
sc.render.fps = FPS; sc.frame_start = 1; sc.frame_end = SON

def doku_malz(ad, klasor, olcek=1.0, renk_carp=1.0, puruz_ek=0.0):
    m = bpy.data.materials.new(ad); nt = m.node_tree; L = nt.links; p = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (olcek,) * 3; L.new(tc.outputs["Object"], mp.inputs["Vector"])
    def img(tur, renkli):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f"{DOK}{klasor}/{klasor}_{tur}.jpg"); t.projection = "BOX"; t.projection_blend = 0.2
        if not renkli: t.image.colorspace_settings.name = "Non-Color"
        L.new(mp.outputs[0], t.inputs["Vector"]); return t
    r = img("renk", True); hsv = nt.nodes.new("ShaderNodeHueSaturation"); hsv.inputs["Value"].default_value = renk_carp; hsv.inputs["Saturation"].default_value = 0.8
    L.new(r.outputs["Color"], hsv.inputs["Color"]); L.new(hsv.outputs["Color"], p.inputs["Base Color"])
    pr = img("puruz", False); mt = nt.nodes.new("ShaderNodeMath"); mt.operation = "ADD"; mt.inputs[1].default_value = puruz_ek; L.new(pr.outputs["Color"], mt.inputs[0]); L.new(mt.outputs[0], p.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); L.new(img("normal", False).outputs["Color"], nm.inputs["Color"]); L.new(nm.outputs["Normal"], p.inputs["Normal"])
    return m
def duz_malz(ad, renk, puruz=0.5, metal=0.0, emis=None, guc=0.0):
    m = bpy.data.materials.new(ad); p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*renk, 1); p.inputs["Roughness"].default_value = puruz; p.inputs["Metallic"].default_value = metal
    if emis: p.inputs["Emission Color"].default_value = (*emis, 1); p.inputs["Emission Strength"].default_value = guc
    return m
def kutu(ad, boyut, konum, malz, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=konum, rotation=rot); o = bpy.context.object; o.name = ad; o.scale = boyut
    bpy.ops.object.transform_apply(scale=True); o.data.materials.append(malz); return o
def duzlem(ad, boyut, konum, rot, malz):
    bpy.ops.mesh.primitive_plane_add(size=1, location=konum, rotation=rot); o = bpy.context.object; o.name = ad; o.scale = (*boyut, 1)
    bpy.ops.object.transform_apply(scale=True); o.data.materials.append(malz); return o

# ---------------------------------------------------------------- oda (4.2 x 5 x 2.9 m)
GX, GY, YUK = 4.2, 5.0, 2.9
zemin = doku_malz("Zemin", "concrete_floor_worn_001", 0.6, 0.55)
duvar = doku_malz("Duvar", "concrete_wall_006", 0.5, 0.5, 0.05)
tavan = doku_malz("Tavan", "ceiling_interior", 0.7, 0.35)
duzlem("Zemin", (GX, GY), (0, 0, 0), (0, 0, 0), zemin)
duzlem("Tavan", (GX, GY), (0, 0, YUK), (math.pi, 0, 0), tavan)
duzlem("DuvarArka", (GX, YUK), (0, GY / 2, YUK / 2), (math.radians(90), 0, 0), duvar)
duzlem("DuvarOn", (GX, YUK), (0, -GY / 2, YUK / 2), (math.radians(-90), 0, 0), duvar)
duzlem("DuvarSol", (GY, YUK), (-GX / 2, 0, YUK / 2), (math.radians(90), 0, math.radians(-90)), duvar)
# sağ duvar: ortasında tek yönlü ayna (koyu, parlak cam) — arkasından soğuk ışık sızar
duzlem("DuvarSag", (GY, YUK), (GX / 2, 0, YUK / 2), (math.radians(90), 0, math.radians(90)), duvar)
ayna = duz_malz("Ayna", (0.01, 0.012, 0.015), 0.04, 0.0); duzlem("Ayna", (2.2, 1.1), (GX / 2 - 0.01, 0.2, 1.55), (math.radians(90), 0, math.radians(90)), ayna)
cer = duz_malz("Cerceve", (0.05, 0.05, 0.05), 0.4, 1.0)
for (dz, dy, sx, sz) in ((0.58, 0, 2.3, 0.05), (-0.58, 0, 2.3, 0.05)): kutu("AynaCerceve", (0.04, sx, sz), (GX / 2 - 0.02, 0.2 + dy, 1.55 + dz), cer)

# ---------------------------------------------------------------- masa (Poly Haven metal_office_desk, CC0) + sandalyeler
bpy.ops.import_scene.gltf(filepath=KOK + "Assets/Fab/Baskin/polyhaven/metal_office_desk/metal_office_desk_2k.gltf")
masa = [o for o in bpy.context.selected_objects]
mn = Vector((1e9,) * 3); mx = Vector((-1e9,) * 3)
for o in masa:
    if o.type == "MESH":
        for v in o.bound_box: w = o.matrix_world @ Vector(v); mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
MASA_UST = mx.z; print("@@MASA", tuple(round(c, 2) for c in (mx - mn)), "üst", round(MASA_UST, 3))
celik = duz_malz("Celik", (0.55, 0.56, 0.58), 0.28, 1.0)
def sandalye(ad, y, yon):
    k = duz_malz(ad + "M", (0.08, 0.085, 0.09), 0.45, 0.6)
    kutu(ad + "Oturak", (0.44, 0.42, 0.03), (0, y, 0.46), k)
    kutu(ad + "Sirt", (0.44, 0.03, 0.42), (0, y + yon * 0.2, 0.72), k, (math.radians(-yon * 8), 0, 0))
    for dx in (-0.2, 0.2):
        for dy in (-0.18, 0.18): kutu(ad + "Ayak", (0.022, 0.022, 0.45), (dx, y + dy, 0.225), k)
sandalye("SandalyeDusty", -0.85, -1); sandalye("SandalyeSorgucu", 0.85, 1)

# ---------------------------------------------------------------- masadaki nesneler: kelepçe, dosya, kayıt cihazı
def kelepce(merkez):
    for i, dx in enumerate((-0.055, 0.055)):
        bpy.ops.mesh.primitive_torus_add(major_radius=0.045, minor_radius=0.0058, location=(merkez[0] + dx * 1.3, merkez[1], MASA_UST + 0.0058), major_segments=48, minor_segments=12)
        o = bpy.context.object; o.data.materials.append(celik); o.rotation_euler.z = math.radians(10 * (1 if i else -1))
        kutu("KelepceKilit", (0.022, 0.012, 0.012), (merkez[0] + dx * 1.62, merkez[1] - 0.004, MASA_UST + 0.007), celik)
    for j in range(3):                                   # zincir halkaları
        bpy.ops.mesh.primitive_torus_add(major_radius=0.007, minor_radius=0.0018, location=(merkez[0] - 0.012 + j * 0.012, merkez[1], MASA_UST + 0.003))
        o = bpy.context.object; o.data.materials.append(celik); o.rotation_euler = (math.radians(90 * (j % 2)), 0, 0)
kelepce((0.08, -0.12))
dosya = duz_malz("Dosya", (0.55, 0.42, 0.24), 0.75); kutu("Dosya", (0.24, 0.32, 0.012), (-0.32, 0.05, MASA_UST + 0.006), dosya, (0, 0, math.radians(-8)))
kutu("DosyaEtiket", (0.08, 0.025, 0.001), (-0.36, 0.17, MASA_UST + 0.0125), duz_malz("Etiket", (0.85, 0.82, 0.74), 0.8), (0, 0, math.radians(-8)))
kayit = duz_malz("Kayit", (0.03, 0.03, 0.035), 0.35, 0.3); kutu("KayitCihazi", (0.12, 0.06, 0.03), (0.42, 0.18, MASA_UST + 0.015), kayit, (0, 0, math.radians(15)))
led = duz_malz("Led", (1, 0.02, 0.01), 0.3, 0, (1, 0.02, 0.01), 18.0)
bpy.ops.mesh.primitive_uv_sphere_add(radius=0.004, location=(0.455, 0.165, MASA_UST + 0.032)); bpy.context.object.data.materials.append(led)

# ---------------------------------------------------------------- tavandan sarkan lamba: kablo + metal şapka + ampul + spot; ölçüye uyumlu sallanma
pivot = bpy.data.objects.new("LambaPivot", None); sc.collection.objects.link(pivot); pivot.location = (0, 0, YUK)
UZ = 1.15
bpy.ops.mesh.primitive_cylinder_add(radius=0.004, depth=UZ, location=(0, 0, -UZ / 2)); kablo = bpy.context.object; kablo.data.materials.append(duz_malz("Kablo", (0.02, 0.02, 0.02), 0.6)); kablo.parent = pivot
bpy.ops.mesh.primitive_cone_add(radius1=0.19, radius2=0.035, depth=0.16, location=(0, 0, -UZ - 0.06), end_fill_type="NOTHING", vertices=48)
sapka = bpy.context.object; sapka.data.materials.append(duz_malz("Sapka", (0.12, 0.14, 0.12), 0.45, 0.7)); sapka.parent = pivot
md = sapka.modifiers.new("Kalin", "SOLIDIFY"); md.thickness = 0.004
amp = duz_malz("Ampul", (1, 0.85, 0.6), 0.2, 0, (1.0, 0.78, 0.5), 25.0)
bpy.ops.mesh.primitive_uv_sphere_add(radius=0.035, location=(0, 0, -UZ - 0.1)); a = bpy.context.object; a.data.materials.append(amp); a.parent = pivot
sp = bpy.data.lights.new("LambaSpot", "SPOT"); sp.energy = 320; sp.color = (1.0, 0.8, 0.55); sp.spot_size = math.radians(78); sp.spot_blend = 0.35; sp.shadow_soft_size = 0.04
so = bpy.data.objects.new("LambaSpot", sp); sc.collection.objects.link(so); so.parent = pivot; so.location = (0, 0, -UZ - 0.09)
pl = bpy.data.lights.new("LambaYayilim", "POINT"); pl.energy = 8; pl.color = (1.0, 0.75, 0.5); pl.shadow_soft_size = 0.05
po = bpy.data.objects.new("LambaYayilim", pl); sc.collection.objects.link(po); po.parent = pivot; po.location = (0, 0, -UZ - 0.02)
# sallanma: periyot = 1 ölçü (müziğin ölçüsü), genlik yavaşça söner — gölgeler müzikle nefes alır
for f in range(1, SON + 1, 2):
    t = f / FPS; ang = math.radians(7.5) * math.exp(-t / 14) * math.sin(2 * math.pi * t / OLCU)
    pivot.rotation_euler = (ang, ang * 0.35, 0); pivot.keyframe_insert("rotation_euler", frame=f)
# ayna arkasından soğuk dolgu + kapı altından sızan ışık
def alan(ad, konum, hedef, guc, renk, boy):
    l = bpy.data.lights.new(ad, "AREA"); l.energy = guc; l.color = renk; l.size = boy
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum; o.rotation_euler = (Vector(hedef) - Vector(konum)).to_track_quat("-Z", "Y").to_euler(); return o
alan("AynaSoguk", (GX / 2 - 0.1, 0.2, 1.6), (-1, 0, 1.0), 18, (0.55, 0.7, 1.0), 1.6)
alan("Kontur", (-1.6, 2.2, 2.4), (0, 0, 0.8), 40, (0.6, 0.72, 1.0), 1.2)
alan("DuvarSicak", (0, -0.6, 1.2), (0, 2.5, 1.4), 22, (1.0, 0.78, 0.55), 2.5)   # lambanın duvara sektirdiği sıcak ışık
# hacimsel pus (lamba huzmesi görünsün)
pus = bpy.data.materials.new("Pus"); nt = pus.node_tree; nt.nodes.remove(nt.nodes["Principled BSDF"]); vs = nt.nodes.new("ShaderNodeVolumeScatter")
vs.inputs["Density"].default_value = 0.06; vs.inputs["Anisotropy"].default_value = 0.55; nt.links.new(vs.outputs[0], nt.nodes["Material Output"].inputs["Volume"])
kutu("Pus", (GX - 0.05, GY - 0.05, YUK - 0.05), (0, 0, YUK / 2), pus)
w = bpy.data.worlds.new("D"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0.002, 0.0025, 0.003, 1)

# ---------------------------------------------------------------- jenerik: "TERION INTERACTIVE / presents" masanın yüzeyine yatık (GTA usulü)
def yazi(ad, metin, font, boy, konum, rot, renk, alfa_kare):
    cu = bpy.data.curves.new(ad, "FONT"); cu.body = metin; cu.font = bpy.data.fonts.load(font); cu.size = boy; cu.align_x = "LEFT"; cu.space_character = 1.05
    o = bpy.data.objects.new(ad, cu); sc.collection.objects.link(o); o.location = konum; o.rotation_euler = rot
    m = bpy.data.materials.new(ad + "M"); nt = m.node_tree; nt.nodes.remove(nt.nodes["Principled BSDF"]); em = nt.nodes.new("ShaderNodeEmission"); em.inputs["Color"].default_value = (*renk, 1); em.inputs["Strength"].default_value = 1.6
    tr = nt.nodes.new("ShaderNodeBsdfTransparent"); mx_ = nt.nodes.new("ShaderNodeMixShader"); nt.links.new(tr.outputs[0], mx_.inputs[1]); nt.links.new(em.outputs[0], mx_.inputs[2]); nt.links.new(mx_.outputs[0], nt.nodes["Material Output"].inputs["Surface"])
    m.blend_method = "BLEND" if hasattr(m, "blend_method") else None
    for (f, v) in alfa_kare: mx_.inputs["Fac"].default_value = v; mx_.inputs["Fac"].keyframe_insert("default_value", frame=f)
    cu.materials.append(m); return o
# ---------------------------------------------------------------- kamera: yüksekten, lambanın yanından masaya doğru yavaş süzülme
cd = bpy.data.cameras.new("K1"); cam = bpy.data.objects.new("K1", cd); sc.collection.objects.link(cam); sc.camera = cam; cd.lens = 28
cd.dof.use_dof = True; cd.dof.aperture_fstop = 2.8
hedef = bpy.data.objects.new("K1Hedef", None); sc.collection.objects.link(hedef)
tr = cam.constraints.new("TRACK_TO"); tr.target = hedef; tr.track_axis = "TRACK_NEGATIVE_Z"; tr.up_axis = "UP_Y"; cd.dof.focus_object = hedef
for f, kp, hp in ((1, (-0.9, -2.3, 1.75), (0.0, 0.1, MASA_UST + 0.55)), (SON, (-0.45, -1.15, 1.32), (0.02, -0.22, MASA_UST + 0.02))):   # lamba ve masa birlikte kadrajda, sonra yazıya iner
    cam.location = kp; cam.keyframe_insert("location", frame=f); hedef.location = hp; hedef.keyframe_insert("location", frame=f)
for o in (cam, hedef):
    for fc in o.animation_data.action.fcurves if hasattr(o.animation_data.action, "fcurves") else []:
        for k in fc.keyframe_points: k.interpolation = "SINE"
# ---------------------------------------------------------------- jenerik (B düzeni, GTA usulü): kameranın görüşüne göre havada dikey 3D yazı
FONT = KOK + "Assets/Vanta/Font/"
from bpy_extras.object_utils import world_to_camera_view as w2c
def isin(u, v):
    fr = cd.view_frame(scene=sc); m = cam.matrix_world; p = [m @ c for c in fr]; tl, bl, br = p[3], p[2], p[1]
    n_ = bl + (br - bl) * u + (tl - bl) * v; o = m.translation; return o, (n_ - o).normalized()
def ekran_genislik(o):
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = e.to_mesh()
    xs = [w2c(sc, cam, o.matrix_world @ v.co).x for v in me.vertices]; e.to_mesh_clear(); return max(xs) - min(xs)
def kart(ad, metin, font, u, v, uzak, genislik, aci, renk, alfa_kare):
    o = yazi(ad, metin, font, 0.1, (0, 0, 0), (0, 0, 0), renk, alfa_kare); o.data.align_x = "CENTER"; o.data.align_y = "CENTER"
    o_, d_ = isin(u, v); p_ = o_ + d_ * uzak; yon = o_ - p_; yaw = math.atan2(yon.y, yon.x) - math.pi / 2
    o.location = p_; o.rotation_euler = (math.radians(90), 0, yaw + math.pi - math.radians(aci))
    for _ in range(6): o.data.size *= genislik / max(ekran_genislik(o), 1e-4)
    return o
gir, cik = int(3.4 * FPS), SON - 4
sc.frame_set(int(gir + (SON - gir) * 0.7))     # yazı, görünür olduğu sürenin ortasındaki kamera konumuna göre yerleşir
kart("JenerikUst", "TERION INTERACTIVE", FONT + "Anton-Regular.ttf", 0.5, 0.58, 1.75, 0.6, 32, (0.93, 0.92, 0.9), [(1, 0), (gir, 0), (gir + 16, 1), (cik, 1), (SON, 0)])
kart("JenerikAlt", "presents", FONT + "Oswald[wght].ttf", 0.5, 0.46, 1.75, 0.13, 32, (0.78, 0.76, 0.72), [(1, 0), (gir + 10, 0), (gir + 26, 1), (cik, 1), (SON, 0)])
sc.frame_set(1)
# açılış: siyahtan beliriş (pozlama)
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
for f, v in ((1, -6.0), (int(1.6 * FPS), -6.0), (int(4.0 * FPS), 0.0)): sc.view_settings.exposure = v; sc.view_settings.keyframe_insert("exposure", frame=f)
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.device = "GPU"
sc.cycles.volume_step_rate = 2.0; sc.render.resolution_x = 1920; sc.render.resolution_y = 1080
sc.render.image_settings.media_type = "VIDEO"; sc.render.image_settings.file_format = "FFMPEG"; f_ = sc.render.ffmpeg
f_.format = "MPEG4"; f_.codec = "H264"; f_.constant_rate_factor = "NONE"; f_.video_bitrate = 40000; f_.maxrate = 60000; f_.buffersize = 16000; f_.audio_codec = "NONE"
sc.render.filepath = "//sorgu_cekim1_"
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True); print("@@KAYIT", OUT, "kare", SON)
