# lib.py: the game's own penguin, trees and houses, made ready for a film-quality render (Cycles)
import bpy, math, os, sys, random
from mathutils import Vector, Euler, Matrix
G=os.environ['TWIN_PENGUIN_HOME'].rstrip('/')+'/'; A=G+'art/'; B=A+'blender/'; T=A+'textures/'; TX=G+'game/Assets/Art/Tex/'
def new():
    bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene; s.render.engine='CYCLES'; c=s.cycles
    p=bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type='OPTIX'; p.get_devices()
    for d in p.devices: d.use = d.type=='OPTIX'
    c.device='GPU'; c.use_denoising=True; c.denoiser='OPENIMAGEDENOISE'; c.denoising_use_gpu=False; c.use_adaptive_sampling=True; c.adaptive_threshold=.02; c.max_bounces=8; c.transparent_max_bounces=24; c.caustics_reflective=c.caustics_refractive=False; c.sample_clamp_indirect=6
    s.render.use_persistent_data=False; s.view_settings.view_transform='AgX'; s.view_settings.look='AgX - Medium High Contrast' if any(True for _ in [0]) else 'None'; s.render.film_transparent=False
    return s
def img(p,data=False):
    i=bpy.data.images.load(p,check_existing=True)
    if data: i.colorspace_settings.name='Non-Color'
    return i
class M:
    """small helper to write node materials"""
    def __init__(m,name):
        m.m=bpy.data.materials.new(name); m.m.use_nodes=True; m.t=m.m.node_tree; m.t.nodes.clear(); m.out=m.n('ShaderNodeOutputMaterial')
    def n(m,k,**kw):
        q=m.t.nodes.new(k)
        for a,v in kw.items(): setattr(q,a,v)
        return q
    def l(m,a,b): m.t.links.new(a,b)
    def tex(m,path,data=False,vec=None):
        q=m.n('ShaderNodeTexImage'); q.image=img(path,data)
        if vec: m.l(vec,q.inputs['Vector'])
        return q
    def bsdf(m,**kw):
        q=m.n('ShaderNodeBsdfPrincipled'); m.l(q.outputs[0],m.out.inputs[0])
        for a,v in kw.items(): q.inputs[a.replace('_',' ')].default_value=v
        return q
def append(blend,names,col=None):
    with bpy.data.libraries.load(blend,link=False) as (s,d): d.objects=[n for n in names if n in s.objects]
    r={}
    for n,o in zip([n for n in names],d.objects):
        (col or bpy.context.scene.collection).objects.link(o); r[n]=o
    return r
def skin():
    m=M('PenguinSkin'); b=m.bsdf(); c=m.tex(A+'export/penguin/penguin_col.png'); r=m.tex(A+'export/penguin/penguin_rough.png',True); n=m.tex(A+'export/penguin/penguin_nor.png',True); nm=m.n('ShaderNodeNormalMap'); nm.inputs[0].default_value=.8
    m.l(c.outputs[0],b.inputs['Base Color']); m.l(r.outputs[0],b.inputs['Roughness']); m.l(n.outputs[0],nm.inputs[1]); m.l(nm.outputs[0],b.inputs['Normal']); b.inputs['Subsurface Weight'].default_value=.0; return m.m
def plume():
    """feathers: hair strands that take their colour from the painted skin under them"""
    m=M('Plume'); c=m.n('ShaderNodeAttribute'); c.attribute_name='col'; hi=m.n('ShaderNodeHairInfo')
    g=m.n('ShaderNodeHueSaturation'); g.inputs['Saturation'].default_value=1; m.l(c.outputs[0],g.inputs['Color'])
    rnd=m.n('ShaderNodeMapRange'); rnd.inputs['To Min'].default_value=.92; rnd.inputs['To Max'].default_value=1.08; m.l(hi.outputs['Random'],rnd.inputs[0]); m.l(rnd.outputs[0],g.inputs['Value'])
    d=m.n('ShaderNodeBsdfPrincipled'); d.inputs['Roughness'].default_value=.55; d.inputs['Specular IOR Level'].default_value=.35; d.inputs['Sheen Weight'].default_value=.25; m.l(g.outputs[0],d.inputs['Base Color'])
    t=m.n('ShaderNodeBsdfTranslucent'); m.l(g.outputs[0],t.inputs[0]); mx=m.n('ShaderNodeMixShader'); mx.inputs[0].default_value=.28; m.l(d.outputs[0],mx.inputs[1]); m.l(t.outputs[0],mx.inputs[2]); m.l(mx.outputs[0],m.out.inputs[0]); return m.m
