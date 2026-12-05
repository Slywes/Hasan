# VANTA — Pier 9 ana sahnesi (Blender 5.3, başsız). Unity düzeniyle aynı ölçü: bina 40 × 24 m, 3 kat × 4,2 m.
# Blender eksenleri: x = cephe boyu (Unity x), y = derinlik (Unity z), z = yukarı. Ön (sokak) cephe y=0, dışa -y.
# Kimlik: istihbarat merkezi + askerî üs (çit, bariyer, kontrol noktası, çatı antenleri/çanaklar/radom, heli pisti).
# Çalıştır: blender -b --factory-startup -P pier9_sahne.py -- <cikti.png> [kamera_adi] [ornek] [genislik]
import bpy, bmesh, math, os, sys, random
from mathutils import Vector

ARG = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
CIKTI = ARG[0] if ARG else "/tmp/pier9.png"
KAMERA = ARG[1] if len(ARG) > 1 else "sokak"
ORNEK = int(ARG[2]) if len(ARG) > 2 else 48
GEN = int(ARG[3]) if len(ARG) > 3 else 1280
KOK = "/home/user/Hasan/bodycam/"
KIT = KOK + "Assets/Vanta/Kit/Cephe/"
DOKU = KOK + "Assets/Bodycam/Dokular/"
PH = KOK + "Assets/Fab/Baskin/polyhaven/"
LOGO = KOK + "Assets/Vanta/Logo/"
W, D, KH = 40.0, 24.0, 4.2
Y3 = 3 * KH
random.seed(7)

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

# ------------------------------------------------------------------ malzemeler
def _img(yol, renk=True):
    if not os.path.exists(yol): return None
    im = bpy.data.images.load(yol, check_existing=True)
    if not renk: im.colorspace_settings.name = "Non-Color"
    return im

def pbr(ad, doku=None, olcek=1.0, ton=(1, 1, 1), puruz=0.6, metal=0.0, isima=None, isima_guc=0.0, nesne_uzay=False):
    """Principled malzeme; doku verilirse renk/normal/pürüz bağlanır. Koordinat: UV (kit: 1 UV = 1 m) ya da nesne uzayı."""
    m = bpy.data.materials.new(ad); m.use_nodes = True
    nt = m.node_tree; n = nt.nodes; L = nt.links
    p = next(x for x in n if x.type == "BSDF_PRINCIPLED")
    p.inputs["Roughness"].default_value = puruz; p.inputs["Metallic"].default_value = metal
    p.inputs["Base Color"].default_value = (*ton, 1)
    if doku:
        tc = n.new("ShaderNodeTexCoord"); mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1 / olcek,) * 3
        L.new(tc.outputs["Object" if nesne_uzay else "UV"], mp.inputs["Vector"])
        r = _img(f"{DOKU}{doku}/{doku}_renk.jpg")
        if r:
            t = n.new("ShaderNodeTexImage"); t.image = r; L.new(mp.outputs[0], t.inputs[0])
            if nesne_uzay: t.projection = "BOX"; t.projection_blend = 0.25
            mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 1
            L.new(t.outputs[0], mx.inputs[6]); mx.inputs[7].default_value = (*ton, 1); L.new(mx.outputs[2], p.inputs["Base Color"])
        q = _img(f"{DOKU}{doku}/{doku}_puruz.jpg", False)
        if q:
            t = n.new("ShaderNodeTexImage"); t.image = q; L.new(mp.outputs[0], t.inputs[0])
            if nesne_uzay: t.projection = "BOX"; t.projection_blend = 0.25
            mr = n.new("ShaderNodeMapRange"); mr.inputs["To Min"].default_value = puruz * 0.6; mr.inputs["To Max"].default_value = min(1, puruz * 1.3)
            L.new(t.outputs[0], mr.inputs[0]); L.new(mr.outputs[0], p.inputs["Roughness"])
        nm = _img(f"{DOKU}{doku}/{doku}_normal.jpg", False)
        if nm:
            t = n.new("ShaderNodeTexImage"); t.image = nm; L.new(mp.outputs[0], t.inputs[0])
            if nesne_uzay: t.projection = "BOX"; t.projection_blend = 0.25
            nn = n.new("ShaderNodeNormalMap"); nn.inputs["Strength"].default_value = 0.8
            L.new(t.outputs[0], nn.inputs["Color"]); L.new(nn.outputs[0], p.inputs["Normal"])
    if isima:
        p.inputs["Emission Color"].default_value = (*isima, 1); p.inputs["Emission Strength"].default_value = isima_guc
    return m

def cam_malzeme():
    m = bpy.data.materials.new("Cam"); m.use_nodes = True
    p = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED")
    p.inputs["Base Color"].default_value = (0.55, 0.62, 0.66, 1); p.inputs["Roughness"].default_value = 0.03
    p.inputs["Transmission Weight"].default_value = 0.92; p.inputs["IOR"].default_value = 1.5
    return m

def dokulu_isima(ad, renk_yol, isima_yol, olcek, guc):
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links
    p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); p.inputs["Roughness"].default_value = 0.5
    tc = n.new("ShaderNodeTexCoord"); mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1 / olcek,) * 3
    L.new(tc.outputs["Object"], mp.inputs[0])
    a = n.new("ShaderNodeTexImage"); a.image = _img(renk_yol); a.projection = "BOX"; L.new(mp.outputs[0], a.inputs[0]); L.new(a.outputs[0], p.inputs["Base Color"])
    b = n.new("ShaderNodeTexImage"); b.image = _img(isima_yol); b.projection = "BOX"; L.new(mp.outputs[0], b.inputs[0]); L.new(b.outputs[0], p.inputs["Emission Color"])
    p.inputs["Emission Strength"].default_value = guc
    return m

def alfa_malzeme(ad, renk_yol, metal=0.0, puruz=0.4, isima=0.0):
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links
    p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); p.inputs["Metallic"].default_value = metal; p.inputs["Roughness"].default_value = puruz
    t = n.new("ShaderNodeTexImage"); t.image = _img(renk_yol); L.new(t.outputs[0], p.inputs["Base Color"]); L.new(t.outputs[1], p.inputs["Alpha"])
    if isima: L.new(t.outputs[0], p.inputs["Emission Color"]); p.inputs["Emission Strength"].default_value = isima
    return m

def islenmis_beton(ad, doku, olcek, ton):
    """Prekast beton: dünya uzayında kutu izdüşümü (modüller arası tekrar kırılır), büyük ölçekli ton oynaması,
    pencere altlarından inen dikey yağmur izleri, girintilerde kir (AO), kenarlarda hafif aşınma (pointiness)."""
    m = bpy.data.materials.new(ad); m.use_nodes = True; nt = m.node_tree; n = nt.nodes; L = nt.links
    p = next(x for x in n if x.type == "BSDF_PRINCIPLED")
    geo = n.new("ShaderNodeNewGeometry")
    mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1 / olcek,) * 3; L.new(geo.outputs["Position"], mp.inputs[0])
    def tx(dosya, renk=True):
        t = n.new("ShaderNodeTexImage"); t.image = _img(f"{DOKU}{doku}/{doku}_{dosya}", renk); t.projection = "BOX"; t.projection_blend = 0.3
        L.new(mp.outputs[0], t.inputs[0]); return t
    alb = tx("renk.jpg")
    # makro ton oynaması (2–6 m ölçekli lekeler)
    mak = n.new("ShaderNodeTexNoise"); mak.inputs["Scale"].default_value = 0.18; mak.inputs["Detail"].default_value = 3; L.new(geo.outputs["Position"], mak.inputs[0])
    mkr = n.new("ShaderNodeMapRange"); mkr.inputs["To Min"].default_value = 0.82; mkr.inputs["To Max"].default_value = 1.1; L.new(mak.outputs[0], mkr.inputs[0])
    # yağmur izi: z yönünde uzatılmış gürültü
    ym = n.new("ShaderNodeMapping"); ym.inputs["Scale"].default_value = (3.0, 3.0, 0.25); L.new(geo.outputs["Position"], ym.inputs[0])
    yg = n.new("ShaderNodeTexNoise"); yg.inputs["Scale"].default_value = 6.0; yg.inputs["Detail"].default_value = 6; L.new(ym.outputs[0], yg.inputs[0])
    yr = n.new("ShaderNodeMapRange"); yr.inputs["From Min"].default_value = 0.45; yr.inputs["From Max"].default_value = 0.75; yr.inputs["To Min"].default_value = 1.0; yr.inputs["To Max"].default_value = 0.62
    L.new(yg.outputs[0], yr.inputs[0])
    # girinti kiri (AO) ve kenar aşınması (pointiness)
    ao = n.new("ShaderNodeAmbientOcclusion"); ao.inputs["Distance"].default_value = 0.35; ao.samples = 8
    aor = n.new("ShaderNodeMapRange"); aor.inputs["To Min"].default_value = 0.45; aor.inputs["To Max"].default_value = 1.0; L.new(ao.outputs["AO"], aor.inputs[0])
    pt = n.new("ShaderNodeMapRange"); pt.inputs["From Min"].default_value = 0.5; pt.inputs["From Max"].default_value = 0.56; pt.inputs["To Min"].default_value = 1.0; pt.inputs["To Max"].default_value = 1.25
    L.new(geo.outputs["Pointiness"], pt.inputs[0])
    def carp(a_out, b_out):
        mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 1
        L.new(a_out, mx.inputs[6]); L.new(b_out, mx.inputs[7]); return mx.outputs[2]
    tn = n.new("ShaderNodeRGB"); tn.outputs[0].default_value = (*ton, 1)
    c = carp(alb.outputs[0], tn.outputs[0]); c = carp(c, mkr.outputs[0]); c = carp(c, yr.outputs[0]); c = carp(c, aor.outputs[0]); c = carp(c, pt.outputs[0])
    L.new(c, p.inputs["Base Color"])
    rg = tx("puruz.jpg", False); rr = n.new("ShaderNodeMapRange"); rr.inputs["To Min"].default_value = 0.6; rr.inputs["To Max"].default_value = 0.95
    L.new(rg.outputs[0], rr.inputs[0]); L.new(rr.outputs[0], p.inputs["Roughness"])
    nm = tx("normal.jpg", False); nn = n.new("ShaderNodeNormalMap"); nn.inputs["Strength"].default_value = 1.0
    L.new(nm.outputs[0], nn.inputs["Color"]); L.new(nn.outputs[0], p.inputs["Normal"])
    return m

