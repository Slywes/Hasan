# VANTA Chapter 1 · 1-1 sinematiği — Pier 9 brifing odası (Cycles CGI).
# Oda: pier9_odalar.py (SINEMATIK=1) → brifing_oda.blend; kadro: Araclar/vanta_karakter/kadro/*.blend; animasyon: animasyon.py ile aktarılmış Rocketbox hareketleri.
# blender -b --factory-startup -P sinematik_brifing.py -- <cikti.blend> [ornek=32]
import bpy, math, os, sys, subprocess
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]; CIK = A[0]; ORNEK = int(A[1]) if len(A) > 1 else 32
KOK = "/home/user/Hasan/bodycam/"; KD = KOK + "Assets/Fab/Vanta/karakter/kadro/"; SN = KOK + "Assets/Fab/Vanta/sinematik/"
RB = KOK + "Assets/Fab/Rocketbox/Animasyon/"; AN = SN + "anim/"; os.makedirs(AN, exist_ok=True)
FPS = 24
# çekimler (kare aralığı)
CEKIM = {"genis": (1, 346), "kapi": (347, 456), "kenan": (457, 725), "dusty": (726, 883), "selin": (884, 1068)}   # İngilizce seslendirmenin sürelerine göre
SON = 1068
# kadro: (kadro dosyası, animasyon, konum, yön°, kaynak başlangıç karesi, görünür çekimler | None = hepsi)
KADRO = {   # ad: (kadro, ana animasyon, konum, yön°, kaynak baş. karesi, görünür çekimler, üst gövde katmanı | None)
    "selin":       ("selin",  "f_sit_chair_idle_neutral_01",     (8.70, 1.80, 0.0),  90, 1, None, "f_gestic_talk_neutral_01"),
    "marcus":      ("marcus", "m_sit_chair_idle_look_around",    (8.70, 3.40, 0.0),  90, 1, None, "m_gestic_talk_neutral_01"),
    "dusty":       ("dusty",  "m_sit_chair_idle_neutral_01",     (8.70, 5.00, 0.0),  90, 1, None, "m_gestic_listen_sad_01"),
    "tomasz":      ("tomasz", "m_sit_chair_idle_waiting_01",     (8.70, 6.60, 0.0),  90, 1, None, None),
    "leo":         ("leo",    "m_gestic_talk_excited_01",        (10.3, 4.20, 0.0), -90, 1, None, None),
    "kenan_kapi":  ("kenan",  "m_walk_neutral",                  (1.60, 0.40, 0.0), 180, 1 - (347 - 1) * 30 / 24, ("kapi",), None),
    "kenan":       ("kenan",  "m_gestic_talk_angry_02",          (12.1, 5.60, 0.0), -90, 1, ("kenan", "dusty", "selin"), None),
}
# 1) animasyonları aktar (yoksa)
for ad, (kd, anim, _, _, bas, _, ust) in KADRO.items():
    lib = AN + f"{ad}.blend"
    if not os.path.exists(lib):
        env = dict(os.environ, **({"UST_FBX": RB + ust + ".fbx"} if ust else {}))
        r = subprocess.run(["blender", "-b", "--factory-startup", "-P", KOK + "Araclar/vanta_karakter/animasyon.py", "--",
                            KD + kd + ".blend", RB + anim + ".fbx", lib, str(bas), str(SON), ad], capture_output=True, text=True, env=env)
        print("@@ANIM", ad, [l for l in r.stdout.splitlines() if l.startswith("@@")])
# 2) oda
bpy.ops.wm.open_mainfile(filepath=SN + "brifing_oda.blend"); sc = bpy.context.scene
for o in list(sc.objects):
    if o.type == "CAMERA": bpy.data.objects.remove(o)
# ekrana termal drone görüntüsü (Sedir Sokak 14)
ekran = bpy.data.objects.get("BrifingEkran")
if ekran and ekran.active_material:
    for n in ekran.active_material.node_tree.nodes:
        if n.type == "TEX_IMAGE": n.image = bpy.data.images.load(KOK + "Assets/Vanta/Dokular/ekran/iha1.png", check_existing=True)
# 3) kadro
def gorunurluk(objs, cekimler):
    if cekimler is None: return
    for o in objs:
        for c, (a, b) in CEKIM.items():
            vis = c in cekimler
            o.hide_render = not vis; o.keyframe_insert("hide_render", frame=a)
        o.hide_render = True; o.keyframe_insert("hide_render", frame=SON + 1)
        for fc in (o.animation_data.action.fcurves if hasattr(o.animation_data.action, "fcurves") else []):
            for k in fc.keyframe_points: k.interpolation = "CONSTANT"
for ad, (kd, anim, konum, yon, _, cekimler, _u) in KADRO.items():
    with bpy.data.libraries.load(KD + kd + ".blend", link=False) as (src, dst): dst.objects = list(src.objects)
    objs = [o for o in dst.objects if o is not None]
    for o in objs: sc.collection.objects.link(o)
    arm = next(o for o in objs if o.type == "ARMATURE")
    ofs = Vector(konum) - Vector((arm.location.x, arm.location.y, 0))   # yalnız yatay (Rocketbox iskelet orijini kalça hizasında)
    for o in [o for o in objs if o.parent is None]:
        o.location += ofs; o.rotation_euler.z += math.radians(yon)
    with bpy.data.libraries.load(AN + f"{ad}.blend") as (src, dst): dst.actions = [ad]
    for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"
    arm.animation_data_create(); arm.animation_data.action = bpy.data.actions[ad]
    try: arm.animation_data.action_slot = arm.animation_data.action_suitable_slots[0]
    except Exception: pass
    arm.name = "ARM_" + ad
    if ad == "kenan_kapi":   # Rocketbox yürüyüşü yerinde → ileri hareket (≈0,95 m/s, +Y)
        a, b = CEKIM["kapi"]; p0 = arm.location.copy()
        arm.location = p0; arm.keyframe_insert("location", frame=a)
        arm.location = p0 + Vector((0, 0.95 * (b - a) / FPS, 0)); arm.keyframe_insert("location", frame=b)
    gorunurluk([o for o in objs if o.type == "MESH"], cekimler)
    print("@@KADRO", ad, len(objs))
