import json, subprocess, os, sys, time
BASE = "/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/varlik"
META = "/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/scripts/sf_meta.json"
MAXB = 250*1024*1024
items = [
 ("ekipman","balistik_kalkan","e68fd1b8e83d440fbc95154f76e29d1d"),
 ("ekipman","m84_flashbang","3dbda8fe68ff4efdbf59f7d414c5619c"),
 ("ekipman","taser_x26","4f3d6c6b94ae4d959bb00da11f5ef098"),
 ("ekipman","telsiz","0b44c0e7c01c4ba883d748640c022d8e"),
 ("ekipman","delil_torbasi","deee24b1f0cc43728dbde3e137e4bfba"),
 ("ekipman","kelepce","878b88610d10411bbb674358ecef5547"),
 ("ekipman","c4","617d754683114b6a8244ececbd03365e"),
 ("ekipman","silah_kemeri","1901c26d4c3e4bc7b063a6311ebf06e3"),
 ("silah","mp5","2a9ce66fe96643fc8f20927401e5054c"),
 ("silah","g17_olight","0200c248eba14385ad2bee8d4dc4e586"),
 ("silah","benelli_m4_lowpoly","caea90a9470143b69e6042f75b9c59cc"),
 ("silah","eotech_exps3","45e4fcdfb1b34756ab9e866564a12f66"),
 ("silah","red_dot","8bf2794c30d04fa0aed1e3df92cd8a9e"),
 ("silah","susturucu_paketi","e96a019757a6440390edfef888f0867e"),
 ("silah","dikey_tutamak","86b3580a65c441db9d3401712c5c9b6d"),
 ("ortam","uyusturucu_lab","fd612e2ea8e94d80ac3b8097eb2e5bbe"),
 ("ortam","kirli_yatak","e914df64a021484a91613b38c28ee538"),
 ("ortam","cop_torbalari_1","cd134204748b4e28a9e3494638cc595f"),
 ("ortam","cop_torbalari_2","51cb07645ffa494e9bb67b292f4df86e"),
 ("ortam","banyo","d5e5035dda434b8d9beaa7271f1c85fc"),
 ("ortam","bina_koridoru","ac43a501050149f396729bdaa4a308fb"),
 ("ortam","amerikan_ev","798ffaeadacf4e08a2665785422fb45d"),
 ("ortam","depo","daa7fd3ff88945298d00045ca40a4c03"),
 ("ortam","motel","ca86a44635054d9aa43f91b49694c3cc"),
 ("arac","bearcat_g3","fc9d85ead28d4756ae7bc2a44c63d731"),
 ("arac","swat_minibus","5b9076973cda47e98609640d745bb8ce"),
 ("arac","polis_arabasi","61766c1e6e1e4b2b803c174f33433a74"),
 ("arac","tepe_lambasi","cfde7dcc1d2c46d29bbdb72055f2d4ee"),
 ("arac","helikopter_animasyonlu","cb8067bc7eeb45f1bc08bed0d64a5ae3"),
 ("arac","md500","da5daae0fe354269895b58c2ed72e2b8"),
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
    sys.stdout.flush(); time.sleep(15)
json.dump(meta, open(META,"w"), ensure_ascii=False, indent=1)
