import sys; sys.path.insert(0,'C:/tmp/key'); from lib import *
arg=sys.argv[sys.argv.index('--')+1:]; part,W,S=arg[0],int(arg[1]),int(arg[2]); crop=len(arg)>3; s=new(); rng=np.random.default_rng(5)
AZ,EL=39,8.5; np.save('C:/tmp/key/dawn_sun.npy',np.array([AZ,EL])); t,b,e,m=sky(T+'belfast_sunset_puresky_4k.hdr',AZ-127.9,1.0); sun(EL,AZ,6.4,(1,.55,.29),.8)
CAM=(0,-6.3,1.62); cam(CAM,(0,20,.05),31); s.camera.data.shift_y=.035; np.save('C:/tmp/key/dawn_cam.npy',np.array(CAM)); DEF['ClothRed']['trans']=.45; DEF['ClothSun']['trans']=.45
# ---- the land
def land(x,y):
    d=np.hypot(x*.9,np.maximum(y,0)); fall=np.where(y>1.6,-(np.clip(y-1.6,0,70)/70)**.82*46-ss(70,330,y)*20,0)
    side=ss(26,190,-x-14+y*-.10)*62*ss(20,120,y)*(1-ss(330,760,y)) + ss(40,230,x-32-y*.12)*48*ss(30,150,y)*(1-ss(330,820,y))
    far=ss(620,2300,y)*95*(.35+.9*ridged(x/900,y/900,5,3)); roll=fbm(x/85,y/85,5,2)*7*ss(8,130,y); path=np.exp(-((x-PX(y))/9)**2)*ss(150,230,y); return fall+side+far+roll*(1-.8*path)-path*1.2
