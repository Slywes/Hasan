# VANTA — Pier 9 iç mekân: OPERASYON MERKEZİ (2. kat, 20 × 15 m). Blender 5.3, başsız.
# Çalıştır: blender -b --factory-startup -P pier9_ic.py -- <cikti.png> [kamera] [ornek] [genislik]
import bpy, bmesh, math, os, sys, random
from mathutils import Vector
ARG = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
CIKTI = ARG[0] if ARG else "/tmp/ops.png"; KAMERA = ARG[1] if len(ARG) > 1 else "genel"
ORNEK = int(ARG[2]) if len(ARG) > 2 else 64; GEN = int(ARG[3]) if len(ARG) > 3 else 1600
KOK = "/home/user/Hasan/bodycam/"; EK = KOK + "Assets/Vanta/Dokular/ekran/"; LOGO = KOK + "Assets/Vanta/Logo/"; IC = KOK + "Assets/Fab/Vanta/ic/"
random.seed(3)
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
exec(open(KOK + "Araclar/vanta_kit/insanlar.py").read())
KOL_ACIKLIK = 0.18

def malz(ad, renk, puruz=0.5, metal=0.0, isima=None, guc=0.0):
    m = bpy.data.materials.new(ad); m.use_nodes = True; p = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    p.inputs["Base Color"].default_value = (*renk, 1); p.inputs["Roughness"].default_value = puruz; p.inputs["Metallic"].default_value = metal
    if isima: p.inputs["Emission Color"].default_value = (*isima, 1); p.inputs["Emission Strength"].default_value = guc
    return m
def ekran_m(dosya, guc=9.0):
    m = bpy.data.materials.new("Ekran_" + dosya); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links
    p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); t = n.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(EK + dosya + ".png", check_existing=True)
    p.inputs["Base Color"].default_value = (0.01, 0.01, 0.012, 1); p.inputs["Roughness"].default_value = 0.08
    L.new(t.outputs[0], p.inputs["Emission Color"]); p.inputs["Emission Strength"].default_value = guc
    return m
def hali(ad):
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links; p = next(x for x in n if x.type == "BSDF_PRINCIPLED")
    geo = n.new("ShaderNodeNewGeometry"); b = n.new("ShaderNodeTexBrick"); b.inputs["Scale"].default_value = 1.0; b.inputs["Brick Width"].default_value = 0.5; b.inputs["Row Height"].default_value = 0.5
    b.inputs["Mortar Size"].default_value = 0.002; b.offset = 0.0; b.inputs["Color1"].default_value = (0.03, 0.033, 0.04, 1); b.inputs["Color2"].default_value = (0.045, 0.048, 0.055, 1); b.inputs["Mortar"].default_value = (0.02, 0.02, 0.025, 1)
    L.new(geo.outputs["Position"], b.inputs["Vector"]); L.new(b.outputs["Color"], p.inputs["Base Color"])
    nz = n.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 600; L.new(geo.outputs["Position"], nz.inputs[0])
    bm = n.new("ShaderNodeBump"); bm.inputs["Strength"].default_value = 0.3; L.new(nz.outputs[0], bm.inputs["Height"]); L.new(bm.outputs[0], p.inputs["Normal"])
    p.inputs["Roughness"].default_value = 0.95; return m
def cam_m():
    m = bpy.data.materials.new("Cam"); m.use_nodes = True; p = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    p.inputs["Base Color"].default_value = (0.6, 0.68, 0.72, 1); p.inputs["Roughness"].default_value = 0.02; p.inputs["Transmission Weight"].default_value = 0.95; return m
def buzlu_m():
    m = bpy.data.materials.new("Buzlu"); m.use_nodes = True; p = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    p.inputs["Base Color"].default_value = (0.25, 0.28, 0.3, 1); p.inputs["Roughness"].default_value = 0.3; p.inputs["Transmission Weight"].default_value = 0.6; return m
