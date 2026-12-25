# comp.py out [bgexp]: air, light and film look for the dawn picture
import numpy as np, sys
from PIL import Image
from scipy.ndimage import gaussian_filter, zoom
K='C:/tmp/key/'
def lum(a): return a@np.array([.2126,.7152,.0722],np.float32)
def agx(c,contrast=1.0,sat=1.18):
    M=np.array([[.842479062253094,.0784335999999992,.0792237451477643],[.0423282422610123,.878468636469772,.0791661274605434],[.0423756549057051,.0784336,.879142973793104]],np.float32); I=np.array([[1.19687900512017,-.0980208811401368,-.0990297440797205],[-.0528968517574562,1.15190312990417,-.0989611768448433],[-.0529716355144438,-.0980434501171241,1.15107367264116]],np.float32)
    x=np.maximum(c,1e-10)@M.T; x=np.clip((np.log2(np.maximum(x,1e-10))+12.47393)/(4.026069+12.47393),0,1); x2=x*x; x4=x2*x2
    y=15.5*x4*x2-40.14*x4*x+31.96*x4-6.868*x2*x+.4298*x2+.1191*x-.00232; y=np.clip(y,0,1)**(1.0); l=lum(y)[...,None]; y=l+(y-l)*sat; y=np.clip(y,0,1)**contrast if contrast!=1 else y; y=np.clip(y@I.T,0,1); return y  # display-ready (2.2)
def air(rgb,pos,cam,sund,L=2600,Lf=520,base=-66,hs=26,cool=(.40,.46,.66),warm=(1.55,.92,.60),k=1.0):
    """haze with distance, and a thin mist that lies in the valley"""
    d=pos-cam; r=np.linalg.norm(d,axis=-1); hit=(r>1)&(np.abs(pos).sum(-1)>0); r=np.where(hit,r,0); u=d/np.maximum(r,1e-3)[...,None]; c=np.clip((u*sund).sum(-1),0,1); g=(c**8*.75+c**60*.9)[...,None]; col=np.array(cool,np.float32)*(1-.35*g)+np.array(warm,np.float32)*g
    z0,z1=cam[2],pos[...,2]; dz=z1-z0; h=np.where(np.abs(dz)<.5,np.exp(-(z0-base)/hs),(np.exp(-(z0-base)/hs)-np.exp(-(z1-base)/hs))/np.where(np.abs(dz)<.5,1,dz)*hs); t=1-np.exp(-(r/L*np.exp(-np.maximum(z1,0)/2600)+r*np.maximum(h,0)/Lf)*k); t=np.where(hit,t,0)[...,None]; return rgb*(1-t)+col*t
if __name__=='__main__':
    bg=np.load(K+'dawn_bg.npz'); fg=np.load(K+'dawn_fg.npz'); B=bg['rgba'][...,:3]; H,W=B.shape[:2]; az,el=np.radians(np.load(K+'dawn_sun.npy')); S=np.array([np.sin(az)*np.cos(el),np.cos(az)*np.cos(el),np.sin(el)],np.float32); cam=np.load(K+'dawn_cam.npy').astype(np.float32)
    B=air(B,bg['pos'],cam,S,L=3300,Lf=640); F=fg['rgba']; 
    if F.shape[1]!=W: F=np.asarray(zoom(F,(W/F.shape[1],W/F.shape[1],1),order=1))
    a=np.clip(F[...,3:],0,1); im=B*(1-a)+F[...,:3]
    # early morning: the night still sits in the upper left, the day comes from the right
    yy,xx=np.mgrid[0:H,0:W].astype(np.float32); xx/=W; yy/=H; far=(1-a[...,0]); skyp=(np.abs(bg['pos']).sum(-1)<=0)*far
    g=np.clip(1.15*xx-.35*yy+.05,0,1)**1.3; tint=np.stack([.34+.92*g,.47+.62*g,.86+.10*g],-1); im=im*(1+(tint-1)*(far*.80)[...,None]); l=lum(im)[...,None]; sh=np.clip(1-l/.55,0,1)**1.4; im=im*(1+sh*np.array([-.16,-.03,.20],np.float32)*.9); im=im*(1-skyp*(.20*np.clip(1-yy/.30,0,1)+.42*np.clip(1-xx/.72,0,1)**.8))[...,None]; im=im+a*im*np.array([.10,.04,0],np.float32)
    # glow of the lens around bright light
    s=W/1000; b=np.maximum(im-1.0,0); im=im+.10*gaussian_filter(b,(6*s,6*s,0))+.10*gaussian_filter(b,(28*s,28*s,0))+.022*gaussian_filter(im,(90*s,90*s,0))
    im=im*float(sys.argv[2] if len(sys.argv)>2 else .62); o=agx(im,1.38,1.46); 
    if len(sys.argv)>3:
        from word import mark,draw; X0,Y0,WW=.190,.125,.335; A,Bq,sc,(w,h),_=mark(int(WW*W)); of=np.array([X0*W,Y0*H]); sh=gaussian_filter(draw(W,H,[p+of for p in A+Bq],2),(9*s,9*s)); o=o*(1-.16*sh)[...,None]
        for ps,c in ((A,(1,1,1)),(sc[0],(.18,.77,.96)),(sc[1],(1,.49,.19)),(Bq,(1,.71,.25))): m=draw(W,H,[p+of for p in ps],3)[...,None]; o=o*(1-m)+np.array(c,np.float32)*m
    rng=np.random.default_rng(1); o=np.clip(o+rng.normal(0,.0035,o.shape[:2])[...,None],0,1); Image.fromarray((o*255+.5).astype(np.uint8)).save(sys.argv[1],quality=95)
