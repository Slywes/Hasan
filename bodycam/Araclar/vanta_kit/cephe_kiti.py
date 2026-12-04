# VANTA Pier 9 — modüler cephe kiti (Blender 5.3, başsız).
# Izgara 0,5 m; modül 4,0 m × 4,2 m (kat yüksekliği); prekast panel kalınlığı 0,30 m.
# Pivot: sol-alt-DIŞ köşe. Dış yüz Blender y=0 düzleminde, panel +y yönüne (içeri) uzanır.
# Her modülde yön işareti "YON_DIS" (dış yüzün önünde küçük boş nesne) → Unity'de yön tespiti.
# Malzeme yuvaları: Beton_Prekast, Derz, Aluminyum, Cam, Celik_Koyu, Kapi_Kol.
# Çalıştır: blender -b --factory-startup -P cephe_kiti.py -- <cikti_klasoru>
import bpy, bmesh, sys, os, math
from mathutils import Vector

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else "/tmp/kit"
os.makedirs(OUT, exist_ok=True)
W, H, T = 4.0, 4.2, 0.30

def temizle():
    bpy.ops.wm.read_factory_settings(use_empty=True); MATS.clear()

MATS = {}
def mat(ad, renk):
    if ad in MATS: return MATS[ad]
    m = bpy.data.materials.new(ad); m.diffuse_color = (*renk, 1)
    bsdf = m.node_tree.nodes.get("Principled BSDF") if m.node_tree else None
    if bsdf: bsdf.inputs["Base Color"].default_value = (*renk, 1)
    MATS[ad] = m; return m

def kutu(ad, x0, y0, z0, x1, y1, z1, m, pah=0.0, kol=None):
    """Eksene hizalı kutu, isteğe bağlı pah (bevel). Dünya metre, UV = kutu izdüşümü (1 UV = 1 m)."""
    me = bpy.data.meshes.new(ad); bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        v.co.x = x0 + (v.co.x + 0.5) * (x1 - x0); v.co.y = y0 + (v.co.y + 0.5) * (y1 - y0); v.co.z = z0 + (v.co.z + 0.5) * (z1 - z0)
    if pah > 0:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=pah, segments=2, profile=0.5, affect='EDGES', clamp_overlap=True)
    uv = bm.loops.layers.uv.new("UVMap")
    for f in bm.faces:
        n = f.normal
        for l in f.loops:
            c = l.vert.co
            if abs(n.z) > 0.7: l[uv].uv = (c.x, c.y)
            elif abs(n.x) > 0.7: l[uv].uv = (c.y, c.z)
            else: l[uv].uv = (c.x, c.z)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(ad, me); (kol or bpy.context.scene.collection).objects.link(o)
    me.materials.append(m)
    for p in me.polygons: p.use_smooth = False
    return o

def birlestir(ad, parcalar):
    """Parçaları tek nesnede birleştir (malzeme yuvaları korunur), pivot (0,0,0)."""
    bpy.ops.object.select_all(action='DESELECT')
    for p in parcalar: p.select_set(True)
    bpy.context.view_layer.objects.active = parcalar[0]
    bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active; o.name = ad; o.data.name = ad
    # yön işareti
    e = bpy.data.objects.new("YON_DIS", None); bpy.context.scene.collection.objects.link(e)
    e.location = (W / 2, -0.5, H / 2); e.parent = o
    return o

def disa_aktar(o, dosya):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True)
    for c in o.children: c.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, dosya), use_selection=True, apply_unit_scale=True,
                             apply_scale_options='FBX_SCALE_UNITS', axis_forward='-Z', axis_up='Y',
                             object_types={'MESH', 'EMPTY'}, mesh_smooth_type='FACE', add_leaf_bones=False, bake_space_transform=True)

def M():
    return dict(beton=mat("Beton_Prekast", (0.62, 0.62, 0.6)), derz=mat("Derz", (0.08, 0.08, 0.085)),
                alu=mat("Aluminyum", (0.25, 0.26, 0.27)), cam=mat("Cam", (0.3, 0.4, 0.45)),
                celik=mat("Celik_Koyu", (0.05, 0.05, 0.055)), kol=mat("Kapi_Kol", (0.7, 0.7, 0.72)))

def derz_arka(m, x0=0, x1=W, z0=0, z1=H):
    # panellerin arkasında koyu derz dolgusu (2 cm derz boşluklarından görünür)
    return kutu("DerzArka", x0, 0.03, z0, x1, T, z1, m["derz"])

def panel(ad):
    """Düz prekast panel: iki yatay levha, aralarında 2 cm derz, kenarlarda 1 cm derz, 12 mm pah."""
    temizle(); m = M(); p = [derz_arka(m)]
    g = 0.01
    p.append(kutu("LevhaAlt", g, 0, g, W - g, T - 0.02, H / 2 - g, m["beton"], 0.012))
    p.append(kutu("LevhaUst", g, 0, H / 2 + g, W - g, T - 0.02, H - g, m["beton"], 0.012))
    return birlestir(ad, p)