M = dict(hali=hali("Hali"), duvar=malz("Duvar", (0.22, 0.225, 0.235), 0.7), tavan=malz("Tavan", (0.14, 0.142, 0.15), 0.8),
         baffle=malz("Akustik", (0.07, 0.072, 0.08), 0.95), led=malz("LED", (1, 1, 1), 0.5, isima=(1.0, 0.95, 0.88), guc=25), ledm=malz("LEDMavi", (0.2, 0.5, 1), 0.5, isima=(0.2, 0.5, 1.0), guc=12),
         masa=malz("MasaUst", (0.02, 0.021, 0.024), 0.3, 0.2), masaon=malz("MasaOn", (0.12, 0.122, 0.13), 0.45, 0.6), cerceve=malz("MonitorCerceve", (0.01, 0.01, 0.012), 0.35, 0.3),
         celik=malz("Celik", (0.04, 0.042, 0.046), 0.4, 0.9), kademe=malz("Kademe", (0.09, 0.092, 0.1), 0.6), cam=cam_m(), buzlu=buzlu_m(), ahsap=malz("Ahsap", (0.18, 0.11, 0.06), 0.45))

def kutu(ad, x0, y0, z0, x1, y1, z1, m, pah=0.0):
    me = bpy.data.meshes.new(ad); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: v.co.x = x0 + (v.co.x + 0.5) * (x1 - x0); v.co.y = y0 + (v.co.y + 0.5) * (y1 - y0); v.co.z = z0 + (v.co.z + 0.5) * (z1 - z0)
    if pah: bmesh.ops.bevel(bm, geom=list(bm.edges), offset=pah, segments=2, affect="EDGES", clamp_overlap=True)
    bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(ad, me); sc.collection.objects.link(o); me.materials.append(m); return o
def duzlem(ad, merkez, boyut, normal, m):
    bpy.ops.mesh.primitive_plane_add(size=1, location=merkez); o = bpy.context.object; o.name = ad; o.scale = (boyut[0], boyut[1], 1)
    o.rotation_euler = Vector(normal).to_track_quat("Z", "Y").to_euler(); o.data.materials.append(m); return o
def isik(ad, tip, konum, guc, renk=(1, 0.92, 0.8), yon=(0, 0, -1), aci=None, boy=0.1, sx=None, sy=None):
    l = bpy.data.lights.new(ad, tip); l.energy = guc; l.color = renk
    if tip in ("POINT", "SPOT"): l.shadow_soft_size = boy
    if tip == "SPOT" and aci: l.spot_size = math.radians(aci); l.spot_blend = 0.5
    if tip == "AREA": l.shape = "RECTANGLE"; l.size = sx or 1; l.size_y = sy or 1
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum; o.rotation_euler = Vector(yon).to_track_quat("-Z", "Y").to_euler(); return o
def gltf(yol, konum, rotz=0, boy=None, uz=None):
    once = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=yol); yeni = [o for o in bpy.data.objects if o not in once]
    for o in list(yeni):
        if o.type in ("LIGHT", "CAMERA"): bpy.data.objects.remove(o); yeni.remove(o)
    bos = bpy.data.objects.new("g", None); sc.collection.objects.link(bos)
    for o in yeni:
        if o.parent is None: o.parent = bos
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in yeni if o.type == "MESH" for c in o.bound_box]
    dz = max(p.z for p in pts) - min(p.z for p in pts); dxy = max(max(p.x for p in pts) - min(p.x for p in pts), max(p.y for p in pts) - min(p.y for p in pts))
    s = (boy / dz) if boy else (uz / dxy); bos.scale = (s,) * 3; bos.rotation_euler = (0, 0, math.radians(rotz)); bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in yeni if o.type == "MESH" for c in o.bound_box]
    cx = (max(p.x for p in pts) + min(p.x for p in pts)) / 2; cy = (max(p.y for p in pts) + min(p.y for p in pts)) / 2; zm = min(p.z for p in pts)
    bos.location = (konum[0] - cx, konum[1] - cy, konum[2] - zm); return bos

