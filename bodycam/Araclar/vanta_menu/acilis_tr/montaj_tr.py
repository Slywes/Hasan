import numpy as np, subprocess, json, os
S="/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad"
SR=48000; FL=2.6
V={"sorgu":S+"/drive_sorgu/acilis.mp4","son":S+"/son_tr/son_tr.mp4"}
for k in ("marcus","selin","tomasz","leo"): V[k]=S+f"/montaj/flas_{k}.mp4"
P=[("sorgu",0.0,29.4,"sorgu"),("marcus",1.2,1.2+FL,"flas"),("selin",1.2,1.2+FL,"flas"),("sorgu",29.4,37.4,"sorgu"),
   ("tomasz",1.2,1.2+FL,"flas"),("leo",1.2,1.2+FL,"flas"),("sorgu",37.4,51.0,"sorgu"),("son",0.0,14.0,"son")]
TOP=sum(b-a for _,a,b,_ in P); N=int(TOP*SR)
# ---- görüntü
gir=[]; fc=[]
for i,(k,a,b,tur) in enumerate(P):
    gir+=["-ss",f"{a:.3f}","-t",f"{b-a:.3f}","-i",V[k]]
    v=f"[{i}:v]scale=1920:1080,fps=24,setsar=1,format=yuv420p"
    if tur=="flas": v+=",eq=saturation=0.35:contrast=1.1:brightness=-0.02,colorbalance=bs=0.06:bm=0.03,noise=alls=10:allf=t,fade=t=in:st=0:d=0.12:color=white"
    if tur=="sorgu" and a>0: v+=",fade=t=in:st=0:d=0.08:color=white"
    fc.append(v+f"[v{i}]")
fc.append("".join(f"[v{i}]" for i in range(len(P)))+f"concat=n={len(P)}:v=1:a=0[vout]")
subprocess.run(["ffmpeg","-v","error","-y",*gir,"-filter_complex",";".join(fc),"-map","[vout]","-c:v","libx264","-crf","18","-preset","medium","goruntu.mp4"],check=True)
# ---- zaman eşleme (sorgu zamanı → montaj zamanı) ve parça başları
bas=[]; t=0
for k,a,b,tur in P: bas.append(t); t+=b-a
def mz(ts):
    for (k,a,b,tur),b0 in zip(P,bas):
        if tur=="sorgu" and a<=ts<b: return b0+(ts-a)
    return None
def oku(p,k=2):
    r=subprocess.run(["ffmpeg","-v","error","-i",p,"-f","f32le","-ac",str(k),"-ar",str(SR),"-"],capture_output=True).stdout
    return np.frombuffer(r,np.float32).reshape(-1,k).copy()
def koy(iz,x,t,v=1.0):
    i=int(t*SR); n=min(len(x),N-i)
    if n>0 and i>=0: iz[i:i+n]+=x[:n]*v
# sorgu efektleri: parça parça kopyala
ef_src=oku(S+"/sorgu_sfx/efektler.wav"); efekt=np.zeros((N,2),np.float32)
for (k,a,b,tur),b0 in zip(P,bas):
    if tur=="sorgu":
        x=ef_src[int(a*SR):int(b*SR)].copy(); f=int(0.05*SR); x[:f]*=np.linspace(0,1,f)[:,None]; x[-f:]*=np.linspace(1,0,f)[:,None]; koy(efekt,x,b0)
    if tur=="flas": koy(efekt,oku(S+"/sorgu_sfx/flas.mp3"),b0-0.15,0.55)
sb=bas[-1]
koy(efekt,oku(S+"/sorgu_sfx/logo_vurus.mp3"),sb+0.9,0.8)
koy(efekt,oku(S+"/sorgu_sfx/yazi_ton.mp3"),sb+6.6,0.45)
fr=oku("/home/user/Hasan/bodycam/Assets/Vanta/Ses/Prolog/firtina_dongu.ogg"); fr=np.concatenate([fr]*3)
n=int(5.6*SR); w=fr[:n]*np.clip(np.linspace(0,1.6,n),0,1)[:,None]**1.5; koy(efekt,w,sb+8.4,0.85)
# replikler
R=json.load(open(S+"/sorgu_ses/replikler_tr.json")); dia=np.zeros((N,2),np.float32); konus=np.zeros(N,np.float32); alt=[]
for r in R:
    tm=mz(r["bas"]); koy(dia,oku(S+"/sorgu_ses/"+r["dosya"]),tm,0.95)
    i=int(tm*SR); konus[max(0,i-int(.25*SR)):i+int((r["sure"]+.35)*SR)]=1; alt.append((r["no"],tm,r["sure"]))
k=int(.3*SR); konus=np.convolve(konus,np.ones(k)/k,"same")
# müzik: kesintisiz; flaşlarda öne, konuşmada geri, kapanışta kum rüzgârına teslim
muz=oku("/home/user/Hasan/bodycam/Assets/Vanta/Muzik/Shadow_Protocol.mp3")
if len(muz)<N: muz=np.pad(muz,((0,N-len(muz)),(0,0)))
muz=muz[:N]; zaman=np.arange(N)/SR
flas=np.zeros(N,np.float32)
for (k_,a,b,tur),b0 in zip(P,bas):
    if tur=="flas": flas[int(b0*SR):int((b0+b-a)*SR)]=1
flas=np.convolve(flas,np.ones(int(.4*SR))/int(.4*SR),"same")
kaz=0.34*(1-0.55*konus)*(1+0.6*flas)
kaz*=np.where(zaman>sb+9.0, np.clip(1-(zaman-sb-9.0)/4.5,0,1), 1.0)
muz*=kaz[:,None]
mix=np.clip(efekt+muz+dia,-0.98,0.98).astype(np.float32)
subprocess.run(["ffmpeg","-v","error","-y","-f","f32le","-ar",str(SR),"-ac","2","-i","-","-c:a","pcm_s24le","ses.wav"],input=mix.tobytes())
json.dump(alt,open("alt_montaj.json","w")); print("toplam",round(TOP,2),"tepe",float(np.abs(mix).max()))
