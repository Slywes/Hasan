"""VANTA yazı logosu: hafif 3D (fırçalanmış koyu çelik, pah) + üstünden dökülüp harflerden süzülen kan (metaball) → saydam PNG.
blender -b --factory-startup -P vanta_logo3d.py -- <cikti.png> [ornek=96] [kan=1]"""
import bpy, sys, json, math
from mathutils import Vector
A = sys.argv[sys.argv.index("--") + 1:]; OUT = A[0]; ORNEK = int(A[1]) if len(A) > 1 else 96; KAN = (A[2] != "0") if len(A) > 2 else True
KOK = "/home/user/Hasan/bodycam/"
bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene
KJ = json.load(open(KOK + "Assets/Vanta/Logo/vanta_harf_kontur.json")); PL = json.load(open(KOK + "Assets/Vanta/Logo/vanta_kan_plan.json"))
EXT, PAH = 0.014, 0.0035; ON = -(EXT + PAH)      # harf ön yüzü (dünya y)

def malz(ad):
    m = bpy.data.materials.new(ad); return m, m.node_tree.nodes["Principled BSDF"], m.node_tree
# harf: koyu, ılık gümüş fırçalanmış çelik
mh, ph, nt = malz("Harf"); ph.inputs["Base Color"].default_value = (0.62, 0.6, 0.57, 1); ph.inputs["Metallic"].default_value = 1.0
tc = nt.nodes.new("ShaderNodeTexCoord"); mp = nt.nodes.new("ShaderNodeMapping"); mp.inputs["Scale"].default_value = (900, 14, 14)
nz = nt.nodes.new("ShaderNodeTexNoise"); nz.inputs["Detail"].default_value = 4; mr = nt.nodes.new("ShaderNodeMapRange"); mr.inputs["To Min"].default_value = 0.24; mr.inputs["To Max"].default_value = 0.4
L = nt.links; L.new(tc.outputs["Object"], mp.inputs["Vector"]); L.new(mp.outputs[0], nz.inputs["Vector"]); L.new(nz.outputs["Fac"], mr.inputs["Value"]); L.new(mr.outputs["Result"], ph.inputs["Roughness"])

cu = bpy.data.curves.new("VANTA", "CURVE"); cu.dimensions = "2D"; cu.fill_mode = "BOTH"; cu.extrude = EXT; cu.bevel_depth = PAH; cu.bevel_resolution = 3
for pl in KJ["beyaz"]:
    sp = cu.splines.new("POLY"); sp.points.add(len(pl) - 1)
    for i, (x, y) in enumerate(pl): sp.points[i].co = (x, y, 0, 1)
    sp.use_cyclic_u = True
harf = bpy.data.objects.new("VANTA", cu); sc.collection.objects.link(harf); cu.materials.append(mh); harf.rotation_euler = (math.radians(90), 0, 0)

