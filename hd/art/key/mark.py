# mark.py out.png [width]: the name of the game as a see-through picture for the menu (letters from word.py)
import sys; sys.path.insert(0,'C:/tmp/key'); from word import *; from PIL import Image
W=1600; A,B,sc,(w,h),_=mark(W); xs=np.concatenate([p for p in A+B+sc[0]+sc[1]]); w2,h2=int(xs[:,0].max()+4),int(xs[:,1].max()+4); o=np.zeros((h2,w2,4),np.float32); o[...,:3]=1
def lay(ps,c):
    m=draw(w2,h2,ps)[...,None]; a=o[...,3:].copy(); na=m+a*(1-m); o[...,:3]=np.where(na>0,(np.array(c,np.float32)*m+o[...,:3]*a*(1-m))/np.maximum(na,1e-6),o[...,:3]); o[...,3:]=na
for ps,c in ((A,(1,1,1)),(sc[0],(.18,.77,.96)),(sc[1],(1,.49,.19)),(B,(1,.71,.25))): lay(ps,c)
im=Image.fromarray((np.clip(o,0,1)*255+.5).astype(np.uint8)); w=int(sys.argv[2]) if len(sys.argv)>2 else 1024; im.resize((w,round(im.height*w/im.width)),Image.LANCZOS).save(sys.argv[1])