def granit(ad, ton=(0.06, 0.062, 0.066)):
    """Cilalı koyu granit: iki ölçekli benek (Voronoi + gürültü), düşük pürüz, hafif yansıma oynaması."""
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links
    p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); geo = n.new("ShaderNodeNewGeometry")
    v = n.new("ShaderNodeTexVoronoi"); v.inputs["Scale"].default_value = 90; L.new(geo.outputs["Position"], v.inputs[0])
    g = n.new("ShaderNodeTexNoise"); g.inputs["Scale"].default_value = 400; g.inputs["Detail"].default_value = 4; L.new(geo.outputs["Position"], g.inputs[0])
    cr = n.new("ShaderNodeValToRGB"); cr.color_ramp.elements[0].color = (*ton, 1); cr.color_ramp.elements[1].color = (ton[0] * 3.2, ton[1] * 3.2, ton[2] * 3.2, 1)
    cr.color_ramp.elements[0].position = 0.45; cr.color_ramp.elements[1].position = 0.75
    mx = n.new("ShaderNodeMix"); mx.data_type = "FLOAT"; mx.inputs["Factor"].default_value = 0.5; L.new(v.outputs["Distance"], mx.inputs[2]); L.new(g.outputs[0], mx.inputs[3])
    L.new(mx.outputs[0], cr.inputs[0]); L.new(cr.outputs[0], p.inputs["Base Color"])
    rr = n.new("ShaderNodeMapRange"); rr.inputs["To Min"].default_value = 0.12; rr.inputs["To Max"].default_value = 0.3; L.new(g.outputs[0], rr.inputs[0]); L.new(rr.outputs[0], p.inputs["Roughness"])
    return m

def islak_asfalt(ad):
    """Asfalt + gürültü maskeli su birikintileri (koyu, aynalı) — akşam ışıkları yansısın."""
    m = pbr(ad, "asphalt_02", 3.0, (0.7, 0.7, 0.72), 0.6, nesne_uzay=True); n = m.node_tree.nodes; L = m.node_tree.links
    p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); geo = n.new("ShaderNodeNewGeometry")
    nz = n.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 0.35; nz.inputs["Detail"].default_value = 5; L.new(geo.outputs["Position"], nz.inputs[0])
    msk = n.new("ShaderNodeMapRange"); msk.inputs["From Min"].default_value = 0.63; msk.inputs["From Max"].default_value = 0.66; L.new(nz.outputs[0], msk.inputs[0])
    eski_r = p.inputs["Roughness"].links[0].from_socket if p.inputs["Roughness"].links else None
    rmx = n.new("ShaderNodeMix"); rmx.data_type = "FLOAT"; L.new(msk.outputs[0], rmx.inputs[0])
    if eski_r: L.new(eski_r, rmx.inputs[2])
    else: rmx.inputs[2].default_value = 0.6
    rmx.inputs[3].default_value = 0.03; L.new(rmx.outputs[0], p.inputs["Roughness"])
    eski_c = p.inputs["Base Color"].links[0].from_socket if p.inputs["Base Color"].links else None
    cmx = n.new("ShaderNodeMix"); cmx.data_type = "RGBA"; cmx.blend_type = "MULTIPLY"; L.new(msk.outputs[0], cmx.inputs[0])
    if eski_c: L.new(eski_c, cmx.inputs[6])
    cmx.inputs[7].default_value = (0.45, 0.45, 0.47, 1); L.new(cmx.outputs[2], p.inputs["Base Color"])
    return m

def doseme_tasi(ad):
    """Beton döşeme taşı: 60 × 30 cm, 6 mm derz, taş başına ton oynaması, derzlerde kir, hafif ıslaklık."""
    m = bpy.data.materials.new(ad); m.use_nodes = True; n = m.node_tree.nodes; L = m.node_tree.links
    p = next(x for x in n if x.type == "BSDF_PRINCIPLED"); geo = n.new("ShaderNodeNewGeometry")
    b = n.new("ShaderNodeTexBrick"); b.inputs["Scale"].default_value = 1.0; b.inputs["Mortar Size"].default_value = 0.008
    b.inputs["Brick Width"].default_value = 0.6; b.inputs["Row Height"].default_value = 0.3; b.offset = 0.5
    b.inputs["Color1"].default_value = (0.42, 0.42, 0.41, 1); b.inputs["Color2"].default_value = (0.33, 0.33, 0.33, 1); b.inputs["Mortar"].default_value = (0.08, 0.08, 0.08, 1)
    L.new(geo.outputs["Position"], b.inputs["Vector"])
    nz = n.new("ShaderNodeTexNoise"); nz.inputs["Scale"].default_value = 3; L.new(geo.outputs["Position"], nz.inputs[0])
    mx = n.new("ShaderNodeMix"); mx.data_type = "RGBA"; mx.blend_type = "MULTIPLY"; mx.inputs["Factor"].default_value = 0.5
    L.new(b.outputs["Color"], mx.inputs[6]); L.new(nz.outputs["Color"], mx.inputs[7]); L.new(mx.outputs[2], p.inputs["Base Color"])
    rr = n.new("ShaderNodeMapRange"); rr.inputs["To Min"].default_value = 0.35; rr.inputs["To Max"].default_value = 0.85; L.new(nz.outputs[0], rr.inputs[0]); L.new(rr.outputs[0], p.inputs["Roughness"])
    bm = n.new("ShaderNodeBump"); bm.inputs["Strength"].default_value = 0.4; L.new(b.outputs["Fac"], bm.inputs["Height"]); L.new(bm.outputs[0], p.inputs["Normal"])
    return m

M = dict(
    beton=islenmis_beton("Beton_Prekast", "concrete_wall_008", 2.4, (0.74, 0.79, 0.95)),
    derz=pbr("Derz", None, ton=(0.03, 0.03, 0.035), puruz=0.9),
    alu=pbr("Aluminyum", None, ton=(0.16, 0.17, 0.18), puruz=0.32, metal=1.0),
    cam=cam_malzeme(),
    celik=pbr("Celik_Koyu", None, ton=(0.035, 0.037, 0.04), puruz=0.45, metal=1.0),
    kol=pbr("Kapi_Kol", None, ton=(0.8, 0.8, 0.82), puruz=0.18, metal=1.0),
    asfalt=islak_asfalt("Asfalt"), granit=granit("Granit"),
    kaldirim=doseme_tasi("Kaldirim"),
    rihtim=pbr("Rihtim", "concrete_floor_worn_001", 3.0, (0.7, 0.7, 0.69), 0.75, nesne_uzay=True),
    bordur=pbr("Bordur", None, ton=(0.55, 0.55, 0.53), puruz=0.8),
    deniz=pbr("Deniz", None, ton=(0.006, 0.018, 0.026), puruz=0.04),
    ic_zemin=pbr("IcZemin", None, ton=(0.08, 0.085, 0.09), puruz=0.25),
    ic_duvar=pbr("IcDuvar", None, ton=(0.5, 0.5, 0.52), puruz=0.7),
    ic_tavan=pbr("IcTavan", None, ton=(0.7, 0.7, 0.72), puruz=0.8),
    led=pbr("LED", None, ton=(1, 1, 1), isima=(1.0, 0.92, 0.82), isima_guc=40.0),
    ledsoguk=pbr("LEDSoguk", None, ton=(1, 1, 1), isima=(0.85, 0.92, 1.0), isima_guc=10.0),
    ikaz=pbr("IkazKirmizi", None, ton=(1, 0.05, 0.05), isima=(1, 0.05, 0.05), isima_guc=40.0),
    band=pbr("CatiBandi", None, ton=(0.03, 0.032, 0.035), puruz=0.5, metal=0.6),
    konteyner=[pbr(f"Konteyner{i}", "corrugated_iron_02", 2.0, c, 0.55, 0.4, nesne_uzay=True) for i, c in enumerate([(0.45, 0.1, 0.07), (0.08, 0.2, 0.38), (0.12, 0.3, 0.16), (0.55, 0.4, 0.1), (0.4, 0.4, 0.4)])],
    vinc=pbr("Vinc", None, ton=(0.35, 0.08, 0.06), puruz=0.5, metal=0.5),
    sehir=dokulu_isima("Sehir", KOK + "Assets/Vanta/Dokular/sehir_renk.png", KOK + "Assets/Vanta/Dokular/sehir_isima.png", 12.0, 3.0),
    zemin_koyu=pbr("KarsiKiyi", None, ton=(0.05, 0.05, 0.055), puruz=0.8),
    beyaz=pbr("BeyazBoya", None, ton=(0.8, 0.8, 0.78), puruz=0.5),
    sari=pbr("SariBoya", None, ton=(0.75, 0.55, 0.05), puruz=0.5),
    tel=pbr("Tel", None, ton=(0.5, 0.5, 0.52), puruz=0.35, metal=1.0),
    haki=pbr("Haki", None, ton=(0.16, 0.17, 0.12), puruz=0.6),
)

# ------------------------------------------------------------------ geometri yardımcıları
def kutu(ad, x0, y0, z0, x1, y1, z1, m, pah=0.0):
    me = bpy.data.meshes.new(ad); bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts:
        v.co.x = x0 + (v.co.x + 0.5) * (x1 - x0); v.co.y = y0 + (v.co.y + 0.5) * (y1 - y0); v.co.z = z0 + (v.co.z + 0.5) * (z1 - z0)
    if pah: bmesh.ops.bevel(bm, geom=list(bm.edges), offset=pah, segments=2, affect="EDGES", clamp_overlap=True)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        nrm = f.normal
        for l in f.loops:
            c = l.vert.co
            l[uv].uv = (c.x, c.y) if abs(nrm.z) > 0.7 else ((c.y, c.z) if abs(nrm.x) > 0.7 else (c.x, c.z))
    bm.to_mesh(me); bm.free(); o = bpy.data.objects.new(ad, me); sc.collection.objects.link(o); me.materials.append(m)
    return o

def silindir(ad, x, y, z0, z1, r, m, seg=24):
    bpy.ops.mesh.primitive_cylinder_add(vertices=seg, radius=r, depth=z1 - z0, location=(x, y, (z0 + z1) / 2))
    o = bpy.context.object; o.name = ad; o.data.materials.append(m); return o

def isik(ad, tip, konum, guc, renk=(1, 0.9, 0.75), yon=None, aci=None, boy=0.1):
    l = bpy.data.lights.new(ad, tip); l.energy = guc; l.color = renk
    if tip in ("POINT", "SPOT"): l.shadow_soft_size = boy
    if aci and tip == "SPOT": l.spot_size = math.radians(aci); l.spot_blend = 0.6
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum
    if yon: o.rotation_euler = Vector(yon).to_track_quat("-Z", "Y").to_euler()
    return o

# ------------------------------------------------------------------ kit modülleri
_kit_onbellek = {}
def kit(ad, x, y, rotz, z0):
    """Kit modülü: pivot sol-alt-dış köşe; rotz: 0 ön (-y dış), 180 arka, -90 sol, 90 sağ."""
    if ad not in _kit_onbellek:
        once = set(bpy.data.objects)
        bpy.ops.import_scene.fbx(filepath=KIT + ad + ".fbx")
        yeni = [o for o in bpy.data.objects if o not in once]
        mesh = next(o for o in yeni if o.type == "MESH")
        for o in yeni:
            if o.type != "MESH": bpy.data.objects.remove(o)
        for s in mesh.material_slots:
            b = s.material.name.split(".")[0] if s.material else ""
            esl = {"Beton_Prekast": "beton", "Derz": "derz", "Aluminyum": "alu", "Cam": "cam", "Celik_Koyu": "celik", "Kapi_Kol": "kol"}
            if b in esl: s.material = M[esl[b]]
        mesh.parent = None
        bpy.ops.object.select_all(action="DESELECT"); mesh.select_set(True); bpy.context.view_layer.objects.active = mesh
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)   # FBX eksen/ölçek dönüşümünü ağa göm
        bpy.context.view_layer.update()
        _kit_onbellek[ad] = mesh
        sc.collection.objects.unlink(mesh)   # şablon sahnede durmaz; kopyaları kullanılır
    src = _kit_onbellek[ad]
    o = bpy.data.objects.new(ad, src.data); sc.collection.objects.link(o)
    o.location = (x, y, z0); o.rotation_euler = (0, 0, math.radians(rotz))
    return o

