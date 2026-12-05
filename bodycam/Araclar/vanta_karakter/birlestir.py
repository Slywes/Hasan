# Kafa nakli 2. adım: hazirla.py çıktıları (kafa + gövde) yüz noktalarına göre birleştirilir.
#  · ölçek: göz bebekleri arası mesafe gövdenin orijinal yüzüne eşitlenir (anatomik ölçü; saç/büst kesiminden bağımsız)
#  · konum: iki gözün ortası gövdenin orijinal göz ortasına oturur (yüz yüzeyi derinliği dahil)
#  · kesim: kafa modelinin boyun altı ve büst omuz/giysi parçaları silinir; boyun gövdenin yakasının içine girer
#  · ten: Rocketbox gövdesinde el/boyun teni yeni yüzün yanak rengine çekilir (yalnız ten pikselleri)
#  · iskelet: kafa parçaları kafa kemiğine bağlanır
# blender -b --factory-startup -P birlestir.py -- <govde.blend> <kafa.blend> <cikti.blend>
import bpy, bmesh, os, sys, json, numpy as np
from mathutils import Vector, Matrix
A = sys.argv[sys.argv.index("--") + 1:]; GB, KB, CIKTI = A
GJ = json.load(open(GB[:-6] + "_yuz.png.json"))
if GJ["kaynak"] == "swat": GJ["bulundu"] = False; GJ.pop("yanak_rgb", None)   # SWAT'ın yüzü yok (yalnız kirpik) → algılayıcı sahte yüz bulabilir
KJ = json.load(open(KB[:-6] + "_yuz.png.json"))
CARP = float(os.environ.get("KAFA_CARP", "1")); DZ = float(os.environ.get("KAFA_DZ", "0")); DY = float(os.environ.get("KAFA_DY", "0"))
bpy.ops.wm.open_mainfile(filepath=GB); sc = bpy.context.scene
govde = [o for o in sc.objects]; arm = next(o for o in govde if o.type == "ARMATURE")
with bpy.data.libraries.load(KB, link=False) as (src, dst): dst.objects = list(src.objects)
kafa_tum = [o for o in dst.objects if o is not None]
for o in kafa_tum: sc.collection.objects.link(o)
bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()

# kafa ağlarını dondur: deforme edilmiş hali yeni ağ, ebeveynsiz, dünya dönüşümü aynı (Joe gibi iskeletli modeller için)
kafa = []
for o in kafa_tum:
    if o.type != "MESH" or o.hide_render: continue
    e = o.evaluated_get(dg); me = bpy.data.meshes.new_from_object(e, preserve_all_data_layers=True, depsgraph=dg)
    n = bpy.data.objects.new("KAFA_" + o.name, me); sc.collection.objects.link(n); n.matrix_world = o.matrix_world.copy(); kafa.append(n)
for o in kafa_tum: bpy.data.objects.remove(o)
bpy.context.view_layer.update()

def dunya_nokta(J, objs, ad):
    """ön çizimdeki noktayı (u,v) yüzeye izdüşür: −Y'den +Y'ye ışın, en öndeki isabet"""
    u, v = J["nokta"][ad]; x = J["cx"] + (u - 0.5) * J["olc"]; z = J["mz"] + (0.5 - v) * J["olc"]
    dg = bpy.context.evaluated_depsgraph_get(); best = None
    for o in objs:
        if o.type != "MESH" or o.hide_render: continue
        e = o.evaluated_get(dg); inv = o.matrix_world.inverted()
        ok, loc, nor, idx = e.ray_cast(inv @ Vector((x, J["ony"] - 0.6, z)), (inv.to_3x3() @ Vector((0, 1, 0))).normalized())
        if ok:
            w = o.matrix_world @ loc
            if best is None or w.y < best.y: best = w
    return best if best is not None else Vector((x, J["ony"], z))

# --- gövde referansı
if GJ.get("bulundu"):
    g_r, g_l = dunya_nokta(GJ, govde, "iris_r"), dunya_nokta(GJ, govde, "iris_l")
