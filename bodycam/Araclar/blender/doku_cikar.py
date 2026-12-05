# Karakter FBX'inin gömülü dokularını adlı dosyalara çıkarır ve malzeme → doku eşlemesini JSON yazar (Unity HDRP malzemeleri için).
import bpy, sys, os, json, re
f, klasor = sys.argv[sys.argv.index('--')+1:][:2]
os.makedirs(klasor, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
(bpy.ops.import_scene.fbx if f.lower().endswith(".fbx") else bpy.ops.import_scene.gltf)(filepath=f)
esle = {}; kayitli = {}
def kaydet(img, ad):
    if img.name in kayitli: return kayitli[img.name]
    ext = '.jpg' if (img.file_format or '').upper() in ('JPEG', 'JPG') else '.png'
    yol = os.path.join(klasor, re.sub(r'[^A-Za-z0-9_]+', '_', ad) + ext)
    img.filepath_raw = yol; img.file_format = 'JPEG' if ext == '.jpg' else 'PNG'
    try: img.save()
    except Exception:
        try: img.save_render(yol)
        except Exception: return None
    kayitli[img.name] = os.path.basename(yol); return kayitli[img.name]
for m in bpy.data.materials:
    if not m.node_tree: continue
    bsdf = next((n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'), None)
    if not bsdf: continue
    g = {}
    def bul(sok):
        for l in m.node_tree.links:
            if l.to_socket == sok:
                n = l.from_node
                if n.type == 'TEX_IMAGE' and n.image: return n.image
                if n.type == 'NORMAL_MAP':
                    s2 = n.inputs.get('Color')
                    for l2 in m.node_tree.links:
                        if l2.to_socket == s2 and l2.from_node.type == 'TEX_IMAGE': return l2.from_node.image
                for s in n.inputs:
                    for l2 in m.node_tree.links:
                        if l2.to_socket == s and l2.from_node.type == 'TEX_IMAGE': return l2.from_node.image
        return None
    r = bul(bsdf.inputs['Base Color']); nrm = bul(bsdf.inputs['Normal'])
    if r and kaydet(r, m.name + '_renk'): g['renk'] = kayitli[r.name]
    if nrm and kaydet(nrm, m.name + '_normal'): g['normal'] = kayitli[nrm.name]
    c = bsdf.inputs['Base Color'].default_value; g['ton'] = [c[0], c[1], c[2]]
    esle[m.name] = g
json.dump({'liste': [dict(ad=k, renk=v.get('renk', ''), normal=v.get('normal', '')) for k, v in esle.items()]}, open(os.path.join(klasor, 'malzemeler.json'), 'w'), indent=1)
print("TAMAM", len(esle), len(kayitli))
