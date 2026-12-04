# Sahne betiklerinin sonunda exec edilir: DISA=<dosya.glb> ortam değişkeni varsa çizim yerine oyun için GLB üretir.
# Atılanlar: iskeletli karakterler (Unity'de animasyonlu NPC olarak gelecek), ışıklar, kameralar, pus/hacim kutuları, stüdyo zemini.
import bpy, os, sys, math
_hedef = os.environ.get("DISA")
if _hedef:
    # ışıklar dışa aktarılmaz → listesi Unity'ye (Pier9Blender.IsiklariKur): tür, konum, yön, güç (W), renk, koni, alan boyu
    import json as _j
    _isik = []
    for o in bpy.data.objects:
        if o.type != "LIGHT" or o.hide_render or o.matrix_world.translation.z < -1000: continue
        L_ = o.data; mw = o.matrix_world; yon = (mw.to_3x3() @ __import__("mathutils").Vector((0, 0, -1))).normalized()
        _isik.append(dict(ad=o.name, tur=L_.type, konum=[round(v, 3) for v in mw.translation], yon=[round(v, 4) for v in yon], guc=round(L_.energy, 2),
                          renk=[round(v, 3) for v in L_.color], koni=round(math.degrees(getattr(L_, "spot_size", 0.0)), 2),
                          boy=[round(getattr(L_, "size", 0.1), 3), round(getattr(L_, "size_y", getattr(L_, "size", 0.1)), 3)], sekil=getattr(L_, "shape", "")))
    _nd2 = "/home/user/Hasan/bodycam/Assets/Vanta/Veri/pier9_isik/"; os.makedirs(_nd2, exist_ok=True)
    with open(_nd2 + os.path.splitext(os.path.basename(_hedef))[0] + ".json", "w") as _f: _j.dump({"isiklar": _isik}, _f, indent=0)
    print(f"@@ISIK {len(_isik)} ışık")
    _kam = []   # sinematik kamera açıları (Unity önizleme / sinematik)
    for o in bpy.data.objects:
        if o.type != "CAMERA": continue
        mw = o.matrix_world; ileri = (mw.to_3x3() @ __import__("mathutils").Vector((0, 0, -1))).normalized(); yukari = (mw.to_3x3() @ __import__("mathutils").Vector((0, 1, 0))).normalized()
        _kam.append(dict(ad=o.name, konum=[round(v, 3) for v in mw.translation], ileri=[round(v, 4) for v in ileri], yukari=[round(v, 4) for v in yukari],
                         fov=round(math.degrees(o.data.angle_y), 2)))
    with open(_nd2 + os.path.splitext(os.path.basename(_hedef))[0] + "_kamera.json", "w") as _f: _j.dump({"kameralar": _kam}, _f, indent=0)
    print(f"@@KAMERA {len(_kam)}")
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