DY = 0.15
GERI = 4.0   # üst kat (kat 2) ön cepheden geri çekilme
for kat in range(2):   # zemin + 1. kat: masif, dar pencereli
    z0 = kat * KH
    for i in range(10):
        m = "SM_Cephe_Panel" if i in (0, 9) else "SM_Cephe_Dar"
        if kat == 0: m = "SM_Cephe_Giris" if i in (2, 3) else "SM_Cephe_Garaj" if i in (7, 8) else "SM_Cephe_Panel" if i in (6, 9) else m
        kit(m, i * 4, -DY, 0, z0)
    for i in range(10): kit("SM_Cephe_Panel" if i >= 6 else "SM_Cephe_Dar", i * 4 + 4, D + DY, 180, z0)
    for i in range(6):
        kit("SM_Cephe_Panel" if i == 5 else "SM_Cephe_Dar", -DY, i * 4 + 4, -90, z0)
        for k in range(4): kit("SM_Cephe_Lamel", -DY, i * 4 + k + 0.54, -90, z0)
    for i in range(6): kit("SM_Cephe_Panel" if (kat == 0 and i < 4) or i == 5 else "SM_Cephe_Dar", W + DY, i * 4, 90, z0)
    for (x, y) in ((-DY, -DY), (W - DY, -DY), (-DY, D - DY), (W - DY, D - DY)): kit("SM_Cephe_Kose", x, y, 0, z0)
z2 = 2 * KH   # üst kat: operasyon katı, her yanı koyu giydirme cam, önden geri çekik
for i in range(10): kit("SM_Cephe_Giydirme", i * 4, GERI - DY, 0, z2)
for i in range(10): kit("SM_Cephe_Giydirme", i * 4 + 4, D + DY, 180, z2)
for i in range(1, 6): kit("SM_Cephe_Giydirme", -DY, i * 4 + 4, -90, z2); kit("SM_Cephe_Giydirme", W + DY, i * 4, 90, z2)
for (x, y) in ((-DY, GERI - DY), (W - DY, GERI - DY), (-DY, D - DY), (W - DY, D - DY)): kit("SM_Cephe_Kose", x, y, 0, z2)
for i in range(10):   # teras korkuluğu (kat 1 çatısı)
    if not (5 <= i <= 7): kit("SM_Korkuluk", i * 4, -DY - 0.05, 0, z2)
for i in range(10): kit("SM_Cephe_Harpusta", i * 4, GERI - DY, 0, Y3 + 0.4)
# YÖNETİM KUTUSU: kat 1–2'de 4 m öne taşan koyu camlı hacim, kalın beton çerçeve (operasyon merkezi + direktör katı)
bx0, bx1, by0 = 20.0, 32.0, -4.15
for kat in (1, 2):
    z0 = kat * KH
    for i in range(3): kit("SM_Cephe_Giydirme", bx0 + i * 4, by0, 0, z0)
    kit("SM_Cephe_Giydirme", bx0, -DY, -90, z0); kit("SM_Cephe_Giydirme", bx1, by0, 90, z0)
kutu("KutuAlt", bx0 - 0.5, by0 - 0.5, KH - 0.55, bx1 + 0.5, GERI - 0.2, KH, M["beton"], 0.02)
kutu("KutuUst", bx0 - 0.5, by0 - 0.5, Y3, bx1 + 0.5, GERI - 0.2, Y3 + 0.7, M["beton"], 0.02)
kutu("KutuSol", bx0 - 0.5, by0 - 0.5, KH - 0.55, bx0 - 0.1, -0.15, Y3 + 0.7, M["beton"], 0.02)
kutu("KutuSag", bx1 + 0.1, by0 - 0.5, KH - 0.55, bx1 + 0.5, -0.15, Y3 + 0.7, M["beton"], 0.02)
kutu("KutuDoseme", bx0, by0, z2 - 0.25, bx1, -0.15, z2, M["ic_zemin"])
for kat in (1, 2):
    l = bpy.data.lights.new(f"KutuIc{kat}", "AREA"); l.size = 11; l.size_y = 3.5; l.energy = 5000; l.color = (0.85, 0.92, 1.0)
    o = bpy.data.objects.new(l.name, l); sc.collection.objects.link(o); o.location = ((bx0 + bx1) / 2, (by0 - 0.15) / 2, kat * KH + 3.55)
    kutu(f"KutuTavan{kat}", bx0, by0, kat * KH + 3.62, bx1, -0.15, kat * KH + 3.64, M["ic_tavan"])
    for x in range(21, 32, 2): kutu(f"KutuEkran{kat}{x}", x - 0.5, by0 + 1.4, kat * KH + 0.8, x + 0.5, by0 + 1.45, kat * KH + 1.4, M["ledsoguk"])
kutu("TerasDoseme", -0.15, -0.15, z2 + 0.0, W + 0.15, GERI - 0.15, z2 + 0.06, M["kaldirim"])
tel_orgu = bpy.data.materials.new("TelOrgu"); tel_orgu.use_nodes = True
po = next(x for x in tel_orgu.node_tree.nodes if x.type == "BSDF_PRINCIPLED"); po.inputs["Base Color"].default_value = (0.4, 0.4, 0.42, 1); po.inputs["Metallic"].default_value = 1; po.inputs["Alpha"].default_value = 0.22
def cit(x0, y0, x1, y1):
    L = math.hypot(x1 - x0, y1 - y0); n = max(1, int(L / 3)); dx, dy = (x1 - x0) / n, (y1 - y0) / n
    for i in range(n + 1): silindir(f"CitDirek", x0 + dx * i, y0 + dy * i, 0, 2.6, 0.04, M["tel"], 10)
    bpy.ops.mesh.primitive_plane_add(size=1); o = bpy.context.object; o.name = "CitOrgu"
    o.scale = (L, 2.4, 1); o.location = ((x0 + x1) / 2, (y0 + y1) / 2, 1.25); o.rotation_euler = (math.radians(90), 0, math.atan2(y1 - y0, x1 - x0)); o.data.materials.append(tel_orgu)
    for i in range(int(L / 0.45)):   # jiletli tel bobinleri
        t = (i + 0.5) / int(L / 0.45)
        bpy.ops.mesh.primitive_torus_add(major_radius=0.3, minor_radius=0.008, major_segments=16, minor_segments=4,
                                         location=(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, 2.85), rotation=(0, math.radians(90), math.atan2(y1 - y0, x1 - x0)))
        bpy.context.object.data.materials.append(M["tel"])
