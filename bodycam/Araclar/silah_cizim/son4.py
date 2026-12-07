# Profesyonel cel boyama: palet bölgeleri + 4 ton (serin gölge / sıcak ışık) + yerel renkli çizgiler + koyu dış hat + arkada yumuşak parlama
import sys,numpy as np
from PIL import Image, ImageFilter
sys.path.insert(0,'.'); from palet import PALET
def oku(p): return np.asarray(Image.open(p).convert('RGBA')).astype(float)/255
cz,tn,rk=oku(sys.argv[1]),oku(sys.argv[2]),oku(sys.argv[3]); cikti=sys.argv[4]
H,W=tn.shape[:2]; P=48
def pad(a): z=np.zeros((H+2*P,W+2*P)+a.shape[2:]); z[P:P+H,P:P+W]=a; return z
cz,tn,rk=pad(cz),pad(tn),pad(rk)
mask=np.clip(np.maximum(tn[...,3],rk[...,3]),0,1); ton=tn[...,0]
cizgi=cz[...,:3].max(-1)*cz[...,3]
# 1) renk bölgeleri: en yakın palet rengi + ufak gürültü temizliği
Pa=np.array(list(PALET.values()))
rgb=rk[...,:3]; k=((rgb[...,None,:]-Pa)**2).sum(-1).argmin(-1).astype(np.uint8)
k=np.asarray(Image.fromarray(k*25).filter(ImageFilter.ModeFilter(5)))//25
taban=Pa[np.clip(k,0,len(Pa)-1)]
# 2) tonlar
serin=np.array([0.16,0.19,0.32]); sicak=np.array([1.0,0.93,0.80])
b=np.select([ton<0.3,ton<0.72,ton<0.92],[0,1,2],3)
renk=np.empty_like(taban)
for i,(c,ka,km) in enumerate([(0.58,serin,0.30),(0.82,serin,0.10),(1.0,None,0),(1.0,sicak,0.30)]):
    s=b==i; t=taban[s]*c
    if ka is not None: t=t*(1-km)+ka*km
    renk[s]=t
# yumuşak kenar: bantlar arası 1px yumuşatma
renk=np.asarray(Image.fromarray((np.clip(renk,0,1)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.6))).astype(float)/255
# 3) çizgiler: yerel rengin koyusu
koyu=taban*0.38+np.array([0.04,0.03,0.05])
renk=renk*(1-cizgi[...,None]*0.9)+koyu*cizgi[...,None]*0.9
# 4) dış hat: maskenin iç halkası
m8=Image.fromarray((mask*255).astype(np.uint8))
ic=np.asarray(m8.filter(ImageFilter.MinFilter(5))).astype(float)/255
hat=np.clip(mask-ic,0,1)
renk=renk*(1-hat[...,None])+np.array([0.09,0.08,0.10])*hat[...,None]
# 5) arkada parlama (glow)
g=np.asarray(m8.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(14))).astype(float)/255
ga=np.clip(g*0.55,0,1)
A=mask+ga*(1-mask)
C=(renk*mask[...,None]+sicak*(ga*(1-mask))[...,None])/np.maximum(A,1e-4)[...,None]
o=np.dstack([np.clip(C,0,1),A])
ys,xs=np.where(A>0.01); o=o[ys.min():ys.max()+1,xs.min():xs.max()+1]
Image.fromarray((o*255).astype(np.uint8)).save(cikti)
