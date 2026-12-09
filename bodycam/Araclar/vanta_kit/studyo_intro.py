# Terion Technology stüdyo introsu (oyun açılışı, ~10 sn): makro — pirinç 5.56 mermiler (dip damgası "TERION TECHNOLOGY") şarjöre basılır,
# çelik kilit (bolt) ileri fırlayıp üstteki mermiyi kapatır; duman, altın ana ışık, lacivert kontur. Logo bölümü 2B (intro_birlestir.py).
# Ölçek: 1 birim = 10 cm (gerçek 5.56: dip çapı 9,6 mm → 0,096). Mermi ekseni +Y (uç kameradan uzağa), dip yüzü kameraya (−Y).
# blender -b --factory-startup -P studyo_intro.py -- <cikti.blend> [ornek=64]
import bpy, bmesh, math, sys, os, random
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]; CIK = A[0]; ORNEK = int(A[1]) if len(A) > 1 else 64
KOK = "/home/user/Hasan/bodycam/"; DD = KOK + "Assets/Vanta/Logo/terion_dipdamga_"
random.seed(4); bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
FPS = 24; SON = 132
# ---------------------------------------------------------------- malzemeler
def malz(ad, renk, metal, puruz, **k):
    m = bpy.data.materials.new(ad); p = m.node_tree.nodes["Principled BSDF"]
    p.inputs["Base Color"].default_value = (*renk, 1); p.inputs["Metallic"].default_value = metal; p.inputs["Roughness"].default_value = puruz
    for a, v in k.items(): p.inputs[a].default_value = v
    return m
def yuzey_detay(m, puruz0, puruz1, cizik=0.15, olcek=60.0):
    """pürüz değişkenliği (gürültü) + ince çizikler (gerilmiş gürültü kabartması)"""
    nt = m.node_tree; p = nt.nodes["Principled BSDF"]; L = nt.links; tc = nt.nodes.new("ShaderNodeTexCoord")
    n1 = nt.nodes.new("ShaderNodeTexNoise"); n1.inputs["Scale"].default_value = olcek * 0.3; n1.inputs["Detail"].default_value = 8; L.new(tc.outputs["Object"], n1.inputs["Vector"])
    mr = nt.nodes.new("ShaderNodeMapRange"); mr.inputs["To Min"].default_value = puruz0; mr.inputs["To Max"].default_value = puruz1; L.new(n1.outputs["Fac"], mr.inputs["Value"]); L.new(mr.outputs["Result"], p.inputs["Roughness"])
    mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (olcek * 8, olcek * 0.4, olcek * 8); L.new(tc.outputs["Object"], mp.inputs["Vector"])
    n2 = nt.nodes.new("ShaderNodeTexNoise"); n2.inputs["Detail"].default_value = 4; L.new(mp.outputs[0], n2.inputs["Vector"])
    b = nt.nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = cizik; b.inputs["Distance"].default_value = 0.0008; L.new(n2.outputs["Fac"], b.inputs["Height"])
    if p.inputs["Normal"].links: L.new(p.inputs["Normal"].links[0].from_socket, b.inputs["Normal"])
    L.new(b.outputs[0], p.inputs["Normal"]); return m
