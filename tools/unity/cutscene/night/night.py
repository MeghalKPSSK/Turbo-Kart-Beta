import sys; sys.path.insert(0,'/tmp/an2'); import cv2,numpy as np,json
from cel import rd,ss
D='/tmp/an2/'; lin=lambda q:np.where(q<.04045,q/12.92,((q+.055)/1.055)**2.4)
def nite(f,M,lens=44):
    col,nor,emi=[rd(f'{D}d/{f:02d}_{p}.png') for p in('col','nor','emi')]; S=1.5; sz=(int(1280*S),int(720*S)); col,nor,emi=[cv2.resize(q,sz,interpolation=cv2.INTER_CUBIC).clip(0,1) for q in(col,nor,emi)]; h,w=col.shape[:2]; A=col[...,3]
    n=lin(nor[...,:3]/np.maximum(nor[...,3:],1e-3))*2-1; n=cv2.GaussianBlur(n,(0,0),1.8); n/=np.linalg.norm(n,axis=2,keepdims=True)+1e-6
    yy,xx=np.mgrid[0:h,0:w].astype(np.float32); F=lens/36*w; d=np.stack([(xx-w/2)/F,-(yy-h/2)/F,-np.ones_like(xx)],2)@np.array(M)[:3,:3].T.astype(np.float32); d/=np.linalg.norm(d,axis=2,keepdims=True); dn=(d*n).sum(2); r=d-2*dn[...,None]*n; fr=np.clip(1+dn,0,1)
    c=cv2.bilateralFilter((col[...,:3]/np.maximum(A,1e-3)[...,None]).astype(np.float32),5,.15,3); mx,mn=c.max(2),c.min(2); hue=cv2.cvtColor(c,cv2.COLOR_RGB2HSV)[...,0]; sat=(mx-mn)/(mx+1e-4)
    pur=ss(.3,.7,cv2.GaussianBlur(((sat>.45)&(hue>240)&(hue<310)&(mx>.2)).astype(np.float32),(0,0),1.2)); whi=ss(.3,.7,cv2.GaussianBlur(((sat<.2)&(mx>.6)).astype(np.float32),(0,0),1.2))*(1-pur)
    L=np.array((.55,.55,.62)); L/=np.linalg.norm(L); nl=n@L; t=ss(.12,.30,nl)[...,None]; t2=ss(.62,.74,nl)[...,None]; v=lambda *q:np.array(q,np.float32)
    P=(v(.095,.02,.30)*(1-t)+v(.235,.035,.66)*t)*(1-t2)+v(.33,.09,.86)*t2; Wt=(v(.33,.28,.46)*(1-t)+v(.66,.60,.77)*t)*(1-t2)+v(.90,.85,.95)*t2; O=v(.018,.012,.035)+.05*t*v(.5,.4,.7)+(mx[...,None]*v(.36,.32,.42)*(.45+.55*t)*(sat<.35)[...,None])+c*(sat>=.35)[...,None]*.6
    g=P*pur[...,None]+Wt*whi[...,None]+O*(1-pur-whi)[...,None]
    # neon on wet lacquer
    el=r[...,2]; az=np.arctan2(r[...,0],r[...,1]); k=f*.42; body=np.maximum(pur+whi*.6,(mx<.03)*.7); hz=ss(-.03,.03,el)*(1-ss(.14,.3,el)); s1=ss(.55,.9,np.sin(az*9+k)); s2=ss(.6,.9,np.sin(az*13-k*1.3+2)); s3=ss(.7,.95,np.sin(az*6+k*.8+4)); g+=(hz*s1*body)[...,None]*v(1.,.18,.62)*.38+(hz*s2*body)[...,None]*v(.35,.35,1.)*.7+(hz*s3*body)[...,None]*v(1.,.66,.30)*.6
    tall=ss(.1,.25,el)*(1-ss(.5,.85,el)); g+=(tall*ss(.8,.97,np.sin(az*15+k))*body)[...,None]*v(.62,.25,1.)*.35; g+=(ss(.93,.985,r@L)*body)[...,None]*v(.95,.9,1.)*.8
    g+=(ss(.60,.85,fr)*ss(-.1,.4,n@v(-.75,-.2,.6))*np.maximum(body,.5))[...,None]*v(1.,.25,.70)*.65; g+=(ss(.60,.85,fr)*ss(-.1,.4,n@v(.75,.2,.6))*np.maximum(body,.5))[...,None]*v(.35,.45,1.)*.5
    nn=cv2.GaussianBlur(nor[...,:3],(0,0),1.3); e=np.zeros((h,w),np.float32)
    for q in range(3): e=np.maximum(e,np.hypot(cv2.Sobel(nn[...,q],cv2.CV_32F,1,0),cv2.Sobel(nn[...,q],cv2.CV_32F,0,1)))
    b=np.zeros((h,w),np.float32)
    for m in(pur,whi): b=np.maximum(b,np.hypot(cv2.Sobel(m,cv2.CV_32F,1,0),cv2.Sobel(m,cv2.CV_32F,0,1))/4)
    ln=np.clip(ss(.32,.65,e)*np.maximum(pur,whi)*.85+ss(.2,.5,b)*.95,0,1)[...,None]; g=g*(1-ln)+v(.02,.008,.05)*ln
    em=emi[...,:3]; wl=(em[...,0]<=em[...,2]*2)*ss(.2,.5,cv2.GaussianBlur(em.max(2),(0,0),1.)); g=g*(1-wl[...,None])+wl[...,None]*v(.92,.97,1.)
    a=cv2.GaussianBlur(A,(0,0),.8); ed=np.clip(a*(1-cv2.erode(A,np.ones((5,5))))*1.5,0,1)[...,None]; g=g*(1-ed)+v(.02,.008,.05)*ed; g=g*(.90-.25*np.clip((yy/h-.45)*2.2,0,1))[...,None]; g=np.where((wl>.5)[...,None],v(.92,.97,1.),g); return np.dstack([g[...,[2,1,0]].clip(0,1),a]).astype(np.float32),wl
if __name__=='__main__':
    C=json.load(open(D+'cams_drive.json')); import os; os.makedirs('n',exist_ok=True)
    for f in ([int(x) for x in sys.argv[1:]] or range(48)): g,wl=nite(f,C[str(f)]); cv2.imwrite(f'n/{f:02d}.png',(g*255).astype(np.uint8)); cv2.imwrite(f'n/l{f:02d}.png',(wl*g[...,3]*255).astype(np.uint8))