def knit(rgb):
    """wool with knitted stitches and soft fuzz"""
    m=M('Knit'); b=m.bsdf(Roughness=.9); b.inputs['Sheen Weight'].default_value=.8; b.inputs['Sheen Roughness'].default_value=.5; uv=m.n('ShaderNodeTexCoord'); sep=m.n('ShaderNodeSeparateXYZ'); m.l(uv.outputs['UV'],sep.inputs[0]); return m,b,sep
import numpy as np
_mask=None
def furmap():
    global _mask
    if _mask is None:
        i=img(A+'export/penguin/penguin_mask.png',True); a=np.empty(len(i.pixels),np.float32); i.pixels.foreach_get(a); _mask=a.reshape(i.size[1],i.size[0],4)[...,2]
    return _mask
def rot(pb,x=0,y=0,z=0):
    """turns a bone in the space of the whole penguin (degrees): x = nod, y = lean sideways, z = look left or right"""
    rig=pb.id_data; bpy.context.view_layer.update(); m=pb.matrix.copy(); p=m.translation.copy(); r=Euler([math.radians(v) for v in (x,y,z)],'XYZ').to_matrix().to_4x4(); pb.matrix=Matrix.Translation(p)@r@Matrix.Translation(-p)@m; bpy.context.view_layer.update()
def coat(p,count,length,seed):
    """a combed coat: small tufts that lie along the body, back from the beak and down"""
    g=np.random.default_rng(seed); arm=[m for m in p.modifiers if m.type=='ARMATURE']
    def grab(on):
        for m in arm: m.show_viewport=on
        bpy.context.view_layer.update(); o=p.evaluated_get(bpy.context.evaluated_depsgraph_get()); e=o.to_mesh(); e.calc_loop_triangles(); n=len(e.vertices); co=np.empty(n*3,np.float32); e.vertices.foreach_get('co',co); no=np.empty(n*3,np.float32); e.vertices.foreach_get('normal',no); t=len(e.loop_triangles); tv=np.empty(t*3,np.int32); e.loop_triangles.foreach_get('vertices',tv); tl=np.empty(t*3,np.int32); e.loop_triangles.foreach_get('loops',tl); mi=np.empty(t,np.int32); e.loop_triangles.foreach_get('material_index',mi); u=np.empty(len(e.loops)*2,np.float32); e.uv_layers[0].data.foreach_get('uv',u); w=np.empty(n,np.float32); e.attributes['coat'].data.foreach_get('value',w); fl=np.empty(n,np.float32); e.attributes['flip'].data.foreach_get('value',fl); r=(co.reshape(-1,3),no.reshape(-1,3),tv.reshape(-1,3),tl.reshape(-1,3),mi,u.reshape(-1,2),w,fl); o.to_mesh_clear(); return r
    R=grab(False); Q=grab(True); co,no,tv,tl,mi,uv,w,fl=R; pc=Q[0]; nm=lambda a:a/np.maximum(np.linalg.norm(a,axis=-1,keepdims=True),1e-9)
    e1=co[tv[:,1]]-co[tv[:,0]]; e2=co[tv[:,2]]-co[tv[:,0]]; cr=np.cross(e1,e2); ar=np.linalg.norm(cr,axis=1)*(mi==1); per=9; nc=count//per; T_=g.choice(len(tv),nc,p=ar/ar.sum()); a,b=g.random(nc),g.random(nc); f=a+b>1; a[f],b[f]=1-a[f],1-b[f]; ba=np.stack([1-a-b,a,b],1).astype(np.float32); mixv=lambda x:(x[tv[T_]]*(ba[...,None] if x.ndim>1 else ba)).sum(1)
    W=mixv(w); keep=W>.06; T_,ba,W=T_[keep],ba[keep],W[keep]; P=mixv(co); N=nm(mixv(no)); z=P[:,2:3]; beak=np.array([0,-.20,.94],np.float32); down=np.array([0,0,-1.],np.float32); k=np.clip((z-.78)/.14,0,1); d=nm(P-beak); D=nm(d*1.2+down*.55)*k+down*(1-k); lo=((P[:,1:2]>.08)&(z<.26)).astype(np.float32); D=D+lo*np.array([0,.8,0],np.float32); fw=mixv(fl)[:,None]; side=np.sign(P[:,:1]); bn=p.parent.data.bones; ax={q:nm(np.array(bn['flip2.'+q].tail_local-bn['flip.'+q].head_local,np.float32)[None])[0] for q in 'LR'}; sl=1 if ax['L'][0]>0 else -1; fa=np.where(side*sl>0,ax['L'][None],ax['R'][None]); D=nm(D)*(1-fw)+fa*fw*1.5; D=nm(D-N*(D*N).sum(1,keepdims=True)); S=np.cross(N,D)
    m=len(P); L=(length*(.30+.70*W)*(1-.62*fw[:,0])*g.uniform(.75,1.2,m))[:,None]; lean=g.normal(0,.13,(m,1)); D1=nm(D+S*lean); rr=g.random((m,per))**.5*.0105; ph=g.random((m,per))*6.283; off=S[:,None]*(np.cos(ph)*rr)[...,None]+D[:,None]*(np.sin(ph)*rr)[...,None]; l=(L*g.uniform(.72,1.12,(m,per)))[...,None]; st=np.array([0,.25,.5,.75,1.],np.float32); pts=[]
    for q in st: pts.append(off*(1-.72*q**1.3)+D1[:,None]*l*q+N[:,None]*(l*(.34*q-.20*q*q)-.0025)+S[:,None]*(g.normal(0,.0010,(m,per))*q)[...,None])
    pts=np.stack(pts,2)
    F0=np.stack([nm(e1[T_]),nm(e2[T_]),nm(cr[T_])],-1); q1=pc[tv[:,1]]-pc[tv[:,0]]; q2=pc[tv[:,2]]-pc[tv[:,0]]; s1=np.linalg.norm(e1[T_],axis=1,keepdims=True); s2=np.linalg.norm(e2[T_],axis=1,keepdims=True); F1=np.stack([q1[T_]/s1,q2[T_]/s2,nm(np.cross(q1,q2))[T_]],-1); J=F1@np.linalg.inv(F0+np.eye(3)*1e-6); PP=mixv(pc); pts=(np.einsum('mij,mpkj->mpki',J,pts)+PP[:,None,None]).reshape(-1,3).astype(np.float32)
    im=img(A+'export/penguin/penguin_col.png'); h_,w_=im.size[1],im.size[0]; px=np.empty(h_*w_*4,np.float32); im.pixels.foreach_get(px); px=px.reshape(h_,w_,4)[...,:3]; uu=(uv[tl[T_]]*ba[...,None]).sum(1); c=px[np.clip((uu[:,1]*h_).astype(int),0,h_-1),np.clip((uu[:,0]*w_).astype(int),0,w_-1)]; c=np.where(c<.04045,c/12.92,((c+.055)/1.055)**2.4); lu=c@np.array([.21,.72,.07]); c=lu[:,None]+(c-lu[:,None])*.9; c=np.repeat(c[:,None],per,1)*g.uniform(.70,1.25,(m,1,1))*g.uniform(.82,1.2,(m,per,1)); col=np.concatenate([c,np.ones((m,per,1))],-1).reshape(-1,4).astype(np.float32)
    n=m*per; hc=bpy.data.hair_curves.new('Coat'); hc.add_curves([5]*n); hc.position_data.foreach_set('vector',pts.ravel()); ra=hc.attributes.get('radius') or hc.attributes.new('radius','FLOAT','POINT'); ra.data.foreach_set('value',np.tile(np.array([.00085,.0010,.00085,.0005,.00012],np.float32),n)); ca=hc.attributes.new('col','FLOAT_COLOR','CURVE'); ca.data.foreach_set('color',col.ravel()); o=bpy.data.objects.new('Coat',hc); bpy.context.scene.collection.objects.link(o); o.parent=p; hc.materials.append(plume()); print('strands',n)