PIRINC = yuzey_detay(malz("Pirinc", (0.76, 0.50, 0.21), 1.0, 0.22), 0.16, 0.38, 0.2)
BAKIR = yuzey_detay(malz("Bakir", (0.78, 0.40, 0.24), 1.0, 0.28), 0.22, 0.42, 0.1)
CELIK = yuzey_detay(malz("Celik", (0.30, 0.31, 0.33), 1.0, 0.3), 0.22, 0.5, 0.25)
SARJOR = yuzey_detay(malz("SarjorAl", (0.016, 0.017, 0.019), 0.25, 0.55), 0.45, 0.75, 0.3, 25.0)   # anotlu alüminyum, koyu
def dip_malz():
    m = bpy.data.materials.new("DipDamga"); nt = m.node_tree; p = nt.nodes["Principled BSDF"]; L = nt.links
    t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(DD + "renk.png", check_existing=True); L.new(t.outputs[0], p.inputs["Base Color"])
    h = nt.nodes.new("ShaderNodeTexImage"); h.image = bpy.data.images.load(DD + "yukseklik.png", check_existing=True); h.image.colorspace_settings.name = "Non-Color"
    b = nt.nodes.new("ShaderNodeBump"); b.inputs["Strength"].default_value = 1.0; b.inputs["Distance"].default_value = 0.007; L.new(h.outputs[0], b.inputs["Height"]); L.new(b.outputs[0], p.inputs["Normal"])
    # yazı çukurlarında kir/patina: yükseklik düşük → koyu ve pürüzlü
    cr = nt.nodes.new("ShaderNodeMapRange"); cr.inputs["From Min"].default_value = 0.36; cr.inputs["From Max"].default_value = 0.5; L.new(h.outputs[0], cr.inputs["Value"])
    mx = nt.nodes.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.inputs["B"].default_value = (0.12, 0.07, 0.03, 1); L.new(cr.outputs["Result"], mx.inputs["Factor"])
    mx.inputs["Factor"].default_value = 0; L.new(t.outputs[0], mx.inputs["A"])
    inv = nt.nodes.new("ShaderNodeMath"); inv.operation = "SUBTRACT"; inv.inputs[0].default_value = 1.0; L.new(cr.outputs["Result"], inv.inputs[1]); L.new(inv.outputs[0], mx.inputs["Factor"])
    L.new(mx.outputs["Result"], p.inputs["Base Color"])
    n1 = nt.nodes.new("ShaderNodeTexNoise"); n1.inputs["Scale"].default_value = 18; n1.inputs["Detail"].default_value = 8
    rr = nt.nodes.new("ShaderNodeMapRange"); rr.inputs["To Min"].default_value = 0.28; rr.inputs["To Max"].default_value = 0.5; L.new(n1.outputs["Fac"], rr.inputs["Value"])
    ad = nt.nodes.new("ShaderNodeMath"); ad.operation = "MAXIMUM"; L.new(rr.outputs["Result"], ad.inputs[0]); m2 = nt.nodes.new("ShaderNodeMath"); m2.operation = "MULTIPLY"; m2.inputs[1].default_value = 0.75; L.new(inv.outputs[0], m2.inputs[0]); L.new(m2.outputs[0], ad.inputs[1])
    L.new(ad.outputs[0], p.inputs["Roughness"]); p.inputs["Metallic"].default_value = 1.0; return m
DIP = dip_malz()
# ---------------------------------------------------------------- mermi (dönel profil, Y ekseni etrafında)
PROFIL_KOVAN = [(0.040, 0.0), (0.048, 0.004), (0.048, 0.012), (0.040, 0.016), (0.040, 0.026), (0.047, 0.032), (0.0465, 0.36),
                (0.0315, 0.40), (0.0315, 0.445)]
PROFIL_CEKIRDEK = [(0.0285, 0.445), (0.0285, 0.48), (0.026, 0.53), (0.019, 0.585), (0.009, 0.625), (0.0, 0.64)]
def donel(ad, profil, mlz, seg=48):
    bm = bmesh.new(); halkalar = []
    for (r, y) in profil:
        halkalar.append([bm.verts.new((r * math.cos(2 * math.pi * i / seg), y, r * math.sin(2 * math.pi * i / seg))) for i in range(seg)])
    for a, b in zip(halkalar, halkalar[1:]):
        for i in range(seg): bm.faces.new((a[i], a[(i + 1) % seg], b[(i + 1) % seg], b[i]))
    me = bpy.data.meshes.new(ad); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    o = bpy.data.objects.new(ad, me); me.materials.append(mlz); return o
def dip_disk(ad, r=0.040, seg=64):
    bm = bmesh.new(); c = bm.verts.new((0, 0, 0)); vs = [bm.verts.new((r * math.cos(2 * math.pi * i / seg), 0, r * math.sin(2 * math.pi * i / seg))) for i in range(seg)]
    for i in range(seg): bm.faces.new((c, vs[i], vs[(i + 1) % seg]))   # normal −Y (kameraya)
    uv = bm.loops.layers.uv.new()
    for f in bm.faces:
        for l in f.loops: l[uv].uv = (0.5 + l.vert.co.x / r * 0.47, 0.5 + l.vert.co.z / r * 0.47)
    me = bpy.data.meshes.new(ad); bm.to_mesh(me); bm.free(); me.materials.append(DIP); return bpy.data.objects.new(ad, me)
