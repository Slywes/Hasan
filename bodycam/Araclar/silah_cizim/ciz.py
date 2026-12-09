import bpy, sys, mathutils, math
argv=sys.argv[sys.argv.index('--')+1:]; yol, cikti = argv[0], argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
if yol.endswith('.glb'): bpy.ops.import_scene.gltf(filepath=yol)
else: bpy.ops.import_scene.fbx(filepath=yol)
KOL=('arm','hand','glove','sleeve','skin','body','camera')
for o in list(bpy.data.objects):
    if o.type=='MESH':
        mats=[ (m.name.lower() if m else '') for m in o.data.materials]
        if any(k in o.name.lower() for k in KOL) or any(any(k in m for k in KOL) for m in mats): bpy.data.objects.remove(o)
    elif o.type not in ('ARMATURE','EMPTY'): bpy.data.objects.remove(o)
import os as _o
for o in list(bpy.data.objects):
    if any(h and h in o.name for h in _o.environ.get('HARIC','').split(',')): bpy.data.objects.remove(o)
ms=[o for o in bpy.data.objects if o.type=='MESH']
print('MESH', [o.name for o in ms])
import numpy as np
for o in ms:
    for m in list(o.modifiers):
        if m.type=='ARMATURE': o.modifiers.remove(m)
    mw=o.matrix_world.copy(); o.parent=None; o.matrix_world=mw
for o in list(bpy.data.objects):
    if o.type!='MESH': bpy.data.objects.remove(o)
bpy.context.view_layer.update()
pts=np.array([tuple(o.matrix_world@v.co) for o in ms for v in o.data.vertices])
c=pts.mean(0); w,V=np.linalg.eigh(np.cov((pts-c).T))
R=mathutils.Matrix([list(V[:,2]),list(V[:,0]),list(V[:,1])])  # satirlar: uzun->X, en kisa->Y, orta->Z
if R.determinant()<0: R[2]=-R[2]
T=R.to_4x4()@mathutils.Matrix.Translation(-mathutils.Vector(c))
F=[float(x) for x in (argv[3] if len(argv)>3 else '1,1').split(',')]
S=mathutils.Matrix.Diagonal((F[0],1,F[1],1))
if F[0]*F[1]<0: S=mathutils.Matrix.Diagonal((F[0],-1,F[1],1))
ROT=mathutils.Matrix.Rotation(math.radians(float(argv[4]) if len(argv)>4 else 0),4,'Y')
for o in ms: o.matrix_world=ROT@S@T@o.matrix_world
bpy.context.view_layer.update()
pts=np.array([tuple(o.matrix_world@v.co) for o in ms for v in o.data.vertices])
mn=mathutils.Vector(pts.min(0)); mx=mathutils.Vector(pts.max(0)); boy=mx-mn; mer=(mn+mx)/2
print('BOY',tuple(round(x,3) for x in boy))
ax=[1,2,0]; bak=1
sc=bpy.context.scene; sc.render.engine='CYCLES'; sc.cycles.samples=8 if not (len(argv)>5 and argv[5]=='ton') else 48; sc.cycles.device='CPU'
sc.render.film_transparent=True; sc.render.resolution_x=1000; sc.render.resolution_y=int(1000*boy[2]/boy[0])+40
sc.render.use_freestyle=True; sc.render.line_thickness_mode='ABSOLUTE'; sc.render.line_thickness=float(argv[2]) if len(argv)>2 else 3.0
fs=sc.view_layers[0].freestyle_settings; fs.crease_angle=math.radians(118)
ls=fs.linesets[0]; ls.select_by_visibility=True
ls.select_silhouette=True; ls.select_external_contour=True; ls.select_border=True; ls.select_crease=True; ls.select_material_boundary=True
st=bpy.data.linestyles.new('L'); ls.linestyle=st; st.color=(1,1,1); st.thickness=float(argv[2]); st.caps='ROUND'; st.chaining='PLAIN'
st.use_same_object=True
mat=bpy.data.materials.new('dolgu'); mat.use_nodes=True; nt=mat.node_tree; nt.nodes.clear()
em=nt.nodes.new('ShaderNodeEmission'); em.inputs[0].default_value=(0,0,0,1); em.inputs[1].default_value=1
tr=nt.nodes.new('ShaderNodeBsdfTransparent'); mx_=nt.nodes.new('ShaderNodeMixShader'); mx_.inputs[0].default_value=0.0
out=nt.nodes.new('ShaderNodeOutputMaterial')
nt.links.new(em.outputs[0],mx_.inputs[1]); nt.links.new(tr.outputs[0],mx_.inputs[2]); nt.links.new(mx_.outputs[0],out.inputs[0])
TON=len(argv)>5 and argv[5]=='ton'
if TON:
    sc.render.use_freestyle=False
    nt.nodes.clear()
    g=nt.nodes.new('ShaderNodeNewGeometry'); dp=nt.nodes.new('ShaderNodeVectorMath'); dp.operation='DOT_PRODUCT'
    L=mathutils.Vector((-0.35,-0.6,0.72)).normalized(); dp.inputs[1].default_value=L
    rp=nt.nodes.new('ShaderNodeValToRGB'); r=rp.color_ramp; r.interpolation='CONSTANT'
    r.elements[0].position=0; r.elements[0].color=(0.0,0,0,1); r.elements[1].position=0.45; r.elements[1].color=(0.33,0.33,0.33,1)
    e=r.elements.new(0.74); e.color=(0.66,0.66,0.66,1); e=r.elements.new(0.92); e.color=(1,1,1,1)
    em=nt.nodes.new('ShaderNodeEmission'); out=nt.nodes.new('ShaderNodeOutputMaterial')
    ao=nt.nodes.new('ShaderNodeAmbientOcclusion'); ao.inputs['Distance'].default_value=boy[0]*0.03; ao.samples=16
    mt=nt.nodes.new('ShaderNodeMath'); mt.operation='MULTIPLY'
    pw=nt.nodes.new('ShaderNodeMath'); pw.operation='POWER'; pw.inputs[1].default_value=1.6
    nt.links.new(ao.outputs['AO'],pw.inputs[0])
    bv=nt.nodes.new('ShaderNodeBevel'); bv.samples=12; bv.inputs['Radius'].default_value=boy[0]*float(argv[6] if len(argv)>6 else 0.006); nt.links.new(bv.outputs[0],dp.inputs[0]); nt.links.new(dp.outputs['Value'],mt.inputs[0]); nt.links.new(pw.outputs[0],mt.inputs[1]); nt.links.new(mt.outputs[0],rp.inputs[0]); nt.links.new(rp.outputs[0],em.inputs[0]); nt.links.new(em.outputs[0],out.inputs[0])
