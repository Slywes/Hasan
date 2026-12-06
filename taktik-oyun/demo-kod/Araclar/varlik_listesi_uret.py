#!/usr/bin/env python3
"""
İstanbul Gölgeleri v2 · varlık listesi üreticisi.

Seçilen bedava varlıkların doğrudan indirme bağlantılarını kaynakların API'lerinden toplar ve
Unity'deki "Varlıkları İndir" penceresinin okuduğu listeyi yazar:
  _IstanbulGolgeleri/Scripts/Editor/varlik_listesi.json

Kaynaklar ve lisanslar:
  · Microsoft Rocketbox (MIT): gerçekçi insan modelleri ve mocap animasyonları  (raw.githubusercontent.com)
  · Poly Haven (CC0): gerçekçi eşyalar, FBX + 1K dokular                         (api.polyhaven.com)
  · ambientCG (CC0): PBR yüzey dokuları, 1K-JPG zip                              (ambientcg.com)

Rocketbox dosya adları yerel bir kısmi kopyadan okunur (git ls-tree):
  GIT_LFS_SKIP_SMUDGE=1 git clone --depth 1 --filter=blob:none --sparse https://github.com/microsoft/microsoft-rocketbox
Kullanım: python3 varlik_listesi_uret.py /yol/microsoft-rocketbox
"""
import json, os, subprocess, sys, urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "_IstanbulGolgeleri", "Scripts", "Editor", "varlik_listesi.json")
RB_RAW = "https://raw.githubusercontent.com/microsoft/Microsoft-Rocketbox/master/"

# Rol → Rocketbox modeli (önizleme: docs/konsept/rocketbox-karakterler.png)
AVATARS = {
    "Male_Adult_07": "Haldun", "Female_Adult_11": "Leyla", "Male_Adult_03": "Hilmi", "Male_Adult_02": "Selim",
    "Male_Adult_05": "Hasan", "Male_Adult_15": "NuriBaba", "Male_Adult_13": "Subay",
    "Male_Adult_08": "Muhafiz1", "Male_Adult_11": "Muhafiz2",
    "Female_Adult_06": "Kadin1", "Female_Adult_10": "Kadin2",
}

ANIMS = [  # (klasör, dosya adı kökü)
    # yürüyüş ve koşu (yerinde, kök hareketi çıkarılmış)
    ("xy", "m_walk_neutral_01"), ("xy", "m_walk_slow_01"), ("xy", "m_walk_fast_01"), ("xy", "m_run_neutral_01"),
    ("xy", "m_run_fast_01"), ("xy", "m_run_slow_01"), ("xy", "m_walk_drunk"), ("xy", "m_walk_bruised"),
    ("xy", "m_crouch_in"), ("xy", "m_crouch_out"),
    ("xy", "f_walk_neutral_01"), ("xy", "f_walk_slow_01"), ("xy", "f_walk_fast_01"), ("xy", "f_run_neutral_01"), ("xy", "f_run_fast_01"),
    # bekleme
    ("static", "m_idle_neutral_01"), ("static", "m_idle_neutral_02"), ("static", "m_idle_breathe_01"), ("static", "m_idle_look_around_01"),
    ("static", "m_idle_nervous_01"), ("static", "m_idle_yawn_01"), ("static", "m_idle_waiting_01"), ("static", "m_idle_angry_01"),
    ("static", "m_idle_scratch_head_01"), ("static", "m_idle_dust_01"), ("static", "m_idle_cough_01"),
    ("static", "f_idle_neutral_01"), ("static", "f_idle_look_around_01"), ("static", "f_idle_nervous_01"), ("static", "f_idle_waiting_01"),
    # çömelme
    ("static", "m_crouch_idle"), ("static", "m_crouch_gestic"), ("static", "f_crouch_idle"),
    # konuşma ve dinleme
    ("static", "m_gestic_talk_neutral_01"), ("static", "m_gestic_talk_neutral_02"), ("static", "m_gestic_talk_excited_01"),
    ("static", "m_gestic_talk_relaxed_01"), ("static", "m_gestic_listen_neutral_01"), ("static", "m_gestic_listen_accept_01"),
    ("static", "m_gestic_shrug_01"), ("static", "m_gestic_thoughtful_01"), ("xyz", "m_gestic_talk_angry_01"),
    ("static", "f_gestic_talk_neutral_01"), ("static", "f_gestic_listen_neutral_01"), ("static", "f_gestic_talk_excited_01"),
    # etkileşim ve oturma
    ("static", "m_knock_door"), ("static", "m_listen_door"), ("static", "m_try_door_inwards"), ("static", "m_documents_check"),
    ("static", "m_documents_take"), ("static", "m_work_table"), ("static", "m_drink_drinking"), ("static", "m_wave_01"),
    ("static", "m_sit_chair_idle_neutral_01"), ("static", "m_sit_chair_gestic_thoughtful"), ("static", "m_sit_table_idle_neutral_01"),
    ("static", "f_sit_chair_idle_neutral_01"), ("static", "f_documents_check"),
]
FOLDERS = {"xy": "all_animations_max_motextr_xy", "xyz": "all_animations_max_motextr_xyz", "static": "all_animations_max_motextr_static"}

