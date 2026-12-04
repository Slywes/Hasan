# Sahne betiklerinin sonunda exec edilir: DISA=<dosya.glb> ortam değişkeni varsa çizim yerine oyun için GLB üretir.
# Atılanlar: iskeletli karakterler (Unity'de animasyonlu NPC olarak gelecek), ışıklar, kameralar, pus/hacim kutuları, stüdyo zemini.
import bpy, os, sys
_hedef = os.environ.get("DISA")
if _hedef:
    sil = set()
    for o in bpy.data.objects:
        if o.type in ("LIGHT", "CAMERA", "ARMATURE"): sil.add(o)
        if o.name.startswith(("PusHacmi", "Pus", "DisGece", "DisGokyuzu")): sil.add(o)
        if o.hide_render or o.matrix_world.translation.z < -1000: sil.add(o)   # park edilmiş şablonlar
        mats = [s.material for s in getattr(o, "material_slots", []) if s.material]
        if any(m.name.startswith("Pus") for m in mats): sil.add(o)
    for o in list(sil):   # iskeletin çocukları (gövde, kafa, yamalar) de gitsin
        for c in o.children_recursive: sil.add(c)
    for o in bpy.data.objects:
        if o.type == "EMPTY" and o.name.startswith("insan"): sil.add(o); [sil.add(c) for c in o.children_recursive]
    for o in sil:
        try: bpy.data.objects.remove(o, do_unlink=True)
        except ReferenceError: pass
    os.makedirs(os.path.dirname(_hedef), exist_ok=True)
    if "NPC_KAYIT" in globals():   # Unity animasyonlu NPC'leri buradan kurar (Pier9Blender.Personel)
        import json; _nd = "/home/user/Hasan/bodycam/Assets/Vanta/Veri/pier9_npc/"; os.makedirs(_nd, exist_ok=True)
        with open(_nd + os.path.splitext(os.path.basename(_hedef))[0] + ".json", "w") as _f: json.dump({"kisiler": NPC_KAYIT}, _f, ensure_ascii=False, indent=1)
        print(f"@@NPC {len(NPC_KAYIT)} kişi")
    exec(open("/home/user/Hasan/bodycam/Araclar/vanta_kit/doku_pisir.py").read())
    hepsini_pisir(os.path.join(os.path.dirname(_hedef), "pisirilen", os.path.splitext(os.path.basename(_hedef))[0]))
    # .gltf + ayrı dokular: Unity dokuları kendi TextureImporter'ıyla sıkıştırır (BC7/DXT); GLB'ye gömülüler sıkıştırılmadan (RGBA32) belleğe yüklenir
    _ayri = _hedef.endswith(".gltf")
    _kw = dict(export_texture_dir=os.path.splitext(os.path.basename(_hedef))[0] + "_doku") if _ayri else {}
    bpy.ops.export_scene.gltf(filepath=_hedef, export_format="GLTF_SEPARATE" if _ayri else "GLB", **_kw, export_apply=True, export_lights=False, export_cameras=False,
                              export_yup=True, export_image_format="AUTO", export_texcoords=True, export_normals=True, export_materials="EXPORT")
    n = sum(1 for o in bpy.data.objects if o.type == "MESH")
    print(f"@@DISA {_hedef} nesne={n} boyut={os.path.getsize(_hedef) / 1e6:.1f} MB (+ dokular)")
    sys.exit(0)