def penguin(name,at,face,tint,act='Idle',frame=0,wear=('Scarf',),pose=(),strands=200000,length=.050,seed=1):
    """face: degrees, 0 looks to -Y. tint: scarf colour (linear)."""
    r=append(B+'penguin_rigged.blend',['Rig','Penguin',*wear]); rig=r['Rig']; rig.location=at; rig.rotation_euler=(0,0,math.radians(face)); rig.name=name
    if not rig.animation_data: rig.animation_data_create()
    if act not in bpy.data.actions:
        with bpy.data.libraries.load(B+'penguin_rigged.blend',link=False) as (s,d): d.actions=[act]
    a=bpy.data.actions[act]; rig.animation_data.action=a
    try: rig.animation_data.action_slot=a.slots[0]
    except Exception as e: print('slot',e)
    bpy.context.scene.frame_set(frame); keep={b.name:b.matrix_basis.copy() for b in rig.pose.bones}; rig.animation_data_clear()
    for b in rig.pose.bones: b.matrix_basis=keep[b.name]
    for bone,x,y,z in pose: rot(rig.pose.bones[bone],x,y,z)
    p=r['Penguin']; me=p.data
    if 'Scarf' in r:
        for m in r['Scarf'].data.materials:
            for n in m.node_tree.nodes:
                if n.type=='MIX':
                    for s in n.inputs:
                        if s.type=='RGBA' and not s.is_linked: s.default_value=(*tint,1)
            for n in m.node_tree.nodes:
                if n.type=='NORMAL_MAP': n.inputs[0].default_value=1.6
                if n.type=='BSDF_PRINCIPLED': n.inputs['Sheen Weight'].default_value=.6; n.inputs['Sheen Roughness'].default_value=.4
        s=r['Scarf'].modifiers.new('s','SUBSURF'); s.levels=s.render_levels=1
    F=furmap(); H,W=F.shape; g=p.vertex_groups.new(name='fur'); full=p.vertex_groups.new(name='full'); uv=me.uv_layers[0].data; v={}
    for q in me.polygons:
        for li in q.loop_indices:
            if q.material_index!=1: continue
            u=uv[li].uv; v[me.loops[li].vertex_index]=float(F[min(H-1,max(0,int(min(u.y,.9995)*H))),min(W-1,max(0,int(min(u.x,.9995)*W)))])
    from mathutils.bvhtree import BVHTree
    if 'Scarf' in r:
        so=r['Scarf']; tg={x.index for x in so.vertex_groups if x.name.startswith('scarf')}; tw=[sum(e.weight for e in q.groups if e.group in tg) for q in so.data.vertices]
        def tail(q): return max(tw[i] for i in q.vertices)>.3
    bv=BVHTree.FromPolygons([q.co[:] for q in r['Scarf'].data.vertices],[list(q.vertices) for q in r['Scarf'].data.polygons if not tail(q)]) if 'Scarf' in r else None; eyes=[rig.data.bones[n].head_local.copy() for n in ('lid.L','lid.R')]
    for i in list(v):
        c=me.vertices[i].co; w=max(v[i],.17)
        if bv:
            hit=bv.find_nearest(c); d=hit[3]
            if d<.022: w=0
            elif d<.075 and c.z>hit[0].z: w=min(w,.13+(d-.022)*6)
        e=min((c-q).length for q in eyes)
        if e<.040: w=0
        elif e<.085: w=min(w,.125+(e-.04)*5)
        v[i]=w
    sub=p.modifiers.new('s','SUBSURF'); sub.levels=sub.render_levels=1; at=me.attributes.new('coat','FLOAT','POINT'); q=np.zeros(len(me.vertices),np.float32)
    for i,w in v.items(): q[i]=w
    at.data.foreach_set('value',q); fg={x.index for x in p.vertex_groups if x.name.startswith('flip')}; at=me.attributes.new('flip','FLOAT','POINT'); at.data.foreach_set('value',np.array([min(1,sum(e.weight for e in q.groups if e.group in fg)) for q in me.vertices],np.float32)); coat(p,strands,length,seed)
    return r
