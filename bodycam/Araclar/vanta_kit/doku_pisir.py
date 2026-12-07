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
    return m and m.use_nodes and (m.get("pisir") or any(n.type in PROSEDUREL for n in m.node_tree.nodes))

# ------------------------------------------------------------------ gerçekçilik: düz renkli yüzeylere gerçek PBR doku (Poly Haven CC0)
DOKU = "/home/user/Hasan/bodycam/Assets/Bodycam/Dokular/"
# ad anahtarı → (doku seti, pürüz çarpanı, normal gücü)
GERCEK = [("KerpicSiva", "clay_plaster", 1.0, 1.0), ("KerpicYikik", "rough_plaster_broken", 1.0, 1.0), ("KerpicTugla", "clay_block_wall", 1.0, 1.0),
          ("Toprak", "mud_cracked_dry_03", 1.0, 1.0), ("Patika", "dirt", 1.0, 1.0), ("TasDuvar", "stacked_stone_wall", 1.0, 1.0), ("EskiAhsap", "old_planks_02", 1.0, 0.8),
          ("DuvarKaro", "dirty_tiles", 0.6, 0.8), ("KarolaZemin", "large_grey_tiles", 0.6, 0.8), ("DolapDuvar", "painted_plaster_wall", 1.0, 0.7),
          ("DinlenmeDuvar", "beige_wall_002", 1.0, 0.6), ("GarajEpoksi", "concrete_floor_worn_001", 0.55, 0.8), ("CatiMembran", "asphalt_02", 1.0, 1.0),
          ("PistZemin", "asphalt_02", 0.9, 0.8), ("DolapYesil", "green_metal_rust", 0.8, 0.7), ("Kepenk", "metal_plate", 0.9, 0.6),
          ("MutfakDolap", "painted_plaster_wall", 0.6, 0.25), ("Celik", "metal_plate", 1.0, 0.5), ("Parapet", "concrete_wall_008", 1.0, 1.0),
          ("BetonIc", "concrete_wall_006", 1.0, 1.0), ("KoridorDuvar", "painted_plaster_wall", 1.0, 0.6), ("Duvar", "painted_plaster_wall", 1.0, 0.6),
          ("Tavan", "ceiling_interior", 1.0, 0.8), ("Epoksi", "concrete_floor_worn_001", 0.45, 0.5), ("YukseltilmisDoseme", "large_grey_tiles", 0.8, 0.8),
          ("Kademe", "concrete_floor_worn_001", 0.7, 0.6), ("BoyaGri", "painted_plaster_wall", 0.55, 0.25), ("MasaOn", "painted_plaster_wall", 0.5, 0.2),
          ("Akustik", "fabric_pattern_05", 1.0, 1.0)]
# prosedürel ahşabı gerçek kaplama dokusuyla değiştir (renkli doku, kendi tonu): ad → (set, pürüz çarpanı, normal, ton çarpanı)
AHSAP = [("Laminat", "oak_veneer_01", 0.8, 0.4, 0.5), ("Ceviz", "american_walnut_veneer", 0.8, 0.5, 0.45), ("AhsapCita", "oak_veneer_01", 0.9, 0.5, 0.75), ("Ahsap", "american_walnut_veneer", 0.9, 0.5, 1.2)]
_ortalama = {}
def _ort(yol):
    if yol not in _ortalama:   # Blender'ın Python'unda PIL yok → bpy görüntüsünü küçült, piksel ortalaması (sRGB → doğrusal)
        im = bpy.data.images.load(yol); im.scale(32, 32); px = list(im.pixels); k = len(px) // 4
        _ortalama[yol] = [(sum(px[j * 4 + i] for j in range(k)) / k) ** 2.2 for i in range(3)]; bpy.data.images.remove(im)
    return _ortalama[yol]

def ahsap_gercek(m):
    """Dalga desenli prosedürel ahşap → fotoğraf kaplama (ceviz/meşe), renk dokudan; pişirilir."""
    if not (m and m.use_nodes) or m.get("pisir"): return False
    k = next((k for k in AHSAP if m.name.split(".")[0] == k[0]), None)
    if not k: return False
    _, setad, pc, ng, ton = k; d = DOKU + setad + "/" + setad
    if not os.path.exists(d + "_renk.jpg"): return False
    nt = m.node_tree; n = nt.nodes; L = nt.links; p = next((x for x in n if x.type == "BSDF_PRINCIPLED"), None)
    for x in [x for x in n if x.type in PROSEDUREL or x.type in ("VALTORGB", "NEW_GEOMETRY")]: n.remove(x)
    geo = n.new("ShaderNodeNewGeometry"); mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (0.5, 0.5, 0.5); L.new(geo.outputs["Position"], mp.inputs[0])
    def tx(ek, renkli):
        t = n.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(d + ek, check_existing=True); t.projection = "BOX"; t.projection_blend = 0.25   # üç düzlemli: duvarlarda dikey çizgi yok
        if not renkli: t.image.colorspace_settings.name = "Non-Color"
        L.new(mp.outputs[0], t.inputs[0]); return t
    c = n.new("ShaderNodeVectorMath"); c.operation = "SCALE"; c.inputs["Scale"].default_value = ton; L.new(tx("_renk.jpg", True).outputs[0], c.inputs[0]); L.new(c.outputs[0], p.inputs["Base Color"])
    pr = n.new("ShaderNodeMath"); pr.operation = "MULTIPLY"; pr.inputs[1].default_value = pc; L.new(tx("_puruz.jpg", False).outputs[0], pr.inputs[0]); L.new(pr.outputs[0], p.inputs["Roughness"])
    nm = n.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = ng; L.new(tx("_normal.jpg", False).outputs[0], nm.inputs["Color"]); L.new(nm.outputs[0], p.inputs["Normal"])
    m["pisir"] = True; m["cozunurluk"] = 2048; return True

