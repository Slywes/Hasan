import math, sys, cairosvg
C=500
def P(r,a): a=math.radians(a); return C+r*math.cos(a), C+r*math.sin(a)
def f(x): return f"{x:.2f}"
def yildiz(cx,cy,r,ri=None,n=5,rot=-90):
    ri=ri or r*0.4; pts=[]
    for k in range(n*2):
        rr=r if k%2==0 else ri; a=math.radians(rot+k*180/n); pts.append(f"{f(cx+rr*math.cos(a))},{f(cy+rr*math.sin(a))}")
    return " ".join(pts)
def yaprak(cx,cy,ang,L,W):
    # simetrik yaprak: iki kuadratik eğri
    a=math.radians(ang); ux,uy=math.cos(a),math.sin(a); vx,vy=-uy,ux
    tx,ty=cx+ux*L,cy+uy*L; mx,my=cx+ux*L*0.5,cy+uy*L*0.5
    return f"M{f(cx)},{f(cy)} Q{f(mx+vx*W)},{f(my+vy*W)} {f(tx)},{f(ty)} Q{f(mx-vx*W)},{f(my-vy*W)} {f(cx)},{f(cy)}Z"
def celenk(taraf):
    out=[]; r=300
    a0,a1=(122,236) if taraf<0 else (58,-56)
    n=15
    pth=[]
    for i in range(n+1):
        t=a0+(a1-a0)*i/n; x,y=P(r,t); pth.append((x,y))
    d="M"+" L".join(f"{f(x)},{f(y)}" for x,y in pth)
    out.append(f'<path d="{d}" fill="none" stroke="url(#altin)" stroke-width="3.2"/>')
    for i in range(1,n+1):
        t=a0+(a1-a0)*i/n; x,y=P(r,t)
        teg=t+(90 if taraf<0 else -90)  # dal ilerleme yönü
        boy=34-i*0.9; gen=9.5-i*0.22
        for s in (-1,1):
            out.append(f'<path d="{yaprak(x,y,teg+s*38,boy,gen)}" fill="url(#altin)" stroke="#5a4520" stroke-width="0.7"/>')
        if i%3==0: bx,by=P(r-14,t+ (2 if taraf<0 else -2)); out.append(f'<circle cx="{f(bx)}" cy="{f(by)}" r="4.2" fill="url(#altin)" stroke="#5a4520" stroke-width="0.6"/>')
    return "".join(out)
def kanat(taraf):
    out=[]; ox,oy=C+taraf*58,C-50
    for i in range(7):
        ang=(-35+i*14)*(1 if taraf>0 else -1); L=150-i*12
        a=math.radians(ang if taraf>0 else 180+ang*-1)
        a=math.radians((-25+i*13)) ; 
        ux=math.cos(a)*taraf; uy=math.sin(a)
        x0,y0=ox,oy+i*13; x1,y1=x0+ux*L,y0+uy*L*0.55-20+i*6
        w=11
        out.append(f'<path d="M{f(x0)},{f(y0-w)} Q{f((x0+x1)/2)},{f((y0+y1)/2-w*1.6)} {f(x1)},{f(y1)} Q{f((x0+x1)/2)},{f((y0+y1)/2+w*0.6)} {f(x0)},{f(y0+w)}Z" fill="url(#altin)" stroke="#4d3a18" stroke-width="1"/>')
    return "".join(out)
def svg(zemin1,zemin2,ad):
    # boncuk çerçeve
    boncuk="".join(f'<circle cx="{f(P(476,a)[0])}" cy="{f(P(476,a)[1])}" r="5.2" fill="url(#altin)"/>' for a in [i*3 for i in range(120)])
    isin="".join(f'<polygon points="{f(C)},{f(C)} {f(P(255,a-1.6)[0])},{f(P(255,a-1.6)[1])} {f(P(255,a+1.6)[0])},{f(P(255,a+1.6)[1])}" fill="url(#altinSoluk)"/>' for a in range(0,360,6))
    yildizlar="".join(f'<polygon points="{yildiz(*P(205,a),10,4.2)}" fill="url(#altin)"/>' for a in [-90+k*18 for k in range(-2,3)])
    kalkan="M430,395 L570,395 L570,520 Q570,585 500,618 Q430,585 430,520 Z"
    kalkanIc="M441,406 L559,406 L559,519 Q559,575 500,605 Q441,575 441,519 Z"
    globe=[]
    for k in (18,36,54): globe.append(f'<ellipse cx="500" cy="500" rx="{k}" ry="70" fill="none" stroke="url(#altinSoluk)" stroke-width="1.4"/>')
    for yy in (-35,0,35): w=math.sqrt(max(0,70**2-yy**2))*0.83; globe.append(f'<line x1="{f(500-w)}" y1="{500+yy}" x2="{f(500+w)}" y2="{500+yy}" stroke="url(#altinSoluk)" stroke-width="1.4"/>')
    globe.append('<circle cx="500" cy="500" r="58" fill="none" stroke="url(#altinSoluk)" stroke-width="1.6"/>')
    v='M462,430 L486,430 L500,478 L514,430 L538,430 L500,560 Z'
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="1000" height="1000" viewBox="0 0 1000 1000">
<defs>
 <linearGradient id="altin" x1="0" y1="0" x2="1" y2="1">
  <stop offset="0" stop-color="#f6e3a8"/><stop offset="0.3" stop-color="#d4af5f"/><stop offset="0.55" stop-color="#8f6d2e"/><stop offset="0.75" stop-color="#e2c27a"/><stop offset="1" stop-color="#7a5a24"/></linearGradient>
 <linearGradient id="altinSoluk" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#c9a85e" stop-opacity="0.55"/><stop offset="1" stop-color="#7a5a24" stop-opacity="0.35"/></linearGradient>
 <radialGradient id="zemin" cx="0.5" cy="0.42" r="0.65"><stop offset="0" stop-color="{zemin1}"/><stop offset="1" stop-color="{zemin2}"/></radialGradient>
 <radialGradient id="ic" cx="0.5" cy="0.4" r="0.6"><stop offset="0" stop-color="{zemin1}"/><stop offset="1" stop-color="{zemin2}"/></radialGradient>
 <linearGradient id="kirmizi" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#e0213f"/><stop offset="1" stop-color="#8e0c22"/></linearGradient>
 <path id="ust" d="M {f(P(382,152)[0])},{f(P(382,152)[1])} A 382 382 0 1 1 {f(P(382,28)[0])},{f(P(382,28)[1])}"/>
 <path id="alt" d="M {f(P(408,148)[0])},{f(P(408,148)[1])} A 408 408 0 0 0 {f(P(408,32)[0])},{f(P(408,32)[1])}"/>
 <filter id="golge" x="-10%" y="-10%" width="120%" height="120%"><feDropShadow dx="0" dy="3" stdDeviation="3" flood-color="#000" flood-opacity="0.55"/></filter>