# ------------------------------------------------------------------ VANTA KAMPÜSÜ: ek binalar (aynı kit → aynı kurum dili)
def ek_bina(ad, x0, y0, nx, ny, katlar, secici, ic_renk=(1.0, 0.86, 0.68), cati_ekipman=True):
    """x0,y0: sol-ön köşe; nx × ny modül (4 m); secici(kat, cephe, i) → modül adı ya da None."""
    Wb, Db = nx * 4.0, ny * 4.0
    for kat in range(katlar):
        z0 = kat * KH
        for i in range(nx):
            m = secici(kat, "on", i);   m and kit(m, x0 + i * 4, y0 - DY, 0, z0)
            m = secici(kat, "arka", i); m and kit(m, x0 + i * 4 + 4, y0 + Db + DY, 180, z0)
        for i in range(ny):
            m = secici(kat, "sol", i);  m and kit(m, x0 - DY, y0 + i * 4 + 4, -90, z0)
            m = secici(kat, "sag", i);  m and kit(m, x0 + Wb + DY, y0 + i * 4, 90, z0)
        for (x, y) in ((x0 - DY, y0 - DY), (x0 + Wb - DY, y0 - DY), (x0 - DY, y0 + Db - DY), (x0 + Wb - DY, y0 + Db - DY)): kit("SM_Cephe_Kose", x, y, 0, z0)
        kutu(f"{ad}_Doseme{kat}", x0 - 0.15, y0 - 0.15, z0 - 0.25, x0 + Wb + 0.15, y0 + Db + 0.15, z0, M["ic_zemin"])
        kutu(f"{ad}_Tavan{kat}", x0 + 0.15, y0 + 0.15, z0 + 3.62, x0 + Wb - 0.15, y0 + Db - 0.15, z0 + 3.64, M["ic_tavan"])
        l = bpy.data.lights.new(f"{ad}_Ic{kat}", "AREA"); l.size = Wb - 1; l.size_y = Db - 1; l.energy = 30 * Wb * Db; l.color = ic_renk
        o = bpy.data.objects.new(l.name, l); sc.collection.objects.link(o); o.location = (x0 + Wb / 2, y0 + Db / 2, z0 + 3.5)
    zt = katlar * KH
    kutu(f"{ad}_Cati", x0 - 0.15, y0 - 0.15, zt - 0.25, x0 + Wb + 0.15, y0 + Db + 0.15, zt + 0.35, M["band"])
    for i in range(nx): kit("SM_Cephe_Harpusta", x0 + i * 4, y0 - DY, 0, zt + 0.35); kit("SM_Cephe_Harpusta", x0 + i * 4 + 4, y0 + Db + DY, 180, zt + 0.35)
    if cati_ekipman:
        for j in range(max(1, nx // 3)):
            cx = x0 + 3 + j * (Wb - 6) / max(1, nx // 3 - 0.999); kutu(f"{ad}_Sogutucu{j}", cx, y0 + Db / 2 - 1.2, zt + 0.35, cx + 2.4, y0 + Db / 2 + 1.2, zt + 1.75, M["alu"], 0.03)
    return Wb, Db

# SOL: taktik eğitim ve araç hangarı (2 kat, zemin katta sıra garaj kapıları)
ek_bina("Hangar", -44.0, 2.0, 7, 5, 2, lambda k, c, i: ("SM_Cephe_Garaj" if (k == 0 and c == "on" and i % 2 == 0) else "SM_Cephe_Panel" if k == 0 else "SM_Cephe_Dar") if c != "sag" else "SM_Cephe_Panel")
for i in range(0, 7, 2): isik(f"HangarKapiIsik{i}", "SPOT", (-44 + i * 4 + 2, 1.0, 3.9), 400, (1, 0.9, 0.75), yon=(0, -0.3, -1), aci=80)
# SAĞ: veri ve haberleşme merkezi (penceresiz masif, çatı anten parkı)
Wv, Dv = ek_bina("VeriMerkezi", 56.0, 0.0, 6, 6, 2, lambda k, c, i: "SM_Cephe_Panel" if not (c == "on" and k == 1 and i in (2, 3)) else "SM_Cephe_Dar", (0.75, 0.88, 1.0))
for (x, y) in ((60, 6), (72, 16)): silindir(f"VMAnten{x}", x, y, 2 * KH, 2 * KH + 22, 0.15, M["alu"], 12); kutu(f"VMIkaz{x}", x - 0.15, y - 0.15, 2 * KH + 22, x + 0.15, y + 0.15, 2 * KH + 22.3, M["ikaz"])
for (x, y, r) in ((65, 4, 1.8), (70, 9, 2.4), (62, 18, 1.4)):
    bpy.ops.mesh.primitive_uv_sphere_add(radius=r, location=(x, y, 2 * KH + 1.4 + r * 0.5)); d = bpy.context.object; d.scale = (1, 0.25, 1); d.rotation_euler = (math.radians(-35), 0, math.radians(190)); d.data.materials.append(M["beyaz"])
    silindir(f"VMCanakAyak{x}", x, y, 2 * KH, 2 * KH + 1.4, 0.1, M["alu"], 10)
# ARKA (rıhtım): deniz birimi tekne hangarı — suya bakan yüksek kapı + iki bot
ek_bina("DenizBirimi", -30.0, D + 4.0, 5, 3, 2, lambda k, c, i: ("SM_Cephe_Garaj" if (c == "arka" and k == 0 and i in (1, 2, 3)) else "SM_Cephe_Panel") if c != "on" or k > 0 else ("SM_Cephe_Giris" if i == 2 else "SM_Cephe_Panel"))
bot = pbr("BotGovde", None, ton=(0.08, 0.09, 0.1), puruz=0.4); turuncu = pbr("BotTuruncu", None, ton=(0.8, 0.3, 0.05), puruz=0.6)
for x in (-24.0, -14.0):
    kutu(f"Bot{x}", x - 1.3, D + 21.2, -1.9, x + 1.3, D + 29.0, -1.1, bot, 0.25); kutu(f"BotKenar{x}", x - 1.45, D + 21.0, -1.6, x + 1.45, D + 29.2, -1.05, turuncu, 0.3)
    kutu(f"BotKonsol{x}", x - 0.7, D + 24.0, -1.1, x + 0.7, D + 25.5, 0.2, bot, 0.05); isik(f"BotNav{x}", "POINT", (x, D + 24.6, 0.5), 15, (0.2, 1, 0.3), boy=0.03)
# ÖN (caddenin karşısı): lojistik ve personel binası (4 kat, alt 2 dar pencere, üst 2 koyu cam)
ek_bina("Lojistik", -4.0, -58.0, 9, 5, 4, lambda k, c, i: ("SM_Cephe_Giydirme" if k >= 2 else "SM_Cephe_Dar") if c in ("arka", "sol", "sag") else None)
kutu("LojistikOnDuvar", -4.3, -58.3, 0, 32.3, -57.9, 4 * KH, M["beton"])   # sokağa sırtını dönen ön cephe (kamera görmez)
kutu("KarsiKaldirim", -80, -40.0, -0.3, 120, -26.0, 0.0, M["kaldirim"]); kutu("KarsiBordur", -80, -26.2, -0.3, 120, -26.0, 0.0, M["bordur"])
kutu("KarsiAvlu", -80, -58.5, -0.3, 120, -40.0, -0.02, M["kaldirim"])
cit(-6, -27.0, 34, -27.0)
# kampüs çiti tüm alanı sarar (sol hangar ve sağ veri merkezi dahil)
cit(-50, -6, -50, D + 18); cit(84, -6, 84, D + 18)

# döşemeler, çatı, iç mekân (camdan görünen aydınlık katlar)
for kat in range(4):
    z = kat * KH
    kutu(f"Doseme{kat}", -0.15, -0.15, z - 0.25 if kat else -0.3, W + 0.15, D + 0.15, z, M["ic_zemin"] if kat < 3 else M["band"])
for kat in range(3):
    z = kat * KH
    kutu(f"Tavan{kat}", 0.15, 0.15, z + 3.62, W - 0.15, D - 0.15, z + 3.64, M["ic_tavan"])
    kutu(f"IcBolme{kat}", 0.15, D / 2 - 0.1, z, W - 0.15, D / 2 + 0.1, z + 3.62, M["ic_duvar"])
    for x in range(2, 40, 4):
        for y in (3.0, 7.5, 16.5, 21.0):
            kutu(f"Led{kat}_{x}_{y}", x - 1.4, y - 0.06, z + 3.58, x + 1.4, y + 0.06, z + 3.62, M["led"] if kat != 2 else M["ledsoguk"])
    for (y0i, y1i) in ((1.0, 11.0), (13.0, 23.0)):   # kat başına iki geniş tavan ışığı (camdan sıcak parlama)
        l = bpy.data.lights.new(f"IcAlan{kat}{y0i}", "AREA"); l.shape = "RECTANGLE"; l.size = 36; l.size_y = 9; l.energy = 16000
        l.color = (1.0, 0.86, 0.68) if kat != 2 else (0.85, 0.92, 1.0)
        o = bpy.data.objects.new(l.name, l); sc.collection.objects.link(o); o.location = (W / 2, (y0i + y1i) / 2, z + 3.55)
    for x in range(2, 40, 8):   # masa sırası silüetleri (camdan bakınca boş oda görünmesin)
        for y in (4.5, 19.5):
            kutu(f"Masa{kat}_{x}_{y}", x - 1.5, y - 0.4, z + 0.72, x + 1.5, y + 0.4, z + 0.76, M["beyaz"])
            kutu(f"Ekran{kat}_{x}_{y}", x - 0.6, y - 0.05, z + 0.8, x + 0.6, y, z + 1.2, M["ledsoguk"])
# çatı bandı (ön + sol) ve VANTA harfleri
kutu("CatiBandiYan", -0.65, GERI - 0.65, Y3 - 0.1, -0.15, D + 0.65, Y3 + 1.6, M["band"])
kutu("BandLedYan", -0.66, GERI - 0.66, Y3 - 0.12, -0.6, D + 0.66, Y3 - 0.08, M["led"])
harf = alfa_malzeme("Harf", LOGO + "harf_renk.png", metal=1.0, puruz=0.3)
bpy.ops.mesh.primitive_plane_add(size=1, location=(-0.72, (D + GERI) / 2, Y3 + 0.75)); o = bpy.context.object; o.name = "VANTA_Harf"
o.scale = (1.15 / 0.875 * 4096 / 640, 1.15 / 0.875, 1); o.rotation_euler = (math.radians(90), 0, math.radians(-90)); o.data.materials.append(harf)
for i in range(5): isik(f"HarfHale{i}", "POINT", (-0.68, (D + GERI) / 2 + (i - 2) * 1.55, Y3 + 0.75), 60, (1, 0.95, 0.85), boy=0.05)
# granit kaide: tüm binanın zemin seviyesinde 0,9 m koyu granit kaplama (kale hissi, darbe dayanımı)
kutu("KaideOn", -0.3, -0.32, -0.05, W + 0.3, -0.15, 0.9, M["granit"]); kutu("KaideArka", -0.3, D + 0.15, -0.05, W + 0.3, D + 0.32, 0.9, M["granit"])
kutu("KaideSol", -0.32, -0.3, -0.05, -0.15, D + 0.3, 0.9, M["granit"]); kutu("KaideSag", W + 0.15, -0.3, -0.05, W + 0.32, D + 0.3, 0.9, M["granit"])
# GÜVENLİK KÖŞKÜ (ziyaretçi araması bina dışında): girişin önüne 6,5 m çıkan granit duvarlı, cam cepheli köşk;
# amblem köşkün dolu granit alnına (frize) monte — pencereye değil
kx0, kx1, ky0, ky1, kh = 7.6, 16.4, -6.8, -0.15, 4.6
kutu("KoskSolDuvar", kx0, ky0, 0, kx0 + 0.6, ky1, kh, M["granit"], 0.01); kutu("KoskSagDuvar", kx1 - 0.6, ky0, 0, kx1, ky1, kh, M["granit"], 0.01)
kutu("KoskCati", kx0 - 0.3, ky0 - 0.4, kh, kx1 + 0.3, ky1, kh + 0.45, M["beton"], 0.02)
kutu("KoskFriz", kx0 + 0.6, ky0, 3.0, kx1 - 0.6, ky0 + 0.6, kh, M["granit"], 0.01)
kutu("KoskCam", kx0 + 0.6, ky0 + 0.25, 0, kx1 - 0.6, ky0 + 0.27, 3.0, M["cam"])
for x in (9.9, 12.0, 14.1): kutu(f"KoskDikme{x}", x - 0.04, ky0 + 0.2, 0, x + 0.04, ky0 + 0.34, 3.0, M["alu"])
kutu("KoskTavanLed", kx0 + 0.8, ky0 + 0.8, kh - 0.05, kx1 - 0.8, ky1 - 0.5, kh - 0.02, M["led"])
isik("KoskIc", "AREA", (12, (ky0 + ky1) / 2, kh - 0.1), 900, (1, 0.88, 0.72))
for x in (9.0, 15.0): kutu(f"XRay{x}", x - 0.4, -4.4, 0, x + 0.4, -2.4, 1.1, M["beyaz"], 0.03)   # tarama cihazları
for x in (10.6, 13.4): kutu(f"Turnike{x}", x - 0.1, -2.0, 0, x + 0.1, -1.0, 1.0, M["alu"])
tab = alfa_malzeme("Tabela", LOGO + "tabela_renk.png", metal=0.75, puruz=0.3)
bpy.ops.mesh.primitive_plane_add(size=1.45, location=(12, ky0 - 0.012, 3.8)); o = bpy.context.object; o.name = "KoskMuhur"; o.rotation_euler = (math.radians(90), 0, 0); o.data.materials.append(tab)
isik("MuhurSpot", "SPOT", (12, ky0 - 1.6, 2.2), 180, (1, 0.9, 0.75), yon=(0, 1.0, 1.0), aci=25, boy=0.05)
harfm = alfa_malzeme("HarfKosk", LOGO + "harf_renk.png", metal=1.0, puruz=0.3)
bpy.ops.mesh.primitive_plane_add(size=1, location=(12, ky0 - 0.42, kh + 0.225)); o = bpy.context.object; o.name = "KoskYazi"
o.scale = (0.32 / 0.875 * 4096 / 640, 0.32 / 0.875, 1); o.rotation_euler = (math.radians(90), 0, 0); o.data.materials.append(harfm)
# ANIT TABELA: kapıda bağımsız granit duvar, mühür + VANTA, zeminden yukarı ışık
kutu("AnitDuvar", 21.0, -7.6, 0, 27.0, -6.9, 2.3, M["granit"], 0.02); kutu("AnitKaide", 20.8, -7.8, -0.05, 27.2, -6.7, 0.25, M["beton"], 0.02)
bpy.ops.mesh.primitive_plane_add(size=1.7, location=(22.4, -7.612, 1.25)); o = bpy.context.object; o.name = "AnitMuhur"; o.rotation_euler = (math.radians(90), 0, 0); o.data.materials.append(tab)
bpy.ops.mesh.primitive_plane_add(size=1, location=(25.0, -7.612, 1.3)); o = bpy.context.object; o.name = "AnitYazi"
o.scale = (0.55 / 0.875 * 4096 / 640 * 0.55, 0.55 / 0.875, 1); o.rotation_euler = (math.radians(90), 0, 0); o.data.materials.append(harfm)
for x in (22.0, 24.0, 26.0): isik(f"AnitUplight{x}", "SPOT", (x, -8.3, 0.05), 120, (1, 0.88, 0.7), yon=(0, 0.35, 1), aci=40, boy=0.03)
# araç saldırısı önlemi (HVM): kaldırım boyunca beton saksılar (içinde çalı), giriş önünde bollard
for x in list(range(-2, 7, 3)) + list(range(18, 26, 3)):
    kutu(f"Saksi{x}", x, -7.5, 0, x + 1.8, -6.6, 0.75, M["beton"], 0.04)
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=2, radius=0.55, location=(x + 0.9, -7.05, 1.0)); b = bpy.context.object; b.scale = (1.4, 0.75, 0.6); b.data.materials.append(M["haki"])
# ------------------------------------------------------------------ dış çevre
kutu("Cadde", -80, -26, -0.3, 120, -8.2, -0.12, M["asfalt"])
for x in range(-78, 120, 6): kutu(f"Serit{x}", x, -16.1, -0.12, x + 3, -15.95, -0.115, M["beyaz"])
kutu("Bordur", -80, -8.2, -0.3, 120, -7.95, 0.0, M["bordur"])
kutu("Kaldirim", -80, -7.95, -0.3, 120, -0.15, 0.0, M["kaldirim"])
kutu("YanZeminSol", -80, -0.15, -0.3, -0.15, D + 0.15, 0.0, M["kaldirim"]); kutu("YanZeminSag", W + 0.15, -0.15, -0.3, 120, D + 0.15, 0.0, M["kaldirim"])
kutu("Rihtim", -80, D + 0.15, -0.3, 120, D + 20, 0.0, M["rihtim"])
kutu("RihtimKenar", -80, D + 20, -3.0, 120, D + 20.6, 0.05, M["derz"])
kutu("Deniz", -400, D + 20.6, -1.9, 400, D + 700, -1.85, M["deniz"])
for x in range(-50, 100, 9): silindir(f"Baba{x}", x, D + 19.8, 0, 0.6, 0.2, M["celik"])
# sokak lambaları (Poly Haven)
def gltf(yol, konum, rotz=0, hedef_boy=None):
    once = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=yol)
    yeni = [o for o in bpy.data.objects if o not in once]; kok = [o for o in yeni if o.parent is None]
    bos = bpy.data.objects.new("grup", None); sc.collection.objects.link(bos)
    for o in kok: o.parent = bos
    bpy.context.view_layer.update()
    if hedef_boy:
        zs = [ (o.matrix_world @ Vector(c)).z for o in yeni if o.type == "MESH" for c in o.bound_box ]
        h = max(zs) - min(zs); bos.scale = (hedef_boy / h,) * 3
    bos.location = konum; bos.rotation_euler = (0, 0, math.radians(rotz)); return bos
for x in range(-44, 100, 16):
    # modern LED sokak direği (tarihî fener değil): koyu çelik direk + yatay kol + ince LED başlık
    silindir(f"Direk{x}", x, -7.6, 0, 7.5, 0.09, M["celik"], 16); kutu(f"Kol{x}", x - 0.05, -9.0, 7.35, x + 0.05, -7.6, 7.45, M["celik"])
    kutu(f"Bas{x}", x - 0.2, -9.7, 7.25, x + 0.2, -8.9, 7.38, M["celik"]); kutu(f"BasLed{x}", x - 0.15, -9.65, 7.24, x + 0.15, -8.95, 7.25, M["led"])
    isik(f"Lamba{x}", "SPOT", (x, -9.3, 7.2), 1100, (1, 0.86, 0.7), yon=(0, -0.05, -1), aci=120, boy=0.15)
# rıhtım projektör direkleri
for x in (-30, 0, 30, 60, 90):
    silindir(f"Mast{x}", x, D + 10, 0, 16, 0.15, M["celik"]); kutu(f"MastBas{x}", x - 1.2, D + 9.6, 16, x + 1.2, D + 10.4, 16.3, M["led"])
    isik(f"MastIsik{x}", "SPOT", (x, D + 10, 15.8), 9000, (1, 0.7, 0.4), yon=(0, 0, -1), aci=120, boy=0.6)
# konteyner istifleri
for i in range(6):
    for k in range(3):
        for j in range(random.randint(1, 3)):
            x0, y0, z0 = 50 + i * 6.4, D + 1.5 + k * 2.6, j * 2.6
            kutu(f"Konteyner{i}{k}{j}", x0, y0, z0, x0 + 6.06, y0 + 2.44, z0 + 2.59, M["konteyner"][(i + k + j) % 5], 0.02)
# karşı kıyı: vinçler + 3D şehir silueti
for vx in (-40, -5, 30, 65):
    vy = D + 230
    kutu(f"VincA{vx}", vx - 9, vy - 1, 0, vx - 8, vy + 1, 46, M["vinc"]); kutu(f"VincB{vx}", vx + 8, vy - 1, 0, vx + 9, vy + 1, 46, M["vinc"])
    kutu(f"VincK{vx}", vx - 10, vy - 60, 44, vx + 10, vy + 25, 48, M["vinc"]); kutu(f"VincT{vx}", vx - 1, vy - 1, 46, vx + 1, vy + 1, 62, M["vinc"])
    kutu(f"VincI{vx}", vx - 0.4, vy - 0.4, 62, vx + 0.4, vy + 0.4, 62.8, M["ikaz"])
kutu("KarsiKiyi", -500, D + 205, -1.9, 500, D + 900, 0.6, M["zemin_koyu"])
# karşı kıyı: gerçek şehir modelleri (Sketchfab CC-BY, kredilerde), üç derinlik katmanı; bağlı kopyalar (bellek dostu)
SH = KOK + "Assets/Fab/Vanta/sehir/"
def kopya(bos, konum, rotz, olcek=1.0):
    yeni = bpy.data.objects.new("kopya", None); sc.collection.objects.link(yeni)
    def kopyala(o, ebeveyn):
        c = bpy.data.objects.new(o.name + "_k", o.data); sc.collection.objects.link(c)
        c.matrix_parent_inverse = o.matrix_parent_inverse.copy(); c.location = o.location; c.rotation_euler = o.rotation_euler; c.rotation_quaternion = o.rotation_quaternion
        c.rotation_mode = o.rotation_mode; c.scale = o.scale; c.parent = ebeveyn
        for k in o.children: kopyala(k, c)
    for k in bos.children: kopyala(k, yeni)
    yeni.scale = tuple(v * olcek for v in bos.scale); yeni.location = konum; yeni.rotation_euler = (0, 0, math.radians(rotz))
    return yeni
def sehir_yerlestir(yol, konum, genislik, rotz=0):
    """Şehir modeli: kapladığı alanın en uzun kenarını 'genislik' metreye ölçekler, XY merkezini konuma, tabanını zemine oturtur."""
    once = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=yol)
    yeni = [o for o in bpy.data.objects if o not in once]
    for o in yeni:
        if o.type in ("LIGHT", "CAMERA"): bpy.data.objects.remove(o)
    yeni = [o for o in bpy.data.objects if o not in once]
    bos = bpy.data.objects.new("sehir", None); sc.collection.objects.link(bos)
    for o in yeni:
        if o.parent is None: o.parent = bos
    bos.rotation_euler = (0, 0, math.radians(rotz)); bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in yeni if o.type == "MESH" for c in o.bound_box]
    dx = max(p.x for p in pts) - min(p.x for p in pts); dy = max(p.y for p in pts) - min(p.y for p in pts)
    bos.scale = (genislik / max(dx, dy),) * 3; bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in yeni if o.type == "MESH" for c in o.bound_box]
    cx = (max(p.x for p in pts) + min(p.x for p in pts)) / 2; cy = (max(p.y for p in pts) + min(p.y for p in pts)) / 2; zm = min(p.z for p in pts)
    bos.location = (konum[0] - cx, konum[1] - cy, konum[2] - zm)
    print("SEHIR", yol.split("/")[-1], "genislik", genislik, "yukseklik", round((max(p.z for p in pts) - zm), 1))
    return bos
