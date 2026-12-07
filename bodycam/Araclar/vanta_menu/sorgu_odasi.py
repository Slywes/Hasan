"""Açılış sinematiği — SORGU ODASI seti + Çekim 1 (lamba, masa, kelepçe, "TERION INTERACTIVE presents").
Süre müziğe bağlı: çekim 1, müziğin davul girişine (9.756 sn ≈ kare 234) kadar sürer.
blender -b --factory-startup -P sorgu_odasi.py -- <cikti.blend> [ornek=64]"""
import bpy, sys, math, json
from mathutils import Vector, Matrix
A = sys.argv[sys.argv.index("--") + 1:]; OUT = A[0]; ORNEK = int(A[1]) if len(A) > 1 else 64
KOK = "/home/user/Hasan/bodycam/"; DOK = KOK + "Assets/Bodycam/Dokular/"; FPS = 24
MH = json.load(open(KOK + "Assets/Vanta/Muzik/manhattan_shadows_harita.json")); OLCU = 4 * MH["vurus_sn"]
DAVUL = 9.756; T1 = int(round(16.2 * FPS)); SON = int(round(51.0 * FPS))                          # tek plan: açılış + Deniz girer, oturur; davul (9.756 sn) yüzü ışığa girer
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
sc.render.fps = FPS; sc.frame_start = 1; sc.frame_end = SON

def doku_malz(ad, klasor, olcek=1.0, renk_carp=1.0, puruz_ek=0.0):
    m = bpy.data.materials.new(ad); nt = m.node_tree; L = nt.links; p = nt.nodes["Principled BSDF"]
    tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (olcek,) * 3; L.new(tc.outputs["Object"], mp.inputs["Vector"])
    def img(tur, renkli):
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(f"{DOK}{klasor}/{klasor}_{tur}.jpg"); t.projection = "BOX"; t.projection_blend = 0.2
        if not renkli: t.image.colorspace_settings.name = "Non-Color"
        L.new(mp.outputs[0], t.inputs["Vector"]); return t
    r = img("renk", True); hsv = nt.nodes.new("ShaderNodeHueSaturation"); hsv.inputs["Value"].default_value = renk_carp; hsv.inputs["Saturation"].default_value = 0.45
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
duvar = doku_malz("Duvar", "concrete_wall_006", 0.5, 0.42, 0.05)
tavan = doku_malz("Tavan", "ceiling_interior", 0.7, 0.35)
duzlem("Zemin", (GX, GY), (0, 0, 0), (0, 0, 0), zemin)
duzlem("Tavan", (GX, GY), (0, 0, YUK), (math.pi, 0, 0), tavan)
duzlem("DuvarArka", (GX, YUK), (0, GY / 2, YUK / 2), (math.radians(90), 0, 0), duvar)
duzlem("DuvarOn", (GX, YUK), (0, -GY / 2, YUK / 2), (math.radians(-90), 0, 0), duvar)
KY0, KY1, KH = -2.05, -1.15, 2.05     # kapı boşluğu (y aralığı, yükseklik)
def sol_parca(ad, y0, y1, z0, z1): duzlem(ad, (y1 - y0, z1 - z0), (-GX / 2, (y0 + y1) / 2, (z0 + z1) / 2), (math.radians(90), 0, math.radians(-90)), duvar)
sol_parca("DuvarSol1", KY1, GY / 2, 0, YUK); sol_parca("DuvarSol2", -GY / 2, KY0, 0, YUK); sol_parca("DuvarSolUst", KY0, KY1, KH, YUK)
kapi_m = duz_malz("Kapi", (0.16, 0.17, 0.17), 0.55, 0.6)
kmen = bpy.data.objects.new("KapiMenteşe", None); sc.collection.objects.link(kmen); kmen.location = (-GX / 2 + 0.02, KY0, 0)
kapi = kutu("Kapi", (0.045, KY1 - KY0, KH), (-GX / 2 + 0.02, (KY0 + KY1) / 2, KH / 2), kapi_m); kapi.parent = kmen; kapi.location = (0, (KY1 - KY0) / 2, KH / 2)
for f, a in ((1, 0), (int(2.4 * FPS), 0), (int(3.3 * FPS), -100), (SON, -104)): kmen.rotation_euler.z = math.radians(a); kmen.keyframe_insert("rotation_euler", frame=f)
kutu("Koridor", (3.0, 0.05, YUK), (-GX / 2 - 1.5, KY0 - 0.6, YUK / 2), duvar); kutu("Koridor2", (3.0, 0.05, YUK), (-GX / 2 - 1.5, KY1 + 0.6, YUK / 2), duvar)
kutu("KoridorZemin", (3.0, 2.2, 0.02), (-GX / 2 - 1.5, (KY0 + KY1) / 2, -0.01), zemin); kutu("KoridorDuvar", (0.05, 2.2, YUK), (-GX / 2 - 2.6, (KY0 + KY1) / 2, YUK / 2), duvar)
kl = bpy.data.lights.new("KoridorIsik", "AREA"); kl.energy = 120; kl.color = (0.75, 0.85, 1.0); kl.size = 1.2
ko = bpy.data.objects.new("KoridorIsik", kl); sc.collection.objects.link(ko); ko.location = (-GX / 2 - 1.2, (KY0 + KY1) / 2, YUK - 0.15)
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
for o in masa:
    if o.type == "MESH":
        for m in o.data.materials:
            pp = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None) if m else None
            if pp:
                ci = pp.inputs["Base Color"]; mx_ = m.node_tree.nodes.new("ShaderNodeMix"); mx_.data_type = "RGBA"; mx_.blend_type = "MULTIPLY"; mx_.inputs["Factor"].default_value = 1
                mx_.inputs["B"].default_value = (0.5, 0.5, 0.52, 1)
                if ci.is_linked: m.node_tree.links.new(ci.links[0].from_socket, mx_.inputs["A"])
                else: mx_.inputs["A"].default_value = ci.default_value
                m.node_tree.links.new(mx_.outputs["Result"], ci)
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
sp = bpy.data.lights.new("LambaSpot", "SPOT"); sp.energy = 520; sp.color = (1.0, 0.8, 0.55); sp.spot_size = math.radians(62); sp.spot_blend = 0.45; sp.shadow_soft_size = 0.04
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
alan("AynaSoguk", (GX / 2 - 0.1, 0.2, 1.6), (-1, 0, 1.0), 9, (0.55, 0.7, 1.0), 1.6)
alan("Kontur", (-1.6, 2.2, 2.4), (0, 0, 0.8), 40, (0.6, 0.72, 1.0), 1.2)
alan("DuvarSicak", (0, -0.6, 1.2), (0, 2.5, 1.4), 7, (1.0, 0.78, 0.55), 2.5)   # lambanın duvara sektirdiği sıcak ışık
# hacimsel pus (lamba huzmesi görünsün)
pus = bpy.data.materials.new("Pus"); nt = pus.node_tree; nt.nodes.remove(nt.nodes["Principled BSDF"]); vs = nt.nodes.new("ShaderNodeVolumeScatter")
vs.inputs["Density"].default_value = 0.035; vs.inputs["Anisotropy"].default_value = 0.7; nt.links.new(vs.outputs[0], nt.nodes["Material Output"].inputs["Volume"])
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
# ---------------------------------------------------------------- Deniz "Dusty": koridordan topallayarak girer, sandalyeye oturur (kesmesiz)
KD = KOK + "Assets/Fab/Vanta/karakter/kadro/"; AN = KOK + "Assets/Fab/Vanta/sinematik/anim/"
with bpy.data.libraries.load(KD + "dusty_sivil.blend", link=False) as (src, dst): dst.objects = list(src.objects)
dobj = [o for o in dst.objects if o is not None]
for o in dobj: sc.collection.objects.link(o)
# uzatılmış boynun arkası ceket yakasının dışına taşıyordu (ensede ten yaması): arka boyun köşelerini yakanın içine çek
for o in [o for o in dobj if o.type == "MESH" and "face" in o.name.lower()]:
    Mi = o.matrix_world.inverted(); n = 0
    for v in o.data.vertices:
        w = o.matrix_world @ v.co
        if w.z < 1.56 and w.y > 0.02:
            k = min(1.0, (1.56 - w.z) / 0.06); hedef = min(w.y, 0.05)
            w.y = w.y + (hedef - w.y) * k; v.co = Mi @ w; n += 1
    print("@@ENSE_CEK", o.name, n, o.data.shape_keys is not None)