RENK=len(argv)>5 and argv[5]=='renk'
if RENK:
    import os,glob,numpy as np,sys as _s
    _s.path.insert(0,os.path.dirname(os.path.abspath(__file__)) if '__file__' in dir() else '.')
    PALET={'metal':(0.34,0.37,0.43),'polimer':(0.22,0.22,0.25),'celik':(0.60,0.63,0.68),'kum':(0.78,0.65,0.46),
 'ahsap':(0.62,0.38,0.21),'ahsapkoyu':(0.42,0.25,0.14),'pirinc':(0.86,0.67,0.33),'zeytin':(0.42,0.45,0.32),'kirmizi':(0.74,0.24,0.19)}
    sc.render.use_freestyle=False
    dok=argv[6]; kural={}
    for k in argv[7].split('|'):
        n,v=k.split('='); kural[n.lower()]=v
    varsay=argv[8] if len(argv)>8 else None
    pal={}
    def boya(c):
        k=tuple(round(x,3) for x in c)
        if k not in pal:
            m=bpy.data.materials.new('P'); m.use_nodes=True; t=m.node_tree; t.nodes.clear()
            e=t.nodes.new('ShaderNodeEmission'); e.inputs[0].default_value=tuple((x/12.92 if x<=0.04045 else ((x+0.055)/1.055)**2.4) for x in k)+(1,); ou=t.nodes.new('ShaderNodeOutputMaterial'); t.links.new(e.outputs[0],ou.inputs[0]); pal[k]=m
        return pal[k]
    from collections import defaultdict
    parcalar=[]   # (obj, kural, ortalama renk, yüz listesi)
    for o in ms:
        me=o.data; uv=me.uv_layers.active; imgs={}; kur={}
        for i,m in enumerate(me.materials):
            ad=m.name.split('.')[0]; kur[i]=kural.get(ad.lower(),kural.get('*','lum:polimer,metal,celik'))
            c=[p for p in glob.glob(dok+'/*') if not p.endswith('.meta') and os.path.basename(p).lower().startswith(ad.lower()+'_') and ('renk' in p.lower() or 'basecolor' in p.lower())] or ([varsay] if varsay else [])
            im=None
            if c: im=bpy.data.images.load(c[0])
            elif m.node_tree:
                b_=[n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED']
                if b_ and b_[0].inputs['Base Color'].links:
                    fn=b_[0].inputs['Base Color'].links[0].from_node
                    if fn.type=='TEX_IMAGE': im=fn.image
            if im:
                w,h=im.size; px=np.empty(w*h*4,dtype=np.float32); im.pixels.foreach_get(px); imgs[i]=(px.reshape(h,w,4)[...,:3],w,h)
        ana=list(range(len(me.vertices)))
        def bul(x):
            while ana[x]!=x: ana[x]=ana[ana[x]]; x=ana[x]
            return x
        for f in me.polygons:
            vs=list(f.vertices)
            for v in vs[1:]:
                a_,b_=bul(vs[0]),bul(v)
                if a_!=b_: ana[a_]=b_
        grup=defaultdict(list)
        for f in me.polygons: grup[(bul(f.vertices[0]),f.material_index)].append(f.index)
        for (r,mi),fl in grup.items():
            top=np.zeros(3); W_=0
            for fi in fl:
                f=me.polygons[fi]
                if mi in imgs and uv:
                    px,w,h=imgs[mi]
                    for l in f.loop_indices:
                        u,v=uv.data[l].uv; top+=px[int((v%1)*(h-1)),int((u%1)*(w-1))]*f.area; W_+=f.area
            parcalar.append((o,kur.get(mi,'polimer'),top/W_ if W_>0 else np.array([0.2,0.2,0.2]),fl))
    # kurala göre renk: sabit | lum:a,b,c (parlaklık kümeleri, koyudan açığa) | renk:a,b (en yakın ton)
    kume=defaultdict(list)
    for i,p in enumerate(parcalar):
        if p[1].startswith('lum:'): kume[p[1]].append(i)
    secim={}
    for kr,ids in kume.items():
        adlar=kr[4:].split(','); L=np.array([parcalar[i][2].mean() for i in ids])
        if len(set(np.round(L,3)))<len(adlar): sinir=[]
        qs=np.quantile(L,[ (j+1)/len(adlar) for j in range(len(adlar)-1)]) if len(L)>1 else []
        # basit 1B k-ortalama
        km_=np.quantile(L,np.linspace(0.1,0.9,len(adlar)))
        for _ in range(20):
            e=np.abs(L[:,None]-km_[None]).argmin(1)
            for j in range(len(adlar)):
                if (e==j).any(): km_[j]=L[e==j].mean()
        sira=np.argsort(km_); e=np.abs(L[:,None]-km_[None]).argmin(1)
        for i,ei in zip(ids,e): secim[i]=adlar[list(sira).index(ei)]
        print('KUME',kr,[round(float(m),3) for m in sorted(km_)])
        for i in sorted(ids,key=lambda i:-sum(parcalar[i][0].data.polygons[f].area for f in parcalar[i][3]))[:14]: print('  P',round(float(parcalar[i][2].mean()),3),round(sum(parcalar[i][0].data.polygons[f].area for f in parcalar[i][3]),4),secim[i])
    hedef={}
    for i,(o,kr,c,fl) in enumerate(parcalar):
        if i in secim: ad=secim[i]
        elif kr.startswith('renk:'):
            adlar=kr[5:].split(','); cc=c/max(c.max(),1e-3)
            ad=min(adlar,key=lambda a:((cc-np.array(PALET[a])/max(PALET[a]))**2).sum())
        else: ad=kr
        hedef.setdefault(o.name,{}).update({fi:boya(PALET[ad]) for fi in fl})
    for o in ms:
        me=o.data; h=hedef.get(o.name,{}); me.materials.clear(); sira={}
        for f in me.polygons:
            m=h.get(f.index) or boya(PALET['polimer'])
            if m.name not in sira: me.materials.append(m); sira[m.name]=len(me.materials)-1
            f.material_index=sira[m.name]
else:
    for o in ms:
        o.data.materials.clear(); o.data.materials.append(mat)
        for p in o.data.polygons: p.material_index=0
sc.view_settings.view_transform='Standard'
cam=bpy.data.objects.new('K',bpy.data.cameras.new('K')); sc.collection.objects.link(cam); sc.camera=cam
cam.data.type='ORTHO'; cam.data.ortho_scale=max(boy[0],boy[2])*1.08
d=mathutils.Vector((0,-1,0))
cam.location=mer+d*5
up=mathutils.Vector((0,0,0)); up[ax[1]]=1
cam.rotation_euler=(math.radians(90),0,0)
sc.render.filepath=cikti; bpy.ops.render.render(write_still=True)