blok = sehir_yerlestir(SH + "sehir_blok/sehir_blok.glb", (-120, D + 340, 0.6), 200)
sehir_yerlestir(SH + "sehir_blok/sehir_blok.glb", (110, D + 360, 0.6), 200, 90)
sehir_yerlestir(SH + "sehir_paket7/sehir_paket7.glb", (-40, D + 560, 0.6), 340, 20)
sehir_yerlestir(SH + "sehir_paket7/sehir_paket7.glb", (330, D + 600, 0.6), 300, 200)
sehir_yerlestir(SH + "gece_silueti/gece_silueti.glb", (150, D + 760, 0.6), 260, 0)
sehir_yerlestir(SH + "gece_silueti/gece_silueti.glb", (-280, D + 740, 0.6), 240, 70)
# KARA TARAFI (güney): kesintisiz kentsel zemin + şehir (ufukta boşluk kalmasın)
kutu("KaraZemin", -900, -1600, -0.4, 900, -58.5, -0.05, M["asfalt"])
kutu("KaraZeminYan1", -900, -58.5, -0.4, -80, D + 20.6, -0.05, M["asfalt"]); kutu("KaraZeminYan2", 120, -58.5, -0.4, 900, D + 20.6, -0.05, M["asfalt"])
sehir_yerlestir(SH + "sehir_blok/sehir_blok.glb", (40, -260, 0), 220, 180)
sehir_yerlestir(SH + "sehir_blok/sehir_blok.glb", (-220, -230, 0), 200, 270)
sehir_yerlestir(SH + "sehir_paket7/sehir_paket7.glb", (-60, -520, 0), 360, 100)
sehir_yerlestir(SH + "sehir_paket7/sehir_paket7.glb", (300, -470, 0), 320, 300)
sehir_yerlestir(SH + "gece_silueti/gece_silueti.glb", (100, -800, 0), 280, 180)
# ------------------------------------------------------------------ askerî üs + istihbarat katmanı
# çevre çiti: 2,4 m direkler + tel örgü (yarı saydam düzlem) + jiletli tel (spiral silindir dizisi)