def sky(hdr,turn=0,power=1,sat=1):
    w=bpy.data.worlds.new('W'); bpy.context.scene.world=w; w.use_nodes=True; t=w.node_tree; t.nodes.clear(); o=t.nodes.new('ShaderNodeOutputWorld'); b=t.nodes.new('ShaderNodeBackground'); e=t.nodes.new('ShaderNodeTexEnvironment'); e.image=img(hdr); m=t.nodes.new('ShaderNodeMapping'); c=t.nodes.new('ShaderNodeTexCoord'); m.inputs['Rotation'].default_value=(0,0,math.radians(turn)); t.links.new(c.outputs['Generated'],m.inputs[0]); t.links.new(m.outputs[0],e.inputs[0]); t.links.new(e.outputs[0],b.inputs[0]); b.inputs[1].default_value=power; t.links.new(b.outputs[0],o.inputs[0]); return t,b,e,m
def cam(at,to,mm=50,f=0,focus=None):
    c=bpy.data.cameras.new('C'); c.clip_end=60000; c.clip_start=.05; o=bpy.data.objects.new('C',c); bpy.context.scene.collection.objects.link(o); bpy.context.scene.camera=o; o.location=at; o.rotation_euler=(Vector(to)-Vector(at)).to_track_quat('-Z','Y').to_euler(); c.lens=mm
    if f: c.dof.use_dof=True; c.dof.aperture_fstop=f; c.dof.focus_distance=focus or (Vector(to)-Vector(at)).length
    return o
def sun(elev,az,power,col=(1,.8,.6),size=1.0):
    """az: where the sun stands, degrees from +Y towards +X"""
    l=bpy.data.lights.new('Sun','SUN'); l.energy=power; l.color=col; l.angle=math.radians(size); o=bpy.data.objects.new('Sun',l); bpy.context.scene.collection.objects.link(o); e,a=math.radians(elev),math.radians(az); d=Vector((math.sin(a)*math.cos(e),math.cos(a)*math.cos(e),math.sin(e))); o.rotation_euler=d.to_track_quat('Z','Y').to_euler(); return o