arm = next(o for o in dobj if o.type == "ARMATURE"); kok = bpy.data.objects.new("DustyKok", None); sc.collection.objects.link(kok)
for o in [o for o in dobj if o.parent is None]:
    o.location.x -= arm.location.x; o.location.y -= arm.location.y; o.parent = kok
def cene_anahtari(objs):
    """yüz ve ağız içi meshlerine 'CeneAc' şekil anahtarı: ağız hattının altındaki köşeler çene ekseni etrafında aşağı döner"""
    agiz = next((o for o in objs if o.type == "MESH" and "mouth" in o.name.lower()), None); yuz = next((o for o in objs if o.type == "MESH" and "face" in o.name.lower()), None)
    if not (agiz and yuz): print("@@CENE yok"); return []
    bpy.context.view_layer.update()
    pa = [agiz.matrix_world @ v.co for v in agiz.data.vertices]; mx = sum(p.x for p in pa) / len(pa); my = min(p.y for p in pa); mz = sum(p.z for p in pa) / len(pa)
    piv = Vector((mx, my + 0.09, mz + 0.018)); ACI = 24     # çene ekseni (kulak önü), en geniş açılma 24°
    for o, tum in ((yuz, False), (agiz, True)):
        if not o.data.shape_keys: o.shape_key_add(name="Temel")
        k = o.shape_key_add(name="CeneAc"); M = o.matrix_world; Mi = M.inverted()
        for i, v in enumerate(o.data.vertices):
            p = M @ v.co
            def yum(a, b, x): t = min(1, max(0, (x - a) / (b - a))); return t * t * (3 - 2 * t)
            if tum: w = yum(mz + 0.004, mz - 0.006, p.z)
            else:   # alt dudak + çene ucu + çene altı: ağız hattının altında tam, yanaklara/kulağa doğru yumuşak sönüm
                w = yum(mz + 0.002, mz - 0.010, p.z) * (1 - yum(0.045, 0.085, abs(p.x - mx))) * (1 - yum(0.075, 0.115, p.y - my))
            if w > 0: k.data[i].co = Mi @ (piv + (Matrix.Rotation(math.radians(ACI * w), 4, "X") @ (p - piv)))
    print("@@CENE tamam", round(mz, 3)); return [yuz, agiz]
from mathutils import Matrix
CENE = cene_anahtari(dobj)
for o in dobj:
    if o.type != "MESH" or o.name.startswith("KAFA_"): continue
    for m in o.data.materials:
        if not m: continue
        nt = m.node_tree; pp = next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None); ci = pp.inputs["Base Color"] if pp else None
        if not ci or not ci.is_linked: continue
        kay = ci.links[0].from_socket; sep = nt.nodes.new("ShaderNodeSeparateColor"); nt.links.new(kay, sep.inputs[0])
        fark = nt.nodes.new("ShaderNodeMath"); fark.operation = "SUBTRACT"; nt.links.new(sep.outputs[0], fark.inputs[0]); nt.links.new(sep.outputs[2], fark.inputs[1])
        msk = nt.nodes.new("ShaderNodeMapRange"); msk.inputs["From Min"].default_value = 0.06; msk.inputs["From Max"].default_value = 0.16; nt.links.new(fark.outputs[0], msk.inputs["Value"])
        hsv = nt.nodes.new("ShaderNodeHueSaturation"); hsv.inputs["Saturation"].default_value = 0.78; hsv.inputs["Value"].default_value = 1.85; nt.links.new(kay, hsv.inputs["Color"])
        mx_ = nt.nodes.new("ShaderNodeMix"); mx_.data_type = "RGBA"; nt.links.new(msk.outputs[0], mx_.inputs["Factor"]); nt.links.new(kay, mx_.inputs["A"]); nt.links.new(hsv.outputs[0], mx_.inputs["B"])
        nt.links.new(mx_.outputs["Result"], ci); print("@@TEN_ESLE", m.name)
for ad in ("sivil_yuru", "sivil_masa"):
    with bpy.data.libraries.load(AN + ad + ".blend") as (src, dst): dst.actions = [ad]
for pb in arm.pose.bones: pb.rotation_mode = "QUATERNION"
arm.animation_data_create(); YUR0, YUR1, OT0 = int(3.0 * FPS), int(7.3 * FPS), int(7.0 * FPS)
t1 = arm.animation_data.nla_tracks.new(); s1 = t1.strips.new("yuru", YUR0, bpy.data.actions["sivil_yuru"]); s1.action_frame_start = 2; s1.action_frame_end = 61; s1.repeat = (OT0 + 30 - YUR0) / 59.0   # yürüyüş döngüsü 59 kare; tekrarla (sonrası bağlama pozu)
s1.extrapolation = "HOLD"
t2 = arm.animation_data.nla_tracks.new(); s2 = t2.strips.new("otur", OT0, bpy.data.actions["sivil_masa"]); s2.action_frame_start = 12; s2.action_frame_end = 12 + (SON - OT0)   # ilk kareler bağlama pozu, atla
s2.blend_in = 34; s2.extrapolation = "HOLD_FORWARD"; s1.blend_out = 20   # yürüyüş yavaşça söner, oturma uzun harmanla girer
# kök yolu: koridor → kapı → sandalyenin önü → dönüp sandalyeye (yüz +y, masaya)
SANDALYE = (0.0, -0.93)
# sandalye çekik durur (arkalıktan geçmesin); oturunca masaya doğru çekilir
SKOK = bpy.data.objects.new("SandalyeDustyKok", None); bpy.context.scene.collection.objects.link(SKOK)
for o in [o for o in bpy.data.objects if o.name.startswith("SandalyeDusty") and o is not SKOK]: o.parent = SKOK; o.matrix_parent_inverse = Matrix.Translation((0, 0.85, 0))
for f, dy, rz in ((1, -0.26, 12), (OT0 + 22, -0.26, 4), (OT0 + 36, 0.0, 0)):
    SKOK.location = (0, -0.85 + dy, 0); SKOK.rotation_euler = (0, 0, math.radians(rz)); SKOK.keyframe_insert("location", frame=f); SKOK.keyframe_insert("rotation_euler", frame=f)
