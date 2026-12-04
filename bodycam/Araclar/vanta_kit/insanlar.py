# VANTA Blender önizleme: Rocketbox siviller + SWAT Operator nöbetçiler, elle doğal duruş (kollar aşağı, hafif adım).
# Not: oyunda animasyon Unity Humanoid ile; burada yalnız sahne önizlemesi için statik poz.
import bpy, math, os
from mathutils import Vector, Matrix
_R = "/home/user/Hasan/bodycam/Assets/Fab/Rocketbox/"
_S = "/home/user/Hasan/bodycam/Assets/Fab/SWATOperator/Karakter/"

def _kemik_dondur(arm, ad, hedef_yon, oran=1.0):
    pb = arm.pose.bones.get(ad)
    if not pb: return
    bpy.context.view_layer.update()
    bas = pb.head.copy()
    cocuk = pb.children[0] if pb.children else None   # Biped kemiklerinin kuyruğu uzuv boyunca değil → çocuğun başını kullan
    uc = cocuk.head if cocuk and (cocuk.head - bas).length > 0.02 else pb.tail
    yon = (uc - bas).normalized()
    hedef = Vector(hedef_yon).normalized()
    # hedef yön dünya uzayında verildi → armatür uzayına çevir
    inv = arm.matrix_world.to_3x3().normalized().inverted(); hedef = (inv @ hedef).normalized()
    q = yon.rotation_difference(hedef)
    if oran < 1: q = Matrix.Identity(3).to_quaternion().slerp(q, oran)
    pb.matrix = Matrix.Translation(bas) @ q.to_matrix().to_4x4() @ Matrix.Translation(-bas) @ pb.matrix
    bpy.context.view_layer.update()

KOL_ACIKLIK = 0.12   # kolların gövdeden açılma oranı (önizlemede artırılabilir)
def _poz(arm, kemikler, yuru, yon_rad):
    ileri = Vector((-math.sin(yon_rad), math.cos(yon_rad), 0))   # karakterin baktığı yön (Blender -Y ön kabul)
    ileri = -ileri
    sag = Vector((math.cos(yon_rad), math.sin(yon_rad), 0))
    uL, fL, uR, fR, thL, caL, thR, caR = kemikler
    s = 0.35 if yuru else 0.0
    # karakter -y'ye bakar: sol kol +x tarafında → dışa açılma +sag (önceden ters işaret kolları gövdeye gömüyordu)
    _kemik_dondur(arm, uL, Vector((0, 0, -1)) + sag * KOL_ACIKLIK + ileri * (s * 0.6))
    _kemik_dondur(arm, uR, Vector((0, 0, -1)) - sag * KOL_ACIKLIK - ileri * (s * 0.6))
    _kemik_dondur(arm, fL, Vector((0, 0, -1)) + ileri * (0.35 + s * 0.5) + sag * 0.05)
    _kemik_dondur(arm, fR, Vector((0, 0, -1)) + ileri * (0.35 - s * 0.2) - sag * 0.05)
    if yuru:
        _kemik_dondur(arm, thL, Vector((0, 0, -1)) + ileri * 0.38)
        _kemik_dondur(arm, thR, Vector((0, 0, -1)) - ileri * 0.3)
        _kemik_dondur(arm, caR, Vector((0, 0, -1)) - ileri * 0.55)

def _yerlestir(yeni, konum, rotz):
    bos = bpy.data.objects.new("insan", None); bpy.context.scene.collection.objects.link(bos)
    for o in yeni:
        if o.parent is None: o.parent = bos
    bos.location = konum; bos.rotation_euler = (0, 0, math.radians(rotz)); bpy.context.view_layer.update()
    return bos

NPC_KAYIT = []   # Unity'ye giden NPC listesi (disa_aktar.py → Assets/Vanta/Veri/pier9_npc/<sahne>.json)
def npc_kaydet(tur, ad, konum, rotz, kip):
    """tur: rb (Rocketbox) | swat; kip: dur | otur | yuru | konus. rotz Blender'da −Y'ye bakan karaktere göre (derece)."""
    NPC_KAYIT.append(dict(tur=tur, ad=ad, konum=[round(v, 3) for v in konum], rotz=round(rotz, 2), kip=kip))