def shoot(path,w,h,samples=64,exposure=0):
    s=bpy.context.scene; s.render.resolution_x,s.render.resolution_y=w,h; s.render.resolution_percentage=100; s.cycles.samples=samples; s.view_settings.exposure=exposure; s.render.filepath=path; s.render.image_settings.file_format='PNG'; import time; t=time.time(); bpy.ops.render.render(write_still=True); print('SHOT',path,round(time.time()-t,1),'s')
# ---------------------------------------------------------------- noise and land
def _h(ix,iy,seed):
    n=(ix*374761393+iy*668265263+seed*974634777)&0xffffffff; n=((n^(n>>13))*1274126177)&0xffffffff; return ((n^(n>>16))&0xffff)/65535.*2*np.pi
def perlin(x,y,seed=0):
    xi=np.floor(x).astype(np.int64); yi=np.floor(y).astype(np.int64); xf=x-xi; yf=y-yi; u=xf*xf*xf*(xf*(xf*6-15)+10); v=yf*yf*yf*(yf*(yf*6-15)+10)
    def g(a,b): t=_h(xi+a,yi+b,seed); return np.cos(t)*(xf-a)+np.sin(t)*(yf-b)
    return ((g(0,0)*(1-u)+g(1,0)*u)*(1-v)+(g(0,1)*(1-u)+g(1,1)*u)*v)*1.45
def fbm(x,y,o=5,seed=0,gain=.5,lac=2.03):
    r=0;a=1;t=0
    for i in range(o): r=r+a*perlin(x,y,seed+i*17); t+=a; a*=gain; x=x*lac+13.7; y=y*lac-7.1
    return r/t
def ridged(x,y,o=7,seed=0,gain=.52,lac=2.07):
    r=0;a=1;t=0;w=1
    for i in range(o): n=1-np.abs(perlin(x,y,seed+i*31)); n=n*n; r=r+a*n*w; w=np.clip(n*1.6,0,1); t+=a; a*=gain; x=x*lac+5.3; y=y*lac+9.2
    return r/t
def ss(a,b,x): t=np.clip((x-a)/(b-a),0,1); return t*t*(3-2*t)
def grid(name,x,y,z,mat,smooth=True):
    h,w=x.shape; v=np.stack([x,y,z],-1).reshape(-1,3).astype(np.float32); i=np.arange(h*w).reshape(h,w); q=np.stack([i[:-1,:-1],i[:-1,1:],i[1:,1:],i[1:,:-1]],-1).reshape(-1,4)
    me=bpy.data.meshes.new(name); me.vertices.add(len(v)); me.vertices.foreach_set('co',v.ravel()); me.loops.add(q.size); me.loops.foreach_set('vertex_index',q.ravel().astype(np.int32)); me.polygons.add(len(q)); me.polygons.foreach_set('loop_start',np.arange(0,q.size,4,dtype=np.int32)); me.polygons.foreach_set('use_smooth',np.ones(len(q),bool)); me.update(calc_edges=True); me.materials.append(mat); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); return o
def many(name,proto,p,s,r,tilt=0):
    """thousands of copies of one thing: p places, s sizes, r turns"""
    n=len(p); a=np.stack([r,r+np.pi/2,r+np.pi,r+1.5*np.pi],1)+np.pi*.25; k=s[:,None]*np.sqrt(.5); v=np.empty((n,4,3),np.float32); v[...,0]=p[:,None,0]+np.cos(a)*k; v[...,1]=p[:,None,1]+np.sin(a)*k; v[...,2]=p[:,None,2]
    me=bpy.data.meshes.new(name); me.from_pydata(v.reshape(-1,3).tolist(),[],np.arange(n*4).reshape(n,4).tolist()); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); o.instance_type='FACES'; o.use_instance_faces_scale=True; o.instance_faces_scale=1; o.show_instancer_for_render=False; proto.parent=o; proto.location=(0,0,0); return o