PROPS = [
    # rıhtım ve depo
    "wine_barrel_01", "wooden_barrels_01", "wooden_crate_01", "wooden_crate_02", "wooden_military_crate", "old_military_crate",
    "cement_bag", "compost_bags", "wooden_bucket_01", "wicker_basket_01", "wicker_basket_02", "modular_wooden_pier",
    "dutch_ship_medium", "cannon_01", "wooden_ladder", "treasure_chest",
    # ışık
    "Lantern_01", "wooden_lantern_01", "vintage_oil_lamp", "street_lamp_01", "street_lamp_02",
    # kahvehane, tezgâh, ev
    "WoodenChair_01", "WoodenTable_01", "wooden_stool_01", "wooden_stool_02", "painted_wooden_bench", "round_wooden_table_01",
    "tea_set_01", "brass_pot_01", "metal_jug", "ceramic_vase_01", "planter_pot_clay", "wooden_display_shelves_01",
    "vintage_cabinet_01", "wooden_bookshelf_worn", "vintage_grandfather_clock_01", "vintage_suitcase",
    # bitki ve doğa (ağaçlar çok ağır: servi ve büyük ağaçlar kodla yapılır)
    "shrub_01", "shrub_02", "shrub_03", "shrub_04", "weed_plant_02", "nettle_plant", "boulder_01",
    # yapı parçası
    "water_manhole_cover", "large_castle_door", "gate_latch_01", "stone_fire_pit",
    # karakter eşyası
    "bolt_action_rifle_7_62", "service_pistol", "pocket_watch", "round_spectacles", "hatchet",
]

TEXTURES = ["PavingStones046", "PavingStones119", "Plaster007", "Plaster002", "PaintedPlaster017", "Bricks097", "Bricks085",
            "RoofingTiles013A", "Planks037A", "WoodFloor051", "Ground103", "Rock030", "Metal063", "Fabric087", "Concrete034"]


def _mats():
    sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "harita"))
    import ch1v2_uret
    return ch1v2_uret.MATERIALS


def map_textures():
    """Ch1 v2 haritasının kullandığı ambientCG dokuları (üretilmiş YaprakKume* depoda gelir)."""
    return sorted({m["tex"] for m in _mats().values() if m.get("tex") and m.get("set") != "ph" and not m["tex"].startswith("YaprakKume")})


def map_ph_textures():
    """Ch1 v2 haritasının Poly Haven 2K PBR dokuları (renk, normal, pürüzlülük, ortam gölgesi, yükseklik)."""
    return sorted({m["tex"] for m in _mats().values() if m.get("set") == "ph"})


# günün saatleri: aynı yerde gün boyu çekilmiş gökyüzü serisi (Poly Haven, CC0)
HDRIS = ["qwantani_sunrise_puresky", "qwantani_morning_puresky", "qwantani_noon_puresky", "qwantani_afternoon_puresky",
         "qwantani_sunset_puresky", "qwantani_dusk_2_puresky", "qwantani_night_puresky"]

# siviller: Rocketbox yetişkinlerinin hepsi (hikâye karakterleri hariç); şortlu, kapüşonlu, parti elbiseli ve burka hariç
CIVILIANS = ["Female_Adult_01", "Female_Adult_02", "Female_Adult_03", "Female_Adult_04", "Female_Adult_05", "Female_Adult_07", "Female_Adult_08",
             "Female_Adult_09", "Female_Adult_13", "Female_Adult_14", "Female_Adult_15", "Female_Adult_17",
             "Male_Adult_01", "Male_Adult_04", "Male_Adult_06", "Male_Adult_09", "Male_Adult_10", "Male_Adult_12", "Male_Adult_14",
             "Male_Adult_16", "Male_Adult_19", "Male_Adult_20", "Male_Adult_21"]


def get(url):
    req = urllib.request.Request(url, headers={"User-Agent": "IstanbulGolgeleri-asset-list/1.0"})
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.loads(r.read().decode("utf-8"))