# ------------------------------------------------------------------ kabuk: 20 × 15 × 4,2
X0, X1, Y0, Y1, H = 0.0, 20.0, 9.0, 24.0, 4.2
kutu("Doseme", X0, Y0, -0.1, X1, Y1, 0, M["hali"])
kutu("Tavan", X0, Y0, H, X1, Y1, H + 0.1, M["tavan"])
kutu("DuvarBati", X0 - 0.2, Y0, 0, X0, Y1, H, M["duvar"])
kutu("DuvarGuney", X0, Y0 - 0.2, 0, X1, Y0, H, M["duvar"])
for x in (6.0, 14.0): kutu(f"Kolon{x}", x - 0.3, Y0, 0, x + 0.3, Y0 + 0.4, H, M["duvar"])
# kuzey: koyu giydirme cam (gece limanı) — dikmeler + cam + dışarıda liman ışıkları
for x in range(0, 21, 2): kutu(f"Dikme{x}", x - 0.04, Y1 - 0.05, 0, x + 0.04, Y1 + 0.1, H, M["celik"])
kutu("BantAlt", X0, Y1 - 0.05, 0, X1, Y1 + 0.1, 0.45, M["celik"]); kutu("BantUst", X0, Y1 - 0.05, H - 0.4, X1, Y1 + 0.1, H, M["celik"])
duzlem("KuzeyCam", ((X0 + X1) / 2, Y1 + 0.04, (0.45 + H - 0.4) / 2), (X1 - X0, H - 0.85), (0, -1, 0), M["cam"])
dis = malz("DisGece", (0.0, 0.0, 0.0), 1.0, isima=(0.02, 0.04, 0.09), guc=1.0); duzlem("DisGokyuzu", (10, Y1 + 120, 30), (500, 120), (0, -1, 0), dis)
sl = malz("LimanIsik", (1, 0.7, 0.4), 0.5, isima=(1.0, 0.65, 0.35), guc=30)
for i in range(60):
    x = random.uniform(-150, 170); y = Y1 + random.uniform(40, 110); z = random.uniform(0.5, 6) if random.random() < 0.7 else random.uniform(10, 40)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=random.uniform(0.15, 0.4), location=(x, y, z), segments=8, ring_count=6); bpy.context.object.data.materials.append(sl)
