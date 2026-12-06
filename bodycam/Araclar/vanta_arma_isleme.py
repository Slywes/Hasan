import numpy as np, cairosvg, io
from PIL import Image, ImageFilter
N=1024
src="/home/user/Hasan/bodycam/research_notes/Hikaye/logo/VANTA_Amblem_resmi.svg"
s=open(src).read()
png=cairosvg.svg2png(bytestring=s.encode(),output_width=N,output_height=N)
im=np.asarray(Image.open(io.BytesIO(png)).convert("RGB")).astype(np.float32)/255
yy,xx=np.mgrid[0:N,0:N].astype(np.float32); c=N/2
r=np.hypot(xx-c,yy-c)/(N/2)
navy=np.array([0x0B,0x17,0x30])/255; gold=np.array([0xC8,0xA5,0x5A])/255
# altın iplik maskesi (amblem çizgileri) ve kırmızı
d_gold=np.linalg.norm(im-gold,axis=2); d_navy=np.linalg.norm(im-navy,axis=2)
g=np.clip((d_navy-d_gold)/0.25*0.5+0.5,0,1)          # 1 = altın iplik
red=((im[...,0]>0.55)&(im[...,1]<0.3)).astype(np.float32)
# yuvarlak arma: iç alan r<0.90, merrow kenar 0.90–1.0
R0=0.895
inside=(r<R0).astype(np.float32); edge=((r>=R0)&(r<1.0)).astype(np.float32)
alpha=(r<1.0).astype(np.float32)
# iplik desenleri
rng=np.random.default_rng(3)
n1=np.asarray(Image.fromarray((rng.random((N//4,N//4))*255).astype(np.uint8)).resize((N,N),Image.BICUBIC)).astype(np.float32)/255
saten=0.5+0.5*np.sin((xx+yy)*0.9+n1*3)              # altın: çapraz saten iplik
dolgu=0.5+0.5*np.sin((xx-yy*0.35)*1.6)*np.sin(yy*0.55)# lacivert zemin: dolgu dikişi
ang=np.arctan2(yy-c,xx-c)
merrow=0.5+0.5*np.sin(ang*N*0.55)                   # kenar: radyal sarma iplik
# yükseklik
h=inside*(0.25+0.12*dolgu)
gm=np.asarray(Image.fromarray((g*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))).astype(np.float32)/255
h=h+inside*gm*(0.35+0.25*saten)
rr=(r-R0)/(1-R0); bump=np.sqrt(np.clip(1-(2*rr-1)**2,0,1))
h=h+edge*(0.55+0.45*bump)*(0.8+0.2*merrow)
h=np.asarray(Image.fromarray((np.clip(h,0,1)*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.7))).astype(np.float32)/255
# renk
col=navy[None,None,:]*(0.85+0.25*dolgu[...,None])
gcol=gold[None,None,:]*(0.78+0.4*saten[...,None])
col=col*(1-gm[...,None])+gcol*gm[...,None]
rc=np.array([0.70,0.06,0.13]); col=col*(1-red[...,None])+rc*(0.8+0.3*saten[...,None])*red[...,None]
ecol=gold*(0.7+0.45*merrow[...,None])*(0.75+0.25*bump[...,None])
col=col*inside[...,None]+ecol*edge[...,None]
col=np.clip(col*(0.92+0.16*n1[...,None]),0,1)
out=np.dstack([col,alpha]); Image.fromarray((out*255).astype(np.uint8),"RGBA").save("arma_renk.png")
# normal (OpenGL, Unity)
gx=np.zeros_like(h); gy=np.zeros_like(h)
gx[:,1:-1]=(h[:,2:]-h[:,:-2]); gy[1:-1,:]=(h[2:,:]-h[:-2,:])
k=6.0; nx=-gx*k; ny=gy*k; nz=np.ones_like(h); l=np.sqrt(nx**2+ny**2+nz**2)
nm=np.dstack([nx/l,ny/l,nz/l])*0.5+0.5
Image.fromarray((nm*255).astype(np.uint8)).save("arma_normal.png")
Image.fromarray((out*255).astype(np.uint8),"RGBA").crop((300,250,724,600)).resize((848,700)).save("onizleme_yakin.png")
print("ok")