# kontrol noktası: kulübe + kalkan bariyer + kama bariyer + bollardlar + beton bloklar
kutu("Kulube", 33.5, -6.6, 0, 36.0, -4.4, 2.7, M["beyaz"], 0.02); kutu("KulubeCam", 33.45, -6.62, 1.0, 36.05, -4.38, 2.3, M["cam"])
kutu("KulubeCati", 33.2, -6.9, 2.7, 36.3, -4.1, 2.85, M["celik"]); isik("KulubeIc", "POINT", (34.7, -5.5, 2.4), 150, (0.9, 0.95, 1))
kutu("BariyerAyak", 27.2, -5.6, 0, 27.6, -5.2, 1.0, M["sari"]); kutu("BariyerKol", 27.4, -5.47, 0.9, 33.2, -5.33, 1.0, M["beyaz"])
for x in range(28, 33): kutu(f"BariyerK{x}", x, -5.48, 0.899, x + 0.5, -5.32, 1.001, M["ikaz"])
kutu("KamaBariyer", 27.6, -4.6, 0, 33.2, -3.8, 0.35, M["sari"], 0.03)
for x in (6.2, 7.0, 17.0, 17.8): silindir(f"Bollard{x}", x, -7.2, 0, 1.0, 0.14, M["celik"], 20)
for x in (-6, -3, 0, 42, 45): kutu(f"NJBlok{x}", x, -6.4, 0, x + 2.0, -5.8, 0.8, M["kaldirim"], 0.05)
# bayrak direkleri
for x in (2.0, 3.6, 5.2):
    silindir(f"Bayrak{x}", x, -5.0, 0, 9.0, 0.05, M["alu"], 12)
    kutu(f"BayrakKumas{x}", x + 0.06, -5.0, 7.6, x + 1.9, -4.99, 8.8, M["band"])
# çatı: uydu çanakları, radom, anten direği, heli pisti, soğutma üniteleri
kutu("HeliPist", 20, 6, Y3 + 0.01, 32, 18, Y3 + 0.06, M["kaldirim"])
bpy.ops.mesh.primitive_circle_add(vertices=48, radius=5.2, fill_type="NOTHING", location=(26, 12, Y3 + 0.07))
c = bpy.context.object; c.name = "HeliDaire"
bpy.ops.object.convert(target="CURVE"); c.data.bevel_depth = 0.12; c.data.materials.append(M["sari"])
kutu("HeliH1", 24.6, 10.0, Y3 + 0.06, 25.2, 14.0, Y3 + 0.08, M["beyaz"]); kutu("HeliH2", 26.8, 10.0, Y3 + 0.06, 27.4, 14.0, Y3 + 0.08, M["beyaz"]); kutu("HeliH3", 25.2, 11.7, Y3 + 0.06, 26.8, 12.3, Y3 + 0.08, M["beyaz"])
bpy.ops.mesh.primitive_uv_sphere_add(radius=2.2, location=(8, 18, Y3 + 2.6)); r = bpy.context.object; r.name = "Radom"; r.data.materials.append(M["beyaz"])
silindir("RadomKaide", 8, 18, Y3, Y3 + 1.0, 1.6, M["celik"])
for (x, y, s) in ((4, 6, 1.6), (12, 7, 1.2), (36, 20, 2.0)):
    silindir(f"CanakAyak{x}", x, y, Y3, Y3 + 1.4, 0.1, M["alu"], 12)
    bpy.ops.mesh.primitive_uv_sphere_add(radius=s, location=(x, y + 0.3, Y3 + 1.6 + s * 0.5)); d = bpy.context.object; d.name = "Canak"
    d.scale = (1, 0.25, 1); d.rotation_euler = (math.radians(-35), 0, math.radians(200)); d.data.materials.append(M["beyaz"])
silindir("AntenDirek", 35, 5, Y3, Y3 + 18, 0.12, M["alu"], 12)
for h in (6, 10, 14): kutu(f"AntenKol{h}", 34, 4.97, Y3 + h, 36, 5.03, Y3 + h + 0.05, M["alu"])
kutu("AntenIkaz", 34.85, 4.85, Y3 + 18, 35.15, 5.15, Y3 + 18.3, M["ikaz"])
for x in (14, 17, 33, 36): kutu(f"Sogutucu{x}", x, 12, Y3, x + 2.4, 14.4, Y3 + 1.4, M["alu"], 0.03)
# park hâlinde araçlar yerine şimdilik siyah SUV silüetleri (sonra gerçek model)
for x in (-4.5, -1.5): kutu(f"SUV{x}", x, -5.4, 0.35, x + 2.0, -0.8, 1.9, M["celik"], 0.15)

# ------------------------------------------------------------------ CANLILIK: insanlar, nöbetçiler, araçlar, helikopter
exec(open(KOK + "Araclar/vanta_kit/insanlar.py").read())
def arac(yol, konum, yon_deg, boy, isik_on=False):
    """glTF araç: gölge düzlemi / sergi zemini gibi yassı-büyük parçaları atar, yalnız gövdeye göre
    gerçek YÜKSEKLİĞE (boy, m) ölçekler; uzun yatay ekseni yon_deg yönüne (0 = +y) hizalar."""
    once = set(bpy.data.objects); bpy.ops.import_scene.gltf(filepath=yol)
    adlar = [o.name for o in bpy.data.objects if o not in once]
    def canli(): return [bpy.data.objects[a] for a in adlar if a in bpy.data.objects]
    for o in canli():
        if o.type in ("LIGHT", "CAMERA"): bpy.data.objects.remove(o)
    bpy.context.view_layer.update()
    def kutu_(o):
        pts = [o.matrix_world @ Vector(c) for c in o.bound_box]
        return [max(p[i] for p in pts) - min(p[i] for p in pts) for i in range(3)]
    govde = []
    for o in canli():
        if o.type != "MESH": continue
        d = kutu_(o); mats = " ".join(m.name.lower() for m in o.data.materials if m)
        if "shadow" in mats or "ground" in o.name.lower() or "plane" in o.name.lower() or (d[2] < 0.02 * max(d[0], d[1], 1e-6)):
            bpy.data.objects.remove(o); continue
        govde.append(o.name)
    govde = [bpy.data.objects[a] for a in govde if a in bpy.data.objects]
    # aykırı büyük parça (sergi kutusu vb.): medyan boyutun 2,5 katından büyük olanları at
    if len(govde) > 3:
        ol = sorted(max(kutu_(o)) for o in govde); med = ol[len(ol) // 2]
        for o in list(govde):
            if max(kutu_(o)) > med * 6 and max(kutu_(o)) > 2 * ol[int(len(ol) * 0.75)]: govde.remove(o); bpy.data.objects.remove(o)
    yeni = canli()
    bos = bpy.data.objects.new("arac", None); sc.collection.objects.link(bos)
    for o in yeni:
        if o.parent is None: o.parent = bos
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in govde for c in o.bound_box]
    dx = max(p.x for p in pts) - min(p.x for p in pts); dy = max(p.y for p in pts) - min(p.y for p in pts); dz = max(p.z for p in pts) - min(p.z for p in pts)
    temel = 0 if dy >= dx else 90
    bos.scale = (boy / dz,) * 3; bos.rotation_euler = (0, 0, math.radians(temel + yon_deg))
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in govde for c in o.bound_box]
    cx = (max(p.x for p in pts) + min(p.x for p in pts)) / 2; cy = (max(p.y for p in pts) + min(p.y for p in pts)) / 2; zmin = min(p.z for p in pts)
    uz = max(max(p.x for p in pts) - min(p.x for p in pts), max(p.y for p in pts) - min(p.y for p in pts))
    bos.location = (bos.location.x + konum[0] - cx, bos.location.y + konum[1] - cy, bos.location.z + konum[2] - zmin)
    print("ARAC", yol.split("/")[-1], "uzunluk", round(uz, 2), "yukseklik", boy)
    if isik_on:
        f = Vector((-math.sin(math.radians(yon_deg)), math.cos(math.radians(yon_deg)), 0)); y = Vector((f.y, -f.x, 0))
        for k in (-0.6, 0.6):
            c = Vector(konum) + f * (uz / 2 + 0.1) + y * k + Vector((0, 0, 0.75))
            isik("Far", "SPOT", c, 220, (1, 0.95, 0.85), yon=tuple(f + Vector((0, 0, -0.12))), aci=45, boy=0.05)
            r = Vector(konum) - f * (uz / 2 + 0.05) + y * k + Vector((0, 0, 0.85))
            isik("Stop", "POINT", r, 8, (1, 0.05, 0.03), boy=0.05)
    return bos
ARAC = KOK + "Assets/Fab/Baskin/arac/"
mb = arac(ARAC + "bearcat_g3/bearcat_g3.glb", (30.3, -12.5, 0), 0, 2.7, True)      # kapıda sırada: zırhlı ekip aracı
bc1 = arac(ARAC + "bearcat_g3/bearcat_g3.glb", (45.5, 4.0, 0), 180, 2.7)                 # yan avluda
bc2 = arac(ARAC + "bearcat_g3/bearcat_g3.glb", (45.5, 11.0, 0), 180, 2.7)
arac(ARAC + "md500/md500.glb", (26, 12, Y3 + 0.06), 35, 2.7)                       # heli pistinde
V = KOK + "Assets/Fab/Vanta/arac/"
def boya(bos, renk, puruz=0.18):
    """Aracın gövde boyasını değiştir: en çok kullanılan ve metalik/boya adlı malzemeler."""
    for o in bos.children_recursive:
        if o.type != "MESH": continue
        for sl in o.material_slots:
            m = sl.material
            if not m or not m.use_nodes: continue
            n_ = m.name.lower()
            if any(k in n_ for k in ("paint", "body", "car", "exterior", "boya", "metal")) and not any(k in n_ for k in ("glass", "window", "light", "chrome", "tire", "wheel", "rim", "interior")):
                pr = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
                if pr:
                    for l in list(pr.inputs["Base Color"].links): m.node_tree.links.remove(l)
                    pr.inputs["Base Color"].default_value = (*renk, 1); pr.inputs["Roughness"].default_value = puruz
                    pr.inputs["Metallic"].default_value = 0.6; pr.inputs["Coat Weight"].default_value = 1.0
VANTA_LACIVERT = (0.012, 0.016, 0.03)
def boya_adlar(bos, adlar, renk=VANTA_LACIVERT, puruz=0.22):
    """Belirtilen malzemeleri VANTA gövde boyasına çevir (eski POLICE/SWAT yazı malzemeleri dahil)."""
    for o in bos.children_recursive:
        if o.type != "MESH": continue
        for sl in o.material_slots:
            m = sl.material
            if not m or not m.use_nodes or m.name.split(".")[0] not in adlar: continue
            pr = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
            if not pr: continue
            for l in list(pr.inputs["Base Color"].links): m.node_tree.links.remove(l)
            pr.inputs["Base Color"].default_value = (*renk, 1); pr.inputs["Roughness"].default_value = puruz
            pr.inputs["Metallic"].default_value = 0.5; pr.inputs["Coat Weight"].default_value = 1.0
