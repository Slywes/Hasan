"""Aşama 1 · Kerem'in anatomik tabanı (MPFB 2 / MakeHuman, CC0).
Makro ayarlar (cinsiyet, yaş, kas, kilo, boy, köken) + yüz ve gövde hedefleri (shape key) → kerem.blend
blender -b -P 01_govde.py -- --out kerem.blend"""
import bpy, sys, os, argparse
a = argparse.ArgumentParser(); a.add_argument("--out", default="kerem.blend")
args = a.parse_args(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
from bl_ext.user_default.mpfb.services.humanservice import HumanService
from bl_ext.user_default.mpfb.services.targetservice import TargetService
from bl_ext.user_default.mpfb.services.locationservice import LocationService

bpy.ops.wm.read_factory_settings(use_empty=True)
# makro: MakeHuman ölçeği 0..1. yaş 0.5 = 25, 1.0 = 90 → 34 yaş ≈ 0.57. boy 0.5 ≈ 1.75 m (erkek)
macro = {"gender": 1.0, "age": 0.57, "muscle": 0.78, "weight": 0.62, "proportions": 0.85, "height": 0.72,
         "cupsize": 0.5, "firmness": 0.5,
         "race": {"caucasian": 0.82, "asian": 0.08, "african": 0.10}}       # Akdeniz / Anadolu
body = HumanService.create_human(macro_detail_dict=macro, scale=0.1)
body.name = "Kerem_Govde"
T = os.path.join(os.path.dirname(LocationService.get_mpfb_data("targets")) if hasattr(LocationService, "get_mpfb_data") else "", "targets")
import bl_ext.user_default.mpfb as _m
T = os.path.join(os.path.dirname(_m.__file__), "data", "targets")

# hedef: (dosya, ağırlık). Kerem: eski dalgıç, iri, sessiz; köşeli çene, belirgin elmacık, hafif kemerli burun, kalın boyun
targets = {
    "head/head-square": 0.45, "head/head-fat-decr": 0.25, "head/head-age-incr": 0.15,
    "chin/chin-width-incr": 0.35, "chin/chin-prominent-incr": 0.30, "chin/chin-bones-incr": 0.45, "chin/chin-height-incr": 0.15,
    "chin/chin-cleft-incr": 0.15,
    "cheek/l-cheek-bones-incr": 0.40, "cheek/r-cheek-bones-incr": 0.40, "cheek/l-cheek-volume-decr": 0.35, "cheek/r-cheek-volume-decr": 0.35,
    "cheek/l-cheek-inner-decr": 0.25, "cheek/r-cheek-inner-decr": 0.25,
    "nose/nose-hump-incr": 0.35, "nose/nose-scale-vert-incr": 0.15, "nose/nose-point-width-incr": 0.20, "nose/nose-greek-decr": 0.20,
    "nose/nose-flaring-incr": 0.15, "nose/nose-septumangle-decr": 0.15,
    "eyebrows/eyebrows-trans-down": 0.35, "eyebrows/eyebrows-angle-down": 0.20, "eyebrows/eyebrows-trans-forward": 0.35,
    "forehead/forehead-trans-backward": 0.15, "forehead/forehead-temple-decr": 0.25,
    "neck/neck-scale-horiz-incr": 0.45, "neck/neck-scale-depth-incr": 0.30, "neck/measure-neck-circ-incr": 0.40,
    "torso/torso-vshape-incr": 0.40, "torso/torso-muscle-pectoral-incr": 0.35, "torso/torso-muscle-dorsi-incr": 0.40,
    "torso/measure-shoulder-dist-incr": 0.35,
}
eyes = {"eyes/l-eye-bag-incr": 0.15, "eyes/r-eye-bag-incr": 0.15, "eyes/l-eye-height1-incr": 0.35, "eyes/r-eye-height1-incr": 0.35,
        "eyes/l-eye-height2-incr": 0.30, "eyes/r-eye-height2-incr": 0.30, "eyes/l-eye-eyefold-up": 0.15, "eyes/r-eye-eyefold-up": 0.15, "mouth/mouth-scale-horiz-incr": 0.10,
        "mouth/mouth-lowerlip-volume-incr": 0.15, "mouth/mouth-upperlip-volume-decr": 0.10}
targets.update(eyes)
loaded, missing = [], []
for rel, w in targets.items():
    p = os.path.join(T, rel + ".target.gz")
    if os.path.exists(p): TargetService.load_target(body, p, weight=w); loaded.append(rel)
    else: missing.append(rel)
print("hedef yüklendi", len(loaded), "eksik", missing)
# boyu 1,84 m'ye ölçekle (yardımcı geometri hariç, yalnız "body" grubu)
import numpy as np
gi = body.vertex_groups["body"].index
idx = np.array([v.index for v in body.data.vertices if any(g.group == gi for g in v.groups)])
bpy.context.view_layer.update()
_e = body.evaluated_get(bpy.context.evaluated_depsgraph_get()); _m = _e.to_mesh()   # MASK modifier'ı köşe sırasını bozar → anahtar karışımından oku
kb = body.data.shape_keys.key_blocks; base = np.empty(len(body.data.vertices) * 3); kb[0].data.foreach_get("co", base); base = base.reshape(-1, 3)
mix = base.copy()
for b_ in kb[1:]:
    t = np.empty_like(base.ravel()); b_.data.foreach_get("co", t); mix += (t.reshape(-1, 3) - base) * b_.value
_e.to_mesh_clear()
zs = mix[idx, 2]
k = 1.84 / (max(zs) - min(zs)); body.scale = (k, k, k)
with bpy.context.temp_override(object=body, active_object=body, selected_objects=[body], selected_editable_objects=[body]):
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
print("ölçek", round(k, 4))
bpy.context.view_layer.update()
dg = bpy.context.evaluated_depsgraph_get(); ev = body.evaluated_get(dg)
import numpy as np
me = ev.to_mesh(); co = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", co); co = co.reshape(-1, 3)
mask_vg = body.vertex_groups.get("body")
print("boyut", [round(x, 3) for x in body.dimensions], "köşe", len(me.vertices))
ev.to_mesh_clear()
bpy.ops.wm.save_as_mainfile(filepath=os.path.abspath(args.out))
print("KAYDEDILDI", args.out)