else:   # SWAT: yüz yok, kirpikler var → göz konumu kirpiklerden
    gov = next(o for o in govde if o.type == "MESH" and any(sl.material and "Eyelash" in sl.material.get("eski_ad", sl.material.name) for sl in o.material_slots))
    li = {i for i, sl in enumerate(gov.material_slots) if sl.material and "Eyelash" in sl.material.get("eski_ad", sl.material.name)}
    mw = gov.matrix_world; pts = [mw @ gov.data.vertices[v].co for p in gov.data.polygons if p.material_index in li for v in p.vertices]
    cx = sum(p.x for p in pts) / len(pts)
    def mer(ps): return sum(ps, Vector()) / len(ps)
    g_r = mer([p for p in pts if p.x < cx]) + Vector((0, 0.002, -0.004)); g_l = mer([p for p in pts if p.x >= cx]) + Vector((0, 0.002, -0.004))
k_r, k_l = dunya_nokta(KJ, kafa, "iris_r"), dunya_nokta(KJ, kafa, "iris_l")
hedef_ipd = (g_l - g_r).length
if GJ["kaynak"] == "swat": hedef_ipd = min(hedef_ipd, 0.0675)   # SWAT kirpik ortası dış köşeye kayık → göz bebeği arası gerçekçi üst sınır
s = hedef_ipd / (k_l - k_r).length * CARP
g_m = (g_r + g_l) / 2; k_m = (k_r + k_l) / 2
T = Matrix.Translation(g_m + Vector((0, DY, DZ))) @ Matrix.Scale(s, 4) @ Matrix.Translation(-k_m)
for o in kafa: o.matrix_world = T @ o.matrix_world
bpy.context.view_layer.update()
# çene: dönüştürülmüş kafada yeniden izdüşür (JSON çerçevesi eski konumda → noktayı da dönüştür)
def kafa_nokta(ad):
    u, v = KJ["nokta"][ad]; x = KJ["cx"] + (u - 0.5) * KJ["olc"]; z = KJ["mz"] + (0.5 - v) * KJ["olc"]
    return T @ Vector((x, KJ["ony"], z))
cene_z = kafa_nokta("cene").z
print("@@OLCU göz arası gövde", round((g_l - g_r).length, 4), "kafa", round((k_l - k_r).length, 4), "ölçek", round(s, 3), "göz", [round(c, 3) for c in g_m], "çene z", round(cene_z, 3))

# --- gövdenin kafası silinir (Rocketbox: kafa, saç/kirpik kartları "opacity", gözlük malzemeleri)
def kemik_bul(adlar, anahtar):
    return next((b for b in adlar if b in arm.data.bones), None) or next(b.name for b in arm.data.bones if anahtar in b.name.lower() and "end" not in b.name.lower() and "top" not in b.name.lower())
KB_BAS = kemik_bul(("mixamorig:Head", "Bip01 Head"), "head"); KB_BOYUN = kemik_bul(("mixamorig:Neck", "Bip01 Neck"), "neck")
bas = arm.matrix_world @ arm.data.bones[KB_BAS].head_local
boyun = arm.matrix_world @ arm.data.bones[KB_BOYUN].head_local
GENEL = GJ["kaynak"].lower().endswith((".gltf", ".glb"))
if GENEL:   # glTF gövde: ağırlıkça kafa/göz/ağız kemiklerine bağlı nesneler tamamen silinir; yaka = silinen kafa nesnesinin alt sınırı
    KAFA_K = ("head", "eye", "mouth", "jaw", "teeth", "tongue", "lid", "brow")
    yaka_g = None; silinen = set(); govde_adlar = [o.name for o in govde]
    for o in [o for o in govde if o.type == "MESH"]:
        ad = {g.index: g.name.lower() for g in o.vertex_groups}
        if not ad: continue
        say = sum(1 for v in o.data.vertices if v.groups and any(k in ad.get(max(v.groups, key=lambda g: g.weight).group, "") for k in KAFA_K))
        if say > 0.4 * len(o.data.vertices):
            zs = sorted((o.matrix_world @ v.co).z for v in o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh().vertices)
            if say > 1000: yaka_g = zs[int(len(zs) * 0.01)]
            print("@@SIL gövde kafa nesnesi", o.name, say); silinen.add(o.name); bpy.data.objects.remove(o)
    govde = [bpy.data.objects[n] for n in govde_adlar if n not in silinen]
