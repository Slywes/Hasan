"""Sıfırdan 2 · Düzlemleri yumuşat (videodaki 2:00–2:06: Mesh Filter / Smooth ile 'Oscar' bloğu yumuşak kafaya döner).
OBJ → Blender, voxel remesh (0,8 mm, Dynamesh karşılığı), Laplace yumuşatma (hacim korumalı), kafa.blend.
blender -b -P 02_yumusat.py -- --obj loomis_1b.obj --out kafa.blend --guc 6"""
import bpy, sys, argparse
a = argparse.ArgumentParser(); a.add_argument("--obj"); a.add_argument("--out"); a.add_argument("--guc", type=int, default=6)
args = a.parse_args(sys.argv[sys.argv.index("--") + 1:])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.obj_import(filepath=args.obj, forward_axis='Y', up_axis='Z')
o = bpy.context.selected_objects[0]; o.name = "Kafa"
bpy.context.view_layer.objects.active = o
def apply(m):
    with bpy.context.temp_override(object=o, active_object=o, selected_objects=[o], selected_editable_objects=[o]):
        bpy.ops.object.modifier_apply(modifier=m.name)
# kaba remesh (2,5 mm) → güçlü yumuşatma (≈ 6–8 mm yarıçap) → ince remesh (0,8 mm)
r = o.modifiers.new("Remesh", "REMESH"); r.mode = "VOXEL"; r.voxel_size = 0.0025; r.adaptivity = 0.0; apply(r)
s = o.modifiers.new("Yumusat", "LAPLACIANSMOOTH"); s.iterations = args.guc; s.lambda_factor = 1.0; s.lambda_border = 0.0
s.use_volume_preserve = True; s.use_normalized = True; apply(s)
c = o.modifiers.new("Duzelt", "SMOOTH"); c.factor = 0.6; c.iterations = 6; apply(c)
r = o.modifiers.new("Remesh2", "REMESH"); r.mode = "VOXEL"; r.voxel_size = 0.0008; r.adaptivity = 0.0; apply(r)
c = o.modifiers.new("Duzelt2", "SMOOTH"); c.factor = 0.5; c.iterations = 3; apply(c)
for p in o.data.polygons: p.use_smooth = True
print("köşe", len(o.data.vertices))
bpy.ops.wm.save_as_mainfile(filepath=args.out)