def gercekci(m):
    """Malzeme adı listede ise: orijinal renk/pürüz tonu korunarak doku seti bağlanır (konum tabanlı, 2 m karo) → pişirilecek."""
    if not (m and m.use_nodes) or m.get("pisir"): return False
    kural = next((k for k in GERCEK if m.name.split(".")[0].startswith(k[0]) or m.name.split(".")[0] == k[0]), None)
    if not kural: return False
    _, setad, pc, ng = kural; d = DOKU + setad + "/" + setad
    if not os.path.exists(d + "_renk.jpg"): return False
    nt = m.node_tree; n = nt.nodes; L = nt.links; p = next((x for x in n if x.type == "BSDF_PRINCIPLED"), None)
    if not p or p.inputs["Base Color"].links: return False
    renk = list(p.inputs["Base Color"].default_value)[:3]; puruz = p.inputs["Roughness"].default_value
    geo = n.new("ShaderNodeNewGeometry"); mp = n.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (0.5, 0.5, 0.5); L.new(geo.outputs["Position"], mp.inputs[0])
    def tx(ek, renkli):
        t = n.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(d + ek, check_existing=True); t.projection = "BOX"; t.projection_blend = 0.25   # üç düzlemli: duvarlarda dikey çizgi yok
        if not renkli: t.image.colorspace_settings.name = "Non-Color"
        L.new(mp.outputs[0], t.inputs[0]); return t
    # dokunun yalnız parlaklık deseni alınır (gri), renk tasarımdan gelir → ton kayması yok
    ort = _ort(d + "_renk.jpg"); lum = 0.2126 * ort[0] + 0.7152 * ort[1] + 0.0722 * ort[2]
    bw = n.new("ShaderNodeRGBToBW"); L.new(tx("_renk.jpg", True).outputs[0], bw.inputs[0])
    carp = n.new("ShaderNodeVectorMath"); carp.operation = "SCALE"; carp.inputs[0].default_value = [min(4.0, renk[i] / max(lum, 1e-3)) for i in range(3)]
    L.new(bw.outputs[0], carp.inputs["Scale"]); L.new(carp.outputs[0], p.inputs["Base Color"])
    pr = n.new("ShaderNodeMath"); pr.operation = "MULTIPLY"; pr.inputs[1].default_value = pc * (0.6 + 0.8 * puruz); pr.use_clamp = True
    L.new(tx("_puruz.jpg", False).outputs[0], pr.inputs[0]); L.new(pr.outputs[0], p.inputs["Roughness"])
    nm = n.new("ShaderNodeNormalMap"); nm.inputs["Strength"].default_value = ng; L.new(tx("_normal.jpg", False).outputs[0], nm.inputs["Color"]); L.new(nm.outputs[0], p.inputs["Normal"])
    m["pisir"] = True; m["cozunurluk"] = 2048; return True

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
        yol = os.path.join(klasor, f"{bpy.path.clean_name(m.name)}_{ad}.jpg"); im.filepath_raw = yol; im.file_format = "JPEG"; im.save()   # JPEG: GLB boyutu (PNG'nin ~1/6'sı)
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
    for n in [n for n in nt.nodes if n.type in PROSEDUREL or (n.type == "TEX_IMAGE" and n.image and n.image not in sonuc.values() and n.image.filepath.startswith(DOKU))]: nt.nodes.remove(n)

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
    pisirilen = 0; gercek = 0
    for m in list(bpy.data.materials):
        if m.users and (ahsap_gercek(m) or gercekci(m)): gercek += 1
    print(f"@@GERCEK {gercek} malzemeye PBR doku")
    for m in list(bpy.data.materials):
        if m.users and prosedurel_mu(m):
            karo = 1.0 if any(k in m.name for k in ("Hali", "Kumas", "Bordur")) else 2.0
            try: pisir(m, klasor, karo, int(m.get("cozunurluk", 1024))); pisirilen += 1
            except Exception as e: print("PISIRME HATASI", m.name, e)
        alfa_kesik(m)
    print(f"@@PISIR {pisirilen} malzeme → {klasor}")