_kaplama_m = {}
def kaplama(bos, yon_deg, doku, yuk_oran=0.42, boy_oran=0.34, uz_oran=0.8, tavan=False):
    """VANTA kaplaması: iki yan panel (alfa'lı doku), en büyük gövde parçasına shrinkwrap ile oturur."""
    if doku not in _kaplama_m: _kaplama_m[doku] = alfa_malzeme("Kaplama_" + doku, LOGO + f"kaplama_{doku}.png", metal=0.3, puruz=0.3)
    mt = _kaplama_m[doku]
    govde = [o for o in bos.children_recursive if o.type == "MESH"]
    pts = [o.matrix_world @ Vector(c) for o in govde for c in o.bound_box]
    f = Vector((-math.sin(math.radians(yon_deg)), math.cos(math.radians(yon_deg)), 0)); r = Vector((f.y, -f.x, 0))
    merkez = sum(pts, Vector()) / len(pts)
    L = max(p.dot(f) for p in pts) - min(p.dot(f) for p in pts); Wd = max(p.dot(r) for p in pts) - min(p.dot(r) for p in pts)
    zmin = min(p.z for p in pts); Hh = max(p.z for p in pts) - zmin
    hedef = max(govde, key=lambda o: len(o.data.vertices))
    for yan in (1, -1):
        n = r * yan; bakan_sag = (-n).cross(Vector((0, 0, 1))).normalized()
        merkez_p = Vector((merkez.x, merkez.y, 0)) + n * (Wd / 2 + 0.05); merkez_p.z = zmin + Hh * yuk_oran
        bpy.ops.mesh.primitive_grid_add(x_subdivisions=40, y_subdivisions=10, size=1, location=merkez_p); pl = bpy.context.object; pl.name = "Kaplama"
        from mathutils import Matrix
        rot = Matrix((bakan_sag, Vector((0, 0, 1)), n)).transposed()
        pl.matrix_world = Matrix.Translation(merkez_p) @ rot.to_4x4() @ Matrix.Diagonal((L * uz_oran, Hh * boy_oran, 1, 1))
        pl.data.materials.append(mt)
        sw = pl.modifiers.new("Otur", "SHRINKWRAP"); sw.target = hedef; sw.wrap_method = "NEAREST_SURFACEPOINT"; sw.offset = 0.012
    if tavan:
        if "tavan" not in _kaplama_m: _kaplama_m["tavan"] = alfa_malzeme("Kaplama_tavan", LOGO + "kaplama_tavan.png", puruz=0.4)
        bpy.ops.mesh.primitive_plane_add(size=1, location=(merkez.x, merkez.y, zmin + Hh + 0.02)); t = bpy.context.object
        t.scale = (Wd * 0.55, Wd * 0.55 * 0.5, 1); t.rotation_euler = (0, 0, math.radians(yon_deg + 90)); t.data.materials.append(_kaplama_m["tavan"])
        sw = t.modifiers.new("Otur", "SHRINKWRAP"); sw.target = hedef; sw.wrap_method = "PROJECT"; sw.use_negative_direction = True; sw.offset = 0.015
def tepe_lambasi(konum):
    for k, c in ((-0.35, (1, 0.05, 0.05)), (0.35, (0.1, 0.25, 1.0))):
        isik("TepeLamba", "POINT", (konum[0] + k, konum[1], konum[2]), 60, c, boy=0.05)
gp1 = arac(V + "polis_suv/polis_suv.glb", (24.2, -10.3, 0), 180, 1.7); gp2 = arac(V + "polis_suv/polis_suv.glb", (21.0, -10.3, 0), 180, 1.7)   # kapı önünde iki VANTA devriye aracı
for g_ in (gp1, gp2): boya_adlar(g_, ("Body", "Texture")); kaplama(g_, 180, "polis", tavan=True)
tepe_lambasi((24.2, -10.3, 1.85)); tepe_lambasi((21.0, -10.3, 1.85))
k1 = arac(V + "koruma_suv/koruma_suv.glb", (5.0, -9.4, -0.12), -90, 1.72, True); boya(k1, (0.01, 0.01, 0.012))   # köşk önünde koruma SUV'leri
k2 = arac(V + "koruma_suv/koruma_suv.glb", (-1.2, -9.4, -0.12), -90, 1.72, True); boya(k2, (0.01, 0.01, 0.012))
ps = arac(V + "polis_suv/polis_suv.glb", (44, -12.4, -0.12), 90, 1.7, True)   # caddede seyir
boya_adlar(ps, ("Body", "Texture")); kaplama(ps, 90, "polis", tavan=True)
kaplama(mb, 0, "zirhli", 0.5, 0.26, 0.7, tavan=True)
for b_ in (bc1, bc2): kaplama(b_, 180, "zirhli", 0.5, 0.26, 0.7, tavan=True)
# kapı ve köşk: nöbetçiler (SWAT Operator) — varsayılan bakış -y (sokağa)
swat((30.0, -6.4, 0), 0); swat((34.6, -7.3, 0), -25); swat((8.1, -7.4, 0), 10); swat((16.0, -7.4, 0), -10)
# ziyaretçiler ve yayalar (Rocketbox)
insan("Business_Male_02", (11.2, -9.6, 0), 180, "yuru")          # köşke yürüyor
insan("Business_Female_02", (13.0, -7.7, 0), 160, "dur")        # köşk kapısında
insan("Male_Adult_01", (-3.0, -5.4, 0), 90, "yuru"); insan("Female_Adult_03", (2.5, -4.9, 0), -90, "yuru")
insan("Male_Adult_02", (19.5, -5.0, 0), 90, "yuru"); insan("Female_Adult_01", (38.5, -6.0, 0), -90, "yuru")
insan("Male_Adult_04", (6.0, 0.3, 2 * KH + 0.06), 0, "dur")       # terasta
insan("Male_Adult_06", (24.0, -2.6, KH), 0, "dur"); insan("Female_Adult_04", (27.5, -2.2, 2 * KH), 20, "dur")   # yönetim kutusunda
for x in (0.5, 20.0, 37.0): gltf(PH + "metal_trash_can/metal_trash_can_2k.gltf", (x, -6.9, 0), 0, 0.95)
gltf(PH + "fire_hydrant/fire_hydrant_2k.gltf", (-5.5, -7.2, 0), 30, 0.8)
koni = pbr("Koni", None, ton=(0.9, 0.3, 0.02), puruz=0.5)
for i, x in enumerate((26.6, 27.4, 33.6, 34.4)):
    bpy.ops.mesh.primitive_cone_add(vertices=16, radius1=0.17, radius2=0.03, depth=0.7, location=(x, -8.6 - (i % 2) * 0.6, 0.35)); bpy.context.object.data.materials.append(koni)
yasak = alfa_malzeme("Yasak", KOK + "Assets/Vanta/Dokular/tabela_yasak.png", puruz=0.5)
for y in (2.0, 10.0, 18.0):
    for x in (-8.05, W + 8.05):
        bpy.ops.mesh.primitive_plane_add(size=1, location=(x, y, 1.5)); t = bpy.context.object; t.scale = (0.8, 0.5, 1)
        t.rotation_euler = (math.radians(90), 0, math.radians(90 if x < 0 else -90)); t.data.materials.append(yasak)
rogar = pbr("Rogar", None, ton=(0.05, 0.05, 0.055), puruz=0.5, metal=0.9)
for x in (-20, 4, 30, 56):
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=0.35, depth=0.02, location=(x, -14.0, -0.115)); bpy.context.object.data.materials.append(rogar)
    kutu(f"Izgara{x}", x + 5, -8.6, -0.125, x + 5.8, -8.25, -0.11, rogar)
for i in range(8): kutu(f"YayaGecidi{i}", 28.0 + i * 0.7, -15.9, -0.12, 28.4 + i * 0.7, -8.4, -0.115, M["beyaz"])
# daha fazla insan: gruplar, devriye, personel, sigara molası
insan("Male_Adult_09", (9.8, -9.2, 0), 200, "dur"); insan("Female_Adult_11", (10.6, -9.6, 0), 150, "dur"); insan("Male_Adult_12", (10.3, -8.6, 0), 10, "dur")   # köşk önünde konuşan grup
swat((-6.8, 6.0, 0), 90); swat((W + 6.8, 15.0, 0), -90); swat((W + 6.8, -2.0, 0), -100)   # çit boyunca devriye
insan("Male_Adult_17", (42.5, 1.5, 0), 0, "yuru"); insan("Female_Adult_12", (43.4, 6.5, 0), 180, "yuru")   # otopark ↔ yan kapı
insan("Male_Adult_18", (37.6, -1.6, 0), 60, "dur"); insan("Female_Adult_17", (38.4, -1.0, 0), 230, "dur")   # garaj önünde mola
insan("Business_Male_02", (3.0, 1.2, 2 * KH + 0.06), 200, "dur"); insan("Female_Adult_03", (14.0, 0.8, 2 * KH + 0.06), 160, "dur")   # terasta
# yan avluda personel otoparkı: koruma SUV bağlı kopyaları (siyah, gri, beyaz) + park çizgileri
for i, renk in enumerate([(0.01, 0.01, 0.012), (0.25, 0.26, 0.27), (0.01, 0.01, 0.012), (0.75, 0.76, 0.77), (0.04, 0.05, 0.07), (0.01, 0.01, 0.012)]):
    yv = -2.0 + i * 3.0
    kutu(f"ParkCizgi{i}", 49.0, yv - 1.55, 0.001, 54.0, yv - 1.45, 0.006, M["beyaz"])
    c = kopya(k1, (51.5, yv, -0.12), 0); boya(c, renk)
for x in (20.0, 23.0): insan("Male_Adult_01", (x, D + 8.0, 0), 90 if x < 21 else -90, "dur")   # rıhtımda iki işçi
# --- RIHTIM (bina arkası): konteyner vinçleri, yanaşmış kargo gemisi, römorkör, depolar, işçiler
sari_vinc = pbr("SariVinc", None, ton=(0.75, 0.55, 0.06), puruz=0.5, metal=0.4)
for vx in (62.0, 92.0):   # rıhtım vinci (STS): 4 ayak, kiriş, bom, kabin, ikaz ve projektör
    for (dx, dy) in ((-8, 0), (8, 0)):
        for yy in (D + 6, D + 18): kutu(f"STSAyak{vx}{dx}{yy}", vx + dx - 0.6, yy - 0.6, 0, vx + dx + 0.6, yy + 0.6, 36, sari_vinc)
    kutu(f"STSKiris{vx}", vx - 9, D + 4, 34, vx + 9, D + 20, 38, sari_vinc)
    kutu(f"STSBom{vx}", vx - 1.6, D - 20, 40, vx + 1.6, D + 70, 42.5, sari_vinc)
    kutu(f"STSKabin{vx}", vx - 1.8, D + 22, 36, vx + 1.8, D + 26, 39, M["beyaz"]); isik(f"STSKabinIc{vx}", "POINT", (vx, D + 24, 37.5), 80, (1, 0.9, 0.7))
    kutu(f"STSIkaz{vx}", vx - 0.4, D + 69, 42.5, vx + 0.4, D + 69.8, 43.3, M["ikaz"])
    isik(f"STSProj{vx}", "SPOT", (vx, D + 12, 33.5), 6000, (1, 0.8, 0.55), yon=(0, 0.2, -1), aci=90, boy=0.4)