yaka_z = None
for o in govde:
    if o.type != "MESH": continue
    mw = o.matrix_world; bm = bmesh.new(); bm.from_mesh(o.data)
    silm = {i for i, sl in enumerate(o.material_slots) if sl.material and any(k in sl.material.get("eski_ad", sl.material.name).lower() for k in ("head", "opac", "lash", "eye", "teeth", "tongue", "glass"))}
    sil = [f for f in bm.faces if f.material_index in silm]
    if sil:
        zs = sorted((mw @ f.calc_center_median()).z for f in sil if "head" in o.material_slots[f.material_index].material.get("eski_ad", o.material_slots[f.material_index].material.name).lower())
        if zs: yaka_z = zs[max(0, int(len(zs) * 0.02))]
    if GJ["kaynak"] == "swat":
        kes_g = boyun.z + (bas.z - boyun.z) * float(os.environ.get("SWAT_KES", "0.55"))   # boyunluk yüksek kalır, yeni boyun içine girer
        def boyunluk(f):
            c = mw @ f.calc_center_median(); return c.z > kes_g and abs(c.x - g_m.x) < 0.16
        sil += [f for f in bm.faces if f not in sil and boyunluk(f)]
    bmesh.ops.delete(bm, geom=list(set(sil)), context="FACES"); bm.to_mesh(o.data); bm.free()
