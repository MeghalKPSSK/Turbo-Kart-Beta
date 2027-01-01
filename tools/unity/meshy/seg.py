"""Each design sheet as clean regions: 0 paint, 1 second colour, 2 dark trim, 3 glass, 4 light."""
import sys,os,numpy as np; from PIL import Image; from scipy import ndimage as N
from pathlib import Path; S=str(Path(__file__).resolve().parent/'sheets')+'/'; UP=3
def views(n):
    import re; a=Image.open(S+n+'.png').convert('L'); g=np.asarray(a).astype(float); g2=N.gaussian_filter(g,1); m=N.binary_dilation(np.hypot(N.sobel(g2,0),N.sobel(g2,1))>28,iterations=5); l,k=N.label(m); F=N.find_objects(l); big=np.argsort(-N.sum(m,l,range(1,k+1)))[:4]; B=[(F[i][1].start,F[i][0].start,F[i][1].stop,F[i][0].stop) for i in big]; W=a.width; L=sorted([b for b in B if b[0]+b[2]<W*1.2],key=lambda b:b[1]); R=sorted([b for b in B if b[0]+b[2]>=W*1.2],key=lambda b:b[1]); out={}
    for v,b in zip(('side','top','front','rear'),L+R):
        c=g[b[1]:b[3],b[0]:b[2]]; d=c<115; ys,xs=np.flatnonzero(d.any(1)),np.flatnonzero(d.any(0)); out[v]=c[ys[0]:ys[-1]+1,xs[0]:xs[-1]+1]
    return out
def classes(c,view,mid2=False):
    im=Image.fromarray(c.astype(np.uint8)).resize((c.shape[1]*UP,c.shape[0]*UP),Image.LANCZOS); g=np.asarray(im).astype(float); r=3*UP//2+1
    clean=N.grey_closing(g,size=(2*r+1,2*r+1)); clean=N.median_filter(clean,size=7); k=np.zeros(g.shape,np.uint8); k[clean<158]=1; k[clean<108]=2; k[N.grey_opening(g,size=(3,3))>226]=4
    if not mid2: k[k==1]=2
    H,W=k.shape; dark=N.binary_erosion(k==2,iterations=4); l,q=N.label(dark); obj=N.find_objects(l); A=N.sum(dark,l,range(1,q+1)) if q else []; 
    for i,o in enumerate(obj):
        cy=(o[0].start+o[0].stop)/2/H; cx=(o[1].start+o[1].stop)/2/W; h=(o[0].stop-o[0].start)/H; w=(o[1].stop-o[1].start)/W; a=A[i]/(H*W); fill=A[i]/((o[0].stop-o[0].start)*(o[1].stop-o[1].start))
        ok={'side':cy<.46 and a>.006 and h>.10 and w>.04,'top':a>.012 and abs(cy-.5)<.42 and .18<cx<.93 and h*w<.5 and fill>.35,'front':cy<.48 and a>.05 and w>.3,'rear':cy<.45 and a>.03 and w>.3 and h>.1}[view]
        if ok: z=N.binary_dilation(l==i+1,iterations=6)&(k==2); k[z]=3
    return k
C=np.array([(200,60,60),(60,120,220),(25,25,30),(60,200,120),(255,255,255)],np.uint8)
if __name__=='__main__':
    T=[]
    for f in sorted(os.listdir(S)):
        n=f[:-4]; V=views(n); ims=[]
        for v,c in V.items(): k=classes(c,v,n in('kitsune',)); np.save(f'{n}/{v}_k.npy',k); im=Image.fromarray(C[k]); s=300/max(im.size)*(1.25 if v in('side','top') else .8); ims.append(im.resize((int(im.width*s),int(im.height*s))))
        q=Image.new('RGB',(1290,200),(90,90,90)); x=0
        for i in ims: q.paste(i,(x,5)); x+=i.width+8
        T.append(q)
    o=Image.new('RGB',(1290,200*len(T))); [o.paste(q,(0,i*200)) for i,q in enumerate(T)]; o.save('v/seg.png')
