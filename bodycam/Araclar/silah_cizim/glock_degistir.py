import bpy,sys,mathutils,math,os,numpy as np
argv=sys.argv[sys.argv.index('--')+1:]; fbx,glb,cikti,dokdir=argv[:4]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=fbx)
arm=[o for o in bpy.data.objects if o.type=='ARMATURE'][0]
arm.data.pose_position='REST'; bpy.context.view_layer.update()
xd={'govde':bpy.data.objects['xd_frame'],'surgu':bpy.data.objects['xd_frame.001'],'sarjor':bpy.data.objects['xd_frame.002']}
kemik={'govde':'PBody','surgu':'Rif','sarjor':'Pmag'}
var_once=set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=glb)
yeni=[o for o in bpy.data.objects if o not in var_once]
for o in list(yeni):
    if o.type=='MESH' and any(k in o.name for k in ('mag_empty','mag_full.001','olight')): bpy.data.objects.remove(o)
yeni=[o for o in bpy.data.objects if o not in var_once]
g={'govde':[o for o in yeni if o.type=='MESH' and 'frame' in o.name][0],'surgu':[o for o in yeni if o.type=='MESH' and 'slide' in o.name][0],'sarjor':[o for o in yeni if o.type=='MESH' and 'mag_full' in o.name][0]}
# glTF hiyerarşisini düzleştir
for o in g.values():
    mw=o.matrix_world.copy(); o.parent=None; o.matrix_world=mw
bpy.context.view_layer.update()
def nok(o):
    dg=bpy.context.evaluated_depsgraph_get(); e=o.evaluated_get(dg); me=e.to_mesh()
    p=np.array([tuple(e.matrix_world@v.co) for v in me.vertices]); e.to_mesh_clear(); return p
def taban(d):
    P={k:nok(o) for k,o in d.items()}
    s=P['surgu']; c=s.mean(0); w,V=np.linalg.eigh(np.cov((s-c).T))
    uzun=V[:,2]
    dlt=P['surgu'].mean(0)-P['sarjor'].mean(0)
    ileri=uzun*np.sign(dlt@uzun)
    yukari=dlt-ileri*(dlt@ileri); yukari/=np.linalg.norm(yukari); yan=np.cross(ileri,yukari)
    B=np.array([ileri,yukari,yan])  # satırlar
    return P,B
Px,Bx=taban(xd); Pg,Bg=taban(g)
def boyut(P,B,ad): q=P[ad]@B.T; return q.min(0),q.max(0)
xmn,xmx=boyut(Px,Bx,'surgu'); gmn,gmx=boyut(Pg,Bg,'surgu')
s=(xmx[1]-xmn[1])/(gmx[1]-gmn[1])*float(argv[4] if len(argv)>4 else 1.0)
print('OLCEK',s,'xd surgu boy',xmx[0]-xmn[0],'g17 surgu boy',(gmx[0]-gmn[0])*s)
R=Bx.T@Bg   # g17 dünya → xd dünya yönelimi
# hizalama noktası: sürgü arka-üst-orta
def nokta(mn,mx,B): return B.T@np.array([mn[0],mx[1],(mn[2]+mx[2])/2])
px=nokta(xmn,xmx,Bx); pg=nokta(gmn,gmx,Bg)
M=mathutils.Matrix.Translation(mathutils.Vector(px))@mathutils.Matrix(R.tolist()).to_4x4()@mathutils.Matrix.Scale(s,4)@mathutils.Matrix.Translation(-mathutils.Vector(pg))
for k,o in g.items():
    o.matrix_world=M@o.matrix_world
bpy.context.view_layer.update()
# dokuları dışa aktar + malzeme adları
os.makedirs(dokdir,exist_ok=True)
for k,o in g.items():
    for m in o.data.materials:
        b=[n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'][0]
        def kaydet(giris,son):
            if not b.inputs[giris].links: return
            n=b.inputs[giris].links[0].from_node
            while n.type!='TEX_IMAGE' and n.inputs and any(i.links for i in n.inputs):
                n=[i for i in n.inputs if i.links][0].links[0].from_node
            if n.type=='TEX_IMAGE':
                im=n.image; im.filepath_raw=f"{dokdir}/G17_{k}_{son}.png"; im.file_format='PNG'; im.save(); print('DOKU',k,son,im.size[:])
        kaydet('Base Color','renk'); kaydet('Normal','normal'); kaydet('Roughness','puruz'); kaydet('Metallic','metal')
    o.name=f"G17_{k}"; o.data.name=f"G17_{k}"
    for m in o.data.materials: m.name=f"M_G17_{k}"
    # kemiğe rijit bağla
    mw=o.matrix_world.copy(); o.parent=arm; o.parent_type='BONE'; o.parent_bone=kemik[k]; o.matrix_world=mw
for o in xd.values(): bpy.data.objects.remove(o)
for o in list(bpy.data.objects):
    if o.type not in ('MESH','ARMATURE'): bpy.data.objects.remove(o)
arm.data.pose_position='POSE'
bpy.ops.wm.save_as_mainfile(filepath=cikti.replace('.fbx','.blend'))
bpy.ops.export_scene.fbx(filepath=cikti,use_selection=False,object_types={'ARMATURE','MESH'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_force_startend_keying=True,path_mode='STRIP',mesh_smooth_type='FACE',apply_scale_options='FBX_SCALE_ALL')
print('TAMAM',cikti)
