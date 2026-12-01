"""
v3 · Quaternius kitini (ücretsiz Standard sürüm, CC0) oyuna hazırlar.
  python3 kit_hazirla.py <kit.zip> <hedef_ad> [<onizleme_klasoru>]
Çıktı (depoya girer; CC0 yeniden dağıtıma izin verir):
  v3/Golge/Kit/<hedef_ad>/FBX/*.fbx      parçalar (Unity içe aktarır)
  v3/Golge/Kit/<hedef_ad>/Dokular/*      renk (jpg), normal (OpenGL, jpg), _MS (metalik R + parlaklık A, png), _AO (jpg)
  v3/Golge/Kit/<hedef_ad>/kit.json       malzeme → doku eşlemesi, parça sınırları
Önizleme klasörü verilirse glTF sürümü oraya açılır (three.js önizlemesi; depoya girmez).
"""
import io, json, os, sys, zipfile
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
MAXRES = 2048


def main(zpath, target, preview=None):
    out = os.path.join(HERE, "..", "Golge", "Kit", target)
    z = zipfile.ZipFile(zpath); names = z.namelist()
    os.makedirs(os.path.join(out, "FBX"), exist_ok=True); os.makedirs(os.path.join(out, "Dokular"), exist_ok=True)
    fbx = [n for n in names if n.lower().endswith(".fbx") and ("Unity" in n or "/FBX/" in n)]
    for n in fbx: open(os.path.join(out, "FBX", os.path.basename(n)), "wb").write(z.read(n))
    gltf_dir = sorted({os.path.dirname(n) for n in names if n.endswith(".gltf")})
    pngs = {}
    for n in names:
        if n.lower().endswith(".png"):
            pngs.setdefault(os.path.basename(n), n)          # ilk bulunan (glTF klasörü ya da Textures)
    mats, pieces = {}, {}
    for n in names:
        if not n.endswith(".gltf"): continue
        g = json.loads(z.read(n)); nm = os.path.basename(n)[:-5]
        imgs = [os.path.basename(i.get("uri", "")) for i in g.get("images", [])]
        tsrc = [t.get("source") for t in g.get("textures", [])]
        T = lambda x: imgs[tsrc[x["index"]]] if x and tsrc[x["index"]] is not None else None
        for m in g.get("materials", []):
            pb = m.get("pbrMetallicRoughness", {})
            mats.setdefault(m["name"], {"renk": T(pb.get("baseColorTexture")), "normal": T(m.get("normalTexture")), "mr": T(pb.get("metallicRoughnessTexture")),
                                        "carpan": pb.get("baseColorFactor"), "alfa": m.get("alphaMode", "OPAQUE"), "metal": pb.get("metallicFactor", 1), "puruz": pb.get("roughnessFactor", 1),
                                        "isik": m.get("emissiveFactor"), "isik_doku": T(m.get("emissiveTexture"))})
        mn, mx = [1e9] * 3, [-1e9] * 3
        for me in g.get("meshes", []):
            for p in me["primitives"]:
                a = g["accessors"][p["attributes"]["POSITION"]]
                for k in range(3): mn[k] = min(mn[k], a["min"][k]); mx[k] = max(mx[k], a["max"][k])
        pieces[nm] = {"min": [round(v, 3) for v in mn], "max": [round(v, 3) for v in mx], "malzeme": [m["name"] for m in g.get("materials", [])]}
    D = lambda fn: os.path.join(out, "Dokular", fn)
    def img(name): return Image.open(io.BytesIO(z.read(pngs[name]))) if name in pngs else None
    def save(im, fn, q=90):
        if os.path.exists(D(fn)): return
        im = im.copy(); im.thumbnail((MAXRES, MAXRES))
        if fn.endswith(".png"): im.save(D(fn), optimize=True)
        else: im.convert("RGB").save(D(fn), quality=q, optimize=True)
    out_mats = {}
    for mname, m in mats.items():
        e = {k: m[k] for k in ("alfa", "carpan", "metal", "puruz", "isik")}
        if m["renk"] and (im := img(m["renk"])) is not None:
            fn = m["renk"][:-4] + (".png" if m["alfa"] != "OPAQUE" or im.mode == "RGBA" and m["alfa"] != "OPAQUE" else ".jpg")
            save(im if fn.endswith(".png") else im.convert("RGB"), fn); e["renk"] = fn
        if m["normal"] and (im := img(m["normal"])) is not None:
            fn = m["normal"][:-4] + ".jpg"; save(im.convert("RGB"), fn, 95); e["normal"] = fn
        if m["isik_doku"] and (im := img(m["isik_doku"])) is not None:
            fn = m["isik_doku"][:-4] + ".jpg"; save(im.convert("RGB"), fn); e["isik_doku"] = fn
        if m["mr"] and (im := img(m["mr"])) is not None:
            src = m["mr"]; base = src[:-4].replace("_Roughness", "").replace("_ORM", "")
            if "ORM" in src:
                r, gch, b = im.convert("RGB").split(); save(r.convert("RGB"), base + "_AO.jpg"); e["ao"] = base + "_AO.jpg"; rough, metal = gch, b
            else:
                rough = im.convert("L"); metal = Image.new("L", rough.size, 0)
            if not os.path.exists(D(base + "_MS.png")):
                rgba = Image.merge("RGBA", (metal, metal, metal, rough.point(lambda v: 255 - v))); rgba.thumbnail((1024, 1024)); rgba.save(D(base + "_MS.png"), optimize=True)
            e["ms"] = base + "_MS.png"
        out_mats[mname] = e
    json.dump({"kaynak": os.path.basename(zpath), "lisans": "CC0 1.0", "malzemeler": out_mats, "parcalar": pieces}, open(os.path.join(out, "kit.json"), "w"), ensure_ascii=False, indent=0)
    for n in names:
        if n.endswith(("License_Standard.txt", "License.txt")): open(os.path.join(out, "LISANS_CC0.txt"), "wb").write(z.read(n)); break
    if preview:
        for gd in gltf_dir:
            for n in names:
                if n.startswith(gd + "/") and not n.endswith("/"):
                    p = os.path.join(preview, os.path.relpath(n, gd)); os.makedirs(os.path.dirname(p), exist_ok=True); open(p, "wb").write(z.read(n))
    print(target, "· FBX:", len(fbx), "· malzeme:", len(out_mats), "· parça:", len(pieces), "· doku:", len(os.listdir(os.path.join(out, "Dokular"))))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None)
