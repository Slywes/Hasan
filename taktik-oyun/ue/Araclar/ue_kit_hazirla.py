"""
Quaternius kitini (CC0, ücretsiz Standard sürüm) Unreal için hazırlar.
  python3 ue_kit_hazirla.py <kit.zip> <hedef_ad>
Çıktı: ue/Golge/KaynakVarlik/<hedef_ad>/FBX/*.fbx   (kitin "FBX (Unreal Engine)" dışa aktarımı)
       ue/Golge/KaynakVarlik/<hedef_ad>/Dokular/*  renk (jpg), normal (DirectX / Unreal, jpg), ORM (R=AO, G=pürüzlülük, B=metal, jpg)
       ue/Golge/KaynakVarlik/<hedef_ad>/kit.json   malzeme → doku, parça sınırları (glTF eksenleri)
"""
import io, json, os, sys, zipfile
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__))
MAXRES = 2048


def main(zpath, target):
    out = os.path.join(HERE, "..", "Golge", "KaynakVarlik", target)
    z = zipfile.ZipFile(zpath); names = z.namelist()
    os.makedirs(os.path.join(out, "FBX"), exist_ok=True); os.makedirs(os.path.join(out, "Dokular"), exist_ok=True)
    fbx = [n for n in names if n.lower().endswith(".fbx") and "Unreal" in n]
    for n in fbx: open(os.path.join(out, "FBX", os.path.basename(n)), "wb").write(z.read(n))
    png = {}
    for n in names:
        if n.lower().endswith(".png"): png.setdefault(os.path.basename(n), n)
    ue_norm = {os.path.basename(n): n for n in names if "Unreal-Normals" in n and n.lower().endswith(".png")}
    mats, pieces = {}, {}
    for n in names:
        if not n.endswith(".gltf"): continue
        g = json.loads(z.read(n)); nm = os.path.basename(n)[:-5]
        imgs = [os.path.basename(i.get("uri", "")) for i in g.get("images", [])]
        tsrc = [t.get("source") for t in g.get("textures", [])]
        T = lambda x: imgs[tsrc[x["index"]]] if x and tsrc[x["index"]] is not None else None
        for m in g.get("materials", []):
            pb = m.get("pbrMetallicRoughness", {})
            mats.setdefault(m["name"], {"renk": T(pb.get("baseColorTexture")), "normal": T(m.get("normalTexture")), "orm": T(pb.get("metallicRoughnessTexture")),
                                        "carpan": pb.get("baseColorFactor"), "alfa": m.get("alphaMode", "OPAQUE"), "isik_doku": T(m.get("emissiveTexture"))})
        mn, mx = [1e9] * 3, [-1e9] * 3
        for me in g.get("meshes", []):
            for p in me["primitives"]:
                a = g["accessors"][p["attributes"]["POSITION"]]
                for k in range(3): mn[k] = min(mn[k], a["min"][k]); mx[k] = max(mx[k], a["max"][k])
        pieces[nm] = {"min": [round(v, 3) for v in mn], "max": [round(v, 3) for v in mx], "malzeme": [m["name"] for m in g.get("materials", [])]}
    D = lambda f: os.path.join(out, "Dokular", f)
    def save(raw, fn, q=90):
        if raw is None or os.path.exists(D(fn)): return fn
        im = Image.open(io.BytesIO(raw)); im = im.convert("RGBA" if fn.endswith(".png") else "RGB"); im.thumbnail((MAXRES, MAXRES))
        im.save(D(fn), **({"optimize": True} if fn.endswith(".png") else {"quality": q, "optimize": True})); return fn
    res = {}
    for mname, m in mats.items():
        e = {"alfa": m["alfa"], "carpan": m["carpan"]}
        if m["renk"] and m["renk"] in png: e["renk"] = save(z.read(png[m["renk"]]), m["renk"][:-4] + (".png" if m["alfa"] != "OPAQUE" else ".jpg"))
        if m["normal"]:
            raw = z.read(ue_norm[m["normal"]]) if m["normal"] in ue_norm else (z.read(png[m["normal"]]) if m["normal"] in png else None)
            if raw: e["normal"] = save(raw, m["normal"][:-4] + ".jpg", 95); e["normal_dx"] = m["normal"] in ue_norm
        if m["orm"] and m["orm"] in png: e["orm"] = save(z.read(png[m["orm"]]), m["orm"][:-4] + ".jpg")
        if m["isik_doku"] and m["isik_doku"] in png: e["isik"] = save(z.read(png[m["isik_doku"]]), m["isik_doku"][:-4] + ".jpg")
        res[mname] = e
    json.dump({"kaynak": os.path.basename(zpath), "lisans": "CC0 1.0", "malzemeler": res, "parcalar": pieces}, open(os.path.join(out, "kit.json"), "w"), ensure_ascii=False, indent=0)
    for n in names:
        if n.endswith("License_Standard.txt"): open(os.path.join(out, "LISANS_CC0.txt"), "wb").write(z.read(n)); break
    print(target, "· FBX:", len(fbx), "· malzeme:", len(res), "· doku:", len(os.listdir(os.path.join(out, "Dokular"))))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