if KAN:
    # kan: koyu, ıslak, parlak (ince cila katmanı), hafif yarı saydam kenar
    mk, pk, nk = malz("Kan"); pk.inputs["Base Color"].default_value = (0.045, 0.0012, 0.002, 1); pk.inputs["Roughness"].default_value = 0.12
    pk.inputs["Coat Weight"].default_value = 1.0; pk.inputs["Coat Roughness"].default_value = 0.03
    pk.inputs["Subsurface Weight"].default_value = 0.25; pk.inputs["Subsurface Radius"].default_value = (0.6, 0.05, 0.03); pk.inputs["Subsurface Scale"].default_value = 0.004
    mb = bpy.data.metaballs.new("KanMB"); MK = 10.0; mb.resolution = 0.012; mb.render_resolution = 0.006; mb.threshold = 0.6   # metaball küçük ölçekte çözülmüyor → 10x kur, nesneyi 0.1 ölçekle
    kan = bpy.data.objects.new("Kan", mb); sc.collection.objects.link(kan); mb.materials.append(mk); kan.scale = (1 / MK,) * 3
    def top(x, z, r, y=None, sx=1.0, sz=1.0, sy=0.55):
        r *= 1.7; yy = ON + r * 0.2 if y is None else y   # görünen yarıçap ≈ 0.58 × etki yarıçapı
        e = mb.elements.new(); e.type = "ELLIPSOID"; e.co = (x * MK, yy * MK, z * MK); e.radius = r * MK
        e.size_x, e.size_y, e.size_z = sx, sy, sz; e.stiffness = 2.0
    # üst kenar birikintisi: harflerin üst yüzeyinde yassı, düzensiz kan
    import random; random.seed(3)
    for (x, z) in PL["ust"]:
        r = random.uniform(0.0022, 0.0032); top(x, z + 0.0006, r, y=ON * 0.6, sx=1.6, sz=0.45, sy=1.5)
    # damlalar: ön yüzde aşağı süzülür, uçta birikip şişer; bazıları alt kenardan sarkar
    for d in PL["damla"]:
        (x0, z0), (x1, z1), r = d["bas"], d["son"], d["r"]; n = max(6, int((z0 - z1) / (r * 0.7)))
        for i in range(n + 1):
            u = i / n; z = z0 + (z1 - z0) * u; rr = r * (0.85 - 0.12 * math.sin(math.pi * u)) * (0.96 + 0.08 * random.random())
            top(x0 + 0.0004 * math.sin(u * 5 + x0 * 40), z, rr, sy=0.45)
        top(x0, z1 - r * 0.5, r * 1.35, sz=1.3, sy=0.6)                       # uçtaki damla
        if d["sarkma"] > 0:                                              # alt kenardan sarkan iplik + kopmak üzere damla
            m_ = 6
            for i in range(1, m_ + 1): top(x0, z1 - r - d["sarkma"] * i / m_, r * (0.75 - 0.3 * i / m_), y=ON - r * 0.3)
            top(x0, z1 - r - d["sarkma"] - r * 1.4, r * 1.7, y=ON - r * 0.3, sz=1.3, sy=1.0)

# ışık: yumuşak üst-sol ana, sağdan ılık dolgu, arkadan kırmızı kontur, önden düşük yansıma kartı
w = bpy.data.worlds.new("D"); sc.world = w; w.node_tree.nodes["Background"].inputs[0].default_value = (0.004, 0.004, 0.005, 1)
def alan(ad, konum, hedef, guc, renk, boy):
    l = bpy.data.lights.new(ad, "AREA"); l.energy = guc; l.color = renk; l.size = boy
    o = bpy.data.objects.new(ad, l); sc.collection.objects.link(o); o.location = konum; o.rotation_euler = (Vector(hedef) - Vector(konum)).to_track_quat("-Z", "Y").to_euler()
alan("Ana", (-0.6, -1.0, 0.9), (0, 0, 0), 60, (1.0, 0.93, 0.85), 0.9)
alan("Dolgu", (0.9, -1.1, 0.1), (0, 0, 0), 14, (1.0, 0.8, 0.6), 1.2)
alan("Kontur", (0.0, 0.6, 0.35), (0, 0, 0), 40, (1.0, 0.12, 0.08), 1.0)
alan("Kart", (0.0, -1.2, -0.5), (0, 0, 0), 9, (0.9, 0.92, 1.0), 2.0)
cd = bpy.data.cameras.new("K"); cam = bpy.data.objects.new("K", cd); sc.collection.objects.link(cam); sc.camera = cam
cd.lens = 120; cam.location = (0.05, -3.4, 0.16); cam.rotation_euler = (Vector((0, 0, -0.005)) - cam.location).to_track_quat("-Z", "Y").to_euler()
sc.render.engine = "CYCLES"; sc.cycles.samples = ORNEK; sc.cycles.use_denoising = True; sc.cycles.device = "CPU"
sc.render.film_transparent = True; sc.render.resolution_x = 2400; sc.render.resolution_y = 640
sc.view_settings.view_transform = "AgX"; sc.view_settings.look = "AgX - Medium High Contrast"
sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"; sc.render.filepath = OUT
bpy.ops.render.render(write_still=True); print("@@BITTI", OUT)
