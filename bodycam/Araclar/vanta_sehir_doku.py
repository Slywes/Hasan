# Karşı kıyı şehir silueti için pencere dokusu: 12 m × 12 m karo (8 sütun × 4 kat). renk + ışıma.
import numpy as np
from PIL import Image
N=512; rng=np.random.default_rng(4); OUT="/home/user/Hasan/bodycam/Assets/Vanta/Dokular/"
col=np.zeros((N,N,3),np.float32)+np.array([0.16,0.16,0.17]); em=np.zeros((N,N,3),np.float32)
cw=N//8; fh=N//4
for r in range(4):
    for c in range(8):
        x0=c*cw+int(cw*0.14); x1=(c+1)*cw-int(cw*0.14); y0=r*fh+int(fh*0.22); y1=(r+1)*fh-int(fh*0.12)
        col[y0:y1,x0:x1]=[0.05,0.06,0.07]
        p=rng.random()
        if p<0.32: e=np.array([1.0,0.72,0.42])*(0.6+0.4*rng.random())     # sıcak ev ışığı
        elif p<0.42: e=np.array([0.75,0.85,1.0])*(0.5+0.5*rng.random())   # ofis floresanı
        else: e=None
        if e is not None:
            em[y0:y1,x0:x1]=e; col[y0:y1,x0:x1]=e*0.4
            if rng.random()<0.4: em[y0:y1,x0+(x1-x0)//2:x1]*=0.35        # perde
Image.fromarray((np.clip(col,0,1)*255).astype(np.uint8)).save(OUT+"sehir_renk.png")
Image.fromarray((np.clip(em,0,1)*255).astype(np.uint8)).save(OUT+"sehir_isima.png")
print("ok")
