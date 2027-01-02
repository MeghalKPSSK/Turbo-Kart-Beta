import numpy as np
def raster(uv,t,val,size):
    """Every texel's value, interpolated over the triangles; nan where none."""
    out=np.full((size,size,val.shape[1]),np.nan,np.float32); p=uv*size-.5; a,b,c=p[t[:,0]],p[t[:,1]],p[t[:,2]]; d=(b[:,0]-a[:,0])*(c[:,1]-a[:,1])-(c[:,0]-a[:,0])*(b[:,1]-a[:,1])
    lo=np.floor(np.minimum(np.minimum(a,b),c)).astype(int); hi=np.ceil(np.maximum(np.maximum(a,b),c)).astype(int); wh=hi-lo+1; 
    for S in np.unique(wh.max(1)):
        m=np.where((wh.max(1)==S)&(abs(d)>1e-9))[0]
        for q in np.array_split(m,max(1,len(m)*S*S//4000000+1)):
            gy,gx=np.mgrid[0:S,0:S]; X=lo[q,0][:,None]+gx.ravel(); Y=lo[q,1][:,None]+gy.ravel(); A,B,C,D=a[q],b[q],c[q],d[q][:,None]
            w1=((X-A[:,0:1])*(C[:,1:2]-A[:,1:2])-(C[:,0:1]-A[:,0:1])*(Y-A[:,1:2]))/D; w2=((B[:,0:1]-A[:,0:1])*(Y-A[:,1:2])-(X-A[:,0:1])*(B[:,1:2]-A[:,1:2]))/D; w0=1-w1-w2; e=-.12; k=(w0>e)&(w1>e)&(w2>e)&(X>=0)&(Y>=0)&(X<size)&(Y<size); i,j=np.where(k); T=t[q[i]]; out[Y[i,j],X[i,j]]=val[T[:,0]]*w0[i,j][:,None]+val[T[:,1]]*w1[i,j][:,None]+val[T[:,2]]*w2[i,j][:,None]
    return out
