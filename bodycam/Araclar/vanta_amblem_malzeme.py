# VANTA amblemi: yüzeye göre doku setleri (metal tabela, zemin kakma, ekran, vinil folyo). Çıktı: Assets/Vanta/Logo/
import numpy as np, cairosvg, io, sys
from PIL import Image, ImageFilter
N=1024; OUT="/home/user/Hasan/bodycam/Assets/Vanta/Logo/"
s=open("/home/user/Hasan/bodycam/research_notes/Hikaye/logo/VANTA_Amblem_resmi.svg").read()
im=np.asarray(Image.open(io.BytesIO(cairosvg.svg2png(bytestring=s.encode(),output_width=N,output_height=N))).convert("RGB")).astype(np.float32)/255
yy,xx=np.mgrid[0:N,0:N].astype(np.float32); c=N/2; r=np.hypot(xx-c,yy-c)/(N/2)
navy=np.array([0x0B,0x17,0x30])/255; gold=np.array([0xC8,0xA5,0x5A])/255
g=np.clip(((np.linalg.norm(im-navy,axis=2)-np.linalg.norm(im-gold,axis=2))/0.25)*0.5+0.5,0,1)
red=((im[...,0]>0.55)&(im[...,1]<0.3)).astype(np.float32)
alpha=np.clip((1.0-r)*N/2,0,1)            # yumuşak kenar
rng=np.random.default_rng(7)
def blur(a,s): return np.asarray(Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(s))).astype(np.float32)/255
def kaydet(a,ad,mode=None): Image.fromarray((np.clip(a,0,1)*255).astype(np.uint8),mode).save(OUT+ad)
def normal(h,k):
    gx=np.zeros_like(h); gy=np.zeros_like(h); gx[:,1:-1]=h[:,2:]-h[:,:-2]; gy[1:-1,:]=h[2:,:]-h[:-2,:]
    nx=-gx*k; ny=gy*k; l=np.sqrt(nx**2+ny**2+1); return np.dstack([nx/l,ny/l,1/l])*0.5+0.5
gb=blur(g,0.8)
# --- 1) METAL TABELA: fırçalanmış pirinç çizgiler (kabartma) + lacivert emaye zemin
firca=blur(rng.random((N,N)),0)*0; 
fr=np.asarray(Image.fromarray((rng.random((N,8))*255).astype(np.uint8)).resize((N,N),Image.BILINEAR)).astype(np.float32)/255  # yatay fırça izleri
pir=np.array([0.78,0.62,0.34])
col=navy*(1-gb[...,None])+pir*(0.85+0.2*fr[...,None])*gb[...,None]
col=col*(1-red[...,None])+np.array([0.62,0.05,0.10])*red[...,None]
kaydet(np.dstack([col,alpha]),"tabela_renk.png","RGBA")
met=gb; ao=1-0.35*(blur(gb,3)-gb).clip(0,1); smo=0.88*(1-gb)+gb*(0.62+0.12*fr)
kaydet(np.dstack([met,ao,np.zeros_like(met),smo]),"tabela_mask.png","RGBA")
kaydet(normal(blur(gb,1.0)*0.6+ (r>0.93)*0.3,5.0),"tabela_normal.png")
# hale (arkadan duvara vuran LED ışığı): yumuşak halka
hale=np.exp(-((r-0.96)/0.10)**2)*(r<1.6); hale=hale/hale.max()
kaydet(np.dstack([np.ones_like(r)*1.0,np.ones_like(r)*0.93,np.ones_like(r)*0.82,hale]),"hale.png","RGBA")
# --- 2) ZEMİN KAKMA: pirinç şerit + koyu terrazzo
ter=np.array([0.07,0.075,0.085])+0.05*(rng.random((N,N))[...,None]>0.985)+0.02*blur(rng.random((N,N)),1.5)[...,None]
col=ter*(1-gb[...,None])+pir*gb[...,None]; col=col*(1-red[...,None])+np.array([0.5,0.05,0.08])*red[...,None]
kaydet(np.dstack([col,alpha]),"zemin_renk.png","RGBA")
kaydet(np.dstack([gb,np.ones_like(gb),np.zeros_like(gb),0.82*(1-gb)+0.7*gb]),"zemin_mask.png","RGBA")
kaydet(normal(blur(gb,0.6)*0.15,3.0),"zemin_normal.png")
# --- 3) EKRAN: piksel ızgarası + tarama çizgisi, ışıma haritası
pix=(0.75+0.25*((xx%4)>0.9)*((yy%4)>0.9))
scan=0.9+0.1*np.sin(yy*np.pi/3)
e=(navy*1.4*(1-gb[...,None])+np.array([1.0,0.85,0.5])*gb[...,None])*pix[...,None]*scan[...,None]
e=e*(1-red[...,None])+np.array([1,0.1,0.15])*red[...,None]
bg=np.array([0.01,0.02,0.04])
e=e*alpha[...,None]+bg*(1-alpha[...,None])*pix[...,None]
kaydet(e,"ekran_isima.png")
# --- 4) VİNİL FOLYO (araç): tek renk gümüş-gri yansıtıcı, lacivert alan şeffaf (boya görünür) + ince dış halka
vin=np.clip(gb+(r>0.985)*(r<1)*1.0,0,1)*alpha
kaydet(np.dstack([np.ones_like(r)*0.78,np.ones_like(r)*0.79,np.ones_like(r)*0.80,vin]),"vinil_renk.png","RGBA")
print("ok")
