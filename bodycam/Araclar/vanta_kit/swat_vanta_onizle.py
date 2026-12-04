# VANTA operatör önizleme: SWAT Operator + VANTA dokuları + göğüs/sırt VANTA yazısı (Cinzel), üç açı.
import bpy, math, os, sys
from mathutils import Vector
ARG = sys.argv[sys.argv.index("--") + 1:]; OUT = ARG[0]; DESEN = ARG[1] if len(ARG) > 1 else "gece"; ORNEK = int(ARG[2]) if len(ARG) > 2 else 48
KOK = "/home/user/Hasan/bodycam/"; exec(open(KOK + "Araclar/vanta_kit/insanlar.py").read())
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
KOL_ACIKLIK = 0.42
op = swat((0, 0, 0), 0, f"VANTA_{DESEN}")
govde = max((o for o in op.children_recursive if o.type == "MESH"), key=lambda o: len(o.data.vertices))
dg = bpy.context.evaluated_depsgraph_get(); e = govde.evaluated_get(dg); me = e.to_mesh(); pts = [e.matrix_world @ v.co for v in me.vertices]; e.to_mesh_clear()
zmax = max(p.z for p in pts)
def bant(z0, z1): return [p for p in pts if z0 <= p.z <= z1 and abs(p.x) < 0.16]
gog = bant(zmax * 0.70, zmax * 0.74); on_y = min(p.y for p in gog); arka_y = max(p.y for p in gog)
harf = bpy.data.materials.new("VANTA_Yazi"); harf.use_nodes = True; n = harf.node_tree.nodes; L = harf.node_tree.links
pr = next(x for x in n if x.type == "BSDF_PRINCIPLED"); t = n.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(KOK + "Assets/Vanta/Logo/harf_renk.png")
L.new(t.outputs[0], pr.inputs["Base Color"]); L.new(t.outputs[1], pr.inputs["Alpha"]); pr.inputs["Roughness"].default_value = 0.7
arm = next(x for x in op.children_recursive if x.type == "ARMATURE")
def bagla(o, kemik_son):
    b = next(x.name for x in arm.pose.bones if x.name.endswith(kemik_son))
    bpy.context.view_layer.update(); mw = o.matrix_world.copy(); o.parent = arm; o.parent_type = "BONE"; o.parent_bone = b; bpy.context.view_layer.update(); o.matrix_world = mw
panel_m = bpy.data.materials.new("CirtPanel"); panel_m.use_nodes = True
pp = next(x for x in panel_m.node_tree.nodes if x.type == "BSDF_PRINCIPLED"); pp.inputs["Base Color"].default_value = (0.01, 0.011, 0.014, 1); pp.inputs["Roughness"].default_value = 0.9
def kimlik_paneli(y, z, gen, arka):
    """Cırt cırtlı kimlik paneli (siyah) + üstünde VANTA (Cinzel, gümüş-beyaz), plaka taşıyıcının yüzeyinden 1 cm önde."""
    s_ = 1 if arka else -1; h_ = gen * 0.26
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, y + s_ * 0.012, z)); b = bpy.context.object; b.scale = (gen, 0.006, h_)
    bv = b.modifiers.new("Pah", "BEVEL"); bv.width = 0.004; bv.segments = 2; b.data.materials.append(panel_m); bagla(b, "Spine1")
    bpy.ops.mesh.primitive_plane_add(size=1, location=(0, y + s_ * 0.0156, z)); o = bpy.context.object
    o.scale = (gen * 0.9, gen * 0.9 * 640 / 4096 / 0.875, 1); o.rotation_euler = (math.radians(-90 if arka else 90), 0, math.radians(180) if arka else 0)
    if arka: o.scale.x *= -1   # sırttan bakınca ayna olmasın
    o.data.materials.append(harf); bagla(o, "Spine1")
def bolge_on_y(z, arka):
    b_ = [p for p in pts if abs(p.z - z) < 0.02 and abs(p.x) < 0.1]
    return max(p.y for p in b_) if arka else min(p.y for p in b_)
kimlik_paneli(bolge_on_y(zmax * 0.70, False), zmax * 0.70, 0.2, False)
kimlik_paneli(bolge_on_y(zmax * 0.765, True), zmax * 0.765, 0.32, True)
# kol armaları: üst kolun dış yüzü, omuzdan %30 aşağı
arma_m = bpy.data.materials.new("Arma"); arma_m.use_nodes = True; an = arma_m.node_tree.nodes
ap = next(x for x in an if x.type == "BSDF_PRINCIPLED"); at = an.new("ShaderNodeTexImage"); at.image = bpy.data.images.load(KOK + "Assets/Vanta/Logo/arma_renk.png")
arma_m.node_tree.links.new(at.outputs[0], ap.inputs["Base Color"]); arma_m.node_tree.links.new(at.outputs[1], ap.inputs["Alpha"]); ap.inputs["Roughness"].default_value = 0.6
for yan in ("Left", "Right"):
    ua = next(x for x in arm.pose.bones if x.name.endswith(yan + "Arm")); fa = next(x for x in arm.pose.bones if x.name.endswith(yan + "ForeArm"))
    a_ = arm.matrix_world @ ua.head; b_ = arm.matrix_world @ fa.head; c_ = a_ + (b_ - a_) * 0.3; eks = (b_ - a_).normalized()
    disa = Vector((c_.x, 0, 0)).normalized()
    yak = [(p - c_).dot(disa) for p in pts if abs((p - c_).dot(eks)) < 0.02 and (p - c_).dot(disa) > 0]
    uz = max(yak) if yak else 0.07
    bpy.ops.mesh.primitive_plane_add(size=0.115, location=c_ + disa * (uz + 0.005)); o = bpy.context.object
    o.rotation_euler = disa.to_track_quat("Z", "Y").to_euler(); o.data.materials.append(arma_m)
    sw = o.modifiers.new("Otur", "SHRINKWRAP"); sw.target = govde; sw.wrap_method = "NEAREST_SURFACEPOINT"; sw.offset = 0.004
    bagla(o, yan + "Arm")