def PX(y): return 18+34*np.sin(y/118+.4)+y*.035
def snowmat(name,rock=False,near=False):
    m=M(name); b=m.bsdf(Roughness=.62); g=m.n('ShaderNodeNewGeometry'); se=m.n('ShaderNodeSeparateXYZ'); m.l(g.outputs['Normal'],se.inputs[0]); n=m.n('ShaderNodeTexNoise'); n.inputs['Scale'].default_value=.006 if rock else .05; n.inputs['Detail'].default_value=9; n.inputs['Roughness'].default_value=.62; m.l(g.outputs['Position'],n.inputs['Vector'])
    if rock:
        n.inputs['Scale'].default_value=.011; n.inputs['Detail'].default_value=14; n.inputs['Roughness'].default_value=.70; ad=m.n('ShaderNodeMath',operation='ADD'); mu=m.n('ShaderNodeMath',operation='MULTIPLY_ADD'); mu.inputs[1].default_value=.55; mu.inputs[2].default_value=-.275; m.l(n.outputs[0],mu.inputs[0]); m.l(se.outputs[2],ad.inputs[0]); m.l(mu.outputs[0],ad.inputs[1]); r=m.n('ShaderNodeMapRange',interpolation_type='SMOOTHSTEP'); r.inputs['From Min'].default_value=.66; r.inputs['From Max'].default_value=.75; m.l(ad.outputs[0],r.inputs[0]); mx=m.n('ShaderNodeMix',data_type='RGBA'); mx.inputs[6].default_value=C(.085,.088,.105); mx.inputs[7].default_value=C(.84,.88,.95); m.l(r.outputs[0],mx.inputs[0]); m.l(mx.outputs[2],b.inputs['Base Color'])
        bu=m.n('ShaderNodeBump'); bu.inputs['Strength'].default_value=.9; bu.inputs['Distance'].default_value=26; n2=m.n('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value=.02; n2.inputs['Detail'].default_value=12; n2.inputs['Roughness'].default_value=.68; m.l(g.outputs['Position'],n2.inputs['Vector']); m.l(n2.outputs[0],bu.inputs['Height']); m.l(bu.outputs[0],b.inputs['Normal'])
    else: b.inputs['Base Color'].default_value=C(.85,.89,.95)
    if near:
        b.inputs['Subsurface Weight'].default_value=.55; b.inputs['Subsurface Radius'].default_value=(.030,.045,.070); b.inputs['Subsurface Scale'].default_value=1; b.inputs['Base Color'].default_value=C(.90,.925,.96)
        n3=m.n('ShaderNodeTexNoise'); n3.inputs['Scale'].default_value=95; n3.inputs['Detail'].default_value=5; m.l(g.outputs['Position'],n3.inputs['Vector']); bu=m.n('ShaderNodeBump'); bu.inputs['Strength'].default_value=.35; bu.inputs['Distance'].default_value=.006; m.l(n3.outputs[0],bu.inputs['Height']); m.l(bu.outputs[0],b.inputs['Normal'])
        gl=m.n('ShaderNodeBsdfGlossy'); gl.inputs['Roughness'].default_value=.18; vo=m.n('ShaderNodeTexVoronoi'); vo.inputs['Scale'].default_value=420; m.l(g.outputs['Position'],vo.inputs['Vector']); nn=m.n('ShaderNodeVectorMath',operation='MULTIPLY_ADD'); nn.inputs[1].default_value=(1.5,1.5,1.5); nn.inputs[2].default_value=(-.75,-.75,-.2); m.l(vo.outputs['Color'],nn.inputs[0]); no=m.n('ShaderNodeVectorMath',operation='NORMALIZE'); m.l(nn.outputs[0],no.inputs[0]); m.l(no.outputs[0],gl.inputs['Normal']); mi=m.n('ShaderNodeMixShader'); mi.inputs[0].default_value=.05; m.l(b.outputs[0],mi.inputs[1]); m.l(gl.outputs[0],mi.inputs[2]); m.l(mi.outputs[0],m.out.inputs[0])
    return m.m
def crest(x,y):
    """the ridge where the two stand: soft drifts, small wind ripples, a rounded edge"""
    z=fbm(x/3.4,y/2.4,4,11)*.20+fbm(x/.9+y*.25,y/.42,4,21)*.035*ss(-6,-1,y+3)+.10*np.exp(-((x-1.1)/1.8)**2-((y-.2)/.9)**2); rip=np.sin((y*6.1+x*1.9+fbm(x/1.3,y/1.3,3,5)*5.2)*2.2)*.0065*np.clip(.5+fbm(x/2.2,y/2.2,3,9)*1.6,0,1); e=1.15+.35*fbm(x/2.6,0*x+3,3,41)+.05*x; k=np.clip(y-e,0,99); return z+rip-.42*k**1.7/(1+.12*k)+.05*np.exp(-(k/.28)**2)*0
P=[(.80,.02),(1.47,.10)]
if part=='bg':
    passes(); rock=snowmat('Rock',True); sn=snowmat('SnowFar')
    x,y=np.meshgrid(np.linspace(-620,620,560),np.concatenate([np.linspace(6,300,240),np.linspace(302,1500,360)])); grid('mid',x,y,land(x,y),sn)
    # far mountains: three chains, each one higher and paler
    def chain(name,y0,y1,w,hi,sc,seed,res,base=-70,mid=0):
        X,Y=np.meshgrid(np.linspace(-w,w,res),np.linspace(y0,y1,int(res*.42))); c=(Y-y0)/(y1-y0); env=np.sin(np.clip(c*1.15,0,1)*np.pi)**.8; side=.42+.58*ss(.02,.75,np.abs(X/w+mid)); Z=base+env*hi*side*ridged(X/sc+3.1,Y/sc,9,seed)**1.35*1.55; grid(name,X,Y,Z,rock); return X,Y,Z
    c1=chain('c1',1500,3600,3200,330,900,61,1100,mid=.16); chain('c2',3400,7200,6000,500,1900,77,1200,mid=-.30); chain('c3',7600,14000,12000,860,3600,91,900,mid=-.20)
    # forest
    n=52000; px=rng.uniform(-560,560,n); py=rng.uniform(22,1450,n)**1.0; d=fbm(px/70,py/70,4,33); keep=(d>-.06+.5*np.exp(-((px-PX(py))/26)**2)-.16*ss(100,30,py))&(np.abs(px)<(py+18)*.78); vx,vy=-8.,372.; keep&=np.hypot((px-vx)/1.5,(py-vy))>40; keep&=~((np.abs(px-(vx+10)*py/vy)<34*py/vy+4)&(py<vy)); keep&=~((np.abs(px)<14+py*.05)&(py<150)); px,py=px[keep],py[keep]; pz=land(px,py)-.25; r=rng.uniform(0,6.28,len(px)); sz=rng.uniform(.62,1.25,len(px)); kind=rng.integers(0,3,len(px)); print('trees',len(px))
    X,Y,Z=c1; k=rng.integers(0,X.size,90000); hx,hy,hz=X.ravel()[k]+rng.uniform(-3,3,len(k)),Y.ravel()[k],Z.ravel()[k]; ok=(hz<-70+150+60*fbm(hx/240,hy/240,3,8))&(fbm(hx/150,hy/150,4,19)>-.10)&(np.abs(hx)<hy*.72)&(hy<2700)&(hz>-66); hx,hy,hz=hx[ok],hy[ok],hz[ok]; print('far trees',len(hx)); px=np.concatenate([px,hx]); py=np.concatenate([py,hy]); pz=np.concatenate([pz,hz-.3]); r=np.concatenate([r,rng.uniform(0,6.28,len(hx))]); sz=np.concatenate([sz,rng.uniform(.8,1.5,len(hx))]); kind=np.concatenate([kind,rng.integers(0,3,len(hx))])
    for i,k in enumerate('ABC'):
        j=kind==i; many(f'pine{k}',spruce('T'+k,(13,10,15)[i],(2.7,2.5,2.9)[i],i+1),np.stack([px,py,pz],1)[j],sz[j],r[j])
    def lamp(at,r,p=60):
        m=bpy.data.materials.get('Lamp')
        if not m: q=M('Lamp'); e=q.n('ShaderNodeEmission'); e.inputs[0].default_value=C(1,.50,.17); e.inputs[1].default_value=p; q.l(e.outputs[0],q.out.inputs[0]); m=q.m
        if 'lamp' not in bpy.data.meshes: bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1); o=bpy.context.object; o.data.name='lamp'; o.data.materials.append(m); o.location=(0,0,-9999)
        o=bpy.data.objects.new('l',bpy.data.meshes['lamp']); bpy.context.scene.collection.objects.link(o); o.location=at; o.scale=(r,r,r)
    for q in ((-28,358),(-8,360),(-40,372),(-18,380),(4,382),(-30,400),(-55,362)): lamp((q[0],q[1],float(land(np.array([q[0]*1.]),np.array([q[1]*1.]))[0])+3.2),.62)
    # the village with its lamps, and the start arch of the course
    ch=thing('Chalet',0,1.); spots=[(-52,352,25,1.25),(-34,366,-20,1.35),(-15,350,10,1.3),(2,368,-30,1.35),(-44,388,50,1.3),(-22,392,0,1.35),(-2,396,-60,1.3),(14,390,15,1.2),(-62,376,80,1.2),(-12,414,30,1.3),(-36,412,-15,1.3),(18,352,-75,1.15)]
    for i,(a,c,tu,z) in enumerate(spots): put(ch,(a,c,float(land(np.array([a*1.]),np.array([c*1.]))[0])-.2),tu,z,i==0)
    ar=thing('Arch',0,1.); ya=330.; put(ar,(float(PX(ya)),ya,float(land(np.array([PX(ya)]),np.array([ya]))[0])),0,1.25,True)
    la=thing('LanternPost',0,1.)
    for i,yy in enumerate(np.linspace(300,760,24)):
        for sg in (-1,1): xx=float(PX(yy))+sg*7.; put(la,(xx,yy,float(land(np.array([xx]),np.array([yy]))[0])),0,1.4,i==0 and sg<0); lamp((xx+sg*-.6,yy,float(land(np.array([xx]),np.array([yy]))[0])+4.0),.42+yy/1500)
    ba=thing('Balloon',0,0.); ba.data.polygons.foreach_set('use_smooth',np.ones(len(ba.data.polygons),bool)); import bmesh; bm=bmesh.new(); bm.from_mesh(ba.data); cl=bm.edges.layers.float.get('crease_edge') or bm.edges.layers.float.new('crease_edge'); [e.__setitem__(cl,1.) for e in bm.edges if len(e.link_faces)!=2 or e.calc_face_angle(0)>.95]; bm.to_mesh(ba.data); bm.free(); q=ba.modifiers.new('s','SUBSURF'); q.levels=q.render_levels=2; ba.data.update(); put(ba,(22,250,28),30,5.6,True); put(ba,(330,760,84),80,8.5); put(ba,(205,980,96),10,8.5)
    shoot_exr('C:/tmp/key/dawn_bg',W,W//2,S)
else:
    s.render.film_transparent=True; passes()
    xs=np.concatenate([np.linspace(-13,-3.2,150,endpoint=False),np.linspace(-3.2,3.6,520),np.linspace(3.62,13,150)]); ys=np.concatenate([np.linspace(-5.4,1.4,560),np.linspace(1.42,16,180)]); x,y=np.meshgrid(xs,ys); z=crest(x,y)
    # their own tracks lead up to where they stand
    def foot(z,fx,fy,a,dep):
        c,si=math.cos(a),math.sin(a); u=(x-fx)*c+(y-fy)*si; v=-(x-fx)*si+(y-fy)*c; near=(np.abs(u)<.3)&(np.abs(v)<.3); pr=np.exp(-((u/.052)**2+(v/.075)**2)**2)
        for q in (-1,0,1): pr=np.maximum(pr,.9*np.exp(-(((u-q*.045-q*.25*(v-.05))/.020)**2+((v-.085)/.055)**2)**2))
        rim=np.exp(-((np.hypot(u/.085,v/.125)-1)/.28)**2)*.22; return z+np.where(near,-dep*pr+dep*rim,0)
    for (tx,ty),sd,bend in ((P[0],3,-.42),(P[1],4,.30)):
        for k in range(1,15):
            yy=ty-.10-k*.30; xx=tx+bend*(k/6.)**1.6*.55; z=foot(z,xx+(.085 if k%2 else -.085),yy,-bend*.10*k**.6,.052+.012*math.sin(k*7+sd))
    for tx,ty in P: z=z-.03*np.exp(-(((x-tx)/.24)**2+((y-ty)/.22)**2)**2)
    grid('crest',x,y,z,snowmat('SnowNear',near=True)); H=lambda a,b:float(crest(np.array([a]),np.array([b]))[0])-.035
    wind=[('scarf0_1',-30,8,-34),('scarf0_2',-20,6,-26),('scarf0_3',14,-10,-14),('scarf1_1',-44,10,-40),('scarf1_2',-16,4,-24),('scarf1_3',20,-12,-10)]
    l=bpy.data.lights.new('Fill','AREA'); l.energy=95; l.size=5; l.color=(.62,.76,1); o=bpy.data.objects.new('Fill',l); bpy.context.scene.collection.objects.link(o); o.location=(-4.2,-4.6,3.4); o.rotation_euler=(Vector((1.1,0,.6))-o.location).to_track_quat('-Z','Y').to_euler()
    l=bpy.data.lights.new('Rim','AREA'); l.energy=620; l.size=1.4; l.color=(1,.55,.27); o=bpy.data.objects.new('Rim',l); bpy.context.scene.collection.objects.link(o); o.location=(4.6,2.9,2.5); o.rotation_euler=(Vector((1.1,0,.65))-o.location).to_track_quat('-Z','Y').to_euler()
    n=260000
    penguin('Cy',(P[0][0],P[0][1],H(*P[0])),184,(.004,.235,.46),frame=12,pose=[('chest',0,0,-8),('neck',0,0,-26),('head',-5,4,-42),('flip.R',0,34,10),('flip.R',-52,0,0),('flip2.R',0,8,4)]+wind,seed=1,strands=n)
    o=penguin('Or',(P[1][0],P[1][1],H(*P[1])),172,(.80,.115,.008),frame=64,pose=[('chest',0,-2,4),('neck',0,0,8),('head',-7,-5,14),('flip.L',0,-5,0)]+wind,seed=2,strands=n); o['Rig'].scale=(1.05,)*3
    if crop: s.render.use_border=True; s.render.use_crop_to_border=True; s.render.border_min_x,s.render.border_max_x,s.render.border_min_y,s.render.border_max_y=.52,.78,.04,.46
    shoot_exr('C:/tmp/key/dawn_fg'+('c' if crop else ''),W,W//2,S)