# ekran parlaklığı (yüzleri yıkmasın) + Kenan'a sıcak ana ışık (ekip tarafından)
if ekran and ekran.active_material:
    for n in ekran.active_material.node_tree.nodes:
        for g in n.inputs:
            if g.name in ("Strength", "Emission Strength") and not g.links: g.default_value = min(g.default_value, 2.2)
for o in sc.objects:
    if o.type == "LIGHT" and o.name.startswith("EkranIsik"): o.data.energy *= 0.5
ka = bpy.data.lights.new("KenanAna", "AREA"); ka.energy = 90; ka.size = 1.0; ka.color = (1.0, 0.86, 0.7)
kao = bpy.data.objects.new("KenanAna", ka); sc.collection.objects.link(kao); kao.location = (10.4, 4.3, 2.6); kao.rotation_euler = (Vector((12.1, 5.6, 1.6)) - kao.location).to_track_quat("-Z", "Y").to_euler()
# kapının ardında aydınlık koridor + Kenan'a kontur ışığı
bpy.ops.mesh.primitive_plane_add(size=1, location=(1.6, -2.2, 1.5), rotation=(math.radians(90), 0, 0)); kor = bpy.context.object; kor.scale = (4, 3.2, 1)
km = bpy.data.materials.new("Koridor"); kp = km.node_tree.nodes["Principled BSDF"]; kp.inputs["Base Color"].default_value = (0.32, 0.33, 0.35, 1); kp.inputs["Roughness"].default_value = 0.7; kor.data.materials.append(km)
bpy.ops.mesh.primitive_plane_add(size=1, location=(1.6, -1.2, 0.0)); kz = bpy.context.object; kz.scale = (3, 2.4, 1); kz.data.materials.append(km)
kl = bpy.data.lights.new("KoridorIsik", "AREA"); kl.energy = 260; kl.size = 1.6; kl.color = (0.85, 0.9, 1.0)
klo = bpy.data.objects.new("KoridorIsik", kl); sc.collection.objects.link(klo); klo.location = (1.6, -1.4, 2.6); klo.rotation_euler = (Vector((1.6, 0.6, 1.2)) - klo.location).to_track_quat("-Z", "Y").to_euler()
# 4) kameralar (çekim başına, hareketli) + işaretlerle kamera geçişi
def kamera(ad, p0, p1, h0, h1, lens, odak=None, fstop=2.8):
    cd = bpy.data.cameras.new(ad); cd.lens = lens; cd.sensor_width = 36
    co = bpy.data.objects.new(ad, cd); sc.collection.objects.link(co); a, b = CEKIM[ad]
    for f, p, h in ((a, p0, h0), (b, p1, h1)):
        co.location = p; co.rotation_euler = (Vector(h) - Vector(p)).to_track_quat("-Z", "Y").to_euler(); co.keyframe_insert("location", frame=f); co.keyframe_insert("rotation_euler", frame=f)
    if odak:
        cd.dof.use_dof = True; cd.dof.aperture_fstop = fstop; cd.dof.focus_distance = (Vector(odak) - Vector(p0)).length
    m = sc.timeline_markers.new(ad, frame=a); m.camera = co
    return co
kamera("genis", (5.0, 0.9, 2.05), (5.8, 1.4, 1.95), (9.6, 4.4, 0.95), (9.7, 4.4, 1.0), 28)
kamera("kapi", (1.95, 7.4, 1.6), (1.95, 7.0, 1.6), (1.6, 0.6, 1.5), (1.6, 3.6, 1.55), 40, odak=(1.6, 2.4, 1.6), fstop=4)
kamera("kenan", (9.5, 4.7, 1.22), (10.4, 5.0, 1.35), (12.1, 5.6, 1.62), (12.1, 5.6, 1.64), 50, odak=(12.1, 5.6, 1.62), fstop=2.8)
kamera("dusty", (10.0, 4.45, 1.28), (9.9, 4.5, 1.27), (8.78, 5.0, 1.24), (8.78, 5.0, 1.24), 85, odak=(8.85, 5.0, 1.24), fstop=2.0)
kamera("selin", (10.0, 2.35, 1.25), (9.9, 2.3, 1.25), (8.78, 1.8, 1.18), (8.78, 1.8, 1.18), 85, odak=(8.85, 1.8, 1.18), fstop=2.0)
sc.camera = bpy.data.objects["genis"]
# 5) render ayarları
sc.frame_start = 1; sc.frame_end = SON; sc.render.fps = FPS
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_adaptive_sampling = True; sc.cycles.adaptive_threshold = 0.03
sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"; sc.cycles.device = "CPU"
sc.cycles.max_bounces = 6; sc.cycles.diffuse_bounces = 3; sc.cycles.glossy_bounces = 3; sc.cycles.transparent_max_bounces = 8
sc.render.resolution_x = 1280; sc.render.resolution_y = 720; sc.render.resolution_percentage = 100
sc.render.use_motion_blur = False; sc.render.film_transparent = False
sc.render.image_settings.file_format = "PNG"; sc.render.filepath = SN + "kare/brifing_"
bpy.ops.wm.save_as_mainfile(filepath=CIK); print("@@SAHNE", CIK)