YOL = [(1, (-GX / 2 - 1.2, -1.6), 90), (YUR0, (-GX / 2 - 1.2, -1.6), 90), (int(4.3 * FPS), (-GX / 2 + 0.3, -1.55), 90),
       (int(6.1 * FPS), (-0.62, -1.22), 70), (OT0, (-0.42, -1.12), 120), (OT0 + 22, (0.0, -1.19), 180), (OT0 + 36, SANDALYE, 180), (T1, SANDALYE, 180), (SON, SANDALYE, 180)]
for f, (x, y), yon in YOL:
    kok.location = (x, y, 0); kok.rotation_euler = (0, 0, math.radians(yon)); kok.keyframe_insert("location", frame=f); kok.keyframe_insert("rotation_euler", frame=f)
# ---------------------------------------------------------------- SORGUCU: yüzü karanlıkta; koridordan girer, karşıya oturur
with bpy.data.libraries.load(KD + "sorgucu.blend", link=False) as (src, dst): dst.objects = list(src.objects)
sobj = [o for o in dst.objects if o is not None and o.type in ("MESH", "ARMATURE", "EMPTY")]
for o in sobj: sc.collection.objects.link(o)
sarm = next(o for o in sobj if o.type == "ARMATURE"); skok = bpy.data.objects.new("SorgucuKok", None); sc.collection.objects.link(skok)
for o in [o for o in sobj if o.parent is None]:
    o.location.x -= sarm.location.x; o.location.y -= sarm.location.y; o.parent = skok
for ad in ("sorgucu_yuru", "sorgucu_otur"):
    with bpy.data.libraries.load(AN + ad + ".blend") as (src, dst): dst.actions = [ad]
for pb in sarm.pose.bones: pb.rotation_mode = "QUATERNION"
sarm.animation_data_create(); SY0, SOT = int(16.6 * FPS), int(20.0 * FPS)
u1 = sarm.animation_data.nla_tracks.new(); a1 = u1.strips.new("yuru", SY0, bpy.data.actions["sorgucu_yuru"]); a1.action_frame_start = 2; a1.action_frame_end = 31; a1.repeat = (SOT + 30 - SY0) / 29.0; a1.extrapolation = "HOLD"
u2 = sarm.animation_data.nla_tracks.new(); a2 = u2.strips.new("otur", SOT, bpy.data.actions["sorgucu_otur"]); a2.action_frame_start = 12; a2.action_frame_end = 12 + (SON - SOT); a2.blend_in = 32; a2.extrapolation = "HOLD_FORWARD"; a1.blend_out = 18
SSAND = (0.0, 0.92)
SYOL = [(1, (-GX / 2 - 1.6, -1.6), 90), (SY0, (-GX / 2 - 1.6, -1.6), 90), (int(17.8 * FPS), (-GX / 2 + 0.4, -1.5), 60), (int(19.3 * FPS), (-0.7, 0.5), 15),
        (SOT, (-0.2, 1.15), -20), (SOT + 22, SSAND, 0), (SON, SSAND, 0)]
for f, (x, y), yon in SYOL:
    skok.location = (x, y, 0); skok.rotation_euler = (0, 0, math.radians(yon)); skok.keyframe_insert("location", frame=f); skok.keyframe_insert("rotation_euler", frame=f)
golge_k = bpy.data.collections.new("SorgucuGolge")
for o in sobj:
    if o.type == "MESH": golge_k.objects.link(o)
for ln in ("LambaSpot", "LambaYayilim", "DuvarSicak", "AynaSoguk"):   # yalnız arka kontur kalır → siluet
    lo = bpy.data.objects.get(ln)
    if lo and hasattr(lo, "light_linking"):
        lo.light_linking.receiver_collection = golge_k
        for co in golge_k.collection_objects: co.light_linking.link_state = "EXCLUDE"
# dolaylı ışık (masadan/pustan sekme) yüzü yine aydınlatıyordu: sorgucunun ten rengini koyulaştır → yüz gölgede kalır
for o in sobj:
    if o.type != "MESH": continue
    for m in o.data.materials:
        if not m or not m.name.endswith("_head"): continue
        nt = m.node_tree; bs = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"); gi = bs.inputs["Base Color"]
        mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 1.0; mx.inputs["B"].default_value = (0.22, 0.2, 0.2, 1)
        if gi.is_linked: nt.links.new(gi.links[0].from_socket, mx.inputs["A"])
        else: mx.inputs["A"].default_value = gi.default_value
        nt.links.new(mx.outputs["Result"], gi); bs.inputs["Specular IOR Level"].default_value = 0.2
print("@@ISIK_BAGLAMA", hasattr(bpy.data.objects["LambaSpot"], "light_linking"))
# ---------------------------------------------------------------- konuşma zaman çizelgesi (sn): (konuşan, başlangıç, süre, metin)
REPLIK = [("S", 21.3, "Your name."), ("D", 23.2, "Deniz Aksoy."), ("S", 25.2, "Call sign."), ("D", 27.0, "Dusty."),
          ("S", 30.3, "No one on your team is alive, Mr. Aksoy."), ("S", 33.2, "And your signature is on every one of their files."),
          ("D", 37.6, "I didn't sign those."), ("S", 40.0, "Then tell me. Where did it all begin?"),
          ("D", 44.2, "In a sandstorm."), ("D", 46.6, "The man who gave me that name... saved my life out there.")]   # ElevenLabs İngilizce (Sorgucu=Eric, Deniz=Callum); zamanlar replikler.json ile aynı