SINEMA = len(ARG) > 3 and ARG[3] == "sinema"
bpy.ops.mesh.primitive_plane_add(size=30); zemin = bpy.context.object; zm = bpy.data.materials.new("Z"); zm.use_nodes = True; zn = zm.node_tree.nodes; zl = zm.node_tree.links
zp = next(x for x in zn if x.type == "BSDF_PRINCIPLED")
if SINEMA:   # beton zemin (gerçek doku) + koyu çevre, sert anahtar ışık, soğuk kontur, hafif pus
    D_ = KOK + "Assets/Bodycam/Dokular/concrete_floor_worn_001/concrete_floor_worn_001_"
    tc = zn.new("ShaderNodeTexCoord"); mp = zn.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (0.4, 0.4, 0.4); zl.new(tc.outputs["Object"], mp.inputs[0])
    for ek, sok, renk in (("renk.jpg", "Base Color", True), ("puruz.jpg", "Roughness", False)):
        t_ = zn.new("ShaderNodeTexImage"); t_.image = bpy.data.images.load(D_ + ek); zl.new(mp.outputs[0], t_.inputs[0])
        if not renk: t_.image.colorspace_settings.name = "Non-Color"
        zl.new(t_.outputs[0], zp.inputs[sok])
    tn_ = zn.new("ShaderNodeTexImage"); tn_.image = bpy.data.images.load(D_ + "normal.jpg"); tn_.image.colorspace_settings.name = "Non-Color"; zl.new(mp.outputs[0], tn_.inputs[0])
    nm_ = zn.new("ShaderNodeNormalMap"); zl.new(tn_.outputs[0], nm_.inputs["Color"]); zl.new(nm_.outputs[0], zp.inputs["Normal"])
else:
    zp.inputs["Base Color"].default_value = (0.12, 0.12, 0.13, 1)
zemin.data.materials.append(zm)
w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (0.04, 0.045, 0.05, 1)
w.node_tree.nodes["Background"].inputs[1].default_value = 0.08 if SINEMA else 0.5
def alan(konum, guc, boy, renk=(1, 1, 1)):
    l = bpy.data.lights.new("a", "AREA"); l.energy = guc; l.size = boy; l.color = renk; o = bpy.data.objects.new("a", l); sc.collection.objects.link(o); o.location = konum
    o.rotation_euler = (Vector((0, 0, 1.1)) - Vector(konum)).to_track_quat("-Z", "Y").to_euler()
def spot(konum, guc, aci, renk, boy=0.08, hedef_z=1.1):
    l = bpy.data.lights.new("s", "SPOT"); l.energy = guc; l.spot_size = math.radians(aci); l.spot_blend = 0.35; l.color = renk; l.shadow_soft_size = boy
    o = bpy.data.objects.new("s", l); sc.collection.objects.link(o); o.location = konum; o.rotation_euler = (Vector((0, 0, hedef_z)) - Vector(konum)).to_track_quat("-Z", "Y").to_euler()
if SINEMA:
    spot((-2.6, -2.4, 3.6), 1800, 34, (1.0, 0.86, 0.68))          # anahtar: sıcak, yüksek, sert gölge
    spot((1.8, 2.6, 2.4), 1400, 30, (0.55, 0.72, 1.0), 0.05)      # kontur: soğuk mavi, arkadan
    spot((2.8, -1.2, 0.6), 120, 50, (0.6, 0.75, 1.0), 0.3, 0.9)   # yerden hafif dolgu
    pus = bpy.data.materials.new("Pus"); pus.use_nodes = True; pn = pus.node_tree.nodes
    for x in list(pn):
        if x.type == "BSDF_PRINCIPLED": pn.remove(x)
    v = pn.new("ShaderNodeVolumePrincipled"); v.inputs["Density"].default_value = 0.012; pus.node_tree.links.new(v.outputs[0], pn["Material Output"].inputs["Volume"])
    bpy.ops.mesh.primitive_cube_add(size=12, location=(0, 0, 5.9)); bpy.context.object.data.materials.append(pus); bpy.context.object.visible_shadow = False
else:
    alan((-2.2, -2.6, 2.8), 220, 2.0, (1, 0.96, 0.9)); alan((2.6, -2.0, 1.6), 60, 3.0, (0.85, 0.9, 1)); alan((0.5, 3.0, 2.6), 200, 1.5)
cd = bpy.data.cameras.new("K"); cd.lens = 70; co = bpy.data.objects.new("K", cd); sc.collection.objects.link(co); sc.camera = co
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.render.resolution_x = 1000; sc.render.resolution_y = 1400
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
hedef = Vector((0, 0, 1.0))
for ad, aci in (("on", -25), ("yan", 80), ("arka", 160)):
    a_ = math.radians(aci); co.location = hedef + Vector((math.sin(a_) * 4.4, -math.cos(a_) * 4.4, 0.3)); co.rotation_euler = (hedef - co.location).to_track_quat("-Z", "Y").to_euler()
    sc.render.filepath = os.path.join(OUT, f"vanta_op_{DESEN}_{ad}{'_sinema' if SINEMA else ''}.png"); bpy.ops.render.render(write_still=True)
print("@@BITTI")
