"""OBJ kafa + göz küreleri → .blend (kil kontrolü için). blender -b -P sahne.py -- --obj kafa3.obj --goz gozler.obj --out kafa3.blend"""
import bpy, bmesh, sys, argparse, math
a = argparse.ArgumentParser(); a.add_argument("--obj"); a.add_argument("--goz"); a.add_argument("--out")
args = a.parse_args(sys.argv[sys.argv.index("--") + 1:])
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.wm.obj_import(filepath=args.obj, forward_axis='Y', up_axis='Z')
o = bpy.context.selected_objects[0]; o.name = "Kafa"
for p in o.data.polygons: p.use_smooth = True
ex, ey, ez, r = map(float, open(args.goz).read().split()[2:6])
m = bpy.data.materials.new("Goz_Kil"); b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
b.inputs["Base Color"].default_value = (0.75, 0.73, 0.70, 1); b.inputs["Roughness"].default_value = 0.3
for s in (1, -1):
    bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=64, v_segments=48, radius=r)
    me = bpy.data.meshes.new("Goz"); bm.to_mesh(me); bm.free()
    for p in me.polygons: p.use_smooth = True
    g = bpy.data.objects.new("Goz_" + ("L" if s > 0 else "R"), me); bpy.context.scene.collection.objects.link(g)
    g.location = (s * ex, ey, ez); g.rotation_euler = (math.radians(90), 0, 0); me.materials.append(m)
bpy.ops.wm.save_as_mainfile(filepath=args.out)
print("köşe", len(o.data.vertices))