def pencere_cerceve(m, p, x0, x1, z0, z1, girinti, kayit_z=None, orta=True):
    """Alüminyum doğrama: çevre profili 6 × 10 cm, orta dikme, üst kayıt (vasistas), 10 mm cam, denizlik."""
    pw, pd = 0.06, 0.10; y0 = girinti; y1 = girinti + pd
    p.append(kutu("KasaAlt", x0, y0, z0, x1, y1, z0 + pw, m["alu"], 0.004))
    p.append(kutu("KasaUst", x0, y0, z1 - pw, x1, y1, z1, m["alu"], 0.004))
    p.append(kutu("KasaSol", x0, y0, z0, x0 + pw, y1, z1, m["alu"], 0.004))
    p.append(kutu("KasaSag", x1 - pw, y0, z0, x1, y1, z1, m["alu"], 0.004))
    xm = (x0 + x1) / 2
    if orta: p.append(kutu("Dikme", xm - 0.03, y0, z0, xm + 0.03, y1 + 0.02, z1, m["alu"], 0.004))
    if kayit_z: p.append(kutu("Kayit", x0, y0, kayit_z - 0.03, x1, y1, kayit_z + 0.03, m["alu"], 0.004))
    p.append(kutu("Cam", x0 + pw, y0 + 0.045, z0 + pw, x1 - pw, y0 + 0.055, z1 - pw, m["cam"]))
    # denizlik: dışa 4 cm taşan eğimli alüminyum, damlalıklı
    p.append(kutu("Denizlik", x0 - 0.03, -0.04, z0 - 0.04, x1 + 0.03, girinti + 0.02, z0, m["alu"], 0.003))

def pencere(ad, alt=0.6, ust=3.6, kenar=0.4):
    """Pencereli panel: alt/üst levha + yan ayaklar; 15 cm girintili doğrama."""
    temizle(); m = M(); p = [derz_arka(m)]
    g = 0.01
    p.append(kutu("Alt", g, 0, g, W - g, T - 0.02, alt, m["beton"], 0.012))
    p.append(kutu("Ust", g, 0, ust, W - g, T - 0.02, H - g, m["beton"], 0.012))
    p.append(kutu("Sol", g, 0, alt, kenar, T - 0.02, ust, m["beton"], 0.012))
    p.append(kutu("Sag", W - kenar, 0, alt, W - g, T - 0.02, ust, m["beton"], 0.012))
    pencere_cerceve(m, p, kenar, W - kenar, alt, ust, 0.15, kayit_z=ust - 0.7)
    return birlestir(ad, p)

def giris(ad):
    """Zemin kat cam giriş: çift kanat cam kapı + yan sabit camlar + üst kayıt, paslanmaz çekme kollar."""
    temizle(); m = M(); p = []
    g = 0.01
    p.append(kutu("Ust", g, 0, 3.4, W - g, T - 0.02, H - g, m["beton"], 0.012))
    p.append(kutu("DerzUst", 0, 0.03, 3.4, W, T, H, m["derz"]))
    x0, x1, z0, z1 = 0.1, W - 0.1, 0.0, 3.4; y0 = 0.12
    pencere_cerceve(m, p, x0, x1, z0, z1, y0, kayit_z=2.5, orta=False)
    for xd in (1.25, 2.0, 2.75):   # kapı kanatları dikmeleri
        p.append(kutu(f"KanatDikme{xd}", xd - 0.03, y0, 0, xd + 0.03, y0 + 0.1, 2.5, m["alu"], 0.004))
    for xk in (1.9, 2.1):   # çekme kolları (dikey çubuk)
        p.append(kutu(f"Kol{xk}", xk - 0.015, y0 - 0.07, 0.75, xk + 0.015, y0 - 0.04, 1.85, m["kol"], 0.006))
    p = [x for x in p if x.name.split(".")[0] != "Denizlik"] or p
    return birlestir(ad, p)

def garaj(ad):
    """Garaj açıklığı: çelik lento + yan kaplamalar, yukarı kalkmış seksiyonel kapı kutusu."""
    temizle(); m = M(); p = []
    g = 0.01
    p.append(kutu("Lento", 0, 0, 3.6, W, T - 0.02, H - g, m["beton"], 0.012))
    p.append(kutu("CelikLento", 0, -0.02, 3.45, W, 0.12, 3.6, m["celik"], 0.005))
    p.append(kutu("KapiKutusu", 0.05, 0.12, 3.25, W - 0.05, 0.45, 3.6, m["celik"], 0.01))
    for x in (0, W - 0.12):
        p.append(kutu(f"Ray{x}", x, 0.12, 0, x + 0.12, 0.2, 3.45, m["celik"], 0.004))
    return birlestir(ad, p)