def mermi(ad):
    kok = bpy.data.objects.new(ad, None); sc.collection.objects.link(kok)
    for o in (donel(ad + "_kovan", PROFIL_KOVAN, PIRINC), donel(ad + "_cekirdek", PROFIL_CEKIRDEK, BAKIR), dip_disk(ad + "_dip")):
        sc.collection.objects.link(o); o.parent = kok
    kok.rotation_euler.y = random.uniform(-0.25, 0.25)   # damga yönü mermiden mermiye biraz farklı
    return kok
# ---------------------------------------------------------------- şarjör (çift sıra, kademeli)
ZTOP = 0.0; ADIM_Z = 0.084; X_KAY = 0.0245   # çift sıra: merkezler arası ≥ dip çapı (0,096)
def kutu(ad, x0, y0, z0, x1, y1, z1, mlz, bevel=0.003):
    bpy.ops.mesh.primitive_cube_add(size=1, location=((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2)); o = bpy.context.object
    o.scale = (x1 - x0, y1 - y0, z1 - z0); o.name = ad; bpy.ops.object.transform_apply(scale=True); o.data.materials.append(mlz)
    if bevel: m = o.modifiers.new("Pah", "BEVEL"); m.width = bevel; m.segments = 2
    return o
IC = 0.0745; KAL = 0.012
kutu("SarjorSol", -IC - KAL, -0.035, -1.2, -IC, 0.70, ZTOP - 0.005, SARJOR)
kutu("SarjorSag", IC, -0.035, -1.2, IC + KAL, 0.70, ZTOP - 0.005, SARJOR)
kutu("SarjorArka", -IC - KAL, -0.047, -1.2, IC + KAL, -0.035, ZTOP - 0.105, SARJOR)
kutu("SarjorOn", -IC - KAL, 0.70, -1.2, IC + KAL, 0.712, ZTOP - 0.02, SARJOR)
for s in (-1, 1):   # besleme dudakları: içe kıvrık üst kenar
    kutu(f"Dudak{s}", min(s * IC, s * 0.046), 0.12, ZTOP - 0.005, max(s * IC, s * 0.046), 0.70, ZTOP + 0.008, SARJOR, 0.004)
    kutu(f"DudakArka{s}", min(s * (IC + KAL), s * 0.052), -0.035, ZTOP - 0.03, max(s * (IC + KAL), s * 0.052), 0.12, ZTOP + 0.004, SARJOR, 0.004)
# ---------------------------------------------------------------- mermi yığını + doldurma animasyonu
BASLANGIC = 7; OLAYLAR = [38, 64, 90]; SURE = 9          # 3 mermi basılır (kare)
mermiler = []
def konum(n, adet):   # n: alttan sıra, adet: yığındaki toplam
    return Vector(((1 if n % 2 == 0 else -1) * X_KAY, 0.0, ZTOP - 0.0485 - (adet - 1 - n) * ADIM_Z))
for n in range(BASLANGIC + len(OLAYLAR)): mermiler.append(mermi(f"Mermi{n}"))
def anahtar(o, f, p):
    o.location = p; o.keyframe_insert("location", frame=f)
adet = BASLANGIC
for n in range(BASLANGIC): anahtar(mermiler[n], 1, konum(n, adet))
for n in range(BASLANGIC, len(mermiler)): anahtar(mermiler[n], 1, Vector((0, 0.45, ZTOP + 0.6))); mermiler[n].hide_render = True; mermiler[n].keyframe_insert("hide_render", frame=1)
for k, f in enumerate(OLAYLAR):
    n = BASLANGIC + k; o = mermiler[n]; hedef = konum(n, adet + 1)
    o.hide_render = False; o.keyframe_insert("hide_render", frame=f - SURE)
    for c in o.children: c.hide_render = True; c.keyframe_insert("hide_render", frame=1); c.hide_render = False; c.keyframe_insert("hide_render", frame=f - SURE)
    anahtar(o, f - SURE, hedef + Vector((0, 0.22, 0.13)))          # önden-yukarıdan gelir
    anahtar(o, f - 3, hedef + Vector((0, 0.05, 0.035)))             # dudaklara bastırılır
    anahtar(o, f, hedef)                                            # yerine oturur (tık)
    for m in range(n):   # yığın bir kademe aşağı itilir, hafif yaylanır
        p0 = konum(m, adet); p1 = konum(m, adet + 1)
        anahtar(mermiler[m], f - 3, p0); anahtar(mermiler[m], f, p1 + Vector((0, 0, -0.006))); anahtar(mermiler[m], f + 3, p1)
    adet += 1
# kilit (bolt): kameradan ileri fırlar, üstteki mermiyi kapatır
KILIT_F = 112
bolt = donel("Kilit", [(0.0, 0.0), (0.056, 0.0), (0.06, 0.006), (0.06, 0.5), (0.0, 0.5)], CELIK, 40); sc.collection.objects.link(bolt)
for i in range(7):   # kilit tırnakları
    a = 2 * math.pi * i / 7; t = kutu(f"Tirnak{i}", -0.011, -0.03, -0.012, 0.011, 0.0, 0.012, CELIK, 0.002)
    t.location = (0.064 * math.cos(a), 0, 0.064 * math.sin(a)); t.rotation_euler.y = -a; t.parent = bolt
ust = konum(adet - 1, adet)
bolt.rotation_euler.x = math.pi   # ön yüzü +Y'ye baksın
anahtar(bolt, 1, ust + Vector((0, -1.6, 0.035)))
anahtar(bolt, KILIT_F, ust + Vector((0, -0.003, 0.03))); anahtar(bolt, KILIT_F + 3, ust + Vector((0, 0.06, 0.03))); anahtar(bolt, KILIT_F + 6, ust + Vector((0, 0.055, 0.03)))
top = mermiler[adet - 1]   # kilit üstteki mermiyi ileri sıyırır (yatağa sürer)
anahtar(top, KILIT_F, ust); anahtar(top, KILIT_F + 3, ust + Vector((0, 0.063, 0.01))); anahtar(top, KILIT_F + 6, ust + Vector((0, 0.058, 0.01)))
for o in [bolt] + mermiler:
    ad_ = o.animation_data
    if ad_ and ad_.action:
        for lay in ad_.action.layers:
            for st in lay.strips:
                for cb in st.channelbags:
                    for fc in cb.fcurves:
                        for kp in fc.keyframe_points: kp.interpolation = "BEZIER"; kp.easing = "EASE_IN_OUT"
# ---------------------------------------------------------------- duman (hacim)
dm = bpy.data.materials.new("Duman"); nt = dm.node_tree; nt.nodes.remove(nt.nodes["Principled BSDF"]); L = nt.links
vol = nt.nodes.new("ShaderNodeVolumePrincipled"); L.new(vol.outputs[0], nt.nodes["Material Output"].inputs["Volume"])
tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); nz = nt.nodes.new("ShaderNodeTexNoise"); nz.noise_dimensions = "4D"
nz.inputs["Scale"].default_value = 2.2; nz.inputs["Detail"].default_value = 6; nz.inputs["Roughness"].default_value = 0.6
L.new(tc.outputs["Object"], mp.inputs["Vector"]); L.new(mp.outputs[0], nz.inputs["Vector"])
mp.inputs["Location"].default_value = (0, 0, 0); mp.inputs["Location"].keyframe_insert("default_value", frame=1)
mp.inputs["Location"].default_value = (0.05, 0.1, -0.55); mp.inputs["Location"].keyframe_insert("default_value", frame=SON)   # duman yükselir
nz.inputs["W"].default_value = 0; nz.inputs["W"].keyframe_insert("default_value", frame=1); nz.inputs["W"].default_value = 1.2; nz.inputs["W"].keyframe_insert("default_value", frame=SON)
cr = nt.nodes.new("ShaderNodeMapRange"); cr.inputs["From Min"].default_value = 0.58; cr.inputs["From Max"].default_value = 0.85; cr.inputs["To Max"].default_value = 1.1
L.new(nz.outputs["Fac"], cr.inputs["Value"]); L.new(cr.outputs["Result"], vol.inputs["Density"]); vol.inputs["Color"].default_value = (0.8, 0.82, 0.85, 1)
duman = kutu("Duman", -0.7, -0.4, ZTOP - 0.3, 0.7, 0.9, ZTOP + 0.9, dm, 0)
# ---------------------------------------------------------------- ışık: altın ana, lacivert kontur, alttan zayıf dolgu
def isik(ad, tip, konum, hedef, guc, renk, boy=0.3):
    l = bpy.data.lights.new(ad, tip); l.energy = guc; l.color = renk
    if tip == "AREA": l.size = boy
    if tip == "SPOT": l.spot_size = math.radians(35); l.spot_blend = 0.6
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum
    o.rotation_euler = (Vector(hedef) - Vector(konum)).to_track_quat("-Z", "Y").to_euler(); return o