# ağız: İngilizce seslendirmenin genlik zarfından (Assets/Vanta/Ses/Acilis/replikler.json) — gerçek kayıt gelince aynı şekilde
RJ = json.load(open(KOK + "Assets/Vanta/Ses/Acilis/replikler.json"))
for o in CENE:
    kb = o.data.shape_keys.key_blocks["CeneAc"]; kb.value = 0; kb.keyframe_insert("value", frame=1)
    for r in RJ:
        if r["kim"] != "D": continue
        f0 = int(r["bas"] * FPS)
        zr = r["zarf24"]; zr = [(zr[max(0, j - 1)] + 2 * zr[j] + zr[min(len(zr) - 1, j + 1)]) / 4 for j in range(len(zr))]   # yumuşat (titremesin)
        for j, z in enumerate(zr):
            kb.value = min(0.75, (z ** 0.7) * 0.6) if z > 0.05 else 0.0; kb.keyframe_insert("value", frame=f0 + j)
        kb.value = 0; kb.keyframe_insert("value", frame=f0 + len(r["zarf24"]) + 2)
# dosya: sorgucu masaya sürer (30.0 sn)
dobj_dosya = bpy.data.objects["Dosya"]
for f, (x, y) in ((1, (-0.32, 0.05)), (int(29.6 * FPS), (-0.32, 0.05)), (int(30.4 * FPS), (-0.05, -0.28))):
    dobj_dosya.location.x, dobj_dosya.location.y = x, y; dobj_dosya.keyframe_insert("location", frame=f)
# ---------------------------------------------------------------- kamera: tek plan — karşı köşeden geniş, Deniz'i izleyerek yüzüne süzülür
cd = bpy.data.cameras.new("K1"); cam = bpy.data.objects.new("K1", cd); sc.collection.objects.link(cam); sc.camera = cam; cd.lens = 35
cd.dof.use_dof = True; cd.dof.aperture_fstop = 4.0
hedef = bpy.data.objects.new("K1Hedef", None); sc.collection.objects.link(hedef)
tr = cam.constraints.new("TRACK_TO"); tr.target = hedef; tr.track_axis = "TRACK_NEGATIVE_Z"; tr.up_axis = "UP_Y"; cd.dof.focus_object = hedef
MERKEZ = (0.0, -0.9)
def kutup(aci, r, z): return (MERKEZ[0] + r * math.sin(math.radians(aci)), MERKEZ[1] + r * math.cos(math.radians(aci)), z)
# kamera sürekli döner (orbit) ve yaklaşır: kesme yok
KAM = [(1, kutup(38, 3.25, 2.15)), (int(3.2 * FPS), kutup(42, 3.0, 2.0)), (int(5.5 * FPS), kutup(58, 2.4, 1.75)),
       (OT0 + 22, kutup(80, 1.45, 1.42)),                 # oturdu: kamera yanında
       (int(DAVUL * FPS), kutup(28, 1.12, 1.34)),         # etrafında dönerek önüne gelir
       (int(12.5 * FPS), kutup(4, 1.0, 1.3)), (T1, kutup(-8, 0.95, 1.29)),
       (int(18.8 * FPS), kutup(-48, 2.0, 1.55)),          # geri çekilir: kapıdan sorgucu girer
       (int(21.0 * FPS), (-0.62, -1.78, 1.45)),            # Deniz'in omzunun üstünden sorgucuya
       (int(24.4 * FPS), (-0.5, -1.72, 1.42)),
       (int(27.0 * FPS), (0.52, 1.62, 1.45)),              # sorgucunun omzunun üstünden Deniz'e (masanın etrafında yay)
       (int(30.0 * FPS), (1.25, 0.55, 1.55)),              # dosya sürülürken yandan
       (int(35.5 * FPS), (1.05, -0.35, 1.38)),
       (int(38.6 * FPS), (0.72, -0.62, 1.3)),              # Deniz yakın profil
       (int(41.6 * FPS), (-0.48, -1.62, 1.4)),             # tekrar Deniz'in arkasından sorgucuya
       (int(43.6 * FPS), None),                             # saate iner (bilek konumuna göre aşağıda doldurulur)
       (int(47.5 * FPS), (0.42, 0.05, 1.3)), (SON, (0.36, -0.08, 1.29))]   # yüzüne yükselir
KAM_SAAT_F = int(43.6 * FPS)
for f, kp in KAM:
    if kp is None: continue
    cam.location = kp; cam.keyframe_insert("location", frame=f)
# lens: açılışta geniş; Deniz yürürken daralır (onu takip eden dar plan), sonra yüzüne doğru orta
for f, mm in ((1, 30), (int(3.0 * FPS), 34), (int(5.0 * FPS), 52), (OT0 + 10, 50), (int(DAVUL * FPS), 40), (T1, 42), (int(18.8 * FPS), 32), (int(21.0 * FPS), 45), (int(30.0 * FPS), 38), (int(38.6 * FPS), 55), (int(43.6 * FPS), 60), (int(47.5 * FPS), 42), (SON, 44)): cd.lens = mm; cd.keyframe_insert("lens", frame=f)
# hedef: önce masa/kapı, sonra Deniz'in başını takip eder (kök yolundan, baş yüksekliğinde)
HED = [(1, (0.25, 0.5, 1.5)), (int(1.9 * FPS), (0.1, 0.35, 1.48)), (int(3.2 * FPS), (-1.4, -1.35, 1.35))]   # açılış: yazı kadrajda; kapı açılınca kamera Deniz'e döner, yazı açıdan çıkar
for f, (x, y), yon in YOL:
    if f >= YUR0: HED.append((f, (x, y, 1.6 if f < OT0 else (1.45 if f < OT0 + 22 else 1.24))))
sc.frame_set(int(44.5 * FPS)); bpy.context.view_layer.update()
# babasından kalan saat: masada şeffaf delil torbasının içinde (lamba ışığında)
saat_m = duz_malz("SaatKasa", (0.78, 0.62, 0.36), 0.22, 1.0); kay_m = duz_malz("SaatKayis", (0.14, 0.08, 0.045), 0.6, 0.0)
kadran = duz_malz("SaatKadran", (0.92, 0.88, 0.8), 0.35, 0.0)
SX, SY = 0.26, -0.24
once = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=KOK + "Assets/Fab/Vanta/ic/eski_kol_saati/eski_kol_saati.glb")
saat_obj = [o for o in bpy.data.objects if o not in once]; smesh = [o for o in saat_obj if o.type == "MESH"]
kok_s = bpy.data.objects.new("SaatKok", None); sc.collection.objects.link(kok_s)
for o in saat_obj:
    if o.parent is None: o.parent = kok_s
bpy.context.view_layer.update()
mn = Vector((1e9,) * 3); mx_ = Vector((-1e9,) * 3)
for o in smesh:
    for v in o.bound_box: w = o.matrix_world @ Vector(v); mn = Vector(map(min, mn, w)); mx_ = Vector(map(max, mx_, w))