# Wikimedia Commons ortam sesleri: depoya girmeyenler (sunucu bu ortamdan indirmeye izin vermedi) senin bilgisayarında iner.
# Resources/Ortam altına düşer, SehirSesleri ve AudioManager adla yükler. Lisanslar: docs/16-ses-kaynaklari.md
SOUNDS = [
    ("https://upload.wikimedia.org/wikipedia/commons/a/ad/WWS_Smallwaves.ogg", "dalga.ogg", 870000),
    ("https://upload.wikimedia.org/wikipedia/commons/a/a3/Bells_ringing_in_Tower_of_P%C5%99ibyslav.ogg", "can.ogg", 1270000),
    ("https://upload.wikimedia.org/wikipedia/commons/d/d3/Husseyni_Saz_Semayissi_.ogg", "gramofon_1.ogg", 2610000),
    ("https://upload.wikimedia.org/wikipedia/commons/6/60/Sivastopol_%C3%96n%C3%BCnde_Yatar_Gemiler.ogg", "gramofon_2.ogg", 2710000),
]


def add_sounds(files):
    files[:] = [f for f in files if f["grp"] != "ses"]
    for url, name, size in SOUNDS:
        files.append({"grp": "ses", "url": url, "path": "Resources/Ortam/" + name, "size": size, "zip": False})


def textures_only():
    """--yalniz-doku: doku kayıtlarını harita malzemelerine göre yeniler, eksik eşyaları ekler (Rocketbox klonu gerekmez)."""
    with open(OUT, encoding="utf-8") as fp: data = json.load(fp)
    files = [f for f in data["files"] if f["grp"] not in ("doku", "gokyuzu") and not f["grp"].startswith("sivil:")]
    missing = []
    for t in map_ph_textures():
        try:
            d = get("https://api.polyhaven.com/files/" + t)
            for key in ("Diffuse", "nor_gl", "Rough", "AO", "Displacement"):
                f = d[key]["2k"]["jpg"]
                files.append({"grp": "doku", "url": f["url"], "path": "Dokular/%s/%s" % (t, os.path.basename(f["url"])), "size": f.get("size", 0), "zip": False})
        except Exception:
            missing.append(t)
    for h in HDRIS:
        try:
            f = get("https://api.polyhaven.com/files/" + h)["hdri"]["2k"]["hdr"]
            files.append({"grp": "gokyuzu", "url": f["url"], "path": "Gokyuzu/%s.hdr" % h, "size": f.get("size", 0), "zip": False})
        except Exception:
            missing.append(h)
    rb = os.path.expanduser("~/microsoft/microsoft-rocketbox")
    if os.path.isdir(rb):
        tree = subprocess.run(["git", "-C", rb, "ls-tree", "-r", "--name-only", "HEAD"], capture_output=True, text=True).stdout.splitlines()
        for av in CIVILIANS:
            base = "Assets/Avatars/Adults/%s/" % av
            for p in tree:
                if not p.startswith(base): continue
                name = os.path.basename(p)
                if p == base + "Export/%s.fbx" % av or ("/Textures/" in p and name.endswith(".tga") and "specular" not in name and " - " not in name):
                    files.append({"grp": "sivil:" + av, "url": RB_RAW + p.replace(" ", "%20"), "path": "Karakterler/%s/%s" % (av, ("Textures/" if "/Textures/" in p else "") + name),
                                  "size": 13_000_000 if name.endswith(".tga") else 600_000, "zip": False})
    else:
        print("Rocketbox klonu yok (~/microsoft/microsoft-rocketbox): siviller eklenmedi")
    for t in sorted(set(TEXTURES) | set(map_textures())):
        try:
            d = get("https://ambientcg.com/api/v2/full_json?id=%s&include=downloadData" % t)
            dl = [x for x in d["foundAssets"][0]["downloadFolders"]["default"]["downloadFiletypeCategories"]["zip"]["downloads"] if x["attribute"] == "1K-JPG"][0]
        except Exception:
            missing.append(t); continue
        files.append({"grp": "doku", "url": dl["downloadLink"], "path": "Dokular/%s/%s_1K-JPG.zip" % (t, t), "size": dl.get("size", 0), "zip": True})
    # haritanın kullandığı eksik Poly Haven eşyaları
    have = {f["path"].split("/")[1] for f in files if f["grp"] == "esya"}
    for a in PROPS:
        if a in have: continue
        try:
            f = get("https://api.polyhaven.com/files/" + a)["fbx"]["1k"]["fbx"]
        except Exception:
            missing.append(a); continue
        files.append({"grp": "esya", "url": f["url"], "path": "Esyalar/%s/%s" % (a, os.path.basename(f["url"])), "size": f.get("size", 0), "zip": False})
        for rel, inc in f.get("include", {}).items():
            files.append({"grp": "esya", "url": inc["url"], "path": "Esyalar/%s/%s" % (a, rel), "size": inc.get("size", 0), "zip": False})
    add_sounds(files)
    data["files"] = files
    with open(OUT, "w", encoding="utf-8") as fp: json.dump(data, fp, ensure_ascii=False, indent=0)
    print("doku:", sum(1 for f in files if f["grp"] == "doku"), "toplam dosya:", len(files), "≈ %.0f MB" % (sum(f["size"] for f in files) / 1e6))
    if missing: print("bulunamayan dokular:", missing)


