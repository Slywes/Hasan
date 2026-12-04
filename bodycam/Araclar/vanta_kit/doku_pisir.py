# Blender → oyun: prosedürel malzemeleri doku dosyasına "pişirir" (glTF yalnız görüntü dokusu taşır).
# disa_aktar.py içinden, dışa aktarmadan hemen önce çağrılır.
#  1) UV'si olmayan her ağa dünya ölçekli kutu izdüşümü UV (1 UV = 1 m)
#  2) prosedürel düğüm içeren her malzeme için 1 m'lik karoya renk + pürüz + normal pişir (Cycles, ışıksız)
#  3) malzemeyi görüntü dokulu Principled'a çevir (UV × 1/karo ölçeği → KHR_texture_transform)
#  4) alfa dokulu (logo, yazı) malzemeleri "kesik" (MASK) olarak işaretle
import bpy, bmesh, os
from mathutils import Vector
PROSEDUREL = {"TEX_NOISE", "TEX_VORONOI", "TEX_WAVE", "TEX_BRICK", "TEX_MUSGRAVE", "TEX_GRADIENT", "TEX_MAGIC", "TEX_CHECKER", "AMBIENT_OCCLUSION", "BEVEL"}

def uv_ver(o):
    if o.type != "MESH" or o.data.uv_layers: return
    me = o.data; bm = bmesh.new(); bm.from_mesh(me); uv = bm.loops.layers.uv.new("UVMap"); mw = o.matrix_world
    for f in bm.faces:
        n = (mw.to_3x3() @ f.normal); ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            c = mw @ l.vert.co
            l[uv].uv = (c.x, c.y) if ax == 2 else ((c.y, c.z) if ax == 0 else (c.x, c.z))
    bm.to_mesh(me); bm.free()

def prosedurel_mu(m):
    return m and m.use_nodes and any(n.type in PROSEDUREL for n in m.node_tree.nodes)

def pisir(m, klasor, karo=2.0, cozunurluk=1024):
    """m'yi karo × karo metrelik düzleme uygular, Position/Object tabanlı desen o bölgeyi örnekler; renk/pürüz/normal pişirilir."""
    sc = bpy.context.scene
    bpy.ops.mesh.primitive_plane_add(size=karo, location=(karo / 2 + 9000, karo / 2, 0)); d = bpy.context.object; d.name = "_PisirDuzlem"
    d.data.materials.append(m)
    sonuc = {}
    for ad, tip, renk in (("renk", "DIFFUSE", True), ("puruz", "ROUGHNESS", False), ("normal", "NORMAL", False)):
        im = bpy.data.images.new(f"{m.name}_{ad}", cozunurluk, cozunurluk, alpha=False)
        if not renk: im.colorspace_settings.name = "Non-Color"
        nt = m.node_tree; tn = nt.nodes.new("ShaderNodeTexImage"); tn.image = im; nt.nodes.active = tn
        bpy.ops.object.select_all(action="DESELECT"); d.select_set(True); bpy.context.view_layer.objects.active = d
        sc.render.engine = "CYCLES"; sc.cycles.samples = 4
        kw = dict(type=tip, margin=4, use_clear=True)
        if tip == "DIFFUSE": sc.render.bake.use_pass_direct = False; sc.render.bake.use_pass_indirect = False; sc.render.bake.use_pass_color = True
        bpy.ops.object.bake(**kw)
        yol = os.path.join(klasor, f"{bpy.path.clean_name(m.name)}_{ad}.png"); im.filepath_raw = yol; im.file_format = "PNG"; im.save()
        nt.nodes.remove(tn); sonuc[ad] = im
    bpy.data.objects.remove(d)
    # malzemeyi yeniden kur: görüntü dokulu, UV × 1/karo
    p = next(x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"); nt = m.node_tree; L = nt.links
    for s in ("Base Color", "Roughness", "Normal"):
        for l in list(p.inputs[s].links): L.remove(l)
    tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (1 / karo, 1 / karo, 1); L.new(tc.outputs["UV"], mp.inputs[0])
    def tx(im): t = nt.nodes.new("ShaderNodeTexImage"); t.image = im; L.new(mp.outputs[0], t.inputs[0]); return t
    L.new(tx(sonuc["renk"]).outputs[0], p.inputs["Base Color"]); L.new(tx(sonuc["puruz"]).outputs[0], p.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap"); L.new(tx(sonuc["normal"]).outputs[0], nm.inputs["Color"]); L.new(nm.outputs[0], p.inputs["Normal"])
    for n in [n for n in nt.nodes if n.type in PROSEDUREL]: nt.nodes.remove(n)

def alfa_kesik(m):
    """Alfa'sı görüntüden gelen malzeme → MASK (oyunda yarı saydam değil, kesik kenar)."""
    if not (m and m.use_nodes): return
    p = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
    if not p or not p.inputs["Alpha"].links: return
    kaynak = p.inputs["Alpha"].links[0].from_socket; nt = m.node_tree
    if kaynak.node.type == "MATH": return
    yuvarla = nt.nodes.new("ShaderNodeMath"); yuvarla.operation = "ROUND"; nt.links.new(kaynak, yuvarla.inputs[0]); nt.links.new(yuvarla.outputs[0], p.inputs["Alpha"])   # glTF dışa aktarıcı: ROUND → alphaMode MASK

def hepsini_pisir(klasor):
    os.makedirs(klasor, exist_ok=True)
    for o in bpy.data.objects: uv_ver(o)
    pisirilen = 0
    for m in list(bpy.data.materials):
        if m.users and prosedurel_mu(m):
            karo = 1.0 if any(k in m.name for k in ("Hali", "Kumas", "Bordur")) else 2.0
            try: pisir(m, klasor, karo); pisirilen += 1
            except Exception as e: print("PISIRME HATASI", m.name, e)
        alfa_kesik(m)
    print(f"@@PISIR {pisirilen} malzeme → {klasor}")
