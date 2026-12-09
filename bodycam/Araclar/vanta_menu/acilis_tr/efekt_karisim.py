import numpy as np, subprocess, json
SR=48000; T=51.0; N=int(SR*T)
def oku(p,kanal=2):
    r=subprocess.run(["ffmpeg","-v","error","-i",p,"-f","f32le","-ac",str(kanal),"-ar",str(SR),"-"],capture_output=True).stdout
    return np.frombuffer(r,np.float32).reshape(-1,kanal).copy()
def koy(iz,x,t,v=1.0,fi=0.0,fo=0.0):
    i=int(t*SR); x=x*v; n=min(len(x),N-i)
    if n<=0: return
    x=x[:n].copy()
    if fi>0: k=min(n,int(fi*SR)); x[:k]*=np.linspace(0,1,k)[:,None]
    if fo>0: k=min(n,int(fo*SR)); x[-k:]*=np.linspace(1,0,k)[:,None]
    iz[i:i+n]+=x
efekt=np.zeros((N,2),np.float32)
lam=oku("lamba.mp3"); dong=np.concatenate([lam]*6)[:N]; koy(efekt,dong,0,0.16,2.5,1.5)
for ad,t,v in [("adim_bot",3.0,0.55),("sandalye_otur",6.8,0.6),("kelepce",9.4,0.35),("nefes",15.2,0.45),("kapi",16.5,0.7),
               ("adim_kundura",17.9,0.5),("sandalye_ikinci",20.2,0.5),("dosya",30.9,0.55),("kelepce",32.6,0.3),("kayit_bip",42.7,0.4),("saat",43.0,0.55)]:
    koy(efekt,oku(ad+".mp3"),t,v,0.02,0.15)
# replikler (geçici yapay zekâ sesi) — mono → iki kanal
R=json.load(open("/home/user/Hasan/bodycam/Assets/Vanta/Ses/Acilis/replikler.json"))
diyalog=np.zeros((N,2),np.float32)
for r in R: koy(diyalog,oku("/home/user/Hasan/bodycam/Assets/Vanta/Ses/Acilis/"+r["dosya"].replace(".mp3",".wav")),r["bas"],0.95)
# müzik: konuşma anlarında kısılır (yan zincir), sonda söner
muz=oku("/home/user/Hasan/bodycam/Assets/Vanta/Muzik/Shadow_Protocol.mp3")[:N]
if len(muz)<N: muz=np.pad(muz,((0,N-len(muz)),(0,0)))
konusma=np.zeros(N,np.float32)
for r in R: i=int(r["bas"]*SR); konusma[max(0,i-int(0.25*SR)):i+int((r["sure"]+0.35)*SR)]=1
k=int(0.3*SR); konusma=np.convolve(konusma,np.ones(k)/k,"same")
kazanc=0.34*(1-0.55*konusma)
kazanc*=np.clip((T-np.arange(N)/SR)/2.5,0,1)   # son 2,5 sn söner
muz*=kazanc[:,None]
def yaz(ad,x):
    x=np.clip(x,-0.98,0.98).astype(np.float32)
    subprocess.run(["ffmpeg","-v","error","-y","-f","f32le","-ar",str(SR),"-ac","2","-i","-","-c:a","pcm_s24le",ad],input=x.tobytes())
yaz("efektler.wav",efekt); yaz("muzik_kisik.wav",muz)
yaz("sesli_repliksiz.wav",efekt+muz)
yaz("sesli_gecici_replik.wav",efekt+muz+diyalog)
print("tepe", float(np.abs(efekt+muz+diyalog).max()))
