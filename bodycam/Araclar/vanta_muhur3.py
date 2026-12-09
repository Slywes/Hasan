import math, cairosvg
C=500
def P(r,a): a=math.radians(a); return C+r*math.cos(a), C+r*math.sin(a)
def f(x): return f"{x:.2f}"
def yildiz(cx,cy,r,ri):
    return " ".join(f"{f(cx+(r if k%2==0 else ri)*math.cos(math.radians(-90+k*36)))},{f(cy+(r if k%2==0 else ri)*math.sin(math.radians(-90+k*36)))}" for k in range(10))
def yaprak(x,y,ang,L,W):
    a=math.radians(ang); ux,uy=math.cos(a),math.sin(a); vx,vy=-uy,ux; mx,my=x+ux*L*0.45,y+uy*L*0.45; tx,ty=x+ux*L,y+uy*L
    return f"M{f(x)},{f(y)} C{f(mx+vx*W)},{f(my+vy*W)} {f(tx+vx*W*0.2)},{f(ty+vy*W*0.2)} {f(tx)},{f(ty)} C{f(tx-vx*W*0.2)},{f(ty-vy*W*0.2)} {f(mx-vx*W)},{f(my-vy*W)} {f(x)},{f(y)}Z"
def dal(taraf,renk):
    out=[]; r=262; bas,son=(118,218) if taraf<0 else (62,-38); n=11
    pts=[P(r,bas+(son-bas)*i/n) for i in range(n+1)]
    out.append(f'<path d="M{f(pts[0][0])},{f(pts[0][1])} A{r},{r} 0 0 {1 if taraf<0 else 0} {f(pts[-1][0])},{f(pts[-1][1])}" fill="none" stroke="{renk}" stroke-width="3"/>')
    for i in range(1,n+1):
        t=bas+(son-bas)*i/n; x,y=P(r,t); ilerle=t+(90 if taraf<0 else -90); L=30-i*0.9; W=8.5-i*0.25
        for s in (-1,1): out.append(f'<path d="{yaprak(x,y,ilerle+s*42,L,W)}" fill="{renk}"/>')
    return "".join(out)
def muhur(zemin,renk,vurgu,ad):
    s=f'''<svg xmlns="http://www.w3.org/2000/svg" width="1000" height="1000" viewBox="0 0 1000 1000">
<defs>
 <path id="ust" d="M {f(P(382,155)[0])},{f(P(382,155)[1])} A 382 382 0 1 1 {f(P(382,25)[0])},{f(P(382,25)[1])}"/>
 <path id="alt" d="M {f(P(408,147)[0])},{f(P(408,147)[1])} A 408 408 0 0 0 {f(P(408,33)[0])},{f(P(408,33)[1])}"/>
</defs>
<circle cx="500" cy="500" r="490" fill="{renk}"/>
<circle cx="500" cy="500" r="478" fill="{zemin}"/>
<circle cx="500" cy="500" r="466" fill="none" stroke="{renk}" stroke-width="3"/>
<circle cx="500" cy="500" r="322" fill="none" stroke="{renk}" stroke-width="8"/>
<circle cx="500" cy="500" r="308" fill="none" stroke="{renk}" stroke-width="2"/>
<text font-family="Cinzel" font-weight="700" font-size="42" fill="{renk}" letter-spacing="4"><textPath href="#ust" startOffset="50%" text-anchor="middle">VANGUARD ARMED TACTICAL RESPONSE AGENCY</textPath></text>
<text font-family="Cinzel" font-weight="700" font-size="30" fill="{renk}" letter-spacing="10"><textPath href="#alt" startOffset="50%" text-anchor="middle">INDEPENDENT · INTERNATIONAL</textPath></text>
<polygon points="{yildiz(*P(395,153),13,5.2)}" fill="{renk}"/><polygon points="{yildiz(*P(395,27),13,5.2)}" fill="{renk}"/>
{dal(-1,renk)}{dal(1,renk)}
<!-- kalkan -->
<path d="M392,330 L608,330 L608,500 C608,580 556,628 500,656 C444,628 392,580 392,500 Z" fill="{renk}"/>
<path d="M404,342 L596,342 L596,498 C596,571 549,614 500,641 C451,614 404,571 404,498 Z" fill="{zemin}"/>
<!-- meridyen yarım küre (kalkan içinde, ince) -->
<g fill="none" stroke="{renk}" stroke-width="2" opacity="0.55">
 <circle cx="500" cy="470" r="78"/><ellipse cx="500" cy="470" rx="40" ry="78"/><line x1="422" y1="470" x2="578" y2="470"/><line x1="432" y1="431" x2="568" y2="431"/><line x1="432" y1="509" x2="568" y2="509"/>
</g>
<!-- mızrak ucu V: keskin geometrik -->
<path d="M430,372 L474,372 L500,470 L526,372 L570,372 L500,604 Z" fill="{renk}"/>
<path d="M484,372 L516,372 L500,432 Z" fill="{zemin}"/>
<rect x="497.5" y="342" width="5" height="299" fill="{vurgu}"/>
<!-- üst: üç yıldız + VANTA -->
<polygon points="{yildiz(458,300,8,3.2)}" fill="{renk}"/><polygon points="{yildiz(500,294,10,4)}" fill="{renk}"/><polygon points="{yildiz(542,300,8,3.2)}" fill="{renk}"/>
<text x="500" y="266" text-anchor="middle" font-family="Cinzel" font-weight="900" font-size="46" letter-spacing="12" fill="{renk}">VANTA</text>
<!-- slogan şeridi: düz, temiz -->
<rect x="360" y="690" width="280" height="44" fill="{renk}"/>
<polygon points="360,690 330,712 360,734" fill="{renk}"/><polygon points="640,690 670,712 640,734" fill="{renk}"/>
<text x="500" y="721" text-anchor="middle" font-family="Cinzel" font-weight="900" font-size="24" letter-spacing="5" fill="{zemin}">NULLI SUBDITUS</text>
<text x="500" y="776" text-anchor="middle" font-family="Cinzel" font-weight="700" font-size="20" letter-spacing="9" fill="{renk}">EST · MMXII</text>
</svg>'''
    open(f"logo/muhur3_{ad}.svg","w").write(s)
    cairosvg.svg2png(bytestring=s.encode(),write_to=f"logo/muhur3_{ad}.png",output_width=1600,output_height=1600)
muhur("#0b1730","#c8a55a","#c8102e","lacivert_altin")
muhur("#0a0a0b","#d6d8db","#c8102e","siyah_gumus")
muhur("#f4f2ee","#0b1730","#c8102e","beyaz_lacivert")
from PIL import Image
ims=[Image.open(f"logo/muhur3_{a}.png") for a in ("lacivert_altin","siyah_gumus","beyaz_lacivert")]
s=Image.new("RGB",(1600*3+80,1640),(30,30,32))
for i,im in enumerate(ims): s.paste(im,(20+i*1620,20),im)
s.resize((2440,820)).save("muhur3.jpg",quality=92)