alt_z = (boyun.z + (bas.z - boyun.z) * (float(os.environ.get("SWAT_KES", "0.55")) - 0.55) - 0.025) if GJ["kaynak"] == "swat" else (((yaka_g if GENEL and yaka_g else None) or yaka_z or boyun.z) - 0.035)
if os.environ.get("KAFA_ALT"): alt_z = max(alt_z, cene_z - float(os.environ["KAFA_ALT"]))   # büstün yakası/giysisi boyuna yakınsa
# --- kafa modelinin boyun altı, büst omuzları/giysisi, (istenirse) çene altındaki koyu giysi ve kopuk küçük parçalar silinir
BOYUN_R = float(os.environ.get("KAFA_BOYUN_R", "0"))   # >0: çene altında boyun ekseninden uzak (yaka/ceket) yüzler silinir
omuz_z = cene_z - 0.035; KOYU = float(os.environ.get("KAFA_KOYU", "0"))
RENK = {}
YESIL = os.environ.get("KAFA_YESIL") == "1"   # yeşil tonlu giysi (kapüşon) yüzleri silinir: ten kırmızımsı, saç gri
def doku_parlak(o):
    """yüz başına taban renk dokusundan parlaklık (UV merkezinde)"""
    m = o.active_material; im = None
    if m and m.use_nodes:
        p = next((x for x in m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"), None)
        if p and p.inputs["Base Color"].links:
            n_ = p.inputs["Base Color"].links[0].from_node
            while n_ and n_.type != "TEX_IMAGE" and n_.inputs and n_.inputs[0].links: n_ = n_.inputs[0].links[0].from_node
            im = n_.image if n_ and n_.type == "TEX_IMAGE" else None
    if not im or not o.data.uv_layers: return None
    W, H = im.size; px = np.empty(W * H * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(H, W, 4)
    uv = o.data.uv_layers.active.data; out = {}
    for f in o.data.polygons:
        u = sum(uv[i].uv[0] for i in f.loop_indices) / f.loop_total; v = sum(uv[i].uv[1] for i in f.loop_indices) / f.loop_total
        rgb = px[int((v % 1) * (H - 1)), int((u % 1) * (W - 1)), :3]; out[f.index] = float(rgb.mean()); RENK[(o.name, f.index)] = rgb
    return out
boyun_m = None
if BOYUN_R or KOYU:   # boyun ekseni: çenenin 2–5 cm altındaki dilimde, ortadaki (|x|<6 cm) köşelerin ortası
    dil = [o.matrix_world @ v.co for o in kafa for v in o.data.vertices]
    dil = [p for p in dil if cene_z - 0.05 < p.z < cene_z - 0.02 and abs(p.x - g_m.x) < 0.06]
    if dil: boyun_m = Vector((g_m.x, (min(p.y for p in dil) + 0.058)))   # boyun ekseni: ön yüzeyden ~6 cm geride (BOYUN_R bundan büyük olmalı)
    print("@@BOYUN eksen", boyun_m)
for o in kafa:
    mw = o.matrix_world; lum = doku_parlak(o) if (KOYU or YESIL) else None
    bm = bmesh.new(); bm.from_mesh(o.data); bm.faces.ensure_lookup_table()
    def sil_mi(f):
        c = mw @ f.calc_center_median()
        if c.z < alt_z or (c.z < omuz_z and abs(c.x - g_m.x) > 0.072) or (c.z < omuz_z and c.y > g_m.y + 0.16): return True
        if BOYUN_R and boyun_m is not None and BOYUN_R > 0:
            r = (Vector((c.x, c.y)) - boyun_m).length
            tam = os.environ.get("KAFA_BOYUN_TAM") == "1"   # saçsız karakter: tüm çevre; saçlı: yalnız ön yarı (saç arkada korunur)
            if c.z < cene_z - 0.01 and r > BOYUN_R and (tam or c.y < boyun_m.y): return True
            ENSE = float(os.environ.get("KAFA_ENSE", "0"))   # >0: ensede, çenenin bu kadar üstüne kadar dışa taşan yaka/kapüşon da silinir
            if tam and ENSE and c.z < cene_z + ENSE and c.y > boyun_m.y + 0.03 and r > BOYUN_R + 0.025: return True
            if tam and ENSE and c.z < cene_z + ENSE and c.y > boyun_m.y - 0.03 and r > BOYUN_R + 0.04: return True   # yanlarda kulak altına kadar kapüşon/yaka
        EK = float(os.environ.get("KAFA_ENSE_KES", "0"))   # >0: ense (kulak arkası, çenenin bu kadar üstüne kadar) tamamen kesilir → boyun dolgusu yerini alır
        if EK and boyun_m is not None and c.z < cene_z + EK and c.y > boyun_m.y + 0.015: return True
        if EK and boyun_m is not None and c.z < cene_z + 0.04 and c.y > boyun_m.y - 0.045 and (Vector((c.x, c.y)) - boyun_m).length > 0.082: return True   # çene yanında (kulak altı) kalan yaka
        if YESIL and (o.name, f.index) in RENK and c.z < cene_z + 0.13:
            r_, g_, b_ = RENK[(o.name, f.index)]
            if g_ > r_ + 0.015 and max(r_, g_, b_) - min(r_, g_, b_) > 0.03: return True
        if lum and lum.get(f.index, 1) < KOYU:
            if c.z < cene_z and (boyun_m is None or (c.y < boyun_m.y and abs(c.x - g_m.x) < 0.065)): return True   # önde/ortada koyu giysi (saç korunur)
            KA = float(os.environ.get("KAFA_KOYU_ARKA", "0"))   # açık saçlı/kel: arkada, çenenin bu kadar üstüne kadar koyu kapüşon/yaka
            if KA and boyun_m is not None and c.z < cene_z + KA and c.y > boyun_m.y - 0.02: return True
        return False
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if sil_mi(f)], context="FACES")
    # kopuk adacıklar: kırıntılar ve çene hizasında yanlarda kalan büst omuz/giysi parçaları
    bm.faces.ensure_lookup_table(); bm.faces.index_update(); gor = set(); sil = []; N = len(bm.faces)
    for f0 in bm.faces:
        if f0.index in gor: continue
        ada = []; yig = [f0]; gor.add(f0.index)
        while yig:
            f = yig.pop(); ada.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g.index not in gor: gor.add(g.index); yig.append(g)
        mrk = sum((mw @ f.calc_center_median() for f in ada), Vector()) / len(ada)
        # çene altında, önde (yaka/omuz bölgesi) ve yüzden uzakta kalan küçük parça → büst giysisi; saç kabukları arkada kalır, korunur
        if len(ada) < N * 0.03 and mrk.z < cene_z and mrk.y < g_m.y + 0.03 and (mrk - g_m).length > 0.11: sil += ada
    print("@@ADA", o.name, N, "silinen yüz", len(sil))
    if sil: bmesh.ops.delete(bm, geom=sil, context="FACES")
    bm.to_mesh(o.data); bm.free()
bos = [o for o in kafa if not o.data.polygons]; kafa = [o for o in kafa if o.data.polygons]
for o in bos: bpy.data.objects.remove(o)
print("@@KESIM yaka", round(yaka_z, 3) if yaka_z else None, "alt", round(alt_z, 3), "omuz", round(omuz_z, 3))

# --- boyun dolgusu (istenirse): taramanın ensesi boşsa ten renkli, içeride kalan ince boyun; dokusu kafanın kendi yanak tenidir
if os.environ.get("KAFA_BOYUN_DOLGU") and boyun_m is not None:
    r0 = float(os.environ["KAFA_BOYUN_DOLGU"]); z0 = alt_z; z1 = cene_z + float(os.environ.get("KAFA_DOLGU_UST", "0.07")); z0 = min(z0, cene_z - 0.06)
    # yanak noktasının UV'si: kafa yüzeyine ışın
    u_, v_ = KJ["nokta"]["yanak_r"]; yx = KJ["cx"] + (u_ - 0.5) * KJ["olc"]; yz = KJ["mz"] + (0.5 - v_) * KJ["olc"]
    yp = T @ Vector((yx, KJ["ony"] - 0.6, yz)); yon = (T.to_3x3() @ Vector((0, 1, 0))).normalized(); en = None
    for o in kafa:
        inv = o.matrix_world.inverted(); ok, loc, nor, fi = o.ray_cast(inv @ yp, (inv.to_3x3() @ yon).normalized())
        if ok:
            w = o.matrix_world @ loc
            if en is None or (w - yp).length < en[0]: en = ((w - yp).length, o, fi)
    bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=False, segments=32, radius1=r0, radius2=r0 * 0.9, depth=z1 - z0)
    me = bpy.data.meshes.new("BoyunDolgu"); bm.to_mesh(me); bm.free()
    for p_ in me.polygons: p_.use_smooth = True
    dol = bpy.data.objects.new("KAFA_BoyunDolgu", me); sc.collection.objects.link(dol); dol.location = (boyun_m.x, boyun_m.y + 0.014, (z0 + z1) / 2)
    if en:
        o, fi = en[1], en[2]; poly = o.data.polygons[fi]; uvk = o.data.uv_layers.active.data[poly.loop_indices[0]].uv.copy()
        me.materials.append(o.data.materials[poly.material_index]); uvl = me.uv_layers.new()
        for d in uvl.data: d.uv = uvk
    kafa.append(dol); print("@@DOLGU yarıçap", r0, "doku", en[1].name if en else None)

