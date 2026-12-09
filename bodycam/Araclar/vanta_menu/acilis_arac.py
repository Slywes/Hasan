"""VANTA açılış sinematiği — geçmişten flaş: ekip gece, yağmurda operasyona giden zırhlı minibüsün arka bölmesinde.
Karşılıklı sıralarda oturan kadro, loş kırmızı-amber tavan ışığı, pencerelerden süpürülen sokak lambaları, yol titreşimi.
Jenerik (GTA usulü): kabinde sabit 3D yazı, kamera ilerledikçe kadraja girer. 6 sn.
blender -b --factory-startup -P acilis_arac.py -- <cikti.blend> [ornek=96]"""
import bpy, sys, math, os
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]; OUT = A[0]; ORNEK = int(A[1]) if len(A) > 1 else 96
KOK = "/home/user/Hasan/bodycam/"; KD = KOK + "Assets/Fab/Vanta/karakter/kadro/"; AN = KOK + "Assets/Fab/Vanta/sinematik/anim/"; FONT = KOK + "Assets/Vanta/Font/"
FPS = 24; SURE = int(6.0 * FPS); F0 = 1; F1 = SURE
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
sc.render.fps = FPS; sc.frame_start, sc.frame_end = F0, F1

def malz(ad, renk, puruz=0.6, metal=0.0, isik=None, guc=0.0):
    m = bpy.data.materials.new(ad); p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*renk, 1); p.inputs["Roughness"].default_value = puruz; p.inputs["Metallic"].default_value = metal
    if isik: p.inputs["Emission Color"].default_value = (*isik, 1); p.inputs["Emission Strength"].default_value = guc
    return m
def kutu(ad, boyut, konum, m, kok=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=konum); o = bpy.context.object; o.name = ad; o.scale = boyut; o.data.materials.append(m)
    if kok: o.parent = kok
    return o

# ---------------------------------------------------------------- araç kabini (iç: x ±0.95, y -1.7..1.7, z 0..1.55); hepsi yalpalayan kök altında
KOK_ARAC = bpy.data.objects.new("AracKok", None); sc.collection.objects.link(KOK_ARAC)
duvar = malz("KabinDuvar", (0.11, 0.115, 0.12), 0.55, 0.6); zemin = malz("KabinZemin", (0.035, 0.035, 0.04), 0.85)
sira = malz("Sira", (0.06, 0.065, 0.07), 0.5, 0.3); minder = malz("Minder", (0.04, 0.04, 0.045), 0.9)
kutu("Zemin", (1.9, 3.4, 0.04), (0, 0, -0.02), zemin, KOK_ARAC); kutu("Tavan", (1.9, 3.4, 0.04), (0, 0, 1.57), duvar, KOK_ARAC)
for sx in (-1, 1):
    kutu("YanDuvar", (0.04, 3.4, 1.6), (sx * 0.97, 0, 0.78), duvar, KOK_ARAC)
    for i in range(7): kutu("Kaburga", (0.05, 0.05, 1.5), (sx * 0.94, -1.5 + i * 0.5, 0.78), duvar, KOK_ARAC)      # yan duvar kaburgaları
    kutu("Sira", (0.42, 3.1, 0.06), (sx * 0.74, 0, 0.44), sira, KOK_ARAC); kutu("Minder", (0.4, 3.0, 0.05), (sx * 0.74, 0, 0.495), minder, KOK_ARAC)
    kutu("Sirtlik", (0.05, 3.0, 0.45), (sx * 0.93, 0, 0.78), minder, KOK_ARAC)
    kutu("Tutamak", (0.03, 3.2, 0.03), (sx * 0.7, 0, 1.42), malz("Krom", (0.6, 0.6, 0.62), 0.3, 1.0), KOK_ARAC)    # tavan tutamak borusu
    for i in range(3):   # küçük yan pencereler (dışarıdan lamba ışığı süpürülür)
        kutu("Pencere", (0.02, 0.32, 0.16), (sx * 0.975, -1.0 + i * 1.0, 1.2), malz("Cam", (0.02, 0.025, 0.03), 0.05, 0.0), KOK_ARAC)
kutu("OnBolme", (1.9, 0.05, 1.6), (0, 1.72, 0.78), duvar, KOK_ARAC); kutu("ArkaKapi", (1.9, 0.05, 1.6), (0, -1.72, 0.78), duvar, KOK_ARAC)
kutu("OnPencere", (0.5, 0.02, 0.2), (0, 1.69, 1.2), malz("Cam2", (0.02, 0.02, 0.025), 0.05), KOK_ARAC)
# teçhizat: tavan rafında çantalar, zeminde kasa
for i, y in enumerate((-1.2, -0.3, 0.6, 1.3)):
    kutu("Canta", (0.3, 0.45, 0.18), ((-1) ** i * 0.72, y, 1.3), malz("CantaM", (0.05, 0.06, 0.045), 0.9), KOK_ARAC)