def insan(ad, konum, rotz=0, kip="dur", kayit=True):
    """Rocketbox karakteri (Business_Male_02, Female_Adult_01 …): dokular klasörden, duruş elle."""
    if kayit: npc_kaydet("rb", ad, konum, rotz, kip)
    once = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=f"{_R}{ad}/{ad}_facial.fbx", use_anim=False)
    yeni = [o for o in bpy.data.objects if o not in once]; arm = next(o for o in yeni if o.type == "ARMATURE")
    tx = f"{_R}{ad}/Textures/"
    for o in yeni:
        if o.type != "MESH": continue
        for s in o.material_slots:
            m = s.material
            if not m or not m.use_nodes: continue
            p = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
            n_ = m.name.lower(); an = "head" if "head" in n_ else ("opacity" if ("opac" in n_ or "eyelash" in n_) else "body")
            dos = [f for f in os.listdir(tx) if f.endswith(f"{an}_color.png")]
            if p and dos:
                t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(tx + dos[0], check_existing=True)
                m.node_tree.links.new(t.outputs[0], p.inputs["Base Color"])
                if an == "opacity": m.node_tree.links.new(t.outputs[1], p.inputs["Alpha"])
            if p: p.inputs["Roughness"].default_value = 0.6
    bos = _yerlestir(yeni, konum, rotz)
    _poz(arm, ("Bip01 L UpperArm", "Bip01 L Forearm", "Bip01 R UpperArm", "Bip01 R Forearm", "Bip01 L Thigh", "Bip01 L Calf", "Bip01 R Thigh", "Bip01 R Calf"), kip == "yuru", math.radians(rotz))
    return bos

def swat(konum, rotz=0, desen="Siyah", kayit=True, kip="dur"):
    """SWAT Operator nöbetçi (Mixamo iskeleti), siyah desen dokuları, kollar aşağı."""
    if kayit: npc_kaydet("swat", desen, konum, rotz, kip)
    once = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=_S + "SWAT_Operator.fbx", use_anim=False)
    yeni = [o for o in bpy.data.objects if o not in once]; arm = next((o for o in yeni if o.type == "ARMATURE"), None)
    d = _S + f"Dokular/{desen}/"
    print("SWAT malzemeler:", [(o.name, [sl.material.name if sl.material else None for sl in o.material_slots]) for o in yeni if o.type == "MESH"])
    for o in yeni:
        if o.type != "MESH": continue
        if not o.material_slots: o.data.materials.append(None)
        for s in o.material_slots:
            ipucu = ((s.material.name if s.material else "") + " " + o.name).lower()
            parca = "HeadGear" if ("head" in ipucu or "gear" in ipucu or "helmet" in ipucu) else "Body"
            m = bpy.data.materials.new(f"SWAT_{parca}"); s.material = m
            m.use_nodes = True; p = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
            for ek, sok in (("BaseColor", "Base Color"),):
                yol = d + f"{parca}_{ek}.png"
                if p and os.path.exists(yol):
                    t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(yol, check_existing=True); m.node_tree.links.new(t.outputs[0], p.inputs[sok])
            yol = d + f"{parca}_Normal.png"
            if p and os.path.exists(yol):
                t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(yol, check_existing=True); t.image.colorspace_settings.name = "Non-Color"
                nm = m.node_tree.nodes.new("ShaderNodeNormalMap"); m.node_tree.links.new(t.outputs[0], nm.inputs["Color"]); m.node_tree.links.new(nm.outputs[0], p.inputs["Normal"])
            if p: p.inputs["Roughness"].default_value = 0.7
    bos = _yerlestir(yeni, konum, rotz)
    # ölçek: 1,80 m
    bpy.context.view_layer.update()
    zs = [(o.matrix_world @ Vector(c)).z for o in yeni if o.type == "MESH" for c in o.bound_box]
    h = max(zs) - min(zs)
    if h > 0.1: bos.scale = (1.8 / h,) * 3; bpy.context.view_layer.update()
    if arm:
        b = [x.name for x in arm.pose.bones]
        def bul(k): return next((x for x in b if x.endswith(k)), None)
        _poz(arm, (bul("LeftArm"), bul("LeftForeArm"), bul("RightArm"), bul("RightForeArm"), bul("LeftUpLeg"), bul("LeftLeg"), bul("RightUpLeg"), bul("RightLeg")), False, math.radians(rotz))
    return bos