isik("Ana", "SPOT", (-0.45, -0.85, 0.45), (0, 0.0, ZTOP - 0.06), 120, (1.0, 0.8, 0.52)).data.shadow_soft_size = 0.01
isik("Kontur", "AREA", (0.55, 0.6, 0.25), (0, 0.0, ZTOP - 0.05), 60, (0.25, 0.42, 1.0), 0.25)
isik("Dolgu", "AREA", (0.0, -1.0, -0.4), (0, 0, ZTOP), 6, (1.0, 0.85, 0.7), 0.8)
isik("Yansima", "AREA", (0.08, -1.5, 0.3), (0, 0, ZTOP - 0.07), 18, (1.0, 0.82, 0.55), 0.9)   # dip yüzleri bu yumuşak ışığı yansıtır → damga okunur
w = bpy.data.worlds.new("Siyah"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0, 0, 0, 1)
# ---------------------------------------------------------------- kamera: arkadan-yukarıdan makro, yavaş yaklaşma
cd = bpy.data.cameras.new("K"); cd.lens = 85; cd.dof.use_dof = True; cd.dof.aperture_fstop = 1.6
co = bpy.data.objects.new("K", cd); sc.collection.objects.link(co); sc.camera = co
hedef = Vector((0, 0.0, ZTOP - 0.075))
for f, p in ((1, (0.05, -0.95, 0.16)), (SON, (0.015, -0.72, 0.11))):
    co.location = p; co.rotation_euler = (hedef - Vector(p)).to_track_quat("-Z", "Y").to_euler()
    co.keyframe_insert("location", frame=f); co.keyframe_insert("rotation_euler", frame=f)