</defs>
<circle cx="500" cy="500" r="492" fill="url(#altin)"/>
<circle cx="500" cy="500" r="484" fill="#2a2010"/>
{boncuk}
<circle cx="500" cy="500" r="465" fill="url(#altin)"/>
<circle cx="500" cy="500" r="458" fill="url(#zemin)"/>
<circle cx="500" cy="500" r="445" fill="none" stroke="url(#altin)" stroke-width="2"/>
<circle cx="500" cy="500" r="330" fill="url(#altin)"/>
<circle cx="500" cy="500" r="322" fill="url(#ic)"/>
<circle cx="500" cy="500" r="314" fill="none" stroke="url(#altin)" stroke-width="1.5"/>
<text font-family="Cinzel" font-weight="900" font-size="40" fill="url(#altin)" letter-spacing="3" filter="url(#golge)"><textPath href="#ust" startOffset="50%" text-anchor="middle">VANGUARD ARMED TACTICAL RESPONSE AGENCY</textPath></text>
<text font-family="Cinzel" font-weight="700" font-size="30" fill="url(#altin)" letter-spacing="8" filter="url(#golge)"><textPath href="#alt" startOffset="50%" text-anchor="middle">INDEPENDENT · INTERNATIONAL</textPath></text>
<polygon points="{yildiz(*P(392,150),14,5.6)}" fill="url(#altin)"/><polygon points="{yildiz(*P(392,30),14,5.6)}" fill="url(#altin)"/>
{isin}
<circle cx="500" cy="500" r="232" fill="url(#ic)" opacity="0.82"/>
{celenk(-1)}{celenk(1)}
{yildizlar}
<g filter="url(#golge)">{kanat(-1)}{kanat(1)}</g>
<g filter="url(#golge)"><path d="{kalkan}" fill="url(#altin)"/><path d="{kalkanIc}" fill="url(#ic)"/></g>
{''.join(globe)}
<path d="{v}" fill="url(#altin)" stroke="#4d3a18" stroke-width="1.2" filter="url(#golge)"/>
<rect x="497" y="388" width="6" height="225" fill="url(#kirmizi)"/>
<text x="500" y="365" text-anchor="middle" font-family="Cinzel" font-weight="900" font-size="64" letter-spacing="10" fill="url(#altin)" filter="url(#golge)">VANTA</text>
<g filter="url(#golge)">
 <path d="M340,660 Q500,700 660,660 L668,700 Q500,742 332,700 Z" fill="url(#altin)"/>
 <path d="M340,660 L300,672 L318,690 L300,710 L332,700 Z" fill="#8f6d2e"/><path d="M660,660 L700,672 L682,690 L700,710 L668,700 Z" fill="#8f6d2e"/>
</g>
<path id="kurdele" d="M352,692 Q500,728 648,692" fill="none"/>
<text font-family="Cinzel" font-weight="900" font-size="27" letter-spacing="5" fill="{zemin2}"><textPath href="#kurdele" startOffset="50%" text-anchor="middle">NULLI SUBDITUS</textPath></text>
<text x="500" y="782" text-anchor="middle" font-family="Cinzel" font-weight="700" font-size="22" letter-spacing="8" fill="url(#altin)">EST · MMXII</text>
</svg>'''
for z1,z2,ad in [("#18284a","#070d1c","lacivert"),("#1c1c1f","#050506","siyah")]:
    s=svg(z1,z2,ad); open(f"logo/muhur2_{ad}.svg","w").write(s)
    cairosvg.svg2png(bytestring=s.encode(),write_to=f"logo/muhur2_{ad}.png",output_width=1600,output_height=1600)
print("ok")