boy = mx_ - mn; ince = min(range(3), key=lambda i: boy[i])            # en ince eksen yukarı (masaya yatık)
kok_s.rotation_euler = [(math.radians(90), 0, 0), (0, math.radians(90), 0), (0, 0, 0)][ince] if ince != 2 else (0, 0, 0)
olc = 0.105 / max(boy); kok_s.scale = (olc,) * 3; bpy.context.view_layer.update()
mn = Vector((1e9,) * 3); mx_ = Vector((-1e9,) * 3)
for o in smesh:
    for v in o.bound_box: w = o.matrix_world @ Vector(v); mn = Vector(map(min, mn, w)); mx_ = Vector(map(max, mx_, w))
kok_s.location += Vector((SX, SY, MASA_UST + 0.003)) - Vector(((mn.x + mx_.x) / 2, (mn.y + mx_.y) / 2, mn.z)); kok_s.rotation_euler.z += math.radians(-20)
print("@@SAAT_MODEL", tuple(round(c, 3) for c in boy), "ölçek", round(olc, 4))
torba = bpy.data.materials.new("DelilTorba"); pt = torba.node_tree.nodes["Principled BSDF"]; pt.inputs["Transmission Weight"].default_value = 1.0; pt.inputs["Roughness"].default_value = 0.06; pt.inputs["IOR"].default_value = 1.05; pt.inputs["Base Color"].default_value = (0.95, 0.95, 0.95, 1)
kutu("DelilTorba", (0.13, 0.19, 0.014), (SX, SY, MASA_UST + 0.008), torba)
kutu("DelilEtiket", (0.08, 0.035, 0.0008), (SX, SY - 0.06, MASA_UST + 0.0165), duz_malz("Etiket2", (0.9, 0.88, 0.8), 0.7))
kutu("DelilSerit", (0.11, 0.012, 0.0008), (SX, SY + 0.07, MASA_UST + 0.0165), duz_malz("Serit", (0.7, 0.05, 0.05), 0.5))
SAAT_MASA = (SX, SY, MASA_UST + 0.01)
_el = next((b for b in arm.pose.bones if b.name.lower() in ("bip01 l hand", "bip01 l forearm")), None)
_el = next((b for b in arm.pose.bones if b.name.lower() in ("bip01 l hand", "bip01 l forearm")), None)
SAAT = SAAT_MASA; print("@@SAAT", tuple(round(c, 2) for c in SAAT))
DB, SB = (0.0, -0.93, 1.24), (0.0, 0.92, 1.3)
HED = [h for h in HED if h[0] <= T1] + [(T1, DB), (int(17.6 * FPS), (-1.6, -1.5, 1.45)), (int(19.3 * FPS), (-0.6, 0.4, 1.45)), (int(21.0 * FPS), SB), (int(24.4 * FPS), SB),
       (int(27.0 * FPS), DB), (int(30.0 * FPS), (-0.05, -0.4, 0.95)), (int(35.5 * FPS), DB), (int(38.6 * FPS), DB), (int(41.6 * FPS), SB), (int(43.6 * FPS), SAAT), (int(45.0 * FPS), SAAT), (int(47.5 * FPS), DB), (SON, DB)]
for f, hp in sorted(HED): hedef.location = hp; hedef.keyframe_insert("location", frame=f)
cam.location = (SAAT[0] + 0.12, SAAT[1] + 0.3, SAAT[2] + 0.26); cam.keyframe_insert("location", frame=KAM_SAAT_F)   # masadaki delil torbasına iner (makro)
cam.location = (SAAT[0] + 0.1, SAAT[1] + 0.24, SAAT[2] + 0.2); cam.keyframe_insert("location", frame=int(45.0 * FPS))
for fc in (hedef.animation_data.action.fcurves if hasattr(hedef.animation_data.action, "fcurves") else []):
    nz = fc.modifiers.new("NOISE"); nz.scale = 60; nz.strength = 0.005            # çok hafif el kamerası nefesi
def yumusat(o):
    for fc in (o.animation_data.action.fcurves if hasattr(o.animation_data.action, "fcurves") else []):
        for k in fc.keyframe_points: k.interpolation = "BEZIER"; k.handle_left_type = k.handle_right_type = "AUTO_CLAMPED"
        fc.update()
try:
    import bpy_extras.anim_utils as _au
except Exception: _au = None
for o in (cam, hedef):
    act = o.animation_data.action
    fcs = []
    try:
        for sl in act.slots:
            for lay in act.layers:
                for st in lay.strips:
                    cb = st.channelbag(sl)
                    if cb: fcs += list(cb.fcurves)
    except Exception: fcs = list(getattr(act, "fcurves", []))
    for fc in fcs:
        for k in fc.keyframe_points: k.interpolation = "BEZIER"; k.handle_left_type = k.handle_right_type = "AUTO_CLAMPED"
        fc.update()
# ---------------------------------------------------------------- jenerik (B düzeni, GTA usulü): kameranın görüşüne göre havada dikey 3D yazı
FONT = KOK + "Assets/Vanta/Font/"
from bpy_extras.object_utils import world_to_camera_view as w2c
def isin(u, v):
    fr = cd.view_frame(scene=sc); m = cam.matrix_world; p = [m @ c for c in fr]; tl, bl, br = p[3], p[2], p[1]
    n_ = bl + (br - bl) * u + (tl - bl) * v; o = m.translation; return o, (n_ - o).normalized()
def ekran_genislik(o):
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = e.to_mesh()
    xs = [w2c(sc, cam, o.matrix_world @ v.co).x for v in me.vertices]; e.to_mesh_clear(); return max(xs) - min(xs)
def kart(ad, metin, font, u, v, uzak, genislik, aci, renk, alfa_kare, konum=None):
    o = yazi(ad, metin, font, 0.1, (0, 0, 0), (0, 0, 0), renk, alfa_kare); o.data.align_x = "CENTER"; o.data.align_y = "CENTER"
    o_, d_ = isin(u, v); p_ = Vector(konum) if konum else o_ + d_ * uzak; yon = o_ - p_; yaw = math.atan2(yon.y, yon.x) - math.pi / 2
    o.location = p_; o.rotation_euler = (math.radians(90), 0, yaw + math.pi - math.radians(aci))
    for _ in range(6): o.data.size *= genislik / max(ekran_genislik(o), 1e-4)
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = e.to_mesh()
    zmin = min((o.matrix_world @ v.co).z for v in me.vertices); e.to_mesh_clear()
    if zmin < MASA_UST + 0.05: o.location.z += MASA_UST + 0.05 - zmin      # masanın içine gömülmesin
    return o