def main():
    if "--yalniz-doku" in sys.argv: return textures_only()
    rb = sys.argv[1] if len(sys.argv) > 1 else os.path.expanduser("~/microsoft/microsoft-rocketbox")
    tree = subprocess.run(["git", "-C", rb, "ls-tree", "-r", "--name-only", "HEAD"], capture_output=True, text=True).stdout.splitlines()
    files = []
    def add(grp, url, path, size=0, zip_=False):
        files.append({"grp": grp, "url": url, "path": path, "size": size, "zip": zip_})

    # ---- Rocketbox karakterleri: model + renk / normal / saydamlık dokuları
    for av, role in AVATARS.items():
        base = "Assets/Avatars/Adults/%s/" % av
        for p in tree:
            if not p.startswith(base): continue
            name = os.path.basename(p)
            if p == base + "Export/%s.fbx" % av or ("/Textures/" in p and name.endswith(".tga") and "specular" not in name and " - " not in name):
                add("karakter:" + role, RB_RAW + p.replace(" ", "%20"), "Karakterler/%s/%s" % (av, ("Textures/" if "/Textures/" in p else "") + name), 13_000_000 if name.endswith(".tga") else 600_000)
    # ---- Rocketbox animasyonları
    missing = []
    for folder, stem in ANIMS:
        p = "Assets/Animations/%s/%s.max.fbx" % (FOLDERS[folder], stem)
        if p not in tree: missing.append(stem); continue
        add("animasyon", RB_RAW + p.replace(" ", "%20"), "Animasyonlar/%s.fbx" % stem, 1_000_000)

    # ---- Poly Haven eşyaları (FBX 1K + dahil dokular)
    ph_missing = []
    for a in PROPS:
        try:
            d = get("https://api.polyhaven.com/files/" + a)
            f = d["fbx"]["1k"]["fbx"]
        except Exception as e:
            ph_missing.append(a); continue
        add("esya", f["url"], "Esyalar/%s/%s" % (a, os.path.basename(f["url"])), f.get("size", 0))
        for rel, inc in f.get("include", {}).items():
            add("esya", inc["url"], "Esyalar/%s/%s" % (a, rel), inc.get("size", 0))

    # ---- ambientCG dokuları (1K-JPG zip, Unity açar)
    tx_missing = []
    for t in sorted(set(TEXTURES) | set(map_textures())):
        try:
            d = get("https://ambientcg.com/api/v2/full_json?id=%s&include=downloadData" % t)
            dl = [x for x in d["foundAssets"][0]["downloadFolders"]["default"]["downloadFiletypeCategories"]["zip"]["downloads"] if x["attribute"] == "1K-JPG"][0]
        except Exception:
            tx_missing.append(t); continue
        add("doku", dl["downloadLink"], "Dokular/%s/%s_1K-JPG.zip" % (t, t), dl.get("size", 0), True)

    add_sounds(files)
    out = {"aciklama": "İstanbul Gölgeleri v2 varlık listesi. Rocketbox (MIT), Poly Haven (CC0), ambientCG (CC0), Wikimedia Commons sesleri.", "files": files}
    with open(OUT, "w", encoding="utf-8") as fp:
        json.dump(out, fp, ensure_ascii=False, indent=0)
    from collections import Counter
    c = Counter(f["grp"].split(":")[0] for f in files)
    total = sum(f["size"] for f in files)
    print("dosya:", len(files), dict(c), "≈ %.0f MB" % (total / 1e6))
    if missing: print("bulunamayan animasyonlar:", missing)
    if ph_missing: print("bulunamayan eşyalar:", ph_missing)
    if tx_missing: print("bulunamayan dokular:", tx_missing)


if __name__ == "__main__":
    main()
