import numpy as np,cv2
rng=np.random.default_rng(5); W,H=2600,1500
def fbm(w,h,sx,sy,o=7,sd=0,warp=None):
    r=np.random.default_rng(sd); z=np.zeros((h,w),np.float32); a=1;tot=0
    for k in range(o):
        gw,gh=max(2,int(w/sx*2**k)+3),max(2,int(h/sy*2**k)+3); g=r.random((gh,gw)).astype(np.float32); z+=a*cv2.resize(g,(w,h),interpolation=cv2.INTER_CUBIC); tot+=a; a*=.52
    return z/tot
ss=lambda a,b,x:np.clip((x-a)/(b-a),0,1)**2*(3-2*np.clip((x-a)/(b-a),0,1))
yy,xx=np.mgrid[0:H,0:W].astype(np.float32); HZ=980; v=yy/HZ
st=[(0,(36,28,96)),(.28,(84,52,150)),(.52,(178,82,160)),(.74,(250,128,118)),(.90,(255,186,112)),(1.,(255,226,160)),(1.6,(255,226,160))]
sky=np.stack([np.interp(v,[s[0] for s in st],[s[1][k] for s in st]) for k in range(3)],2).astype(np.float32)/255
sx,sy=1180,905; d=np.hypot(xx-sx,(yy-sy)*1.1); sky+=np.exp(-(d/360)**1.3)[...,None]*np.array((.45,.34,.18)); sky=np.where((d<58)[...,None],np.array((1,.97,.86)),sky)
# stars up high
for _ in range(260):
    x,y=rng.integers(0,W),int(rng.random()**1.6*430); cv2.circle(sky,(int(x),y),int(rng.integers(1,3)),(1.,.95,1.),-1,cv2.LINE_AA)
cl=np.zeros((H,W,4),np.float32)
# big cumulus: density from stacked billows, light from the sun side
def cloud(cx,base,w,h,sd):
    r=np.random.default_rng(sd); dn=np.zeros((H,W),np.float32); ht=np.full((H,W),0,np.float32); n=420
    for i in range(n):
        u=r.normal(0,.36); u=np.clip(u,-1,1); t=r.random()**.8; top=h*(1-abs(u)**1.5)*(.72+.28*np.sin(u*7+sd)); x=cx+u*w; y=base-t*top; rad=(46+74*r.random()**2)*(h/520)*(1.05-.45*t)
        x0,x1,y0,y1=int(max(0,x-rad)),int(min(W,x+rad)),int(max(0,y-rad)),int(min(H,y+rad))
        if x1<=x0 or y1<=y0: continue
        q=rad**2-(xx[y0:y1,x0:x1]-x)**2-(yy[y0:y1,x0:x1]-y)**2; ht[y0:y1,x0:x1]=np.maximum(ht[y0:y1,x0:x1],np.where(q>0,np.sqrt(np.maximum(q,0))+40*r.random(),0))
    nz=fbm(W,H,120,95,5,sd+50); ht2=cv2.GaussianBlur(ht,(0,0),5)+(nz-.5)*46*ss(0,8,ht); m=ss(4,24,ht2)*ss(-10,190,base-yy+30*(nz-.5)); g=cv2.GaussianBlur(ht2,(0,0),8); gx=cv2.Sobel(g,cv2.CV_32F,1,0,ksize=5)/90; gy=cv2.Sobel(g,cv2.CV_32F,0,1,ksize=5)/90
    lx,ly=sx-cx,-420; l=np.hypot(lx,ly); lx/=l; ly/=l; s=-(gx*lx+gy*ly)/np.sqrt(gx**2+gy**2+.55); dep=np.clip((base-yy)/h,0,1); s=s*.75+dep*.55-.12
    c0,c1,c2,c3=[np.array(q)/255 for q in((112,66,140),(196,104,158),(255,160,140),(255,232,196))]; a,b,c=ss(-.24,.06,s),ss(.14,.42,s),ss(.44,.74,s); col=c0*(1-a[...,None])+c1*a[...,None]; col=col*(1-b[...,None])+c2*b[...,None]; col=col*(1-c[...,None])+c3*c[...,None]
    col=col*(1-.35*(1-dep[...,None]))+np.array((1,.72,.55))*.35*(1-dep[...,None]); return m,col
for cx,b,w,h,sd in((420,940,560,640,3),(2130,950,620,760,8),(1330,900,330,230,12)):
    m,c=cloud(cx,b,w,h,sd); a=m[...,None]; cl[...,:3]=cl[...,:3]*(1-a)+c*a; cl[...,3]=np.maximum(cl[...,3],m)
# high thin streaks
s=fbm(W,H,900,70,5,77); q=ss(.55,.72,s)*ss(900,300,yy)*.5; sky=sky*(1-q[...,None])+np.array((1,.62,.66))*q[...,None]
cv2.imwrite('/tmp/an2/sky.jpg',(sky.clip(0,1)*255).astype(np.uint8)[...,::-1],[1,94]); cv2.imwrite('/tmp/an2/clouds.png',(cl.clip(0,1)*255).astype(np.uint8)[...,[2,1,0,3]])
a=cl[...,3:]; o=sky*(1-a)+cl[...,:3]*a; cv2.imwrite('/tmp/an2/prevsky.jpg',cv2.resize((o.clip(0,1)*255).astype(np.uint8)[...,::-1],(1300,750)))