# --- boğazlık (istenirse): kesik boynu giysiyle örter. Boyunu ölçerek saran örgü tüp: önde çene altından, arkada enseye kadar.
#     KAFA_BOGAZ="ön_üst,arka_üst,r,g,b"  (çeneye göre m; renk sRGB)
if os.environ.get("KAFA_BOGAZ"):
    import math
    v_ = [float(x) for x in os.environ["KAFA_BOGAZ"].split(",")]; on_ust, arka_ust, renk = v_[0], v_[1], v_[2:5]
    RMAX = v_[5] if len(v_) > 5 else 0.075; YUZDE = v_[6] if len(v_) > 6 else 80   # tüpün en geniş yarıçapı, ölçüm yüzdeliği
    eksen = boyun_m if boyun_m is not None else Vector((g_m.x, g_m.y + 0.07))
    # ölçüm noktaları: kafa + gövde köşeleri, eksene 10 cm'den yakın
    dg2 = bpy.context.evaluated_depsgraph_get(); P = []
    for o in kafa + [o for o in govde if o.type == "MESH" and o.name in bpy.data.objects]:
        e = o.evaluated_get(dg2); me_ = e.to_mesh()
        co_ = np.array([v.co for v in me_.vertices]); e.to_mesh_clear()
        if not len(co_): continue
        M = np.array(o.matrix_world); co_ = co_ @ M[:3, :3].T + M[:3, 3]
        P.append(co_)
    P = np.vstack(P); dx = P[:, 0] - eksen.x; dy = P[:, 1] - eksen.y; rr = np.hypot(dx, dy); ang = np.arctan2(dy, dx)
    z_alt = alt_z - 0.03; NA, NZ = 48, 14
    def ust_z(a):   # a: açı; arka = +Y (π/2)
        t = (1 + math.sin(a)) / 2; return cene_z + on_ust + (arka_ust - on_ust) * t
    R = np.zeros((NZ, NA))
    for j in range(NA):
        a = -math.pi + 2 * math.pi * j / NA; zt = ust_z(a)
        da = np.abs((ang - a + math.pi) % (2 * math.pi) - math.pi) < (2 * math.pi / NA)
        for i in range(NZ):
            z = z_alt + (zt - z_alt) * i / (NZ - 1)
            sel = da & (np.abs(P[:, 2] - z) < 0.008) & (rr < RMAX + 0.01)
            R[i, j] = (np.percentile(rr[sel], YUZDE) if sel.sum() > 3 else 0.055) + 0.004
    R = np.clip(R, 0.05, RMAX)
    for _ in range(3):   # yumuşat (açı ve yükseklik)
        R = (np.roll(R, 1, 1) + R * 2 + np.roll(R, -1, 1)) / 4
        R[1:-1] = (R[:-2] + R[1:-1] * 2 + R[2:]) / 4
    bm = bmesh.new(); ring = []
    for i in range(NZ):
        row = []
        for j in range(NA):
            a = -math.pi + 2 * math.pi * j / NA; zt = ust_z(a); z = z_alt + (zt - z_alt) * i / (NZ - 1)
            row.append(bm.verts.new((eksen.x + R[i, j] * math.cos(a), eksen.y + R[i, j] * math.sin(a), z)))
        ring.append(row)
    for i in range(NZ - 1):
        for j in range(NA):
            bm.faces.new((ring[i][j], ring[i][(j + 1) % NA], ring[i + 1][(j + 1) % NA], ring[i + 1][j]))
    # üst kenara katlanmış ağız (kalınlık)
    ust = ring[-1]; ic = [bm.verts.new((eksen.x + (v.co.x - eksen.x) * 0.9, eksen.y + (v.co.y - eksen.y) * 0.9, v.co.z - 0.004)) for v in ust]
    for j in range(NA): bm.faces.new((ust[j], ust[(j + 1) % NA], ic[(j + 1) % NA], ic[j]))
    me = bpy.data.meshes.new("Bogazlik"); bm.normal_update(); bm.to_mesh(me); bm.free()
    for p_ in me.polygons: p_.use_smooth = True
    bog = bpy.data.objects.new("KAFA_Bogazlik", me); sc.collection.objects.link(bog)
    m = bpy.data.materials.new("Bogazlik_Orgu"); nt = m.node_tree; pp = nt.nodes["Principled BSDF"]
    def lin1(c): return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4
    pp.inputs["Base Color"].default_value = (*[lin1(c) for c in renk], 1); pp.inputs["Roughness"].default_value = 0.9
    pp.inputs["Sheen Weight"].default_value = 0.12
    # örgü dokusu: dikey nervür (dalga) → kabartı
    tc = nt.nodes.new("ShaderNodeTexCoord"); wv = nt.nodes.new("ShaderNodeTexWave"); wv.wave_type = "BANDS"; wv.bands_direction = "X"
    wv.inputs["Scale"].default_value = 140; wv.inputs["Distortion"].default_value = 1.5
    nt.links.new(tc.outputs["Object"], wv.inputs["Vector"])
    bp = nt.nodes.new("ShaderNodeBump"); bp.inputs["Strength"].default_value = 0.25; nt.links.new(wv.outputs["Fac"], bp.inputs["Height"]); nt.links.new(bp.outputs["Normal"], pp.inputs["Normal"])
    me.materials.append(m); mod = bog.modifiers.new("Kalinlik", "SOLIDIFY"); mod.thickness = 0.003
    kafa.append(bog); print("@@BOGAZ R", round(float(R.min()), 3), round(float(R.max()), 3))