# ---------------------------------------------------------------- materials of the game world
C=lambda r,g,b:(r,g,b,1)
DEF={'PineBark':{},'JBark':{},'DeadTrunk':{},'StumpM':{},'RootsM':{},'BoulderM':{},'RockMossA':{},'RockMossB':{},'PineLeaf':dict(cut=.45,c=(.80,.92,.84),trans=.35),'JungleLeaf':dict(cut=.42,trans=.45),'Palm':dict(cut=.4,trans=.45),'Planks':{},'OldPlanks':{},'WoodDark':dict(c=(.62,.50,.42)),'Stone':{},'MossStone':dict(c=(1.5,1.5,1.55)),'Metal':dict(metal=.7),'SteelPaint':dict(tex='Metal',c=(.62,.70,.78),metal=.35),'RedPaint':dict(tex=None,c=(.62,.05,.04)),'Chrome':dict(tex=None,c=(.86,.9,.95),metal=1),'Gold':dict(tex=None,c=(1,.76,.30),metal=1),
 'ClothGreen':dict(tex='Cloth',c=(.16,.5,.30)),'ClothRed':dict(tex='Cloth',c=(.92,.13,.09)),'RopeM':dict(tex='Cloth',c=(.8,.6,.38)),'ChestM':{},'CrateM':{},'LanternM':{},'SnowProp':dict(tex=None,c=(.88,.92,.97),snow=0),'WindowGlow':dict(tex=None,c=(1,.62,.26),emit=9),'BlueGlow':dict(tex=None,c=(.35,.85,1),emit=2),'Carrot':dict(tex=None,c=(1,.36,.06)),'Coal':dict(tex=None,c=(.04,.04,.05)),'ClothSun':dict(tex='Cloth',c=(1,.66,.14)),'ClothSail':dict(tex='Cloth',c=(.92,.87,.76)),'Flame':dict(tex=None,c=(1,.34,.05),emit=8),'WhitePaint':dict(tex=None,c=(.9,.9,.86)),'GemM':dict(tex=None,c=(.1,.7,.9)),'Ice':dict(tex=None,c=(.6,.85,.95)),'Fern':dict(cut=.4,trans=.4),'Sorrel':dict(cut=.4,trans=.4),'ShellP':dict(tex=None,c=(1,.84,.8)),'ShellM':dict(tex=None,c=(1,.5,.58)),'StalM':dict(tex='BoulderM'),'Stem':dict(tex=None,c=(.86,.84,.68)),'ShroomGlow':dict(tex=None,c=(.45,1,.55),emit=.5)}
_mats={}
def prop(name,snow=0.):
    k=(name,snow)
    if k in _mats: return _mats[k]
    d=dict(tex=name,c=(1,1,1),cut=0,trans=0,metal=0,emit=0,snow=1); d.update(DEF.get(name,{})); m=M(name+str(snow)); b=m.n('ShaderNodeBsdfPrincipled'); tint=(*[x for x in d['c']],1); last=None; al=None
    if d['tex'] and os.path.exists(TX+d['tex']+'_a.png'):
        t=m.tex(TX+d['tex']+'_a.png'); t.image.alpha_mode='CHANNEL_PACKED'; mx=m.n('ShaderNodeMix',data_type='RGBA',blend_type='MULTIPLY'); mx.inputs[0].default_value=1; mx.inputs[7].default_value=tint; m.l(t.outputs[0],mx.inputs[6]); last=mx.outputs[2]
        if d['cut']: g=m.n('ShaderNodeMath',operation='GREATER_THAN'); g.inputs[1].default_value=d['cut']; m.l(t.outputs[1],g.inputs[0]); al=g.outputs[0]; b.inputs['Roughness'].default_value=.7
        else: r=m.n('ShaderNodeMapRange'); r.inputs['To Min'].default_value=1; r.inputs['To Max'].default_value=.3; m.l(t.outputs[1],r.inputs[0]); m.l(r.outputs[0],b.inputs['Roughness'])
        f=TX+d['tex']+'_n.jpg'
        if os.path.exists(f): q=m.tex(f,True); nm=m.n('ShaderNodeNormalMap'); m.l(q.outputs[0],nm.inputs[1]); m.l(nm.outputs[0],b.inputs['Normal'])
    else: rgb=m.n('ShaderNodeRGB'); rgb.outputs[0].default_value=tint; last=rgb.outputs[0]; b.inputs['Roughness'].default_value=.45 if not d['metal'] else .2
    b.inputs['Metallic'].default_value=d['metal']
    if snow and d['snow'] and not d['emit']:
        ge=m.n('ShaderNodeNewGeometry'); se=m.n('ShaderNodeSeparateXYZ'); m.l(ge.outputs['True Normal' if d['cut'] else 'Normal'],se.inputs[0]); z=se.outputs[2]
        if d['cut']: ab=m.n('ShaderNodeMath',operation='ABSOLUTE'); m.l(z,ab.inputs[0]); z=ab.outputs[0]
        mr=m.n('ShaderNodeMapRange',interpolation_type='SMOOTHSTEP'); mr.inputs['From Min'].default_value=.30; mr.inputs['From Max'].default_value=.80; mr.inputs['To Max'].default_value=snow; m.l(z,mr.inputs[0]); sm=m.n('ShaderNodeMix',data_type='RGBA'); sm.inputs[7].default_value=C(.86,.90,.96); m.l(mr.outputs[0],sm.inputs[0]); m.l(last,sm.inputs[6]); last=sm.outputs[2]
    m.l(last,b.inputs['Base Color'])
    if d['emit']: b.inputs['Emission Strength'].default_value=d['emit']; b.inputs['Emission Color'].default_value=tint
    sh=b.outputs[0]
    if d['trans']: tr=m.n('ShaderNodeBsdfTranslucent'); m.l(last,tr.inputs[0]); mi=m.n('ShaderNodeMixShader'); mi.inputs[0].default_value=d['trans']; m.l(sh,mi.inputs[1]); m.l(tr.outputs[0],mi.inputs[2]); sh=mi.outputs[0]
    if al: tp=m.n('ShaderNodeBsdfTransparent'); mi=m.n('ShaderNodeMixShader'); m.l(al,mi.inputs[0]); m.l(tp.outputs[0],mi.inputs[1]); m.l(sh,mi.inputs[2]); sh=mi.outputs[0]
    m.l(sh,m.out.inputs[0]); _mats[k]=m.m; return m.m