# doğu: buzlu cam bölme (koridor) + üstünde VANTA mührü
for y in range(9, 25, 3): kutu(f"BolmeDikme{y}", X1 - 0.04, y - 0.04, 0, X1 + 0.04, y + 0.04, H, M["celik"])
duzlem("DoguBuzlu1", (X1, (Y0 + 10.0) / 2, H / 2), (10.0 - Y0, H), (-1, 0, 0), M["buzlu"]); duzlem("DoguBuzlu2", (X1, (11.4 + Y1) / 2, H / 2), (Y1 - 11.4, H), (-1, 0, 0), M["buzlu"])
duzlem("DoguBuzluLento", (X1, 10.7, (2.3 + H) / 2), (1.4, H - 2.3), (-1, 0, 0), M["buzlu"])   # koridora kapı (y 10–11,4)
tab = bpy.data.materials.new("Muhur"); tab.use_nodes = True; tn = tab.node_tree.nodes; tp = next(x for x in tn if x.type == "BSDF_PRINCIPLED")
tt = tn.new("ShaderNodeTexImage"); tt.image = bpy.data.images.load(LOGO + "tabela_renk.png"); tab.node_tree.links.new(tt.outputs[0], tp.inputs["Base Color"]); tab.node_tree.links.new(tt.outputs[1], tp.inputs["Alpha"])
tp.inputs["Metallic"].default_value = 0.7; tp.inputs["Roughness"].default_value = 0.3
duzlem("DuvarMuhur", (10.0, Y0 + 0.02, 2.9), (1.6, 1.6), (0, 1, 0), tab); isik("MuhurSpot", "SPOT", (10, Y0 + 1.4, H - 0.1), 120, (1, 0.9, 0.75), yon=(0, -0.6, -1), aci=30)
harf = bpy.data.materials.new("Harf"); harf.use_nodes = True; hn = harf.node_tree.nodes; hp = next(x for x in hn if x.type == "BSDF_PRINCIPLED")
ht = hn.new("ShaderNodeTexImage"); ht.image = bpy.data.images.load(LOGO + "harf_renk.png"); harf.node_tree.links.new(ht.outputs[0], hp.inputs["Base Color"]); harf.node_tree.links.new(ht.outputs[1], hp.inputs["Alpha"]); hp.inputs["Metallic"].default_value = 1.0
o = duzlem("DuvarYazi", (10.0, Y0 + 0.02, 1.8), (2.6, 2.6 * 640 / 4096 / 0.875), (0, 1, 0), harf)
# dünya saatleri (güney duvarı, LED)
saat_m = malz("SaatLED", (0.9, 0.2, 0.15), 0.5, isima=(1, 0.15, 0.1), guc=8)
for i, sh in enumerate(("VELLMAR", "LONDON", "NEW YORK", "DUBAI", "TOKYO")):
    kutu(f"Saat{i}", 13.5 + i * 1.2, Y0 + 0.01, 3.3, 14.4 + i * 1.2, Y0 + 0.04, 3.65, M["cerceve"], 0.01); kutu(f"SaatYuz{i}", 13.6 + i * 1.2, Y0 + 0.045, 3.38, 14.3 + i * 1.2, Y0 + 0.05, 3.58, saat_m)

# ------------------------------------------------------------------ VİDEO DUVARI (batı, 4 × 3 panel, ince çerçeve)
icerik = ["iha1", "harita1", "harita1", "cctv_izgara", "pano", "harita1", "harita1", "yuz", "harita2", "bekleme", "iha2", "veri2"]
VW, VH, vz0 = 12.0, 3.2, 0.7; pw, ph = VW / 4, VH / 3
kutu("VideoDuvarArka", X0, 16.5 - VW / 2 - 0.1, vz0 - 0.1, X0 + 0.15, 16.5 + VW / 2 + 0.1, vz0 + VH + 0.1, M["cerceve"])
# ortadaki 2×2: tek büyük harita (dört panel birleşik görünür)
for i in range(4):
    for j in range(3):
        k = icerik[j * 4 + i]; yc = 16.5 - VW / 2 + pw * (i + 0.5); zc = vz0 + ph * (j + 0.5)
        if k == "harita1":
            continue
        duzlem(f"Panel{i}{j}", (X0 + 0.16, yc, zc), (pw - 0.025, ph - 0.025), (1, 0, 0), ekran_m(k))
duzlem("PanelHaritaBuyuk", (X0 + 0.16, 16.5, vz0 + ph * 1.5), (pw * 2 - 0.025, ph * 2 - 0.025), (1, 0, 0), ekran_m("harita1"))   # 2×2 harita
for i in (1, 2, 3): kutu(f"BezelD{i}", X0 + 0.16, 16.5 - VW / 2 + pw * i - 0.012, vz0, X0 + 0.17, 16.5 - VW / 2 + pw * i + 0.012, vz0 + VH, M["cerceve"]) if i != 2 else None
isik("VideoDuvarIsigi", "AREA", (X0 + 0.6, 16.5, vz0 + VH / 2), 900, (0.55, 0.75, 1.0), yon=(1, 0, 0), sx=VW, sy=VH)

