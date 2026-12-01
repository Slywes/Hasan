"""Poly Haven CC0 3D modellerini indirir (glTF 2K: .gltf + .bin + dokular) → Assets/Bodycam/Hazir/PolyHaven/<ad>/
python3 Araclar/polyhaven_model.py ad1 ad2 ... [--cozunurluk 2k]"""
import json, os, sys, urllib.request
KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Bodycam", "Hazir", "PolyHaven")
UA = {"User-Agent": "bodycam-model-indirici/1.0"}
def get(u): return urllib.request.urlopen(urllib.request.Request(u, headers=UA), timeout=180).read()
args = [a for a in sys.argv[1:] if not a.startswith("--")]
coz = "2k"
if "--cozunurluk" in sys.argv: coz = sys.argv[sys.argv.index("--cozunurluk") + 1]; args.remove(coz)
kaynak = []
for ad in args:
    f = json.loads(get("https://api.polyhaven.com/files/" + ad))
    g = f["gltf"].get(coz) or f["gltf"].get("1k")
    g = g["gltf"]; hedef = os.path.join(KOK, ad); os.makedirs(hedef, exist_ok=True)
    open(os.path.join(hedef, ad + ".gltf"), "wb").write(get(g["url"]))
    for yol, ic in g.get("include", {}).items():
        p = os.path.join(hedef, yol); os.makedirs(os.path.dirname(p), exist_ok=True)
        if not os.path.exists(p): open(p, "wb").write(get(ic["url"]))
    kaynak.append(ad); print("tamam", ad, len(g.get("include", {})), "dosya")
with open(os.path.join(KOK, "KAYNAKLAR.md"), "a") as fh:
    for ad in kaynak: fh.write(f"- {ad}: https://polyhaven.com/a/{ad} (CC0)\n")
