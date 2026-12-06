import bpy, math, sys
from mathutils import Vector
from bpy_extras.object_utils import world_to_camera_view as w2c
S = sys.argv[sys.argv.index("--") + 1]
sc = bpy.context.scene; sc.cycles.device = 'CPU'; sc.cycles.samples = 32; r = sc.render; r.resolution_percentage = 60
r.image_settings.media_type = 'IMAGE'; r.image_settings.file_format = 'PNG'
F = '/home/user/Hasan/bodycam/Assets/Vanta/Font/'
ust = bpy.data.objects['JenerikUst']; alt = bpy.data.objects['JenerikAlt']
ust.data.font = bpy.data.fonts.load(F + 'Anton-Regular.ttf'); alt.data.font = bpy.data.fonts.load(F + 'Oswald[wght].ttf')
for o in (ust, alt): o.data.align_x = 'CENTER'; o.data.align_y = 'CENTER'
ust.data.body = 'TERION INTERACTIVE'; alt.data.body = 'Directed by'
sc.frame_set(200); cam = sc.camera; MU = 0.788
def isin(u, v):
    """ekran (u,v: 0..1, v yukarı) → dünya yönü"""
    cd = cam.data; fr = cd.view_frame(scene=sc); m = cam.matrix_world
    p = [m @ c for c in fr]   # sağ üst, sağ alt, sol alt, sol üst
    tl, bl, br = p[3], p[2], p[1]; nokta = bl + (br - bl) * u + (tl - bl) * v
    o = m.translation; return o, (nokta - o).normalized()
def ekran_genislik(o):
    bpy.context.view_layer.update(); me = o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh()
    xs = [w2c(sc, cam, o.matrix_world @ v.co).x for v in me.vertices]; o.evaluated_get(bpy.context.evaluated_depsgraph_get()).to_mesh_clear()
    return max(xs) - min(xs)
def boyutla(o, hedef):
    for _ in range(6):
        g = ekran_genislik(o); o.data.size *= hedef / max(g, 1e-4)
# A: masada boş ön bölge (ekranda sol-orta alt), masaya yatık, ekranın %58'i
o_, d_ = isin(0.36, 0.30); t = (MU + 0.002 - o_.z) / d_.z; pA = o_ + d_ * t
ust.location = pA; ust.rotation_euler = (0, 0, 0); ust.data.size = 0.15; boyutla(ust, 0.58)
o2, d2 = isin(0.36, 0.40); t2 = (MU + 0.002 - o2.z) / d2.z; alt.location = o2 + d2 * t2; alt.rotation_euler = (0, 0, 0); alt.data.size = 0.06; boyutla(alt, 0.20)
alt.location.x = ust.location.x - 0.0 ; r.filepath = S + '/jen3d_A.png'; bpy.ops.render.render(write_still=True)
# B: havada dikey, kameraya 35° açılı; ekranda üst-orta, %62 genişlik
o3, d3 = isin(0.5, 0.72); pB = o3 + d3 * 1.7; yon = (o3 - pB); yaw = math.atan2(yon.y, yon.x) - math.pi / 2
rot = (math.radians(90), 0, yaw + math.pi - math.radians(35))
ust.location = pB; ust.rotation_euler = rot; ust.data.size = 0.2; boyutla(ust, 0.62)
o4, d4 = isin(0.5, 0.88); alt.location = o4 + d4 * 1.7; alt.rotation_euler = rot; alt.data.size = 0.07; boyutla(alt, 0.22)
r.filepath = S + '/jen3d_B.png'; bpy.ops.render.render(write_still=True); print('@@tamam')