gir, cik = int(0.9 * FPS), int(8.0 * FPS)   # en baştan görünür; kamera Deniz'e dönünce kadrajdan kendiliğinden çıkar (sonra görünmezken söner)
sc.frame_set(int(1.9 * FPS))                   # açılış kadrajına göre (lamba + yazı)
kart("JenerikUst", "TERION INTERACTIVE", FONT + "Anton-Regular.ttf", 0.5, 0.5, 0, 0.5, 22, (0.93, 0.92, 0.9), [(1, 1)], konum=(0.2, 0.6, 1.6))   # ön tarafta (sorgucunun sandalyesi üstü): kamera kapıya dönünce sağdan çıkar, yürüyüş çizgisinde değil
ust_ = bpy.data.objects["JenerikUst"]
alt_ = kart("JenerikAlt", "presents", FONT + "Oswald[wght].ttf", 0.5, 0.5, 0, 0.12, 28, (0.78, 0.76, 0.72), [(1, 1)], konum=(1.15, -0.25, 1.38))
# "presents": büyük yazının hemen altında, aynı düzlemde, biraz önde (asla arkasında kalmaz)
alt_.rotation_euler = ust_.rotation_euler.copy(); bpy.context.view_layer.update()
R = ust_.matrix_world.to_3x3().normalized(); alt_.location = ust_.location + R @ Vector((0, -ust_.data.size * 0.78, 0)) + (cam.matrix_world.translation - ust_.location).normalized() * 0.02
# Deniz'in adı: davulla birlikte, başının sağında havada
dg0 = int(DAVUL * FPS) + 6; sc.frame_set(int(DAVUL * FPS) + 40)
def ekran_x(p, f):
    sc.frame_set(f); bpy.context.view_layer.update(); v = w2c(sc, cam, Vector(p)); return v.x, v.y, v.z
en_iyi = None
def gorunur(p, f):
    x, y, z = ekran_x(p, f); return -0.12 < x < 1.12 and -0.1 < y < 1.1 and z > 0
for aci in range(-90, 95, 5):
    for r in (0.6, 0.85, 1.1, 1.4):
        for zz in (1.45, 1.6):
            p = (SANDALYE[0] + r * math.sin(math.radians(aci)), SANDALYE[1] - r * math.cos(math.radians(aci)), zz)
            gec = [ekran_x(p, f) for f in range(int(DAVUL * FPS) + 24, T1, 12)]
            if not all(0.1 < x < 0.9 and 0.45 < y < 0.95 and z > 0 for x, y, z in gec): continue     # sonda kadrajda, baş hizasında
            onceki = sum(gorunur(p, f) for f in range(int(4.0 * FPS), OT0 + 10, 4))                           # oturmadan önce görünme sayısı
            giris = next((f for f in range(OT0 - 40, T1, 2) if gorunur(p, f) and all(gorunur(p, g) for g in range(f, min(T1, f + 30), 6))), T1)
            puan = onceki * 100 + abs(giris - int(DAVUL * FPS))
            if en_iyi is None or puan < en_iyi[0]: en_iyi = (puan, p, giris, onceki)
print("@@DUSTY_YAZI", en_iyi)
KONUM_D = en_iyi[1] if en_iyi else (0.55, -1.95, 1.5)
sc.frame_set(int(12.5 * FPS))
ad1 = kart("JenerikDusty", "DENIZ \"DUSTY\" AKSOY", FONT + "Anton-Regular.ttf", 0.5, 0.5, 0, 0.5, 0, (0.93, 0.92, 0.9), [(1, 1)], konum=KONUM_D)   # kamera Deniz'in etrafında dönerken kadraj kenarından girer
# ---------------------------------------------------------------- konuşma bölümünün jenerik kartları: kamera yoluna göre otomatik yerleşim
# kamera her karede bir kez hesaplanır (hızlı izdüşüm), sonra odadaki aday noktalar taranır
KAMLIST = {}
for f in range(1, SON + 1, 3):
    sc.frame_set(f); bpy.context.view_layer.update(); KAMLIST[f] = (cam.matrix_world.inverted().copy(), cd.lens, cam.matrix_world.translation.copy())
def izd(p, f):
    f3 = max(1, min(SON, 1 + 3 * round((f - 1) / 3))); Mi, lens, _ = KAMLIST.get(f3) or KAMLIST[min(KAMLIST, key=lambda k: abs(k - f3))]
    c = Mi @ Vector(p)
    if c.z >= -0.05: return None
    k = lens / 36.0; return (0.5 + c.x / -c.z * k, 0.5 + c.y / -c.z * k * (1920 / 1080))
def ekranda(p, f, pay=0.0):
    q = izd(p, f); return q is not None and -pay < q[0] < 1 + pay and -pay < q[1] < 1 + pay
YUZLER = [(0.0, -0.93, 1.22), (0.0, 0.92, 1.25)]   # oturan baş yükseklikleri
def kart_yeri(t0, t1):
    f0, f1 = int(t0 * FPS), int(t1 * FPS); en = None
    aday = [(x, y, z) for x in [i * 0.3 for i in range(-6, 7)] for y in [i * 0.3 for i in range(-8, 8)] for z in (1.35, 1.65, 1.95)]
    aday += [(sx * 1.9, y * 0.25, z) for sx in (-1, 1) for y in range(-8, 9) for z in (1.3, 1.6, 1.9, 2.2)]          # duvar önleri
    aday += [(x * 0.25, sy * 2.3, z) for sy in (-1, 1) for x in range(-7, 8) for z in (1.3, 1.6, 1.9, 2.2)]
    for p in aday:
                x, y, z = p
                if abs(x) > 1.85 or abs(y) > 2.2: continue
                if abs(x) < 1.1 and abs(y) < 0.55 and z < MASA_UST + 0.35: continue          # masanın içine/üstüne gömülmesin
                if any((Vector(p) - Vector(yz)).length < 0.6 for yz in YUZLER): continue       # yüzlere yapışmasın
                once = sum(ekranda(p, f, 0.15) for f in range(max(1, f0 - 48), f0 - 3, 3))      # hemen öncesinde görünmesin
                sure = [ekranda(p, f, -0.08) for f in range(f0, f1, 3)]
                if not sure or sum(sure) < len(sure) * 0.6: continue
                # yüzleri kapatmasın (ekranda baş noktalarına uzak)
                yak = 0
                for f in range(f0, f1, 6):
                    q = izd(p, f)
                    for yz in YUZLER:
                        h = izd(yz, f)
                        if q and h and abs(q[0] - h[0]) < 0.32 and abs(q[1] - h[1]) < 0.3: yak += 3 if (Vector(p) - KAMLIST[min(KAMLIST, key=lambda kk: abs(kk - f))][2]).length < (Vector(yz) - KAMLIST[min(KAMLIST, key=lambda kk: abs(kk - f))][2]).length else 1
                giris = next((f for f in range(f0 - 24, f1, 3) if ekranda(p, f, -0.05)), f1)
                cam_p = KAMLIST[min(KAMLIST, key=lambda kk: abs(kk - f0))][2]; uz = (Vector(p) - cam_p).length
                puan = once * 50 + yak * 60 + abs(giris - f0) * 0.5 + abs(uz - 2.0) * 10
                if en is None or puan < en[0]: en = (puan, p, giris, once, yak)
    print("@@KART", t0, en); return en[1] if en else (0.0, 2.0, 1.6)