def kose(ad):
    """Köşe kolonu: 0,3 × 0,3 pahlı prekast, kat yüksekliğinde."""
    temizle(); m = M()
    o = kutu("Kose", 0, 0, 0.005, T, T, H - 0.005, m["beton"], 0.015)
    return birlestir(ad, [o])

def harpusta(ad):
    """Çatı parapeti harpuştası: 4 m alüminyum kapak, dışa 5 cm taşar, damlalık."""
    temizle(); m = M()
    p = [kutu("Kapak", 0, -0.05, 0, W, T + 0.05, 0.06, m["alu"], 0.004),
         kutu("Damlalik", 0, -0.05, -0.06, W, -0.03, 0.0, m["alu"], 0.003)]
    return birlestir(ad, p)

def lamel(ad):
    """Dikey alüminyum güneş kırıcı lamel: 8 × 45 cm kesit, kat yüksekliğinde, yuvarlatılmış."""
    temizle(); m = M()
    return birlestir(ad, [kutu("Lamel", 0, -0.45, 0, 0.08, 0, H, m["alu"], 0.02)])

def dar_pencere(ad):
    """Masif prekast panel, üç dikey yarık pencere (0,55 × 2,9 m), 22 cm derin girinti — kale/istihbarat dili."""
    temizle(); m = M(); p = [derz_arka(m)]
    g = 0.01; alt, ust = 0.7, 3.6; yw = 0.55
    xs = [0.55, 1.725, 2.9]
    p.append(kutu("Alt", g, 0, g, W - g, T - 0.02, alt, m["beton"], 0.012))
    p.append(kutu("Ust", g, 0, ust, W - g, T - 0.02, H - g, m["beton"], 0.012))
    kenar = [g] + [x + yw for x in xs]; bas = xs + [W - g]
    for i in range(4): p.append(kutu(f"Ayak{i}", kenar[i], 0, alt, bas[i], T - 0.02, ust, m["beton"], 0.012))
    for x in xs:
        y0 = 0.22
        p.append(kutu(f"Cerceve{x}", x, y0, alt, x + yw, y0 + 0.06, ust, m["alu"], 0.003))
        p.append(kutu(f"Cam{x}", x + 0.04, y0 + 0.03, alt + 0.04, x + yw - 0.04, y0 + 0.04, ust - 0.04, m["cam"]))
        p.append(kutu(f"Denizlik{x}", x - 0.02, -0.03, alt - 0.04, x + yw + 0.02, y0, alt, m["alu"], 0.003))
    return birlestir(ad, p)

def giydirme(ad):
    """Giydirme cephe: tam boy koyu cam, 4 m modülde 3 dikme (1,33 m) + dışa taşan şapkalar, döşeme ve tavan hizasında alüminyum bant."""
    temizle(); m = M(); p = []
    p.append(kutu("BantAlt", 0, 0, 0, W, 0.12, 0.45, m["alu"], 0.004))
    p.append(kutu("BantUst", 0, 0, H - 0.5, W, 0.12, H, m["alu"], 0.004))
    for i in range(4):
        x = i * W / 3
        p.append(kutu(f"Dikme{i}", max(0, x - 0.04), -0.12, 0.45, min(W, x + 0.04), 0.12, H - 0.5, m["alu"], 0.004))
    p.append(kutu("Cam", 0, 0.05, 0.45, W, 0.062, H - 0.5, m["cam"]))
    return birlestir(ad, p)

def korkuluk(ad):
    """Cam korkuluk: 1,1 m, alüminyum küpeşte ve alt profil."""
    temizle(); m = M()
    p = [kutu("AltProfil", 0, 0, 0, W, 0.08, 0.08, m["alu"], 0.004), kutu("Cam", 0, 0.03, 0.08, W, 0.045, 1.04, m["cam"]),
         kutu("Kupeste", 0, -0.01, 1.04, W, 0.09, 1.1, m["alu"], 0.01)]
    return birlestir(ad, p)

uret = [("SM_Cephe_Dar", dar_pencere), ("SM_Cephe_Giydirme", giydirme), ("SM_Korkuluk", korkuluk), ("SM_Cephe_Panel", panel), ("SM_Cephe_Pencere", pencere), ("SM_Cephe_Giris", giris),
        ("SM_Cephe_Garaj", garaj), ("SM_Cephe_Kose", kose), ("SM_Cephe_Harpusta", harpusta), ("SM_Cephe_Lamel", lamel)]
for ad, f in uret:
    o = f(ad)
    tri = sum(len(p.vertices) - 2 for p in o.data.polygons)
    disa_aktar(o, ad + ".fbx")
    print(f"@@KIT {ad} tri={tri} boyut={tuple(round(d, 3) for d in o.dimensions)} malzeme={[s.material.name for s in o.material_slots]}")