# ------------------------------------------------------------------ KADEMELİ KONSOL SIRALARI (3 sıra × 4 istasyon) + süpervizör
istasyon_icerik = ["pano", "harita1", "cctv_izgara", "iha1", "yuz", "harita2", "veri1", "iha2", "cctv_izgara", "pano", "harita1", "veri2"]
koltuk_yol = IC + "deri_koltuk/deri_koltuk.glb"
kisiler = ["Business_Male_02", "Business_Female_02", "Male_Adult_06", "Business_Male_02", "Female_Adult_04", "Business_Female_02", "Male_Adult_12", "Business_Male_02"]   # merkez personeli: iş kıyafeti
ki = 0
for sira, (xr, zr) in enumerate(((5.0, 0.0), (9.0, 0.3), (13.0, 0.6))):
    if zr > 0: kutu(f"Kademe{sira}", xr - 1.6, Y0 + 1.2, 0, X1 - 0.6 if sira == 2 else xr + 2.4, Y1 - 1.2, zr, M["kademe"]); kutu(f"KademeLed{sira}", xr - 1.62, Y0 + 1.2, zr - 0.03, xr - 1.6, Y1 - 1.2, zr - 0.01, M["ledm"])
    kutu(f"KonsolUst{sira}", xr - 0.45, 10.6, zr + 0.74, xr + 0.45, 22.4, zr + 0.78, M["masa"], 0.01)
    kutu(f"KonsolOn{sira}", xr - 0.45, 10.6, zr, xr - 0.38, 22.4, zr + 0.74, M["masaon"])
    for k in range(4):
        yc = 12.0 + k * 2.8; idx = sira * 4 + k
        for m_ in range(3):   # üç monitör, hafif kavisli dizilim
            dy = (m_ - 1) * 0.62; ac = (m_ - 1) * 18
            n = Vector((-math.cos(math.radians(ac)), math.sin(math.radians(ac)) * 0.0 - math.sin(math.radians(ac)), 0)).normalized()
            c = Vector((xr - 0.18 + abs(m_ - 1) * 0.08, yc + dy, zr + 1.12))
            kutu(f"MonAyak{sira}{k}{m_}", c.x + 0.08, c.y - 0.03, zr + 0.78, c.x + 0.12, c.y + 0.03, c.z - 0.1, M["celik"])
            fr = duzlem(f"MonCerceve{sira}{k}{m_}", c + Vector((0.012, 0, 0)), (0.62, 0.38), (-1, 0, 0), M["cerceve"]); fr.rotation_euler[2] += math.radians(-ac)
            sc_ = duzlem(f"Mon{sira}{k}{m_}", c, (0.59, 0.35), (-1, 0, 0), ekran_m(istasyon_icerik[(idx + m_) % len(istasyon_icerik)], 4.0)); sc_.rotation_euler[2] += math.radians(-ac)
        gltf(koltuk_yol, (xr + 0.55, yc, zr), 270 + random.uniform(-15, 15), boy=1.15)   # model önü ters: +180
        isik(f"MasaSpot{sira}{k}", "SPOT", (xr + 0.2, yc, H - 0.15), 60, (1, 0.88, 0.7), aci=50, boy=0.05)
        if random.random() < 0.75:   # operatör (ayakta / eğilmiş duruş)
            insan(kisiler[ki % len(kisiler)], (xr + 0.75, yc + random.uniform(-0.3, 0.3), zr), -90 + random.uniform(-20, 20), "dur", kayit=False)
            npc_kaydet("rb", kisiler[ki % len(kisiler)], (xr + 0.62, yc, zr), -90, "otur"); ki += 1   # oyunda koltuğunda oturur, ekranlara bakar
# süpervizör masası (arka, yükseltilmiş)
kutu("SupervizorPlatform", 15.8, 13.0, 0, 19.2, 20.0, 0.9, M["kademe"]); kutu("SupervizorMasa", 16.4, 14.0, 1.64, 17.4, 19.0, 1.68, M["ahsap"], 0.01)
for k in range(5): duzlem(f"SupMon{k}", (16.5, 14.6 + k * 0.95, 2.05), (0.85, 0.5), (-1, 0, 0), ekran_m(istasyon_icerik[k], 4.0))
insan("Male_Adult_12", (17.9, 16.2, 0.9), -90, "dur")   # vardiya amiri