KARTLAR = [("JenK1", "Directed by", "TERION INTERACTIVE", 21.4, 25.0), ("JenK2", "Director, VANTA", "KENAN ATEŞ", 39.2, 42.6),
           ("JenK3", "Story & Game Design", "TERION INTERACTIVE", 35.6, 39.0), ("JenK4", "Art, Animation & Programming", "TERION INTERACTIVE", 29.4, 33.4),
           ("JenK5", "Original Music & Sound", "TERION INTERACTIVE", 45.2, 49.6)]
KART_GRUP = []
MASADA = {}
# sorgucu = Kenan Ateş: adı, oturduktan sonra başının yanında havada (ekranda yüzüne yakın ama üstüne binmeden, süresince görünür)
def kenan_yeri(t0, t1):
    f0, f1 = int(t0 * FPS), int(t1 * FPS); bas = Vector(YUZLER[1]); en = None
    for x in [i * 0.12 for i in range(-8, 9)]:
        for y in (0.55, 0.75, 0.95, 1.15):
            for z in (1.3, 1.42, 1.55, 1.68, 1.8):
                p = Vector((x, y, z)); d = (p - bas).length
                if not 0.38 < d < 0.95: continue
                sure = [ekranda(p, f, -0.12) for f in range(f0, f1, 3)]
                if sum(sure) < len(sure) * 0.75: continue
                ceza = 0
                for f in range(f0, f1, 3):
                    q, h = izd(p, f), izd(bas, f)
                    if q and h:
                        dx, dy = abs(q[0] - h[0]), abs(q[1] - h[1])
                        if dx < 0.2 and dy < 0.22: ceza += 5            # yüzün üstüne binmesin
                        ceza += max(0, dx - 0.35) * 10                 # ama yanında kalsın
                puan = ceza - sum(sure) * 2 + abs(d - 0.6) * 4
                if en is None or puan < en[0]: en = (puan, tuple(p))
    print("@@KENAN", en); return en[1] if en else (0.55, 0.9, 1.5)
for ad, rol, isim, t0, t1 in KARTLAR:
    pk = kenan_yeri(t0, t1) if ad == "JenK2" else kart_yeri(t0, t1); sc.frame_set(int((t0 + 1.0) * FPS))
    o_ad = kart(ad + "Ad", isim, FONT + "Anton-Regular.ttf", 0.5, 0.5, 0, 0.42, 16, (0.93, 0.92, 0.9), [(1, 1)], konum=pk)
    o_rol = kart(ad + "Rol", rol, FONT + "Oswald[wght].ttf", 0.5, 0.5, 0, 0.2, 16, (0.8, 0.78, 0.74), [(1, 1)], konum=pk)
    o_rol.rotation_euler = o_ad.rotation_euler.copy(); bpy.context.view_layer.update()
    if ad in MASADA:   # masaya yatık: harflerin üstü kameradan uzağa bakar (okunur)
        cp = cam.matrix_world.translation; d_ = Vector((cp.x - pk[0], cp.y - pk[1], 0)).normalized(); th = math.atan2(d_.x, -d_.y)
        for o in (o_ad, o_rol): o.rotation_euler = (0, 0, th)
        o_ad.data.size *= 0.55; o_rol.data.size *= 0.55; o_ad.location = Vector(pk); bpy.context.view_layer.update()
        for o in (o_ad, o_rol):   # beyaz masada koyu mürekkep gibi okunsun
            for n_ in o.data.materials[0].node_tree.nodes:
                if n_.type == "EMISSION": n_.inputs["Color"].default_value = (0.8, 0.78, 0.74, 1)
    Rr = o_ad.matrix_world.to_3x3().normalized(); o_rol.location = o_ad.location + Rr @ Vector((0, o_ad.data.size * 0.8, 0))   # rol, ismin üstünde
    KART_GRUP.append(((o_ad.name, o_rol.name), int(t0 * FPS) - 40))
