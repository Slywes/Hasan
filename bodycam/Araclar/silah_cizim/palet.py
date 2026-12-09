# Dokuyu düzenli palete oturt: bulanıklaştır, en yakın palet rengine eşle, küçük adacıkları temizle
import sys,numpy as np
from PIL import Image, ImageFilter
PALET={'metal':(0.34,0.37,0.43),'polimer':(0.22,0.22,0.25),'celik':(0.60,0.63,0.68),'kum':(0.78,0.65,0.46),
 'ahsap':(0.62,0.38,0.21),'ahsapkoyu':(0.42,0.25,0.14),'pirinc':(0.86,0.67,0.33),'zeytin':(0.42,0.45,0.32),'kirmizi':(0.74,0.24,0.19)}
def ana():
    ad=list(PALET); P=np.array([PALET[k] for k in ad])
    izin=sys.argv[3].split(',') if len(sys.argv)>3 else ad
    idx=[ad.index(k) for k in izin]; Pi=P[idx]
    im=Image.open(sys.argv[1]).convert('RGB'); im=im.resize((512,512*im.height//im.width))
    im=im.filter(ImageFilter.MedianFilter(9)).filter(ImageFilter.GaussianBlur(3))
    a=np.asarray(im).astype(float)/255
    # parlaklığa göre esnek: dokular koyu, palet de görece; değeri normalize et
    v=a.mean(-1,keepdims=True); a2=a/np.maximum(v.mean(),1e-3)*0.38
    d=((a2[:,:,None,:]-Pi[None,None])**2*np.array([1,1.3,1])).sum(-1)
    k=d.argmin(-1).astype(np.uint8)
    km=Image.fromarray(k*20).filter(ImageFilter.ModeFilter(11)).filter(ImageFilter.ModeFilter(7))
    k=(np.asarray(km)//20).clip(0,len(Pi)-1)
    Image.fromarray((Pi[k]*255).astype(np.uint8)).save(sys.argv[2])
    print('palet',sys.argv[1].split('/')[-1],{izin[i]:round(float((k==i).mean()),2) for i in range(len(Pi))})
if __name__=='__main__': ana()
