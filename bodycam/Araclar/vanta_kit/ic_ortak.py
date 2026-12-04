# Pier 9 iç mekân ortak yardımcıları (malzeme, kutu, düzlem, ışık, glTF yerleştirme). pier9_ic.py ve pier9_lobi.py exec eder.
import bpy, bmesh, math, os, random
from mathutils import Vector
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
M = dict(hali=hali("Hali"), duvar=malz("Duvar", (0.11, 0.115, 0.125), 0.7), tavan=malz("Tavan", (0.05, 0.052, 0.058), 0.8),
         baffle=malz("Akustik", (0.07, 0.072, 0.08), 0.95), led=malz("LED", (1, 1, 1), 0.5, isima=(1.0, 0.95, 0.88), guc=25), ledm=malz("LEDMavi", (0.2, 0.5, 1), 0.5, isima=(0.2, 0.5, 1.0), guc=12),
         masa=malz("MasaUst", (0.02, 0.021, 0.024), 0.3, 0.2), masaon=malz("MasaOn", (0.06, 0.062, 0.068), 0.45, 0.6), cerceve=malz("MonitorCerceve", (0.01, 0.01, 0.012), 0.35, 0.3),
         celik=malz("Celik", (0.04, 0.042, 0.046), 0.4, 0.9), kademe=malz("Kademe", (0.035, 0.036, 0.04), 0.6), cam=cam_m(), buzlu=buzlu_m(), ahsap=malz("Ahsap", (0.18, 0.11, 0.06), 0.45))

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
def _gltf_ilk(yol, konum, rotz=0, boy=None, uz=None):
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


_gltf_sablon = {}
def gltf(yol, konum, rotz=0, boy=None, uz=None, dik=False):
    """Aynı model tekrar istenirse ağ ve dokular paylaşılır (bağlı kopya) — GLB boyutu ve bellek için.
    Şablon görünmez bir yere (z = -5000) park edilir, render'da görünmez; dışa aktarmada atılır."""
    anahtar = (yol, boy, uz)
    if anahtar not in _gltf_sablon:
        bos = _gltf_ilk(yol, (0, 0, -5000), 0, boy, uz)
        for o in [bos] + list(bos.children_recursive): o.hide_render = True
        _gltf_sablon[anahtar] = bos
    return _kopya_kur(_gltf_sablon[anahtar], konum, rotz, dik)
def _kopya_kur(kaynak, konum, rotz, dik=False):
    """Kaynağın bağlı kopyası: kökü yeni boş nesne, çocuklar aynı mesh verisiyle; merkez (konum) etrafında rotz döndürülür."""
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in kaynak.children_recursive if o.type == "MESH" for c in o.bound_box]
    cx = (max(p.x for p in pts) + min(p.x for p in pts)) / 2; cy = (max(p.y for p in pts) + min(p.y for p in pts)) / 2; zm = min(p.z for p in pts)
    from mathutils import Matrix
    if dik:   # en uzun yatay ekseni dikeye çevir (dolaptaki tüfekler gibi), dipten oturt
        dx = max(p.x for p in pts) - min(p.x for p in pts); dy = max(p.y for p in pts) - min(p.y for p in pts)
        R = Matrix.Rotation(math.radians(-90), 4, "Y") if dx >= dy else Matrix.Rotation(math.radians(90), 4, "X")
        cz = (max(p.z for p in pts) + min(p.z for p in pts)) / 2
        R = R @ Matrix.Translation((-cx, -cy, -cz)); q = [R @ p for p in pts]
        T = Matrix.Translation(konum) @ Matrix.Rotation(math.radians(rotz), 4, "Z") @ Matrix.Translation((0, 0, -min(v.z for v in q))) @ R
    else:
        T = Matrix.Translation((konum[0], konum[1], konum[2])) @ Matrix.Rotation(math.radians(rotz), 4, "Z") @ Matrix.Translation((-cx, -cy, -zm))
    kok = bpy.data.objects.new("kopya", None); sc.collection.objects.link(kok)
    for o in kaynak.children_recursive:
        if o.type != "MESH": continue
        c = bpy.data.objects.new(o.name + "_k", o.data); sc.collection.objects.link(c); c.matrix_world = T @ o.matrix_world; c.parent = kok; c.matrix_parent_inverse = kok.matrix_world.inverted()
    return kok