# --- KAFA_BOYUN_UZAT: kafa modelinin alttaki kesik kenarı (açık sınır) aşağı uzatılır → boyun kesintisiz yakanın içine girer, iç yüzey görünmez
if os.environ.get("KAFA_BOYUN_UZAT"):
    UZ = float(os.environ["KAFA_BOYUN_UZAT"])
    for o in kafa:
        if o.type != "MESH" or "face" not in o.name.lower(): continue
        M = o.matrix_world; Mi = M.inverted(); bm = bmesh.new(); bm.from_mesh(o.data)
        sinir = [e for e in bm.edges if e.is_boundary and all((M @ v.co).z < cene_z - 0.005 for v in e.verts)]
        if not sinir: bm.free(); continue
        vs = list({v for e in sinir for v in e.verts}); mx_ = sum((M @ v.co).x for v in vs) / len(vs); my_ = sum((M @ v.co).y for v in vs) / len(vs)
        for adim in range(3):   # 3 halka: biraz içe daralarak aşağı
            r = bmesh.ops.extrude_edge_only(bm, edges=sinir); yeni_v = [g for g in r["geom"] if isinstance(g, bmesh.types.BMVert)]
            for v in yeni_v:
                w = M @ v.co; w.z -= UZ / 3; w.x = mx_ + (w.x - mx_) * 0.985; w.y = my_ + (w.y - my_) * 0.985; v.co = Mi @ w
            sinir = [g for g in r["geom"] if isinstance(g, bmesh.types.BMEdge) and g.is_boundary]
        bm.to_mesh(o.data); bm.free(); o.data.update(); print("@@BOYUN_UZAT", o.name, len(vs), "köşe", UZ)