odak = bpy.data.objects.new("Odak", None); sc.collection.objects.link(odak); odak.location = konum(BASLANGIC + len(OLAYLAR) - 1, BASLANGIC + len(OLAYLAR)); cd.dof.focus_object = odak; cd.dof.aperture_fstop = 2.2
# ikinci kamera: kilidin ileri fırladığı an — yandan-üstten, netlik kilit yüzünde
cd2 = bpy.data.cameras.new("K2"); cd2.lens = 65; cd2.dof.use_dof = True; cd2.dof.aperture_fstop = 2.8
co2 = bpy.data.objects.new("K2", cd2); sc.collection.objects.link(co2)
h2 = ust + Vector((0, 0.02, 0.02))
for f, p in ((KILIT_F - 10, (0.62, -0.38, 0.30)), (SON, (0.56, -0.30, 0.26))):
    co2.location = p; co2.rotation_euler = (h2 - Vector(p)).to_track_quat("-Z", "Y").to_euler()
    co2.keyframe_insert("location", frame=f); co2.keyframe_insert("rotation_euler", frame=f)
cd2.dof.focus_distance = (h2 - Vector((0.6, -0.35, 0.28))).length
sc.timeline_markers.new("makro", frame=1).camera = co; sc.timeline_markers.new("kilit", frame=KILIT_F - 10).camera = co2
anahtar(bolt, KILIT_F - 10, ust + Vector((0, -0.95, 0.03)))   # yan kamerada kadraj dışından gelir
# ---------------------------------------------------------------- render
sc.frame_start, sc.frame_end = 1, SON; sc.render.fps = FPS
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"; sc.cycles.device = "CPU"
sc.cycles.volume_step_rate = 2.0; sc.cycles.volume_max_steps = 96
sc.render.resolution_x = 1920; sc.render.resolution_y = 1080; sc.render.resolution_percentage = 100
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - High Contrast"; sc.view_settings.exposure = -0.3
sc.render.image_settings.file_format = "PNG"; sc.render.filepath = KOK + "Assets/Fab/Vanta/intro/kare/intro_"
bpy.ops.wm.save_as_mainfile(filepath=CIK); print("@@INTRO", CIK)
