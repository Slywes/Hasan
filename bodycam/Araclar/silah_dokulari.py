#!/usr/bin/env python3
"""FPS silah paketlerinin dokularını HDRP setine çevirir: <malzeme>_renk / _normal / _maske (R metal, G AO, B 1, A düzgünlük).
python3 Araclar/silah_dokulari.py <paket_acik_klasoru> <hedef_klasor> malzeme=onek [malzeme=onek ...]"""
import os, sys, glob
from PIL import Image
kaynak, hedef = sys.argv[1], sys.argv[2]; os.makedirs(hedef, exist_ok=True)
dosyalar = glob.glob(os.path.join(kaynak, "**", "*.*"), recursive=True)
def bul(onek, *anahtarlar):
    for f in dosyalar:
        b = os.path.basename(f).lower()
        if b.startswith(onek.lower()) and any(k in b for k in anahtarlar): return f
    return None
def ac(f, boy, mod):
    im = Image.open(f).convert(mod)
    if max(im.size) > boy: im = im.resize((boy, boy), Image.LANCZOS)
    return im
for es in sys.argv[3:]:
    mat, onek = es.split("=")
    renk = bul(onek, "albedo", "basecolor", "base_color", "color", "diffuse")
    nor = bul(onek, "normal")
    puruz = bul(onek, "rough"); metal = bul(onek, "metal"); ao = bul(onek, "_ao", "ao.")
    boy = 2048
    if renk: ac(renk, boy, "RGBA").save(os.path.join(hedef, f"{mat}_renk.png"))
    if nor: ac(nor, boy, "RGB").save(os.path.join(hedef, f"{mat}_normal.png"))
    ref = ac(renk, boy, "L") if renk else None
    w, h = ref.size if ref else (1024, 1024)
    M = ac(metal, boy, "L").resize((w, h)) if metal else Image.new("L", (w, h), 0)
    A = ac(ao, boy, "L").resize((w, h)) if ao else Image.new("L", (w, h), 255)
    R = ac(puruz, boy, "L").resize((w, h)) if puruz else Image.new("L", (w, h), 128)
    D = Image.eval(R, lambda v: 255 - v)
    Image.merge("RGBA", (M, A, Image.new("L", (w, h), 255), D)).save(os.path.join(hedef, f"{mat}_maske.png"))
    print("DOKU", mat, "renk" if renk else "-", "normal" if nor else "-", "metal" if metal else "-", "ao" if ao else "-", "puruz" if puruz else "-")
