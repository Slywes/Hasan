"""VANTA açılış sinematiği — geçmişten sessiz flaş kareleri (sorgu tek planının arasına montajda girer).
Her çekim ayrı .blend: hazır kamera + sahneye yerleşik 3D jenerik (GTA usulü: yazı orada durur, kamera döndükçe kadraja girer,
kadrajdan çıkınca sahneden kalkar). Renk/siyah-beyaz/gren montajda.
blender -b --factory-startup -P acilis_flas.py -- <cekim> <cikti.blend> [ornek=96]
cekim: selin | tomasz | marcus | leo"""
import bpy, sys, math, os, subprocess
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view as w2c
A = sys.argv[sys.argv.index("--") + 1:]; CEK = A[0]; OUT = A[1]; ORNEK = int(A[2]) if len(A) > 2 else 96
KOK = "/home/user/Hasan/bodycam/"; SN = KOK + "Assets/Fab/Vanta/sinematik/"; KD = KOK + "Assets/Fab/Vanta/karakter/kadro/"
AN = SN + "anim/"; RB = KOK + "Assets/Fab/Rocketbox/Animasyon/"; FONT = KOK + "Assets/Vanta/Font/"
FPS = 24; SURE = int(5.0 * FPS)

# çekim tanımı: sahne, karakter (baş noktası), kamera yayı (merkez etrafında açı°, yarıçap, yükseklik), mercek, jenerik
CEKIMLER = {
    # brifing odası (brifing_sahne.blend: kadro oturuyor, Kenan anlatıyor) — kareler 1..: oturma döngüsü sürüyor
    "selin":  dict(sahne="brifing", bas=(8.70, 1.80, 1.22), on=0, yay=(-58, -22), r=(1.55, 1.2), z=(1.36, 1.27), lens=(55, 68), kaynak0=200, arm="ARM_selin", boyun=True, yuz="KAFA_Object_4", sac="KAFA_Object_5", genislik=0.27, yazi=(0.45, -0.32, 1.24),
                   ad="SELIN ARIKAN", lakap="\"Hex\""),
    "tomasz": dict(sahne="brifing", bas=(8.70, 6.60, 1.36), on=0, yay=(62, 26), r=(1.75, 1.4), z=(1.5, 1.42), lens=(46, 56), kaynak0=360, arm="ARM_tomasz", genislik=0.26, yazi=(0.55, 0.3, 1.4), anahtar_z=1.62,
                   ad="TOMASZ NOWAK", lakap="\"Pilgrim\""),
    "marcus": dict(sahne="brifing", bas=(8.70, 3.40, 1.33), on=0, yay=(-60, -24), r=(1.75, 1.4), z=(1.48, 1.4), lens=(46, 56), kaynak0=120, arm="ARM_marcus",
                   genislik=0.26, yazi=(0.55, -0.3, 1.38), anahtar_z=1.62, ad="MARCUS REYES", lakap="\"Anchor\""),
    "leo":    dict(sahne="brifing", bas=(10.3, 4.20, 1.62), on=180, yay=(-55, -20), r=(1.9, 1.5), z=(1.72, 1.66), lens=(44, 54), kaynak0=40, arm="ARM_leo",
                   genislik=0.24, yazi=(0.1, 0.42, 1.64), anahtar_z=1.95, ad="LEO CASTILLO", lakap="\"Rook\""),
}
C = CEKIMLER[CEK]

# ---------------------------------------------------------------- sahne
if C["sahne"] == "brifing":
    bpy.ops.wm.open_mainfile(filepath=SN + "brifing_sahne.blend")
