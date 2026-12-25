# isle.py -- w samples [part]: the real Penguin Island (heights, trees, houses from Island.bytes) and the two friends on their gliders
import sys, json; sys.path.insert(0,'C:/tmp/key'); from lib import *
arg=sys.argv[sys.argv.index('--')+1:]; part,W,S=arg[0],int(arg[1]),int(arg[2]); s=new(); rng=np.random.default_rng(3); D=np.load('C:/tmp/key/isle.npz'); hh,cc=D['h'],D['c']/255.; PUT=json.load(open('C:/tmp/key/isle.json'))
AZ,EL=-112,21; CAM=(34,-262,47); np.savez('C:/tmp/key/isle_cam.npz',cam=np.array(CAM),to=np.array((2,40,-8.)),mm=30.,sun=np.array([AZ,EL]))
sky(T+'kloofendal_48d_partly_cloudy_puresky_4k.hdr',AZ+90-(.595-.5)*360+0,.85); sun(EL,AZ,15,(1,.72,.46),.7); c=cam(CAM,(2,40,-8),30); c.data.shift_y=.0
from scipy_free import up3
def ground():
    k=4; h=up3(hh,k); col=up3(cc,k); n0,n1=h.shape; x=np.linspace(-160,160,n1); y=np.linspace(-128,128,n0); X,Y=np.meshgrid(x,y); rock=np.clip(col[...,1]*1.9-.35,0,1); z=h+fbm(X/2.2,Y/2.2,4,3)*.18+(ridged(X/9,Y/9,5,7)-.5)*2.6*rock; o=grid('Ground',X,Y,z,gmat()); me=o.data
    a=me.color_attributes.new('mask','FLOAT_COLOR','POINT'); q=np.ones((n0*n1,4),np.float32); q[:,:3]=np.clip(col.reshape(-1,4)[:,:3],0,1); a.data.foreach_set('color',q.ravel()); return o
def gmat():
    m=M('Ground'); b=m.bsdf(Roughness=.85); g=m.n('ShaderNodeNewGeometry'); at=m.n('ShaderNodeAttribute'); at.attribute_name='mask'; sp=m.n('ShaderNodeSeparateColor'); m.l(at.outputs['Color'],sp.inputs[0]); xyz=m.n('ShaderNodeSeparateXYZ'); m.l(g.outputs['Position'],xyz.inputs[0])
    def tex(n,sc): t=m.tex(TX+n+'_a.png'); t.image.alpha_mode='CHANNEL_PACKED'; t.projection='BOX'; t.projection_blend=.3; mp=m.n('ShaderNodeVectorMath',operation='SCALE'); mp.inputs[3].default_value=sc; m.l(g.outputs['Position'],mp.inputs[0]); m.l(mp.outputs[0],t.inputs[0]); return t.outputs[0]
    def mul(c,k): x=m.n('ShaderNodeMix',data_type='RGBA',blend_type='MULTIPLY'); x.inputs[0].default_value=1; x.inputs[7].default_value=(*k,1); m.l(c,x.inputs[6]); return x.outputs[2]
    def mix(f,a,b_): x=m.n('ShaderNodeMix',data_type='RGBA'); m.l(f,x.inputs[0]); m.l(a,x.inputs[6]); m.l(b_,x.inputs[7]); return x.outputs[2]
    def rng_(v,a,b_): r=m.n('ShaderNodeMapRange',interpolation_type='SMOOTHSTEP'); r.inputs['From Min'].default_value=a; r.inputs['From Max'].default_value=b_; m.l(v,r.inputs[0]); return r.outputs[0]
    def rgb(c): r=m.n('ShaderNodeRGB'); r.outputs[0].default_value=(*c,1); return r.outputs[0]
    no=m.n('ShaderNodeTexNoise'); no.inputs['Scale'].default_value=.07; no.inputs['Detail'].default_value=6; m.l(g.outputs['Position'],no.inputs['Vector']); gr=mix(rng_(no.outputs[0],.35,.65),mul(tex('GrassT',.16),(.42,.62,.24)),mul(tex('GrassT',.16),(.72,.86,.34))); sn=mul(tex('SnowT',.12),(1.02,1.03,1.06)); pa=mul(tex('TrailT',.2),(1.0,.80,.62)); ro=mul(tex('CliffT',.07),(1.0,.95,.92)); sa=rgb((.78,.62,.42))
    c=mix(rng_(sp.outputs[2],.35,.6),gr,sn); wa=m.n('ShaderNodeMath',operation='ADD'); nn=m.n('ShaderNodeMath',operation='MULTIPLY_ADD'); nn.inputs[1].default_value=1.6; nn.inputs[2].default_value=-.8; m.l(no.outputs[0],nn.inputs[0]); m.l(xyz.outputs[2],wa.inputs[0]); m.l(nn.outputs[0],wa.inputs[1]); pa=mix(rng_(sp.outputs[2],.35,.6),pa,mul(tex('SnowT',.2),(.50,.68,.92))); c=mix(rng_(sp.outputs[0],.3,.6),c,pa); inv=m.n('ShaderNodeMapRange',interpolation_type='SMOOTHSTEP'); inv.inputs['From Min'].default_value=1.7; inv.inputs['From Max'].default_value=1.05; m.l(wa.outputs[0],inv.inputs[0]); c=mix(inv.outputs[0],c,sa); c=mix(rng_(sp.outputs[1],.25,.55),c,ro)
    wet=m.n('ShaderNodeMapRange',interpolation_type='SMOOTHSTEP'); wet.inputs['From Min'].default_value=.05; wet.inputs['From Max'].default_value=.35; wet.inputs['To Min'].default_value=.55; m.l(xyz.outputs[2],wet.inputs[0]); w=m.n('ShaderNodeVectorMath',operation='SCALE'); m.l(c,w.inputs[0]); m.l(wet.outputs[0],w.inputs[3]); m.l(w.outputs[0],b.inputs['Base Color']); return m.m
