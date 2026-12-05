import json, subprocess, os
BASE = "/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/varlik/polyhaven"
META = "/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/scripts/ph_meta.json"
ids = "Sofa_01 sofa_02 ArmChair_01 old_bed_frame drawer_cabinet electric_stove vintage_microwave dining_table wooden_bookshelf_worn metal_office_desk trashbag cardboard_box_01 plastic_crate_01 metal_trash_can street_lamp_01 street_lamp_02 fire_hydrant utility_box_01 modular_chainlink_fence security_light modular_urban_apartments_facade modular_fire_escape Megaphone_01 security_camera_01".split()
def getj(u): return json.loads(subprocess.run(["curl","-s","--max-time","60",u],capture_output=True,text=True).stdout)
meta = {}
for a in ids:
    rec={"id":a,"page":f"https://polyhaven.com/a/{a}"}
    try:
        info=getj(f"https://api.polyhaven.com/info/{a}")
        files=getj(f"https://api.polyhaven.com/files/{a}")
        rec.update(title=info.get("name"),author=", ".join(info.get("authors",{}).keys()),polycount=info.get("polycount"),dimensions_mm=info.get("dimensions"))
        g=files["gltf"]["2k"]["gltf"]
        dst=os.path.join(BASE,a.lower()); os.makedirs(dst,exist_ok=True)
        jobs=[(g["url"],os.path.join(dst,os.path.basename(g["url"])))]
        for rel,v in g["include"].items():
            jobs.append((v["url"],os.path.join(dst,rel)))
        total=0; ok=True
        for u,p in jobs:
            os.makedirs(os.path.dirname(p),exist_ok=True)
            if subprocess.run(["curl","-s","-f","--max-time","600","-o",p,u]).returncode!=0: ok=False
            else: total+=os.path.getsize(p)
        rec.update(status="ok" if ok else "kismi hata", file=jobs[0][1], dir=dst, size=total)
    except Exception as e:
        rec["status"]=f"hata: {e}"
    print(a,rec["status"],rec.get("size"),rec.get("polycount"))
    meta[a]=rec
json.dump(meta,open(META,"w"),ensure_ascii=False,indent=1)
