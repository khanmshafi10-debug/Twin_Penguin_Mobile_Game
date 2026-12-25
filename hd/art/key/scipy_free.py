import numpy as np
def up3(a,k):
    """smooth (cubic) enlargement of a grid"""
    def ax(a,axis):
        a=np.moveaxis(a,axis,0).astype(np.float32); n=a.shape[0]; t=np.linspace(0,n-1,(n-1)*k+1); i=np.minimum(t.astype(int),n-2); f=(t-i).astype(np.float32).reshape((-1,)+(1,)*(a.ndim-1)); g=lambda j:a[np.clip(j,0,n-1)]; p0,p1,p2,p3=g(i-1),g(i),g(i+1),g(i+2); r=.5*(2*p1+(p2-p0)*f+(2*p0-5*p1+4*p2-p3)*f*f+(3*p1-p0-3*p2+p3)*f**3); return np.moveaxis(r,0,axis)
    return ax(ax(a,0),1)