# okunabilirlik: her yazı kendi penceresinde en az %70 oranında TAMAMEN kadraj içinde kalsın — sığmıyorsa merkezi etrafında küçülür ve
# kameranın baktığı noktaya doğru kayar (yazı yine sahnede sabittir; yalnız yeri/boyu ayarlanır)
def sigdir(adlar, f0, f1, hedef=0.7):
    """Yazı grubunu, süresinin çoğunda kadrajın tam içinde, kimsenin arkasında kalmadan ve kameraya dönük okunacak yere taşır.
    Aday ekran noktaları × ölçekler; her karede örnek köşeler ekrana izdüşürülür + kameradan ışın atılır (kafa/gövde önünü kapatıyor mu)."""
    obs = [bpy.data.objects[n] for n in adlar]; adset = set(adlar)
    fm = (f0 + f1) // 2; sc.frame_set(fm); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
    C = sum((o.location for o in obs), Vector()) / len(obs)
    orn = []                                   # örnek noktalar (C'ye göre, dünya)
    for o in obs:
        e = o.evaluated_get(dg); me = e.to_mesh(); orn += [o.matrix_world @ v.co - C for v in me.vertices]; e.to_mesh_clear()
    orn = orn[::max(1, len(orn) // 36)]
    yerler = [(C, 1.0), (C, 0.85)]; adaylar = [("yerinde", 1.0, 1.0), ("yerinde", 0.85, 1.0)]
    for fa in (f0 + (f1 - f0) // 5, fm, f1 - (f1 - f0) // 5):     # aday ekran noktaları pencerenin üç anında (kamera dönerken sabit kalan yer bulunsun)
        sc.frame_set(fa); bpy.context.view_layer.update()
        kp = cam.matrix_world.translation.copy(); ileri = (cam.matrix_world.to_3x3() @ Vector((0, 0, -1))).normalized(); d = max(0.8, (C - kp).dot(ileri))
        vf = [cam.matrix_world @ c for c in cam.data.view_frame(scene=sc)]
        for u in (0.22, 0.36, 0.5, 0.64, 0.78):
            for v in (0.18, 0.3, 0.7, 0.82):
                q = vf[2] + (vf[1] - vf[2]) * u + (vf[3] - vf[2]) * v; r_ = q - kp; P0 = kp + r_ * (d / r_.dot(ileri))
                for s_ in (1.0, 0.8):
                    for k_ in (1.0, 0.7, 0.5):
                        yerler.append((kp + (P0 - kp) * k_, s_ * k_)); adaylar.append(((fa, u, v), s_, k_))
    kollar = [o for o in sc.objects if o.type == "ARMATURE" and "Bip01 Head" in o.pose.bones]
    GOVDE = (("Bip01 Head", 0.19, 0.05), ("Bip01 Neck", 0.1, 0), ("Bip01 Spine1", 0.15, 0))
    ASP = sc.render.resolution_x / sc.render.resolution_y
    puan = [0.0] * len(yerler); top = 0; seri = [0] * len(yerler); enuzun = [0] * len(yerler)
    for f in range(max(1, f0 - 60), min(SON, f1 + 96) + 1, 3):
        icinde = f0 - 24 <= f <= f1 + 24
        sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); kp_ = cam.matrix_world.translation; top += icinde
        kz = cd.lens / 36.0; Ri = cam.matrix_world.inverted()
        bolge = []                                  # karakterlerin baş/gövdesi ekranda (merkez, yarıçap): yazı bunların üstüne binmez
        for a_ in kollar:
            for bn, rr, yuk in GOVDE:
                if bn not in a_.pose.bones: continue
                w = a_.matrix_world @ a_.pose.bones[bn].head + Vector((0, 0, yuk)); dz = -(Ri @ w).z
                if dz <= 0.05: continue
                e2 = w2c(sc, cam, w); bolge.append((e2.x, e2.y, rr / dz * kz))
        for k, (P, s_) in enumerate(yerler):
            iyi = acik = 0; xs = []; ys = []; gor = False
            for q in orn:
                w = P + q * s_; e2 = w2c(sc, cam, w)
                if 0 < e2.x < 1 and 0 < e2.y < 1 and e2.z > 0: gor = True
                if not icinde: continue
                if not (0.03 < e2.x < 0.97 and 0.05 < e2.y < 0.95 and e2.z > 0): iyi = -1; break
                xs.append(e2.x); ys.append(e2.y)
                yon = w - kp_; L = yon.length; hit, _, _, _, ho, _ = sc.ray_cast(dg, kp_, yon / L, distance=L - 0.02)
                acik += (not hit) or ho.type == "FONT"
            if not icinde:
                if gor: puan[k] -= 0.25            # penceresi dışında ekranda kalmasın (başka yazıyla üst üste binmesin)
                continue
            if iyi == 0 and any(min(xs) - r < bx < max(xs) + r and min(ys) - r * ASP < by < max(ys) + r * ASP for bx, by, r in bolge): iyi = -1
            if iyi == 0 and acik >= len(orn): seri[k] += 1; enuzun[k] = max(enuzun[k], seri[k])
            else: seri[k] = 0
    for k in range(len(yerler)): puan[k] += enuzun[k]
    sec = max(range(len(yerler)), key=lambda k: puan[k] / max(1, top) + 0.06 * yerler[k][1] - (0.03 if k > 1 else 0))
    P, s_ = yerler[sec]; o0 = puan[0] / max(1, top)
    if sec != 0:
        sc.frame_set(fm); bpy.context.view_layer.update()
        for o in obs:
            o.location = P + (o.location - C) * s_; o.data.size *= s_
            yon = cam.matrix_world.translation - P; o.rotation_euler.z += math.atan2(yon.y, yon.x) - math.atan2((cam.matrix_world.translation - C).y, (cam.matrix_world.translation - C).x)
    print("@@SIGDIR", adlar, "temiz okunur oran", round(o0, 2), "→", round(puan[sec] / max(1, top), 2), "aday", adaylar[sec])
sigdir(("JenerikDusty",), int(DAVUL * FPS), T1)
for (ad, rol, isim, t0, t1), (grup, _) in zip(KARTLAR, KART_GRUP):
    if ad in MASADA: continue
    sigdir(grup, int(t0 * FPS), int(t1 * FPS))
# kadrajdan çıkan yazı sahneden kalkar (kamera geri dönse de görünmez): köşelerin ekran izdüşümüyle
def kadrajda(o, f):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = e.to_mesh()
    pts = [w2c(sc, cam, o.matrix_world @ v.co) for i, v in enumerate(me.vertices) if i % 7 == 0]; e.to_mesh_clear()
    return any(-0.02 < q.x < 1.02 and -0.02 < q.y < 1.02 and q.z > 0 for q in pts)
for grup, bas in [(("JenerikUst", "JenerikAlt"), 1), (("JenerikDusty",), OT0 - 30)] + KART_GRUP:
    obs = [bpy.data.objects[n] for n in grup]
    # sahneye giriş: 'bas'tan sonra kadraj dışındayken eklenir (ekranda birden belirmez); çıkış: kadrajdan tamamen çıkınca kalkar
    if bas == 1: ekle_f = 1
    else:   # hedef zamandan geriye doğru: kadraj dışında olduğu son kare (ekranda birden belirmesin)
        hedef_f = bas + 40; ekle_f = next((f for f in range(hedef_f, max(1, bas - 120), -2) if not any(kadrajda(o, f) for o in obs)), bas)
    gorundu = False; cikis = None
    for f in range(ekle_f, SON + 1, 2):
        g = any(kadrajda(o, f) for o in obs)
        if g: gorundu = True
        elif gorundu: cikis = f; break
    print("@@KADRAJ", grup, "ekle", ekle_f, "çıkış", cikis)
    for o in obs:
        for alan in ("hide_render", "hide_viewport"):   # çalışma ekranında da render'daki gibi görünsün
            setattr(o, alan, ekle_f > 1); o.keyframe_insert(alan, frame=1)
            if ekle_f > 1: setattr(o, alan, False); o.keyframe_insert(alan, frame=ekle_f)
            if cikis: setattr(o, alan, True); o.keyframe_insert(alan, frame=cikis)
sc.frame_set(1)
# açılış: siyahtan beliriş (pozlama)
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
for f, v in ((1, -6.0), (int(1.6 * FPS), -6.0), (int(4.0 * FPS), 0.0)): sc.view_settings.exposure = v; sc.view_settings.keyframe_insert("exposure", frame=f)
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.device = "GPU"
sc.cycles.volume_step_rate = 2.0; sc.render.resolution_x = 1920; sc.render.resolution_y = 1080
sc.render.image_settings.media_type = "VIDEO"; sc.render.image_settings.file_format = "FFMPEG"; f_ = sc.render.ffmpeg
f_.format = "MPEG4"; f_.codec = "H264"; f_.constant_rate_factor = "NONE"; f_.video_bitrate = 40000; f_.maxrate = 60000; f_.buffersize = 16000; f_.audio_codec = "NONE"
sc.render.filepath = "//VANTA_acilis_tekplan_"
import os
for im in list(bpy.data.images):     # FBX'ten kalan, diskte olmayan (D:/temp/...) doku kayıtları paketlemeyi bozar
    if im.source == "FILE" and not im.packed_file and not os.path.exists(bpy.path.abspath(im.filepath)): print("@@EKSIK_DOKU", im.name, im.users); bpy.data.images.remove(im)
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True); print("@@KAYIT", OUT, "kare", SON)
