"""Selin (taranmış kafa + Rocketbox gövde) boyun düzeltmesi: boğazlık tüpü kaldırılır, boyun yakanın içine girer, çene korunur,
yakaya taşan ten/saç parçaları silinir. Oturan pozda ölçülür. acilis_flas.py ve brifing_paket.py kullanır."""
import bpy, bmesh, math
from mathutils import Vector
def duzelt(sc, ARM, yuz, sac, on, kare):
    # Selin: boğazlık tüpü kaldırılır (boyunluk gibi duruyordu). Gövdenin kendi çizgili balıkçı yakası kalır.
    # Teşhis (nesne renkleriyle): yüz/ten modeli yakanın kenarından dışarı taşıyor, saçın alt uçları yakaya sarkıyordu.
    # Ölçüm oturan pozda (değerlendirilmiş köşeler) yapılır; düzeltme köşe sırasıyla ana modele uygulanır.
    for o in [o for o in bpy.data.objects if o.parent is ARM and o.type == "MESH" and "Bogazlik" in o.name]: bpy.data.objects.remove(o)
    yuz_ = bpy.data.objects[yuz]; sac_ = bpy.data.objects[sac]
    gov_ = next(o for o in bpy.data.objects if o.parent is ARM and o.type == "MESH" and not o.name.startswith("KAFA_"))
    sc.frame_set(kare); bpy.context.view_layer.update(); dg = bpy.context.evaluated_depsgraph_get()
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
    fy = Vector((math.cos(math.radians(on)), math.sin(math.radians(on)), 0))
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
    yo = bpy.data.objects[yuz]; M = yo.matrix_world; Mi = M.inverted(); bm = bmesh.new(); bm.from_mesh(yo.data)
    zs_ = sorted((M @ v.co).z for v in bm.verts); zmin0 = zs_[0]
    sinir = [e for e in bm.edges if e.is_boundary and all((M @ v.co).z < zmin0 + 0.035 for v in e.verts)]
    if sinir:
        vs = list({v for e in sinir for v in e.verts}); mx0 = sum((M @ v.co).x for v in vs) / len(vs); my0 = sum((M @ v.co).y for v in vs) / len(vs)
        for _ in range(3):
            r_ = bmesh.ops.extrude_edge_only(bm, edges=sinir)
            for v in [g for g in r_["geom"] if isinstance(g, bmesh.types.BMVert)]:
                w = M @ v.co; w.z -= 0.015; w.x = mx0 + (w.x - mx0) * 0.93; w.y = my0 + (w.y - my0) * 0.93; v.co = Mi @ w
            sinir = [g for g in r_["geom"] if isinstance(g, bmesh.types.BMEdge) and g.is_boundary]
        bm.to_mesh(yo.data); yo.data.update(); print("@@BOYUN_UZAT", yuz, len(vs))
    bm.free()
    print("@@CENE_Z", round(cene_z, 3))
    print("@@BOYUN", "yaka_z", round(z_yaka, 3), "yüz_alt", round(zmin, 3), "r_ic", round(r_ic, 3), "yüz çekilen", n_, "saç silinen", len(sil), "/", len(Ps))
    for o in [yuz_, sac_]:
        for m in o.data.materials:
            pp = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
            if pp:
                pp.inputs["Roughness"].default_value = max(pp.inputs["Roughness"].default_value, 0.62); pp.inputs["Specular IOR Level"].default_value = 0.32
                pp.inputs["Subsurface Weight"].default_value = 0.12; pp.inputs["Subsurface Radius"].default_value = (0.6, 0.3, 0.2)