# --- KAFA_KOYU_BOYA: yüz dokusunun BOYUN bölgesindeki (çenenin altı) koyu pikseller (eski tişört) ten rengine boyanır; kaş/saç etkilenmez
if os.environ.get("KAFA_KOYU_BOYA") and KJ.get("yanak_rgb"):
    tenk = np.array(KJ["yanak_rgb"], np.float32) * 0.9
    for o in kafa:
        if o.type != "MESH" or "face" not in o.name.lower() or not o.data.uv_layers: continue
        M = o.matrix_world; uvl = o.data.uv_layers.active.data
        boyun_uv = [uvl[li].uv.copy() for pg in o.data.polygons if (M @ pg.center).z < cene_z - 0.01 for li in pg.loop_indices]
        for sl in o.material_slots:
            m = sl.material
            if not m or not m.use_nodes: continue
            for n_ in m.node_tree.nodes:
                if n_.type != "TEX_IMAGE" or not n_.image or "normal" in n_.image.name.lower() or n_.image.colorspace_settings.name == "Non-Color": continue
                im = n_.image; W_, H_ = im.size; px = np.empty(W_ * H_ * 4, np.float32); im.pixels.foreach_get(px); px = px.reshape(H_, W_, 4)
                mk = np.zeros((H_, W_), bool)
                for u in boyun_uv:
                    x = int((u.x % 1) * (W_ - 1)); y = int((u.y % 1) * (H_ - 1)); mk[max(0, y - 18):y + 19, max(0, x - 18):x + 19] = True
                lum = px[..., :3].mean(-1); koyu = (np.clip((0.2 - lum) / 0.08, 0, 1) * mk)[..., None]
                px[..., :3] = px[..., :3] * (1 - koyu) + tenk * koyu
                os.makedirs(os.path.dirname(CIKTI) + "/doku", exist_ok=True); yol = os.path.dirname(CIKTI) + "/doku/" + os.path.basename(CIKTI)[:-6] + "_yuz_boyun.png"
                out = bpy.data.images.new(os.path.basename(yol), W_, H_, alpha=True); out.pixels.foreach_set(px.ravel()); out.filepath_raw = yol; out.file_format = "PNG"; out.save()
                n_.image = out; print("@@KOYU_BOYA", o.name, im.name, "boyun uv", len(boyun_uv), "boyanan %", round(float((koyu > 0.5).mean()) * 100, 2))

# --- ten rengi (Rocketbox gövde dokusu): yalnız ten pikselleri yeni yanak rengine
def lin(c): c = np.asarray(c); return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
if GJ.get("yanak_rgb") and KJ.get("yanak_rgb") and GJ["kaynak"].startswith("rb:"):
    oran = lin(KJ["yanak_rgb"]) / np.maximum(lin(GJ["yanak_rgb"]), 1e-4)
    parlak = float(np.clip(oran.mean(), 0.7, 1.35)); oran = np.clip(oran / oran.mean(), 0.6, 1.6) * parlak   # renk tonu tam, parlaklık sınırlı (tarama ışığı)
    AV = GJ["kaynak"][3:]; tx = f"/home/user/Hasan/bodycam/Assets/Fab/Rocketbox/{AV}/Textures/"
    bas_d = next(f for f in os.listdir(tx) if f.endswith("head_color.png")); gov_d = next(f for f in os.listdir(tx) if f.endswith("body_color.png"))
    def oku(yol):   # sRGB 0–1, üstten alta değil (Blender sırası; yalnız istatistik/maske için fark etmez)
        im = bpy.data.images.load(yol, check_existing=True); px = np.empty(im.size[0] * im.size[1] * 4, np.float32); im.pixels.foreach_get(px)
        return px.reshape(im.size[1], im.size[0], 4), im
    hb4, _ = oku(tx + bas_d); hb = hb4[..., :3]; h, w = hb.shape[:2]
    ten = np.median(hb[int(h * 0.35):int(h * 0.65), int(w * 0.35):int(w * 0.65)].reshape(-1, 3), 0)
    gb4, gim = oku(tx + gov_d); gb = gb4[..., :3]
    def krom(x): sm = x.sum(-1, keepdims=True) + 1e-4; return x / sm
    d = np.linalg.norm(krom(gb) - krom(ten), axis=-1); lum = gb.mean(-1) / max(ten.mean(), 1e-3)
    maske = np.clip(1 - (d - 0.025) / 0.03, 0, 1) * np.clip((lum - 0.25) / 0.2, 0, 1) * np.clip((2.2 - lum) / 0.4, 0, 1)
    yeni_lin = lin(gb) * (1 + maske[..., None] * (oran - 1))
    yeni = np.where(yeni_lin <= 0.0031308, yeni_lin * 12.92, 1.055 * np.power(np.clip(yeni_lin, 0, None), 1 / 2.4) - 0.055)
    os.makedirs(os.path.dirname(CIKTI) + "/doku", exist_ok=True); yol = os.path.dirname(CIKTI) + "/doku/" + os.path.basename(CIKTI)[:-6] + "_govde.png"
    out = bpy.data.images.new(os.path.basename(yol), gim.size[0], gim.size[1]); out.pixels.foreach_set(np.concatenate([np.clip(yeni, 0, 1), gb4[..., 3:]], -1).astype(np.float32).ravel())
    out.filepath_raw = yol; out.file_format = "PNG"; out.save(); bpy.data.images.remove(out)
    im = bpy.data.images.load(yol)
    for o in govde:
        if o.type != "MESH": continue
        for sl in o.material_slots:
            m = sl.material
            if not m: continue
            for n_ in m.node_tree.nodes:
                if n_.type == "TEX_IMAGE" and n_.image and n_.image.name.endswith("body_color.png"): n_.image = im
    print("@@TEN oran", np.round(oran, 3).tolist(), "maske %", round(float(maske.mean()) * 100, 2))