gemi_g = pbr("GemiGovde", None, ton=(0.08, 0.1, 0.14), puruz=0.5, metal=0.3); gemi_k = pbr("GemiKirmizi", None, ton=(0.35, 0.06, 0.05), puruz=0.6)
gx0, gx1, gy0 = 40.0, 132.0, D + 23.0   # kargo gemisi rıhtıma yanaşmış
kutu("GemiAlt", gx0, gy0, -4.0, gx1, gy0 + 20, -1.6, gemi_k, 0.6); kutu("GemiGovde", gx0, gy0, -1.6, gx1, gy0 + 20, 6.0, gemi_g, 0.6)
kutu("GemiPruva", gx1 - 0.6, gy0 + 2, -2, gx1 + 6, gy0 + 18, 6.0, gemi_g, 2.0)
kutu("GemiKopru", gx0 + 3, gy0 + 2, 6.0, gx0 + 15, gy0 + 18, 20.0, M["beyaz"], 0.1)
for z in (8.5, 11.5, 14.5, 17.5): kutu(f"GemiPencere{z}", gx0 + 2.95, gy0 + 3, z, gx0 + 3.0, gy0 + 17, z + 1.0, M["led"])
kutu("GemiBaca", gx0 + 6, gy0 + 8, 20, gx0 + 10, gy0 + 12, 26, gemi_k)
for i in range(11):   # güverte konteynerleri
    for k in range(3):
        for j in range(random.randint(1, 3)):
            cx = gx0 + 18 + i * 6.4; cy = gy0 + 2 + k * 5.4
            kutu(f"GemiKont{i}{k}{j}", cx, cy, 6 + j * 2.6, cx + 6.06, cy + 2.44, 6 + j * 2.6 + 2.59, M["konteyner"][(i + k + j) % 5], 0.02)
for x in (gx0 + 1, gx1 + 5): isik(f"GemiSeyirFeneri{x}", "POINT", (x, gy0 + 10, 8), 40, (0.2, 1, 0.3) if x > gx0 + 50 else (1, 0.1, 0.1), boy=0.05)
kutu("Romorkor", 20, D + 40, -2.0, 34, D + 46, 1.5, gemi_k, 0.8); kutu("RomorkorKabin", 23, D + 41, 1.5, 28, D + 45, 4.5, M["beyaz"], 0.1)
isik("RomorkorIsik", "POINT", (25, D + 43, 5.0), 60, (1, 0.9, 0.7))
depo = pbr("Depo", "corrugated_iron_02", 2.5, (0.45, 0.47, 0.5), 0.5, 0.5, nesne_uzay=True)
for (x0_, x1_) in ((-95, -55), (100, 140)):   # rıhtım depoları
    kutu(f"Depo{x0_}", x0_, D + 2, 0, x1_, D + 18, 10, depo, 0.05)
    for k in range(4): kutu(f"DepoKapi{x0_}{k}", x0_ + 3 + k * 9, D + 17.95, 0, x0_ + 9 + k * 9, D + 18.05, 5.5, M["celik"])
    isik(f"DepoIsik{x0_}", "SPOT", ((x0_ + x1_) / 2, D + 19, 9.5), 2500, (1, 0.8, 0.55), yon=(0, 0.3, -1), aci=110)
for (x, y, r) in ((58, D + 12, 30), (61, D + 13, 200), (88, D + 9, 90), (105, D + 14, -60), (46, D + 18, 10)): insan(random.choice(("Male_Adult_02", "Male_Adult_04", "Male_Adult_06", "Male_Adult_09")), (x, y, 0), r, random.choice(("dur", "yuru")))
# --- EK BİNALARA LOGO (metal tabela + hale) ve önlerine canlılık
VantaTab = alfa_malzeme("TabelaEk", LOGO + "tabela_renk.png", metal=0.75, puruz=0.3)
for (x, y, z, rz, c) in ((-30.0, 1.75, 6.3, 0, 2.2), (68.0, -0.25, 6.3, 0, 2.6), (-20.0, D + 3.75, 6.3, 0, 2.0), (14.0, -40.0 + 0.0, 0, 0, 0)):
    if c == 0: continue
    bpy.ops.mesh.primitive_plane_add(size=c, location=(x, y - 0.1, z)); o = bpy.context.object; o.rotation_euler = (math.radians(90), 0, math.radians(rz)); o.data.materials.append(VantaTab)
    isik(f"EkLogoHale{x}", "POINT", (x, y - 0.05, z), 80, (1, 0.85, 0.65), boy=0.2)
    harfE = alfa_malzeme("HarfEk", LOGO + "harf_renk.png", metal=1.0, puruz=0.3)
    bpy.ops.mesh.primitive_plane_add(size=1, location=(x, y - 0.12, z - c * 0.5 - 0.45)); o = bpy.context.object; o.scale = (0.4 / 0.875 * 4096 / 640, 0.4 / 0.875, 1); o.rotation_euler = (math.radians(90), 0, 0); o.data.materials.append(harfE)
hangar_bc = arac(ARAC + "bearcat_g3/bearcat_g3.glb", (-38.0, -3.0, 0), 0, 2.7); kaplama(hangar_bc, 0, "zirhli", 0.5, 0.26, 0.7)   # hangar önünde bakımdaki zırhlı
insan("Male_Adult_12", (-35.5, -2.0, 0), 80, "dur"); insan("Male_Adult_17", (-36.0, -5.5, 0), 20, "dur")   # teknisyenler
swat((-22.0, -1.5, 0), 0); swat((-28.0, -1.0, 0), 15)   # hangar önünde eğitim ekibi
swat((62.0, -1.4, 0), 0); insan("Female_Adult_04", (66.0, -2.0, 0), 160, "yuru")   # veri merkezi girişi
# cephe aydınlatması: zemine gömülü yıkayıcılar (ön + sol), mavi saatte binayı okutur
for x in range(2, 40, 4):
    if 7 < x < 17: continue
    isik(f"CepheYikaOn{x}", "SPOT", (x, -0.75, 0.05), 260, (1, 0.9, 0.78), yon=(0, 0.12, 1), aci=22, boy=0.03)
for y in range(2, 24, 4): isik(f"CepheYikaSol{y}", "SPOT", (-1.0, y, 0.05), 260, (1, 0.9, 0.78), yon=(0.12, 0, 1), aci=22, boy=0.03)

# ------------------------------------------------------------------ gök, güneş, kamera, render
w = bpy.data.worlds.new("Aksam"); sc.world = w; w.use_nodes = True
sky = w.node_tree.nodes.new("ShaderNodeTexSky"); bg = w.node_tree.nodes["Background"]; w.node_tree.links.new(sky.outputs[0], bg.inputs[0])
try: sky.sky_type = "MULTIPLE_SCATTERING"
except Exception: pass
sky.sun_elevation = math.radians(-2.5); sky.sun_rotation = math.radians(250); sky.air_density = 1.2; sky.aerosol_density = 2.0
bg.inputs["Strength"].default_value = 3.5
if os.environ.get("GECE"):   # gece yarısı sonrası (1-1 sinematiği, 01:12): güneş çok aşağıda, gökyüzü koyu lacivert
    sky.sun_elevation = math.radians(-14); bg.inputs["Strength"].default_value = 1.4
# pus: sınırlı hacim kutusu (dünya hacmi gökyüzünü yutuyordu); uzak şehir havaya karışır, lamba konileri görünür
pus = bpy.data.materials.new("Pus"); pus.use_nodes = True; pn = pus.node_tree.nodes
for x in list(pn):
    if x.type == "BSDF_PRINCIPLED": pn.remove(x)
vol = pn.new("ShaderNodeVolumePrincipled"); vol.inputs["Density"].default_value = 0.0005; vol.inputs["Anisotropy"].default_value = 0.45
vol.inputs["Color"].default_value = (0.78, 0.83, 0.92, 1); pus.node_tree.links.new(vol.outputs[0], pn["Material Output"].inputs["Volume"])
kp = None if os.environ.get("NET") else kutu("PusHacmi", -900, -1100, -2, 900, D + 900, 260, pus)
if kp: kp.visible_shadow = False
gun = bpy.data.lights.new("Gunes", "SUN"); gun.energy = 0.0; gun.color = (1.0, 0.62, 0.38); gun.angle = math.radians(0.6)
go = bpy.data.objects.new("Gunes", gun); sc.collection.objects.link(go); go.rotation_euler = (math.radians(88.8), 0, math.radians(250 - 90 + 180))

kameralar = {
    "sokak": ((-16, -24, 2.0), (12, 6, 6.5), 22),
    "uzak": ((-70, -75, 22), (18, 10, 4), 26),
    "kampus": ((22, -135, 105), (20, 4, 0), 32),
    "giris": ((5, -15, 1.7), (14, -4, 2.8), 26),
    "anit": ((19.5, -12, 1.5), (24, -7.2, 1.2), 30),
    "araclar": ((19.5, -18.5, 1.8), (28.5, -10.5, 1.0), 30),
    "yakin_kosk": ((6.5, -17.5, 1.65), (12.0, -6.5, 3.3), 30),
    "yakin_kose": ((-9.5, -10.0, 1.9), (3.0, 7.0, 7.0), 22),
    "cati": ((-10, -14, 22), (22, 12, 13), 24),
    "rihtim": ((-8, D + 34, 6), (40, D + 6, 6), 24),
    "arka": ((10, D + 95, 30), (20, 6, 4), 30),
}
p, h, lens = kameralar.get(KAMERA, kameralar["sokak"])
cd = bpy.data.cameras.new("Kam"); cd.lens = lens; cd.clip_end = 3000
co = bpy.data.objects.new("Kam", cd); sc.collection.objects.link(co); co.location = p
co.rotation_euler = (Vector(h) - Vector(p)).to_track_quat("-Z", "Y").to_euler(); sc.camera = co
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.device = "CPU"; sc.cycles.use_denoising = True; sc.cycles.denoiser = "OPENIMAGEDENOISE"; sc.cycles.denoising_input_passes = "RGB_ALBEDO_NORMAL"; sc.cycles.adaptive_threshold = 0.01
sc.cycles.max_bounces = 6; sc.cycles.volume_step_rate = 4.0; sc.cycles.volume_max_steps = 64; sc.cycles.transparent_max_bounces = 16
sc.render.resolution_x = GEN; sc.render.resolution_y = int(GEN * 9 / 16)
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"; sc.view_settings.exposure = 0.0
sc.render.filepath = CIKTI
if os.environ.get("SINEMATIK"):   # CGI sinematik kurulumu: hareketli kamera (SIN_KAM="x,y,z;x,y,z;hx,hy,hz;hx,hy,hz;kare"), .blend kaydedilir
    v = [tuple(float(t) for t in q.split(",")) for q in os.environ.get("SIN_KAM", "-72,-78,24;-52,-58,15;18,10,5;18,8,4;120").split(";")]
    p0, p1, h0, h1, nk = v[0], v[1], v[2], v[3], int(v[4][0])
    for f, pp, hh in ((1, p0, h0), (nk, p1, h1)):
        co.location = pp; co.rotation_euler = (Vector(hh) - Vector(pp)).to_track_quat("-Z", "Y").to_euler(); co.keyframe_insert("location", frame=f); co.keyframe_insert("rotation_euler", frame=f)
    sc.frame_start, sc.frame_end = 1, nk; sc.render.fps = 24; sc.render.image_settings.file_format = "PNG"
    bpy.ops.wm.save_as_mainfile(filepath=os.environ["SINEMATIK"]); print("@@SINEMATIK DIS", os.environ["SINEMATIK"])
else:
    exec(open(KOK + "Araclar/vanta_kit/disa_aktar.py").read())
    bpy.ops.render.render(write_still=True)
print("@@BITTI", CIKTI)
