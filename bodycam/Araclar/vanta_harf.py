# VANTA cephe harfleri: fırçalanmış çelik, alfa kesmeli (renk + mask + normal). Çıktı Assets/Vanta/Logo/harf_*.png
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import glob
font='/root/.fonts/Cinzel.ttf'
W,H=4096,640; OUT="/home/user/Hasan/bodycam/Assets/Vanta/Logo/"
im=Image.new("L",(W,H),0); d=ImageDraw.Draw(im)
f=ImageFont.truetype(font,560)
try: f.set_variation_by_name("Black")
except Exception:
    try: f.set_variation_by_axes([900])
    except Exception: pass
txt="VANTA"; sp=260
ws=[d.textbbox((0,0),ch,font=f)[2]-d.textbbox((0,0),ch,font=f)[0] for ch in txt]
tot=sum(ws)+sp*(len(txt)-1); x=(W-tot)/2
for ch,w in zip(txt,ws):
    bb=d.textbbox((0,0),ch,font=f); d.text((x-bb[0],(H-(bb[3]-bb[1]))/2-bb[1]),ch,font=f,fill=255); x+=w+sp
a=np.asarray(im).astype(np.float32)/255
rng=np.random.default_rng(2)
fr=np.asarray(Image.fromarray((rng.random((H,16))*255).astype(np.uint8)).resize((W,H),Image.BILINEAR)).astype(np.float32)/255
col=np.dstack([np.full_like(a,0.62)+0.12*fr,np.full_like(a,0.63)+0.12*fr,np.full_like(a,0.65)+0.12*fr,a])
Image.fromarray((np.clip(col,0,1)*255).astype(np.uint8),"RGBA").save(OUT+"harf_renk.png")
Image.fromarray((np.dstack([np.ones_like(a),np.ones_like(a),np.zeros_like(a),0.55+0.15*fr])*255).astype(np.uint8),"RGBA").save(OUT+"harf_mask.png")
h=np.asarray(Image.fromarray((a*255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(5))).astype(np.float32)/255
gx=np.zeros_like(h); gy=np.zeros_like(h); gx[:,1:-1]=h[:,2:]-h[:,:-2]; gy[1:-1,:]=h[2:,:]-h[:-2,:]
nx=-gx*6; ny=gy*6; l=np.sqrt(nx**2+ny**2+1)
Image.fromarray(((np.dstack([nx/l,ny/l,1/l])*0.5+0.5)*255).astype(np.uint8)).save(OUT+"harf_normal.png")
Image.fromarray((np.clip(col,0,1)*255).astype(np.uint8),"RGBA").resize((1024,160)).save("/tmp/claude-0/-home-user-Hasan/57397860-458e-5bcc-8acd-174b221836c9/scratchpad/harf_onizleme.png")
print("ok", font)
