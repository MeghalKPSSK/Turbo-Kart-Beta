import cv2, numpy as np
D='/tmp/anime/'
def rd(v,p): return cv2.imread(f'{D}{v}_{p}.png',-1).astype(np.float32)/255
for v in ('wide','front','lamp'):
    col,lit,nor,emi=[rd(v,p) for p in ('col','lit','nor','emi')]; A=col[...,3]; h,w=A.shape
    c=cv2.bilateralFilter(col[...,:3],7,.15,5); hsv=cv2.cvtColor(c,cv2.COLOR_BGR2HSV); sat,val=hsv[...,1],hsv[...,2]
    purple=((sat>.45)&(hsv[...,0]>240)&(hsv[...,0]<310)&(val>.2)); white=(sat<.2)&(val>.6)
    clean=lambda m,k=5: cv2.medianBlur((m*255).astype(np.uint8),k)>127
    purple,white=clean(purple,7),clean(white,7); L=cv2.GaussianBlur(lit[...,:3].max(2),(0,0),2.2)
    g=np.zeros((h,w,3),np.float32)+np.array([.055,.045,.05])            # blacks (BGR)
    yy,xx=np.mgrid[0:h,0:w]; u=(xx+yy)*.7071; q=(xx-yy)*.7071; P=9.; dot=(np.cos(u*2*np.pi/P)+np.cos(q*2*np.pi/P))/4+.5     # 45deg screentone
    def tone(mask,light,dark,black,lo,hi):
        t=np.clip((L-lo)/(hi-lo),0,1); m=mask[...,None]
        x=np.where((t>.62)[...,None],light,np.where((t>.22)[...,None],np.where((dot>1-((t-.22)/.4)*.9)[...,None],light,dark),black)); g[:]=np.where(m,x,g)
    K=np.array([.055,.045,.05],np.float32)
    lp,hp=np.percentile(L[purple&(A>.5)],[18,82]); lw,hw=np.percentile(L[white&(A>.5)],[15,70])
    tone(purple,np.array([.98,.24,.60]),np.array([.55,.06,.27]),np.array([.22,.02,.11]),lp,hp); tone(white,np.array([.97,.98,.99]),np.array([.62,.56,.60]),np.array([.36,.28,.33]),lw,hw)
    other=~purple&~white; g[other&(L>np.percentile(L[other&(A>.5)],88))]=np.array([.42,.36,.40])
    spec=(lit[...,:3].min(2)>.93)&purple; g[clean(spec,5)]=1
    # ink: silhouette, folds, colour borders
    n=cv2.GaussianBlur(nor[...,:3],(0,0),1.1); e=np.zeros((h,w),np.float32)
    for k in range(3): gx=cv2.Sobel(n[...,k],cv2.CV_32F,1,0); gy=cv2.Sobel(n[...,k],cv2.CV_32F,0,1); e=np.maximum(e,np.hypot(gx,gy))
    fold=np.clip((e-.34)/.25,0,1)*(purple|white)
    bord=np.zeros((h,w),np.float32)
    for m in (purple,white,A>.5): bord=np.maximum(bord,cv2.morphologyEx(m.astype(np.uint8),cv2.MORPH_GRADIENT,np.ones((3,3),np.uint8)).astype(np.float32))
    line=np.clip(cv2.GaussianBlur(np.maximum(fold,bord),(0,0),1.1)*2.4,0,1)[...,None]; g=g*(1-line)+K*line
    a=cv2.GaussianBlur(cv2.dilate((A>.4).astype(np.float32),np.ones((7,7))),(0,0),1); rim=a*(1-cv2.erode(A,np.ones((3,3)))) ; g=np.where((rim>.3)[...,None]&(A<.5)[...,None],K,g)
    off=g.copy(); em=emi[...,:3].max(2); lampm=clean(em>.35,3)&(A>.5); off[lampm]=np.array([.36,.33,.36]); on=g.copy(); red=(emi[...,2]>emi[...,0]*2); on[lampm&~red]=1; on[lampm&red]=np.array([.35,.1,1.])
    for nm,im in (('off',off),('on',on)): cv2.imwrite(f'{D}{v}_{nm}_ink.png',(np.dstack([im,a]).clip(0,1)*255).astype(np.uint8))
    hl=cv2.GaussianBlur(np.where(lampm&~red,1.,0).astype(np.float32),(0,0),3); ys,xs=np.where(lampm&~red); print(v,w,h,'lamps bbox',xs.min(),xs.max(),ys.min(),ys.max(),'car',np.where(A.max(0)>.5)[0][[0,-1]],np.where(A.max(1)>.5)[0][[0,-1]])
    b=np.full((h,w,3),.75); aa=a[...,None]; cv2.imwrite(f'{D}prev_{v}.jpg',((on*aa+b*(1-aa))*255).clip(0,255).astype(np.uint8))
