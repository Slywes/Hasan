import json, subprocess, os, sys, time
BASE = "/home/user/Hasan/bodycam/Assets/Fab/Vanta"
META = "/home/user/Hasan/bodycam/Araclar/vanta_indir/sf_meta.json"
MAXB = 250*1024*1024
items = [
 ("pier9","ofis_binasi","d96380fb001345cca9a9be121f3e43d5"),
 ("pier9","sorusturma_panosu","04eca574acd34c68b0aa6db00e77583e"),
 ("pier9","sunucu_odasi","fe993fa15c254ee88677be6acec6b029"),
 ("pier9","soyunma_odasi","cce67ec0e42b417a969869482c5b2d3a"),
 ("pier9","endustri_ic","41ffced19ad44ba58b3ab8bd99f69ab7"),
 ("pier9","soyunma_banki","14a60c19ae654f7aaf75902fb6363029"),
 ("pier9","sunucu_kabini","5320622f6c0741b7aed399bfa2965dc4"),
 ("pier9","ofis_esyalari","16c1a779bb0a4055a26367741d39e059"),
 ("pier9","ofis_90lar","dadca97505214b9481d35e22c48e18df"),
 ("pier9","toplanti_masasi","1ba845e95a964809a9437c2a92ac59ab"),
 ("pier9","beyaz_tahta","d0b05bd140734a799666f0a29e1fe1bb"),
 ("pier9","silah_rafi","bdcc48898be84871aa1bbf4ad5a629ab"),
 ("pier9","tavan_lambasi","2ba27702aabe4d37822956a2b7bf43d8"),
 ("pier9","su_sebili","4b88c4c4e94c497ca39f831f374e89fc"),
 ("pier9","dosya_dolabi","7ef1ca295ff14af2abcbe0ae0168a241"),
 ("pier9","otomat","f537e142a592428d85ca7a940be221d3"),
 ("arac","polis_suv","259fc16c23d548ba8d5802c563d8ebdc"),
 ("arac","koruma_suv","f8024595e11c48119877c9c7cc554abc"),
 ("arac","polis_explorer","fbf7348d2f8f44858e86272a7c2d1aa4"),
 ("sehir","sehir_paket7","6550e37439814c348e2c884aa740ca3c"),
 ("sehir","gece_silueti","b0035b8713b048bb8ddf311ee67c28c8"),
 ("sehir","sehir_blok","1f50f0d6ec5a493d8e91d7db1106b324"),
 ("ic","eski_kol_saati","438651fc63e84a8aaf5f58202a79c157"),
 ("ic","deri_koltuk","aee7ef0361b848d6b66bd3588fc2190c"),
 ("ic","modern_masa","a960cf40826849f2adc0f262203f8d41"),
 ("ic","turnike","b0fb9ddd343544a681ae108591bf0277"),
]
def getj(url):
    out = subprocess.run(["curl","-s","--max-time","60",url],capture_output=True,text=True).stdout
    return json.loads(out)
meta = json.load(open(META)) if os.path.exists(META) else {}
only = sys.argv[1:]
for cat, short, uid in items:
    if only and short not in only: continue
    if uid in meta and meta[uid].get("status")=="ok": continue
    rec = {"cat":cat,"short":short,"uid":uid,"page":f"https://sketchfab.com/3d-models/{uid}"}
    try:
        d = getj(f"https://api.sketchfab.com/v3/models/{uid}")
        lic = d.get("license") or {}
        rec.update(title=d.get("name"), author=d["user"].get("displayName"), username=d["user"].get("username"),
                   license_slug=lic.get("slug"), license_label=lic.get("label"), license_url=lic.get("url"),
                   faceCount=d.get("faceCount"), vertexCount=d.get("vertexCount"), animationCount=d.get("animationCount"))
        if lic.get("slug") not in ("by","cc0"):
            rec["status"]=f"atlandi: lisans {lic.get('slug')}"; print(short, rec["status"]); meta[uid]=rec; continue
        for attempt in range(8):
            dl = getj(f"https://api.sketchfab.com/v3/models/{uid}/download")
            if "detail" in dl and "many" in str(dl["detail"]).lower():
                print("  429, bekleniyor...", flush=True); time.sleep(90); continue
            break
        g = dl.get("glb")
        if not g:
            rec["status"]=f"glb yok: {list(dl.keys()) or dl}"; print(short, rec["status"]); meta[uid]=rec; continue
        if g.get("size",0) > MAXB:
            rec["status"]=f"atlandi: glb {g['size']/1e6:.0f} MB > 250MB"; rec["glb_size"]=g["size"]; print(short,rec["status"]); meta[uid]=rec; continue
        dst = os.path.join(BASE,cat,short); os.makedirs(dst,exist_ok=True)
        f = os.path.join(dst, short+".glb")
        r = subprocess.run(["curl","-s","-f","--max-time","900","-o",f,g["url"]])
        if r.returncode!=0: rec["status"]=f"indirme hatasi rc={r.returncode}"
        else:
            rec["status"]="ok"; rec["file"]=f; rec["size"]=os.path.getsize(f)
        print(short, rec["status"], rec.get("size"), rec.get("license_slug"), rec.get("title"))
    except Exception as e:
        rec["status"]=f"hata: {e}"; print(short, rec["status"])
    meta[uid]=rec
    json.dump(meta, open(META,"w"), ensure_ascii=False, indent=1)
    sys.stdout.flush(); time.sleep(8)
json.dump(meta, open(META,"w"), ensure_ascii=False, indent=1)