# --- kafa malzemeleri: tarama/ışıksız (unlit) malzemeler gerçek cilde çevrilir — metalik 0, emisyon 0, hafif SSS, cilt pürüzü
gorulen = set()
for o in kafa:
    for sl in o.material_slots:
        m = sl.material
        if not m or m.name in gorulen or not m.use_nodes: continue
        gorulen.add(m.name); nt = m.node_tree; L = nt.links
        p = next((x for x in nt.nodes if x.type == "BSDF_PRINCIPLED"), None)
        if p is None:   # KHR_materials_unlit → Principled
            tex = next((x for x in nt.nodes if x.type == "TEX_IMAGE"), None); cikis = next(x for x in nt.nodes if x.type == "OUTPUT_MATERIAL")
            p = nt.nodes.new("ShaderNodeBsdfPrincipled"); L.new(p.outputs[0], cikis.inputs["Surface"])
            if tex: L.new(tex.outputs[0], p.inputs["Base Color"])
            print("@@UNLIT→PBR", m.name)
        ad = m.name.lower()
        if any(k in ad for k in ("hair", "lash", "brow", "eye", "cornea", "teeth", "gum", "tongue", "wet")): continue
        for g in ("Metallic", "Emission Color"):
            for l in list(p.inputs[g].links): L.remove(l)
        p.inputs["Metallic"].default_value = 0.0; p.inputs["Emission Strength"].default_value = 0.0
        for l in list(p.inputs["Roughness"].links): L.remove(l)
        p.inputs["Roughness"].default_value = 0.5
        dy = float(os.environ.get("KAFA_DOYGUN", "1"))
        if dy != 1 and p.inputs["Base Color"].links:
            src = p.inputs["Base Color"].links[0].from_socket; hs = nt.nodes.new("ShaderNodeHueSaturation"); hs.inputs["Saturation"].default_value = dy
            L.new(src, hs.inputs["Color"]); L.new(hs.outputs[0], p.inputs["Base Color"])
        p.inputs["Subsurface Weight"].default_value = 0.12; p.inputs["Subsurface Radius"].default_value = (1.0, 0.35, 0.18); p.inputs["Subsurface Scale"].default_value = 0.004

# --- iskelet: kafa parçaları kafa kemiğine
kb = KB_BAS
for o in kafa:
    mw = o.matrix_world.copy(); o.parent = arm; o.parent_type = "BONE"; o.parent_bone = kb; bpy.context.view_layer.update(); o.matrix_world = mw
for o in list(sc.objects):
    if o.type in ("CAMERA", "LIGHT"): bpy.data.objects.remove(o)
bpy.ops.wm.save_as_mainfile(filepath=CIKTI); print("@@KAYIT", CIKTI, "kafa parçası", len(kafa))