_kit={}
def thing(name,lod=0,snow=0.,fresh=False):
    """one object of the game's kit with its real materials"""
    n=f'{name}_LOD{lod}'
    for f in ('kit','kit2','kit3'):
        r=None
        with bpy.data.libraries.load(B+f+'.blend',link=False) as (s,d):
            if n in s.objects: d.objects=[n]; r=1
        if r: o=d.objects[0]; break
    bpy.context.scene.collection.objects.link(o)
    for i,m in enumerate(o.data.materials): o.data.materials[i]=prop(m.name.split('.')[0],snow)
    o.parent=None; return o
def put(o,at,turn=0,size=1,first=False):
    q=o if first else o.copy()
    if not first: bpy.context.scene.collection.objects.link(q)
    q.location=at; q.rotation_euler=(0,0,math.radians(turn)); q.scale=(size,)*3; return q
def passes():
    s=bpy.context.scene; v=s.view_layers[0]; v.use_pass_position=True; v.use_pass_z=True
def shoot_exr(path,w,h,samples=48):
    """linear light plus the place of every pixel, for haze and grading afterwards"""
    import time, OpenImageIO as oiio; s=bpy.context.scene; s.render.resolution_x,s.render.resolution_y=w,h; s.cycles.samples=samples; s.render.filepath=path+'.exr'; f=s.render.image_settings
    try: f.media_type='MULTI_LAYER_IMAGE'
    except Exception: pass
    f.file_format='OPEN_EXR_MULTILAYER'; f.color_depth='16'; t=time.time(); bpy.ops.render.render(write_still=True); print('SHOT',path,round(time.time()-t,1),'s'); conv(path)
def conv(path):
    import OpenImageIO as oiio
    ch={}; k=0
    while True:
        i=oiio.ImageInput.open(path+'.exr')
        if not i.seek_subimage(k,0): i.close(); break
        sp=i.spec(); a=np.array(i.read_image(k,0,0,sp.nchannels,oiio.FLOAT)); nm=sp.getattribute('oiio:subimagename') or sp.getattribute('name') or ''
        for j,c in enumerate(sp.channelnames): ch[(nm+'.'+c) if nm and '.' not in c else c]=a[...,j]
        i.close(); k+=1
    print(list(ch))
    def g(*ns): return np.stack([ch[[x for x in ch if x.endswith(n)][0]] for n in ns],-1)
    np.savez(path+'.npz',rgba=g('Combined.R','Combined.G','Combined.B','Combined.A').astype(np.float32),pos=g('Position.X','Position.Y','Position.Z').astype(np.float32))
