# word.py: the wordmark of the game, drawn letter by letter (no font): one stroke width, one corner radius, cut ends.
# The two I are the twins: each wears a small scarf, cyan and orange.
import cv2, numpy as np, sys
def path(pts,r,n=14):
    """a line with round corners. pts: (x,y[,radius])"""
    o=[]; P=[np.array(p[:2],float) for p in pts]; Rr=[(p[2] if len(p)>2 else r) for p in pts]
    for i,p in enumerate(P):
        if i in (0,len(P)-1) or Rr[i]<=0: o.append(p); continue
        a=P[i-1]-p; b=P[i+1]-p; la,lb=np.linalg.norm(a),np.linalg.norm(b); a/=la; b/=lb; th=np.arccos(np.clip(a@b,-1,1)); q=min(Rr[i]/np.tan(th/2),la*(.5 if 1<i else .999),lb*(.5 if i<len(P)-2 else .999)); rr=q*np.tan(th/2); c=p+(a+b)/np.linalg.norm(a+b)*rr/np.sin(th/2); s=p+a*q; e=p+b*q; t0=np.arctan2(*(s-c)[::-1]); t1=np.arctan2(*(e-c)[::-1]); d=(t1-t0+np.pi)%(2*np.pi)-np.pi
        for k in range(n+1): o.append(c+rr*np.array([np.cos(t0+d*k/n),np.sin(t0+d*k/n)]))
    return np.array(o)
def band(pts,w):
    """the outline of a stroke with straight cut ends"""
    p=[pts[0]]; 
    for q in pts[1:]:
        if np.linalg.norm(q-p[-1])>1e-6: p.append(q)
    p=np.array(p); d=np.diff(p,axis=0); d/=np.linalg.norm(d,axis=1,keepdims=True); n=np.stack([-d[:,1],d[:,0]],1); m=np.vstack([n[:1],n[:-1]+n[1:],n[-1:]]); m/=np.linalg.norm(m,axis=1,keepdims=True); k=np.concatenate([[1],1/np.clip((m[1:-1]*n[1:]).sum(1),.35,1),[1]])[:,None]; return np.vstack([p+m*k*w/2,(p-m*k*w/2)[::-1]])
def letters(w,R):
    """cap height 100, y down. every letter: (width, [outlines])"""
    h=w/2; S=lambda *p,r=R:band(path(p,r),w); poly=lambda *p:np.array(p,float); L={}
    L['T']=(74,[S((0,h),(74,h)),S((37,h),(37,100))])
    L['I']=(w,[S((h,0),(h,100))])
    L['N']=(80,[S((h,0),(h,100)),S((80-h,0),(80-h,100)),poly((0,0),(w*1.12,0),(80,100),(80-w*1.12,100))])
    ww=118; ap=8; L['W']=(ww,[poly((0,0),(w*1.05,0),(ww*.30+w*.52,100),(ww*.30-w*.52,100)),poly((ww/2-w*.46,ap),(ww/2+w*.46,ap),(ww*.30+w*.52,100),(ww*.30-w*.52,100)),poly((ww/2-w*.46,ap),(ww/2+w*.46,ap),(ww*.70+w*.52,100),(ww*.70-w*.52,100)),poly((ww-w*1.05,0),(ww,0),(ww*.70+w*.52,100),(ww*.70-w*.52,100))])
    L['P']=(72,[S((h,100),(h,0)),S((h,h),(72-h,h),(72-h,62-h),(h,62-h),r=26)])
    L['E']=(64,[S((h,0),(h,100)),S((h,h),(64,h)),S((h,50),(58,50)),S((h,100-h),(64,100-h))])
    L['G']=(80,[S((80-w*.1,h),(h,h),(h,100-h),(80-h,100-h),(80-h,52)),S((80-w*.0,52),(46,52))])
    L['U']=(78,[S((h,0),(h,100-h),(78-h,100-h),(78-h,0))])
    L['R']=(76,[S((h,100),(h,0)),S((h,h),(74-h,h),(74-h,62-h),(h,62-h),r=26),poly((36-w*.1,62-h),(36+w*1.02,62-h),(77,100),(77-w*1.12,100))])
    L['S']=(74,[S((74-w*.15,h),(h,h),(h,50),(74-h,50),(74-h,100-h),(w*.15,100-h),r=24)])
    L['H']=(80,[S((h,0),(h,100)),S((80-h,0),(80-h,100)),S((h,50),(80-h,50))])
    return L
def line(text,w,R,track,space=44):
    L=letters(w,R); x=0; out=[]; eyes=[]; kern={('T','W'):-4,('P','E'):2,('W','I'):0,('I','N'):3,('U','I'):3}
    for i,c in enumerate(text):
        if c==' ': x+=space; continue
        wd,ps=L[c]; x+=kern.get((text[i-1] if i else '',c),0); out+=[p+np.array([x,0]) for p in ps]
        if c=='I': eyes.append(x)
        x+=wd+track
    return out,x-track,eyes
def draw(W,H,polys,ss=4):
    m=np.zeros((H*ss,W*ss),np.uint8)
    for p in polys: cv2.fillPoly(m,[np.round(p*ss*16).astype(np.int32)],255,cv2.LINE_AA,4)
    return cv2.resize(m,(W,H),interpolation=cv2.INTER_AREA).astype(np.float32)/255
def mark(width,style=0):
    """returns masks (white part, amber part, cyan scarf, orange scarf) and the size"""
    sl=-np.tan(np.radians(9)); 
    a,wa,ey=line('TWIN PENGUIN',19.5,27,15,46); k=1.; gap=26; b,wb,_=line('RUSH',19.5,27,15); top=100+gap; shear=lambda p:np.stack([p[:,0]+(p[:,1]-100)*sl,p[:,1]],1)
    s=width/(wa+38); hgt=int((top+100*k)*s)+4; off=np.array([21,1])
    A=[(shear(p)+off)*s for p in a]; sc=[]
    for e in ey:
        w=19.5; y0,y1=30,47; q=[np.array([(e-3.4,y0),(e+w+3.4,y0),(e+w+3.4,y1),(e-3.4,y1)],float),np.array([(e+w*.42,y1-1),(e+w+1.2,y1-1),(e+w+3.4,y1+22),(e+w*.42+1,y1+26)],float)]; sc.append([(shear(p)+off)*s for p in q])
    B=[(shear(p*k+np.array([0,top]))+off)*s for p in b]; return A,B,sc,(width,hgt),(wa,wb*k,top,k,s,off)
if __name__=='__main__':
    W=1400; A,B,sc,(w,h),_=mark(W); im=np.zeros((h+80,W+80,3),np.float32)+np.array([.16,.15,.27],np.float32); o=np.array([40,40.])
    def lay(polys,c):
        global im; m=draw(W+80,h+80,[p+o for p in polys])[...,None]; im=im*(1-m)+np.array(c,np.float32)*m
    lay(A,(1,1,1))
    # a dark gap round each scarf keeps it readable at small size
    lay(sc[0],(.18,.77,.96)); lay(sc[1],(1,.49,.19)); lay(B,(1,.71,.25)); cv2.imwrite('C:/tmp/key/word.png',(im[...,::-1]*255).astype(np.uint8))