kutu("Kasa", (0.5, 0.35, 0.3), (0, 1.35, 0.15), malz("KasaM", (0.08, 0.09, 0.07), 0.7), KOK_ARAC)

# ---------------------------------------------------------------- kadro: karşılıklı oturuyor (yön 90 → +X'e bakar)
KADRO = [("dusty", "dusty", (-0.6, -0.75), 90), ("marcus", "marcus", (-0.6, 0.35), 90), ("tomasz", "tomasz", (0.6, -0.55), -90),
         ("leo", "leo_otur", (0.6, 0.55), -90)]
for kd, anim, (x, y), yon in KADRO:
    with bpy.data.libraries.load(KD + kd + ".blend", link=False) as (src, dst): dst.objects = list(src.objects)
    objs = [o for o in dst.objects if o is not None]
    for o in objs: sc.collection.objects.link(o)
    arm = next(o for o in objs if o.type == "ARMATURE")
    ofs = Vector((x, y, 0)) - Vector((arm.location.x, arm.location.y, 0))
    for o in [o for o in objs if o.parent is None]:
        o.location += ofs; o.rotation_euler.z += math.radians(yon); o.parent = KOK_ARAC
    with bpy.data.libraries.load(AN + f"{anim}.blend") as (src, dst): dst.actions = [anim]
    for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"
    arm.animation_data_create(); arm.animation_data.action = bpy.data.actions[anim]
    try: arm.animation_data.action_slot = arm.animation_data.action_suitable_slots[0]
    except Exception: pass
    arm.name = "ARM_" + kd
    # kaynak animasyonun ortasından al (oturma döngüsü sürüyor)
    tr = arm.animation_data.nla_tracks.new(); st = tr.strips.new(anim, F0, bpy.data.actions[anim]); arm.animation_data.action = None
    st.action_frame_start = 120; st.action_frame_end = 120 + SURE + 10
    print("@@KADRO", kd, len(objs))

# ---------------------------------------------------------------- yol: titreşim + yalpalama (kökte), ışık: tavan + süpürülen lambalar
for i, (dp, ix, olc, guc) in enumerate((("location", 2, 6, 0.006), ("rotation_euler", 0, 40, 0.012), ("rotation_euler", 1, 25, 0.008))):
    KOK_ARAC.keyframe_insert(dp, index=ix, frame=F0)
for fc in [f for f in (KOK_ARAC.animation_data.action.fcurves if hasattr(KOK_ARAC.animation_data.action, "fcurves") else [])]:
    m = fc.modifiers.new("NOISE"); m.scale = 6 if fc.data_path == "location" else 30; m.strength = 0.012 if fc.data_path == "location" else 0.02
def isik(ad, tur, konum, guc, renk, boy=0.3, hedef=None, kok=None):
    l = bpy.data.lights.new(ad, tur); l.energy = guc; l.color = renk
    if tur == "AREA": l.size = boy
    if tur == "SPOT": l.spot_size = math.radians(70); l.spot_blend = 0.6
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum
    if hedef: o.rotation_euler = (Vector(hedef) - Vector(konum)).to_track_quat("-Z", "Y").to_euler()
    if kok: o.parent = kok
    return o
tav = isik("TavanKirmizi", "AREA", (0, 0.2, 1.53), 55, (1.0, 0.25, 0.12), 0.5, (0, 0.2, 0), KOK_ARAC)        # taktik kırmızı tavan lambası
kutu("TavanLamba", (0.35, 0.12, 0.02), (0, 0.2, 1.545), malz("LambaM", (0.1, 0.02, 0.01), 0.4, 0, (1, 0.2, 0.08), 6), KOK_ARAC)
isik("Dolgu", "AREA", (0, -1.5, 1.2), 6, (0.6, 0.7, 1.0), 1.2, (0, 0.5, 0.9), KOK_ARAC)
# dışarıdan geçen sokak lambaları: pencerelerin dışında, araç boyunca önden arkaya süpürülür (her 1.3 sn)
for sx in (-1, 1):
    sl = isik(f"SokakLamba{sx}", "AREA", (sx * 1.6, 3.0, 1.6), 260, (1.0, 0.62, 0.3), 0.6, (0, 0, 0.9))
    per = int(1.3 * FPS); ofs = 0 if sx < 0 else per // 2
    for f in range(F0 - per, F1 + per, per):
        sl.location.y = 4.0; sl.keyframe_insert("location", index=1, frame=f + ofs)
        sl.location.y = -4.0; sl.keyframe_insert("location", index=1, frame=f + ofs + per - 1)
    for fc in (sl.animation_data.action.fcurves if hasattr(sl.animation_data.action, "fcurves") else []):
        for kp in fc.keyframe_points: kp.interpolation = "LINEAR"