def spruce(name,h=12.,R=2.7,seed=1,snow=.62,dense=1.):
    """a real spruce: whorls of hanging branches, twigs with needles, snow lying on top"""
    g=np.random.default_rng(seed); q=[];mi=[]
    def strip(a,b,w,n,m):
        s=np.cross(b-a,n); s=s/(np.linalg.norm(s)+1e-9)*w; q.append((a-s*.55,a+s*.55,b+s*.25,b-s*.25)); mi.append(m)
    z=h*.07; up=np.array([0,0,1.])
    while z<h*.985:
        t=z/h; L=R*(1-t)**.82*(1-.35*np.exp(-t*14)); nb=max(3,int((9 if t<.8 else 5)*dense)); off=g.uniform(0,6.28)
        for k in range(nb):
            a=off+k*6.283/nb+g.uniform(-.25,.25); l=L*g.uniform(.72,1.12)+.10; d=np.array([math.cos(a),math.sin(a),0]); rise=.55*t-.10; droop=(.62-.45*t)*g.uniform(.8,1.25); P=lambda s:np.array([0,0,z+g_z])+d*l*s+up*(l*(rise*s-droop*s*s+.20*s**4)); g_z=g.uniform(-.14,.14); pn=max(3,int(l/.15)); lay=g.random()<snow+.25*(1-t)
            for j in range(pn):
                s0,s1=(j+.0)/pn,(j+1.25)/pn; A,Bb=P(s0),P(min(1.04,s1)); strip(A,Bb,.075,up,0); w=(.50*l*(1-s0)**.7+.10)*min(1,.35+s0*2.4)*.62
                if s0<.10: continue
                for sd in (-1,1):
                    lat=np.cross(d,up)*sd; e=A+(d*.62+lat*.78)*w*g.uniform(.75,1.15)-up*w*(.18+.30*g.random()); strip(A,e,.085+.05*g.random(),up,0); strip(A,e-up*.05,.07,lat+d*.3,0)
                    m=A+(e-A)*.55; strip(m,m+(d*.9+lat*.15)*w*.42-up*w*.10,.06,up,0)
                    if lay and g.random()<.80: strip(A+up*.028,A+(e-A)*g.uniform(.6,.92)+up*.030,.105,up,1)
                if lay: strip(A+up*.040,Bb+up*.036,.125,up,1)
        z+=(.30+.10*g.random())*(h/12)**.5*(1-.35*t)
    n=8; ring=[(math.cos(i*6.2832/n),math.sin(i*6.2832/n)) for i in range(n)]
    for a,b in ((0,.5),(.5,1)):
        ra,rb=(.020*h*(1-a)+.01),(.020*h*(1-b)+.01)
        for i in range(n): c,d2=ring[i],ring[(i+1)%n]; q.append((np.array([c[0]*ra,c[1]*ra,a*h]),np.array([d2[0]*ra,d2[1]*ra,a*h]),np.array([d2[0]*rb,d2[1]*rb,b*h]),np.array([c[0]*rb,c[1]*rb,b*h]))); mi.append(2)
    v=np.array(q,np.float32).reshape(-1,3); me=bpy.data.meshes.new(name); N=len(q); me.vertices.add(N*4); me.vertices.foreach_set('co',v.ravel()); me.loops.add(N*4); me.loops.foreach_set('vertex_index',np.arange(N*4,dtype=np.int32)); me.polygons.add(N); me.polygons.foreach_set('loop_start',np.arange(0,N*4,4,dtype=np.int32)); me.update(calc_edges=True)
    if 'Needles' not in bpy.data.materials:
        m=M('Needles'); d=m.n('ShaderNodeBsdfDiffuse'); oi=m.n('ShaderNodeObjectInfo'); r=m.n('ShaderNodeValToRGB'); r.color_ramp.elements[0].color=C(.016,.036,.030); r.color_ramp.elements[1].color=C(.034,.058,.036); m.l(oi.outputs['Random'],r.inputs[0]); m.l(r.outputs[0],d.inputs[0]); tr=m.n('ShaderNodeBsdfTranslucent'); tr.inputs[0].default_value=C(.05,.075,.03); x=m.n('ShaderNodeMixShader'); x.inputs[0].default_value=.22; m.l(d.outputs[0],x.inputs[1]); m.l(tr.outputs[0],x.inputs[2]); m.l(x.outputs[0],m.out.inputs[0])
        m=M('TreeSnow'); b=m.n('ShaderNodeBsdfDiffuse'); b.inputs[0].default_value=C(.82,.87,.94); tr=m.n('ShaderNodeBsdfTranslucent'); tr.inputs[0].default_value=C(.80,.86,.95); x=m.n('ShaderNodeMixShader'); x.inputs[0].default_value=.30; m.l(b.outputs[0],x.inputs[1]); m.l(tr.outputs[0],x.inputs[2]); m.l(x.outputs[0],m.out.inputs[0])
        m=M('TreeBark'); b=m.bsdf(Roughness=.95); b.inputs['Base Color'].default_value=C(.055,.040,.032)
    for k in ('Needles','TreeSnow','TreeBark'): me.materials.append(bpy.data.materials[k])
    me.polygons.foreach_set('material_index',np.array(mi,np.int32)); o=bpy.data.objects.new(name,me); bpy.context.scene.collection.objects.link(o); return o