def sea():
    k=3; h=up3(hh,k); n0,n1=h.shape; pad=90; X0=np.concatenate([-160-np.geomspace(9000,.5,pad),np.linspace(-160,160,n1),160+np.geomspace(.5,9000,pad)]); Y0=np.concatenate([-128-np.geomspace(9000,.5,pad),np.linspace(-128,128,n0),128+np.geomspace(.5,9000,pad)]); X,Y=np.meshgrid(X0,Y0); d=np.pad(np.clip(-h,-1,9),pad,mode='edge'); out=np.hypot(np.maximum(np.abs(X)-160,0),np.maximum(np.abs(Y)-128,0)); d=np.minimum(9,d+out/9)
    m=M('Sea'); b=m.bsdf(Roughness=.07); b.inputs['IOR'].default_value=1.33; at=m.n('ShaderNodeAttribute'); at.attribute_name='deep'; g=m.n('ShaderNodeNewGeometry'); r=m.n('ShaderNodeValToRGB'); e=r.color_ramp.elements; e[0].position=0; e[0].color=C(.30,.60,.52); e[1].position=1; e[1].color=C(.004,.050,.115)
    for p,cl in ((.10,(.11,.50,.48)),(.28,(.025,.29,.36)),(.55,(.008,.12,.21))): q=e.new(p); q.color=C(*cl)
    m.l(at.outputs['Fac'],r.inputs[0]); fo=m.n('ShaderNodeTexNoise'); fo.inputs['Scale'].default_value=.55; fo.inputs['Detail'].default_value=8; fo.inputs['Roughness'].default_value=.65; m.l(g.outputs['Position'],fo.inputs['Vector']); mm=m.n('ShaderNodeMath',operation='MULTIPLY_ADD'); mm.inputs[1].default_value=-7.; m.l(at.outputs['Fac'],mm.inputs[0]); m.l(fo.outputs[0],mm.inputs[2]); f=m.n('ShaderNodeMapRange',interpolation_type='SMOOTHSTEP'); f.inputs['From Min'].default_value=.22; f.inputs['From Max'].default_value=.40; m.l(mm.outputs[0],f.inputs[0]); x=m.n('ShaderNodeMix',data_type='RGBA'); m.l(f.outputs[0],x.inputs[0]); m.l(r.outputs[0],x.inputs[6]); x.inputs[7].default_value=C(.90,.95,.97); m.l(x.outputs[2],b.inputs['Base Color']); ro=m.n('ShaderNodeMapRange'); ro.inputs['To Min'].default_value=.07; ro.inputs['To Max'].default_value=.7; m.l(f.outputs[0],ro.inputs[0]); m.l(ro.outputs[0],b.inputs['Roughness'])
    last=None
    for sc,di,stz in ((.10,1.1,.8),(.42,.30,.75),(1.7,.07,.6)):
        n=m.n('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=sc; n.inputs['Detail'].default_value=3; n.inputs['Distortion'].default_value=.5; mp=m.n('ShaderNodeMapping'); mp.inputs['Scale'].default_value=(1,.55,1); mp.inputs['Rotation'].default_value=(0,0,.5); m.l(g.outputs['Position'],mp.inputs[0]); m.l(mp.outputs[0],n.inputs['Vector']); bu=m.n('ShaderNodeBump'); bu.inputs['Strength'].default_value=stz; bu.inputs['Distance'].default_value=di; m.l(n.outputs[0],bu.inputs['Height'])
        if last: m.l(last,bu.inputs['Normal'])
        last=bu.outputs[0]
    m.l(last,b.inputs['Normal']); o=grid('Sea',X,Y,np.zeros_like(X),m.m); a=o.data.attributes.new('deep','FLOAT','POINT'); a.data.foreach_set('value',np.clip(d/9,0,1).astype(np.float32).ravel())
if part=='bg':
    passes(); ground(); sea(); by={}
    for p in PUT: by.setdefault((p[0],p[1]),[]).append(p[2:])
    skip={'FernA','FernB','Sorrel','Balloon'}; seedn=0
    for (n,bi),L in by.items():
        if n in skip: continue
        a=np.array(L); pos=np.stack([a[:,0],a[:,2],a[:,1]],1); yaw=-np.radians(a[:,3]); sz=a[:,4]; seedn+=1
        if n[:4]=='Pine':
            k='ABC'.index(n[4]); ex=pos.copy(); ex[:,:2]+=rng.normal(0,3.2,(len(ex),2)); gi=np.clip((ex[:,1]+128).round().astype(int),0,256),np.clip((ex[:,0]+160).round().astype(int),0,320); ok=(cc[gi][:,2]>.5)&(cc[gi][:,0]<.15)&(cc[gi][:,1]<.3); ex[:,2]=hh[gi]-.1; pos=np.concatenate([pos,ex[ok]]); yaw=np.concatenate([yaw,yaw[ok]+2]); sz=np.concatenate([sz,sz[ok]*.8]); nm=f'sp{k}{bi}'; many('P'+nm,spruce(nm,(9.5,7.5,11)[k],(2.2,2.0,2.4)[k],k+1,.60),pos,sz,yaw)
        elif n[:5] in('JTree','PalmA','PalmB'):
            if n[:5]=='JTree': ex=pos.copy(); ex[:,:2]+=rng.normal(0,3.6,(len(ex),2)); gi=np.clip((ex[:,1]+128).round().astype(int),0,256),np.clip((ex[:,0]+160).round().astype(int),0,320); ok=(cc[gi][:,2]<.3)&(cc[gi][:,0]<.12)&(hh[gi]>1.6)&(cc[gi][:,1]<.3); ex[:,2]=hh[gi]-.1; pos=np.concatenate([pos,ex[ok]]); yaw=np.concatenate([yaw,yaw[ok]+2]); sz=np.concatenate([sz,sz[ok]*.85])
            many('J'+n+str(bi),thing(n,0,0.),pos,sz,yaw)
        else:
            o=thing(n,0,1. if bi==0 else 0.)
            for i in range(len(pos)): q=put(o,tuple(pos[i]),math.degrees(yaw[i]),sz[i],i==0)
    shoot_exr('C:/tmp/key/isle_bg',W,W//2,S)
else:
    s.render.film_transparent=True; passes(); DEF['ClothRed']['trans']=.62; DEF['ClothSun']['trans']=.62; DEF['ClothSail']['trans']=.62; F=(Vector((2,40,-8))-Vector(CAM)).normalized(); R=F.cross(Vector((0,0,1))).normalized(); U=R.cross(F)
    wind=[('scarf0_1',-46,6,-10),('scarf0_2',-16,8,10),('scarf0_3',18,-10,-8),('scarf1_1',-58,-8,12),('scarf1_2',14,8,-10),('scarf1_3',-20,-6,10)]
    for nm,(dx,dy,dist),yaw,bank,tint,fr,sd in (('Cy',(1.95,-1.62,8.2),-16,-15,(.004,.235,.46),6,1),('Or',(-2.7,1.05,17.),10,12,(.80,.115,.008),12,2)):
        at=Vector(CAM)+F*dist+R*dx+U*dy; r=penguin(nm,tuple(at),180+yaw,tint,act='Hang',frame=fr,pose=wind,seed=sd,strands=260000 if nm=='Cy' else 120000); rig=r['Rig']; e=Euler((math.radians(-14),math.radians(bank),0),'XYZ').to_matrix().to_4x4(); mw=Matrix.Translation(at)@Euler((0,0,math.radians(180+yaw)),'XYZ').to_matrix().to_4x4()@Euler((math.radians(36 if nm=='Cy' else 16),math.radians(-bank),0),'XYZ').to_matrix().to_4x4(); rig.matrix_world=mw
        gl=thing('Glider',0,0.); gl.data=gl.data.copy()
        for i,m0 in enumerate(gl.data.materials):
            if m0.name.startswith(('ClothRed','ClothSun','ClothSail')):
                m1=m0.copy(); gl.data.materials[i]=m1; tn={'ClothRed':((.02,.50,1.6),(1.5,.30,.03)),'ClothSun':((.80,.90,.94),(1,.62,.16)),'ClothSail':((.86,.90,.92),(.95,.86,.70))}[m0.name[:-3]][0 if nm=='Cy' else 1]
                for q in m1.node_tree.nodes:
                    if q.type=='MIX': q.inputs[7].default_value=(*tn,1)
        print('glider',[m.name for m in gl.data.materials])
        gl.matrix_world=mw@Matrix.Translation((0,-.10,1.13))@Matrix.Rotation(math.pi if 'turn' in arg else 0,4,'Z')@Matrix.Scale(1.12,4)
    shoot_exr('C:/tmp/key/isle_fg',W,W//2,S)