sc = bpy.context.scene
import bmesh
BAS = Vector(C["bas"])
ARM = bpy.data.objects.get(C.get("arm", ""))
if ARM and C.get("boyun"):
    # Selin: boğazlık tüpü kaldırılır (boyunluk gibi duruyordu). Gövdenin kendi çizgili balıkçı yakası kalır.
    # Teşhis (nesne renkleriyle): yüz/ten modeli yakanın kenarından dışarı taşıyor, saçın alt uçları yakaya sarkıyordu.
    # Ölçüm oturan pozda (değerlendirilmiş köşeler) yapılır; düzeltme köşe sırasıyla ana modele uygulanır.
    for o in [o for o in bpy.data.objects if o.parent is ARM and o.type == "MESH" and "Bogazlik" in o.name]: bpy.data.objects.remove(o)
    yuz_ = bpy.data.objects[C["yuz"]]; sac_ = bpy.data.objects[C["sac"]]
    gov_ = next(o for o in bpy.data.objects if o.parent is ARM and o.type == "MESH" and not o.name.startswith("KAFA_"))
    sc.frame_set(C["kaynak0"] + 60); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
    def poz(o):
        e = o.evaluated_get(dg); me = e.to_mesh(); P = [e.matrix_world @ v.co for v in me.vertices]; e.to_mesh_clear(); return P
    Py, Ps, Pg = poz(yuz_), poz(sac_), poz(gov_)
    zmin = min(w.z for w in Py); alt = [w for w in Py if w.z < zmin + 0.02]
    nx = sum(w.x for w in alt) / len(alt); ny = sum(w.y for w in alt) / len(alt)
    yaka = [w for w in Pg if math.hypot(w.x - nx, w.y - ny) < 0.1 and zmin - 0.1 < w.z < zmin + 0.12]
    z_yaka = max(w.z for w in yaka)
    # boyun ekseni: yakanın halkasının merkezi (yüz modelindeki sarkan parçalar ekseni kaydırmasın)
    for _ in range(2):
        hal = [w for w in Pg if z_yaka - 0.03 < w.z < z_yaka + 0.005 and math.hypot(w.x - nx, w.y - ny) < 0.1]
        nx = (min(w.x for w in hal) + max(w.x for w in hal)) / 2; ny = (min(w.y for w in hal) + max(w.y for w in hal)) / 2
    yaka = [w for w in Pg if math.hypot(w.x - nx, w.y - ny) < 0.1 and zmin - 0.1 < w.z < zmin + 0.12]
    rs = sorted(math.hypot(w.x - nx, w.y - ny) for w in yaka if w.z > z_yaka - 0.03); r_ic = rs[len(rs) // 4] - 0.001
    NB = 24; ZB = [None] * NB                       # her açı diliminde yakanın üst kenarı (önde alçak, arkada yüksek)
    for w in [w for w in yaka if math.hypot(w.x - nx, w.y - ny) < r_ic + 0.03]:   # yalnız balıkçı yaka (ceket yakası değil)
        j = int((math.atan2(w.y - ny, w.x - nx) + math.pi) / (2 * math.pi) * NB) % NB
        ZB[j] = w.z if ZB[j] is None else max(ZB[j], w.z)
    for j in range(NB):
        if ZB[j] is None: ZB[j] = z_yaka
    ZB = [min(ZB[(j - 1) % NB], ZB[j], ZB[(j + 1) % NB]) for j in range(NB)]
    def yerel(w): return ZB[int((math.atan2(w.y - ny, w.x - nx) + math.pi) / (2 * math.pi) * NB) % NB]
    print("@@YAKA_KENAR", round(min(ZB), 3), round(max(ZB), 3))
    # iki kafa kabuğu (aynı taranmış kafanın iki parçası) için: yakanın 2 cm altından aşağısı silinir (önden sarkan tırtıklı ten parçası dahil),
    # yaka hizasındaki halka yakanın iç yarıçapına çekilir → boyun yakanın içine girer, dışarı taşmaz
    fy = Vector((math.cos(math.radians(C["on"])), math.sin(math.radians(C["on"])), 0))
    Yb = [yuz_.matrix_world @ v.co for v in yuz_.data.vertices]; fmax = max(b.dot(fy) for b in Yb)
    ci = min((i for i, b in enumerate(Yb) if b.dot(fy) > fmax - 0.035), key=lambda i: Yb[i].z); cene_z = Yb[ci].z; cene_poz = Py[ci].z
    n_ = 0; sil_t = 0
    for o_, P_ in ((yuz_, Py), (sac_, Ps)):
        Mb = o_.matrix_world; Mi = Mb.inverted(); B = [Mb @ v.co for v in o_.data.vertices]
        # çene koruması (dinlenme pozunda): yüzün en önündeki bandın en alt noktası = çene ucu; bunun üstüne dokunulmaz
        korunan = cene_z - 0.006
        yan = Vector((-fy.y, fy.x, 0)); cn = [b for b in Yb if b.dot(fy) > fmax - 0.035]; cyan = sum(b.dot(yan) for b in cn) / len(cn)
        def koru(b): return b.z > korunan and b.dot(fy) > fmax - 0.045 and abs(b.dot(yan) - cyan) < 0.04   # yalnız çene (yanlardaki bukleler değil)
        ic_ = [i for i, w in enumerate(P_) if z_yaka - 0.03 < w.z < z_yaka + 0.03 and math.hypot(w.x - nx, w.y - ny) < r_ic + 0.02]
        bx = sum(B[i].x for i in ic_) / len(ic_) if ic_ else 0; by = sum(B[i].y for i in ic_) / len(ic_) if ic_ else 0
        for i, (v, w) in enumerate(zip(o_.data.vertices, P_)):
            if not ic_ or w.z > z_yaka - 0.006 or koru(B[i]): continue
            r = math.hypot(w.x - nx, w.y - ny)
            if r > r_ic: k = r_ic / r; b = B[i].copy(); b.x = bx + (b.x - bx) * k; b.y = by + (b.y - by) * k; v.co = Mi @ b; n_ += 1
        # çenenin (pozdaki) altında kalıp boyun silindirinin dışına taşan her parça (bukle/tarama artığı) silinir
        tasan = {i for i, w in enumerate(P_) if w.z < cene_poz - 0.008 and math.hypot(w.x - nx, w.y - ny) > r_ic + 0.012 and not koru(B[i])}
        print("@@TASAN", o_.name, len(tasan), "çene_poz", round(cene_poz, 3), "eksen", round(nx, 3), round(ny, 3))
        bm = bmesh.new(); bm.from_mesh(o_.data); bm.verts.ensure_lookup_table()
        sil = [bm.verts[i] for i, w in enumerate(P_) if (w.z < z_yaka - 0.02 and not koru(B[i])) or i in tasan]
        bmesh.ops.delete(bm, geom=sil, context="VERTS"); bm.to_mesh(o_.data); bm.free(); sil_t += len(sil)
    sil = [None] * sil_t
    print("@@CENE_Z", round(cene_z, 3))
    print("@@BOYUN", "yaka_z", round(z_yaka, 3), "yüz_alt", round(zmin, 3), "r_ic", round(r_ic, 3), "yüz çekilen", n_, "saç silinen", len(sil), "/", len(Ps))
if ARM and C.get("boyun"):
    for o in [yuz_, sac_]:
        for m in o.data.materials:
            pp = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
            if pp:
                pp.inputs["Roughness"].default_value = max(pp.inputs["Roughness"].default_value, 0.62); pp.inputs["Specular IOR Level"].default_value = 0.32
                pp.inputs["Subsurface Weight"].default_value = 0.12; pp.inputs["Subsurface Radius"].default_value = (0.6, 0.3, 0.2)
# ışık: odanın düz ışığını kıs, karaktere yandan sıcak anahtar + arkadan soğuk kontur (derinlik, gölge)
for o in sc.objects:
    if o.type == "LIGHT": o.data.energy *= 0.12          # oda karanlığa gömülür
if sc.world and sc.world.node_tree:
    for n in sc.world.node_tree.nodes:
        if n.type == "BACKGROUND": n.inputs["Strength"].default_value *= 0.1
def isik(ad, konum, guc, renk, boy):
    l = bpy.data.lights.new(ad, "AREA"); l.energy = guc; l.color = renk; l.size = boy; l.shape = "DISK"
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum
    o.rotation_euler = (BAS - Vector(konum)).to_track_quat("-Z", "Y").to_euler()
yon_ = math.radians(C["on"])
def kut(a, r, z): return (BAS.x + math.cos(yon_ + math.radians(a)) * r, BAS.y + math.sin(yon_ + math.radians(a)) * r, z)
isik("FlasAnahtar", kut(-60, 1.5, C.get("anahtar_z", 1.9)), 48, (1.0, 0.82, 0.62), 0.9)     # yüzün bir yanı aydınlık, öbür yanı gölgede
isik("FlasKontur", kut(160, 1.2, 1.9), 70, (0.6, 0.72, 1.0), 0.4)       # saç/omuz çizgisi
isik("FlasDolgu", kut(35, 2.2, 1.4), 5, (0.7, 0.75, 0.85), 1.5)          # gölge tarafı tamamen ölmesin
# pencereden düşen keskin, sıcak huzme (pusun içinde görünür) + karakter çevresinde hafif pus → derinlik
sp = bpy.data.lights.new("FlasHuzme", "SPOT"); sp.energy = 450; sp.color = (1.0, 0.78, 0.55); sp.spot_size = math.radians(18); sp.spot_blend = 0.5; sp.shadow_soft_size = 0.05
so = bpy.data.objects.new("FlasHuzme", sp); sc.collection.objects.link(so); so.location = kut(-75, 3.2, BAS.z + 1.6)
so.rotation_euler = ((BAS + Vector((0, 0, -0.15))) - so.location).to_track_quat("-Z", "Y").to_euler()
pm = bpy.data.materials.new("FlasPus"); nt = pm.node_tree; nt.nodes.remove(nt.nodes["Principled BSDF"]); vs = nt.nodes.new("ShaderNodeVolumeScatter")
vs.inputs["Density"].default_value = 0.01; vs.inputs["Anisotropy"].default_value = 0.75; nt.links.new(vs.outputs[0], nt.nodes["Material Output"].inputs["Volume"])
bpy.ops.mesh.primitive_cube_add(size=1, location=(BAS.x, BAS.y, 1.6)); pk = bpy.context.object; pk.name = "FlasPus"; pk.scale = (7, 7, 3.2); pk.data.materials.append(pm)
pk.visible_shadow = False
sc.timeline_markers.clear()                      # çekim kamerası bağlarını kaldır
F0 = C["kaynak0"]; F1 = F0 + SURE - 1; sc.frame_start, sc.frame_end = F0, F1
for o in list(sc.objects):                       # eski kameralar
    if o.type == "CAMERA": bpy.data.objects.remove(o)
cd = bpy.data.cameras.new("FlasKam"); cam = bpy.data.objects.new("FlasKam", cd); sc.collection.objects.link(cam); sc.camera = cam
cd.sensor_width = 36; cd.dof.use_dof = True; cd.dof.aperture_fstop = 2.8
BAS = Vector(C["bas"]); yon0 = math.radians(C["on"])       # karakterin baktığı yön (0 = +X)
odak = bpy.data.objects.new("FlasOdak", None); sc.collection.objects.link(odak); odak.location = BAS; cd.dof.focus_object = odak
def yumusak(t): return t * t * (3 - 2 * t)
for i in range(0, SURE + 1, 4):
    f = F0 + min(i, SURE - 1); t = yumusak(i / SURE)
    a = yon0 + math.radians(C["yay"][0] + (C["yay"][1] - C["yay"][0]) * t); r = C["r"][0] + (C["r"][1] - C["r"][0]) * t
    p = BAS + Vector((math.cos(a) * r, math.sin(a) * r, 0)); p.z = C["z"][0] + (C["z"][1] - C["z"][0]) * t
    hedef = BAS + Vector((0, 0, -0.05))
    cam.location = p; cam.rotation_euler = (hedef - p).to_track_quat("-Z", "Y").to_euler(); cd.lens = C["lens"][0] + (C["lens"][1] - C["lens"][0]) * t
    cam.keyframe_insert("location", frame=f); cam.keyframe_insert("rotation_euler", frame=f); cd.keyframe_insert("lens", frame=f)
# el kamerası nefesi (çok hafif)
for dp in ("location", "rotation_euler"):
    for i in range(3):
        fc = cam.animation_data.action.fcurves.find(dp, index=i) if hasattr(cam.animation_data.action, "fcurves") else None
        if fc is None: continue
        mo = fc.modifiers.new("NOISE"); mo.scale = 70; mo.strength = 0.004 if dp == "location" else 0.002

# ---------------------------------------------------------------- jenerik: sahnede sabit 3D yazı
def yazi(ad, metin, font, renk):
    cu = bpy.data.curves.new(ad, "FONT"); cu.body = metin; cu.font = bpy.data.fonts.load(font); cu.size = 0.1; cu.align_x = "CENTER"; cu.align_y = "CENTER"; cu.space_character = 1.05
    o = bpy.data.objects.new(ad, cu); sc.collection.objects.link(o)
    m = bpy.data.materials.new(ad + "M"); nt = m.node_tree; nt.nodes.remove(nt.nodes["Principled BSDF"]); em = nt.nodes.new("ShaderNodeEmission")
    em.inputs["Color"].default_value = (*renk, 1); em.inputs["Strength"].default_value = 1.6; nt.links.new(em.outputs[0], nt.nodes["Material Output"].inputs["Surface"])
    cu.materials.append(m); return o
def ekran(p, f):
    sc.frame_set(f); bpy.context.view_layer.update(); return w2c(sc, cam, Vector(p))
def ekran_genislik(o):
    bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = e.to_mesh()
    xs = [w2c(sc, cam, o.matrix_world @ v.co).x for v in me.vertices]; e.to_mesh_clear(); return max(xs) - min(xs)
# yer arama: başlangıçta kadraj dışında, ilk %35'te kenardan girer, sonra kadrajda kalır, yüzü kapatmaz
KAMS = {}
for f in range(F0, F1 + 1, 4):
    sc.frame_set(f); bpy.context.view_layer.update(); KAMS[f] = cam.matrix_world.translation.copy()
en = None
for aci in range(0, 360, 10):
    for rr in (0.45, 0.6, 0.75, 0.95, 1.2, 1.5, 1.9):
        for zz in (1.15, 1.3, 1.45, 1.6, 1.8):
            p = BAS + Vector((math.cos(math.radians(aci)) * rr, math.sin(math.radians(aci)) * rr, 0)); p.z = zz
            iz = {f: ekran(p, f) for f in range(F0, F1 + 1, 6)}
            def ic(q, pay=0.0): return q.z > 0.3 and -pay < q.x < 1 + pay and -pay < q.y < 1 + pay
            fs = sorted(iz)
            if ic(iz[fs[0]], 0.02): continue                                    # ilk karede görünmesin
            giris = next((f for f in fs if ic(iz[f], -0.1)), None)
            if giris is None or giris > F0 + SURE * 0.7: continue
            sonra = [ic(iz[f], -0.06) for f in fs if f >= giris + 12]
            if sonra and sum(sonra) < len(sonra) * 0.7: continue
            yuz = ekran(BAS, giris + 24); q = iz[min(fs, key=lambda k: abs(k - giris - 24))]
            cak = abs(q.x - yuz.x) < 0.3 and abs(q.y - yuz.y) < 0.3
            kp = KAMS[min(KAMS, key=lambda k: abs(k - giris - 24))]
            if (p - kp).length > (BAS - kp).length + 0.7: continue          # karakterin arkasında (sandalyelerin içinde) kalmasın
            sonx = [iz[f].x for f in fs if f >= giris + 24]; yuzx = ekran(BAS, F1).x
            taraf = sum(1 for x in sonx if (x - yuzx) * C.get("ekran_taraf", 1) > 0.25) / max(1, len(sonx))   # baktığı tarafta, yüzden ayrı
            uz = (p - KAMS[min(KAMS, key=lambda k: abs(k - giris))]).length
            if uz < 0.6: continue
            puan = cak * 500 + (1 - taraf) * 300 + abs(giris - (F0 + SURE * 0.22)) * 1.0 + abs(uz - 1.3) * 30 + abs(q.y - 0.6) * 80
            if en is None or puan < en[0]: en = (puan, p.copy(), giris)
print("@@FLAS_YAZI", CEK, en)
if C.get("yazi"):   # elle: son karedeki kameraya göre (arka mesafe, ekran yanı, yükseklik)
    sc.frame_set(F1); bpy.context.view_layer.update(); kp = cam.matrix_world.translation.copy(); fw = (BAS - kp); fw.z = 0; fw.normalize()
    sag = Vector((fw.y, -fw.x, 0)); g_, y_, z_ = C["yazi"]; P_ = BAS + fw * g_ + sag * y_; P_.z = z_
    gir_ = next((f for f in range(F0, F1 + 1, 2) if (lambda q: q.z > 0 and 0 < q.x < 1 and 0 < q.y < 1)(ekran(P_, f))), F0)
    en = (0, P_, gir_); print("@@FLAS_YAZI_EL", tuple(round(c, 2) for c in P_), "giriş", gir_, [tuple(round(c, 2) for c in ekran(P_, f))[:2] for f in range(F0, F1 + 1, 20)])
P = en[1] if en else BAS + Vector((0.6, -0.8, 0.3))
sc.frame_set(min(F1, en[2] + 30) if en else F0 + 60)
o_ad = yazi("FlasAd", C["ad"], FONT + "Anton-Regular.ttf", (0.93, 0.92, 0.9))
o_lk = yazi("FlasLakap", C["lakap"], FONT + "Oswald[wght].ttf", (0.8, 0.78, 0.74))
cp = cam.matrix_world.translation; d_ = cp - P; yaw = math.atan2(d_.y, d_.x) - math.pi / 2
for o in (o_ad, o_lk): o.location = P; o.rotation_euler = (math.radians(90), 0, yaw + math.pi - math.radians(14))
for _ in range(6): o_ad.data.size *= C.get("genislik", 0.4) / max(ekran_genislik(o_ad), 1e-4)
o_lk.data.size = o_ad.data.size * 0.42; bpy.context.view_layer.update()
R = o_ad.matrix_world.to_3x3().normalized(); o_lk.location = P + R @ Vector((o_ad.data.size * 0.9, -o_ad.data.size * 0.78, 0)) + d_.normalized() * 0.01
# kadrajdan tamamen çıkınca kalkar
def kadrajda(o, f):
    sc.frame_set(f); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get(); e = o.evaluated_get(dg); me = e.to_mesh()
    pts = [w2c(sc, cam, o.matrix_world @ v.co) for i, v in enumerate(me.vertices) if i % 5 == 0]; e.to_mesh_clear()
    return any(-0.02 < q.x < 1.02 and -0.02 < q.y < 1.02 and q.z > 0 for q in pts)
gor = False; cikis = None
for f in range(F0, F1 + 1, 2):
    g = kadrajda(o_ad, f) or kadrajda(o_lk, f)
    if g: gor = True
    elif gor: cikis = f; break
for o in (o_ad, o_lk):
    o.hide_render = False; o.keyframe_insert("hide_render", frame=F0)
    if cikis: o.hide_render = True; o.keyframe_insert("hide_render", frame=cikis)
print("@@FLAS_KADRAJ", CEK, "çıkış", cikis)

# ---------------------------------------------------------------- render ayarı (Mac M4, GPU)
sc.frame_set(F0)
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.device = "GPU"; sc.cycles.volume_step_rate = 2.0; sc.cycles.volume_bounces = 0
sc.render.resolution_x = 1920; sc.render.resolution_y = 1080; sc.render.resolution_percentage = 100
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
sc.render.image_settings.media_type = "VIDEO"; sc.render.image_settings.file_format = "FFMPEG"; f_ = sc.render.ffmpeg
f_.format = "MPEG4"; f_.codec = "H264"; f_.constant_rate_factor = "NONE"; f_.video_bitrate = 40000; f_.maxrate = 60000; f_.buffersize = 16000; f_.audio_codec = "NONE"
sc.render.filepath = f"//VANTA_flas_{CEK}_"
for im in list(bpy.data.images):
    if im.source == "FILE" and not im.packed_file and not os.path.exists(bpy.path.abspath(im.filepath)): bpy.data.images.remove(im)
bpy.context.preferences.filepaths.save_version = 0
bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=OUT, compress=True); print("@@KAYIT", OUT, F0, F1)
