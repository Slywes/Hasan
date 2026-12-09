"""
Quaternius Medieval Village MegaKit (ücretsiz Standard sürüm, CC0) → oyuna hazır kit.
  python3 kit_hazirla.py <Medieval Village MegaKit[Standard].zip> [<onizleme_klasoru>]
Çıktı (depoya girer, CC0 yeniden dağıtıma izin verir):
  _IstanbulGolgeleri/Kit/Koy/FBX/*.fbx          parçalar (Unity doğrudan içe aktarır)
  _IstanbulGolgeleri/Kit/Koy/Dokular/*          renk (jpg), normal (Unity/OpenGL, jpg), _MS (metalik R + parlaklık A, png), _AO (jpg)
  _IstanbulGolgeleri/Kit/Koy/kit.json           malzeme → doku eşlemesi, parça sınırları (harita üreticisi ve kurucu okur)
İkinci argüman verilirse glTF sürümü oraya açılır (three.js önizlemesi için; depoya girmez).
"""
import io, json, os, sys, zipfile
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "..", "_IstanbulGolgeleri", "Kit", "Koy")
MAXRES = 2048


def main(zpath, preview=None):
    z = zipfile.ZipFile(zpath)
    names = z.namelist()
    root = names[0].split("/")[0]
    os.makedirs(os.path.join(OUT, "FBX"), exist_ok=True); os.makedirs(os.path.join(OUT, "Dokular"), exist_ok=True)
    # ---- FBX parçaları
    for n in names:
        if "/FBX/" in n and n.lower().endswith(".fbx"):
            open(os.path.join(OUT, "FBX", os.path.basename(n)), "wb").write(z.read(n))
    # ---- glTF'den malzeme ve sınır bilgisi
    mats, pieces = {}, {}
    for n in names:
        if "/glTF/" not in n or not n.endswith(".gltf"): continue
        g = json.loads(z.read(n)); nm = os.path.basename(n)[:-5]
        imgs = [i.get("uri") for i in g.get("images", [])]
        tsrc = [t["source"] for t in g.get("textures", [])]
        T = lambda x: imgs[tsrc[x["index"]]] if x else None
        for m in g.get("materials", []):
            pb = m.get("pbrMetallicRoughness", {})
            mats.setdefault(m["name"], {"renk": T(pb.get("baseColorTexture")), "normal": T(m.get("normalTexture")), "mr": T(pb.get("metallicRoughnessTexture")),
                                        "carpan": pb.get("baseColorFactor"), "alfa": m.get("alphaMode", "OPAQUE"), "metal": pb.get("metallicFactor", 0), "puruz": pb.get("roughnessFactor", 1)})
        mn, mx = [1e9] * 3, [-1e9] * 3
        for me in g.get("meshes", []):
            for p in me["primitives"]:
                a = g["accessors"][p["attributes"]["POSITION"]]
                for k in range(3): mn[k] = min(mn[k], a["min"][k]); mx[k] = max(mx[k], a["max"][k])
        pieces[nm] = {"min": [round(v, 3) for v in mn], "max": [round(v, 3) for v in mx], "malzeme": [m["name"] for m in g.get("materials", [])]}
    # ---- dokular: Unity URP Lit'e uygun
    tex = {os.path.basename(n): n for n in names if "/Textures/" in n and n.endswith(".png") and "Normals" not in n}
    unorm = {os.path.basename(n): n for n in names if "Normals Godot-Unity" in n and n.endswith(".png")}
    def img(name):
        return Image.open(io.BytesIO(z.read(tex[name]))) if name in tex else None
    def save(im, fn, q=90):
        im = im.copy(); im.thumbnail((MAXRES, MAXRES)); p = os.path.join(OUT, "Dokular", fn)
        if fn.endswith(".png"): im.save(p, optimize=True)
        else: im.convert("RGB").save(p, quality=q, optimize=True)
    out_mats = {}
    for mname, m in mats.items():
        e = {"alfa": m["alfa"], "carpan": m["carpan"], "metal": m["metal"], "puruz": m["puruz"]}
        if m["renk"]:
            src = m["renk"].replace("_png.png", ".png")
            im = img(src)
            if im is not None:
                fn = src[:-4] + (".png" if m["alfa"] == "MASK" else ".jpg")
                if not os.path.exists(os.path.join(OUT, "Dokular", fn)): save(im if m["alfa"] == "MASK" else im.convert("RGB"), fn)
                e["renk"] = fn
        if m["normal"]:
            src = m["normal"]; raw = z.read(unorm[src]) if src in unorm else (z.read(tex[src]) if src in tex else None)
            if raw:
                fn = src[:-4] + ".jpg"
                if not os.path.exists(os.path.join(OUT, "Dokular", fn)): save(Image.open(io.BytesIO(raw)).convert("RGB"), fn, 95)
                e["normal"] = fn
        if m["mr"] and m["mr"] in tex:
            src = m["mr"]; im = img(src); base = src.replace("_Roughness.png", "").replace("_ORM.png", "")
            ms_fn = base + "_MS.png"
            if src.endswith("_ORM.png"):
                r, gch, b = im.convert("RGB").split()
                if not os.path.exists(os.path.join(OUT, "Dokular", base + "_AO.jpg")): save(r.convert("RGB"), base + "_AO.jpg")
                e["ao"] = base + "_AO.jpg"; rough, metal = gch, b
            else:
                rough = im.convert("L"); metal = Image.new("L", rough.size, 0)
            if not os.path.exists(os.path.join(OUT, "Dokular", ms_fn)):
                smooth = rough.point(lambda v: 255 - v)
                rgba = Image.merge("RGBA", (metal, metal, metal, smooth)); rgba.thumbnail((1024, 1024))
                rgba.save(os.path.join(OUT, "Dokular", ms_fn), optimize=True)
            e["ms"] = ms_fn
        out_mats[mname] = e
    json.dump({"kaynak": "Quaternius Medieval Village MegaKit (Standard, CC0)", "izgara": 2.0, "kat": 3.0, "malzemeler": out_mats, "parcalar": pieces},
              open(os.path.join(OUT, "kit.json"), "w"), ensure_ascii=False, indent=0)
    lic = [n for n in names if n.endswith("License_Standard.txt")]
    if lic: open(os.path.join(OUT, "LISANS_CC0.txt"), "wb").write(z.read(lic[0]))
    if preview:
        for n in names:
            if "/glTF/" in n or "/Textures/" in n:
                rel = n.split(root + "/", 1)[1]; p = os.path.join(preview, rel)
                if n.endswith("/"): continue
                os.makedirs(os.path.dirname(p), exist_ok=True); open(p, "wb").write(z.read(n))
    print("FBX:", len(os.listdir(os.path.join(OUT, "FBX"))), "· malzeme:", len(out_mats), "· parça:", len(pieces), "· doku:", len(os.listdir(os.path.join(OUT, "Dokular"))))


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2] if len(sys.argv) > 2 else None)