w = bpy.data.worlds.new("Gece"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0.002, 0.0025, 0.004, 1)
# kabin içinde hafif pus (ışık süpürmeleri görünsün)
pm = bpy.data.materials.new("Pus"); nt = pm.node_tree; nt.nodes.remove(nt.nodes["Principled BSDF"]); vs = nt.nodes.new("ShaderNodeVolumeScatter")
vs.inputs["Density"].default_value = 0.05; vs.inputs["Anisotropy"].default_value = 0.5; nt.links.new(vs.outputs[0], nt.nodes["Material Output"].inputs["Volume"])
pu = kutu("Pus", (1.85, 3.3, 1.5), (0, 0, 0.78), pm, KOK_ARAC); pu.visible_shadow = False

# ---------------------------------------------------------------- kamera: arka kapıdan, koridor boyunca yavaşça ilerler (omuz yüksekliği), hafif el titremesi
cd = bpy.data.cameras.new("AracKam"); cam = bpy.data.objects.new("AracKam", cd); sc.collection.objects.link(cam); sc.camera = cam; cam.parent = KOK_ARAC
cd.sensor_width = 36; cd.dof.use_dof = True; cd.dof.aperture_fstop = 2.2
odak = bpy.data.objects.new("Odak", None); sc.collection.objects.link(odak); odak.parent = KOK_ARAC; cd.dof.focus_object = odak
for f, p, h, lens in ((F0, (0.05, -1.55, 1.05), (0.0, 1.0, 1.0), 24), (F1, (0.0, -0.55, 1.08), (0.15, 1.2, 1.05), 26)):
    cam.location = p; cam.rotation_euler = (Vector(h) - Vector(p)).to_track_quat("-Z", "Y").to_euler(); cd.lens = lens
    cam.keyframe_insert("location", frame=f); cam.keyframe_insert("rotation_euler", frame=f); cd.keyframe_insert("lens", frame=f)
    odak.location = (0.0, -0.1 if f == F0 else 0.4, 1.2); odak.keyframe_insert("location", frame=f)

# ---------------------------------------------------------------- jenerik: kabinde sabit (tavan rafının önünde), kamera ilerledikçe kadraja girer
def yazi(ad, metin, font, boy, konum, renk):
    cu = bpy.data.curves.new(ad, "FONT"); cu.body = metin; cu.font = bpy.data.fonts.load(font); cu.size = boy; cu.align_x = "CENTER"; cu.align_y = "CENTER"
    o = bpy.data.objects.new(ad, cu); sc.collection.objects.link(o); o.location = konum; o.parent = KOK_ARAC
    o.rotation_euler = (math.radians(90), 0, math.radians(180))      # kameraya (-Y) dönük
    m = bpy.data.materials.new(ad + "M"); n = m.node_tree; n.nodes.remove(n.nodes["Principled BSDF"]); e = n.nodes.new("ShaderNodeEmission")
    e.inputs["Color"].default_value = (*renk, 1); e.inputs["Strength"].default_value = 1.4; n.links.new(e.outputs[0], n.nodes["Material Output"].inputs["Surface"])
    cu.materials.append(m); return o
yazi("JenAracRol", "Lead Character Art", FONT + "Oswald[wght].ttf", 0.035, (0.42, 0.9, 1.33), (0.8, 0.78, 0.74))
yazi("JenAracAd", "TERION INTERACTIVE", FONT + "Anton-Regular.ttf", 0.075, (0.42, 0.9, 1.26), (0.93, 0.92, 0.9))

# ---------------------------------------------------------------- render (Mac M4 GPU)
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.device = "GPU"; sc.cycles.volume_step_rate = 2.0
sc.render.resolution_x = 1920; sc.render.resolution_y = 1080; sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
sc.render.image_settings.media_type = "VIDEO"; sc.render.image_settings.file_format = "FFMPEG"; f_ = sc.render.ffmpeg
f_.format = "MPEG4"; f_.codec = "H264"; f_.constant_rate_factor = "NONE"; f_.video_bitrate = 40000; f_.maxrate = 60000; f_.buffersize = 16000; f_.audio_codec = "NONE"
sc.render.filepath = "//VANTA_flas_arac_"
for im in list(bpy.data.images):
    if im.source == "FILE" and not im.packed_file and not os.path.exists(bpy.path.abspath(im.filepath)): bpy.data.images.remove(im)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True); print("@@KAYIT", OUT, F0, F1)
