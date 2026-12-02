"""Poly Haven CC0 dokularını indirir (2K jpg: renk, normal (GL), pürüzlülük, AO, metal) → Assets/Bodycam/Dokular/<ad>/.
Ayrıca HDRP maske haritası üretir (R metal, G AO, B detay maskesi, A düzgünlük = 1 - pürüzlülük).
python3 Araclar/doku_indir.py"""
import json, os, sys, urllib.request, io
from PIL import Image
KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Bodycam", "Dokular")
DOKULAR = ["concrete_floor_worn_001", "beige_wall_002", "concrete_wall_006", "damaged_plaster", "ceiling_interior",
           "green_metal_rust", "metal_plate", "corrugated_iron_02", "metal_grate_rusty", "old_planks_02",
           "dark_wooden_planks", "distressed_painted_planks", "denim_fabric", "fabric_pattern_05", "dirty_tiles",
           "asphalt_02", "red_brick_03", "concrete_wall_008", "rusty_metal_02", "brown_mud_leaves_01", "painted_plaster_wall"]
if len(sys.argv) > 1: DOKULAR = sys.argv[1:]
HARITA = {"Diffuse": "renk", "nor_gl": "normal", "Rough": "puruz", "AO": "ao", "Metal": "metal"}
UA = {"User-Agent": "bodycam-doku-indirici/1.0"}

def get(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120).read()

kayit = []
for ad in DOKULAR:
    hedef = os.path.join(KOK, ad); os.makedirs(hedef, exist_ok=True)
    files = json.loads(get("https://api.polyhaven.com/files/" + ad))
    yollar = {}
    for k, kisa in HARITA.items():
        if k not in files: continue
        u = files[k]["2k"]["jpg"]["url"] if "jpg" in files[k]["2k"] else files[k]["2k"]["png"]["url"]
        yol = os.path.join(hedef, f"{ad}_{kisa}.jpg")
        if not os.path.exists(yol):
            open(yol, "wb").write(get(u))
        yollar[kisa] = yol
    # HDRP maske haritası
    r = Image.open(yollar["puruz"]).convert("L")
    ao = Image.open(yollar["ao"]).convert("L").resize(r.size) if "ao" in yollar else Image.new("L", r.size, 255)
    me = Image.open(yollar["metal"]).convert("L").resize(r.size) if "metal" in yollar else Image.new("L", r.size, 0)
    sm = r.point(lambda v: 255 - v)
    Image.merge("RGBA", (me, ao, Image.new("L", r.size, 255), sm)).save(os.path.join(hedef, f"{ad}_maske.png"))
    kayit.append(ad); print("tamam", ad, list(yollar))
# kaynak listesi: klasördeki TÜM dokular (yalnız bu çalıştırmadakiler değil; eskiler silinmesin)
hepsi = sorted(d for d in os.listdir(KOK) if os.path.isdir(os.path.join(KOK, d)))
with open(os.path.join(KOK, "KAYNAKLAR.md"), "w") as f:
    f.write("# Doku kaynakları\n\nTüm dokular Poly Haven (https://polyhaven.com), lisans CC0 (kamu malı).\n\n")
    for ad in hepsi: f.write(f"- {ad}: https://polyhaven.com/a/{ad}\n")