# ------------------------------------------------------------------ tavan: akustik baffle + doğrusal LED + ince hava kanalı
for x in range(2, 20, 3): kutu(f"Baffle{x}", x - 0.02, Y0 + 0.5, H - 0.35, x + 0.02, Y1 - 0.5, H, M["baffle"])
for x in (3.0, 7.0, 11.0, 15.0, 19.0):
    kutu(f"Led{x}", x - 0.04, Y0 + 1, H - 0.45, x + 0.04, Y1 - 1, H - 0.42, M["led"])
    isik(f"LedAlan{x}", "AREA", (x, (Y0 + Y1) / 2, H - 0.5), 160, (1, 0.93, 0.85), sx=0.15, sy=Y1 - Y0 - 2)

# ------------------------------------------------------------------ kamera, ışık, render
w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.01, 0.012, 0.02, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 0.3
KAM = {"genel": ((19.4, 22.6, 2.35), (0.0, 15.8, 2.0), 22), "operator": ((17.6, 10.4, 2.7), (2.0, 17.5, 1.6), 26), "duvar": ((8.5, 16.5, 1.7), (0.0, 16.5, 2.3), 24),
       "supervizor": ((18.6, 18.8, 2.6), (8.0, 14.0, 1.2), 22)}
p, h, lens = KAM[KAMERA]
cd = bpy.data.cameras.new("K"); cd.lens = lens; co = bpy.data.objects.new("K", cd); sc.collection.objects.link(co); co.location = p
co.rotation_euler = (Vector(h) - Vector(p)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"
sc.render.resolution_x = GEN; sc.render.resolution_y = int(GEN * 9 / 16)
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = 0.5
# ------------------------------------------------------------------ yaşanmışlık: Poly Haven CC0 eşyalar
PHM = KOK + "Assets/Bodycam/Hazir/PolyHaven/"
def esya(ad, konum, rotz=0, boy=None, uz=None):
    yol = PHM + f"{ad}/{ad}.gltf"
    return gltf(yol, konum, rotz, boy=boy, uz=uz) if os.path.exists(yol) else None
random.seed(41)
for sira, (xr, zr) in enumerate(((5.0, 0.0), (9.0, 0.3), (13.0, 0.6))):
    for k in range(4):
        yc = 12.0 + k * 2.8; r_ = random.random()
        esya("office_notepads", (xr + 0.2, yc + 0.45, zr + 0.78), random.uniform(-30, 30), uz=0.28)
        if r_ < 0.4: esya("binder_notebook", (xr + 0.1, yc - 0.55, zr + 0.78), random.uniform(60, 120), uz=0.3)
        elif r_ < 0.6: esya("classic_laptop", (xr + 0.15, yc - 0.5, zr + 0.78), 90, uz=0.34)
for (x, y) in ((0.8, 9.7), (19.2, 23.3), (19.2, 9.7)): esya("potted_plant_02", (x, y, 0), random.uniform(0, 360), boy=1.3)
esya("korean_fire_extinguisher_01", (19.6, 22.2, 0), 180, boy=0.6); esya("fire_alarm", (19.95, 22.2, 1.4), 90, boy=0.15)
esya("potted_plant_04", (16.6, 18.6, 1.68), 0, boy=0.3)   # süpervizör masası
exec(open(KOK + "Araclar/vanta_kit/gercekcilik.py").read())   # fotoğraf dokular + kir/aşınma
exec(open(KOK + "Araclar/vanta_kit/disa_aktar.py").read())
sc.render.filepath = CIKTI; bpy.ops.render.render(write_still=True); print("@@BITTI", CIKTI)
