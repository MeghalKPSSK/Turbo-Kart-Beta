import cv2,numpy as np,json,sys
D='/tmp/an2/'
def rd(f): return cv2.imread(f,-1)[...,[2,1,0,3]].astype(np.float32)/255
ss=lambda a,b,x:np.clip((x-a)/(b-a),0,1)**2*(3-2*np.clip((x-a)/(b-a),0,1))
def cel(pre,M,lens,out,lamp=1.,shift=0.,sun=(-.62,.45,.42),scale=1.):
    col,nor,emi=[rd(f'{D}{pre}_{p}.png') for p in('col','nor','emi')]; h,w=col.shape[:2]; A=col[...,3]; lin=lambda q:np.where(q<.04045,q/12.92,((q+.055)/1.055)**2.4); nor[...,:3]=lin(nor[...,:3]/np.maximum(nor[...,3:],1e-3))*nor[...,3:]; An=np.maximum(nor[...,3:],1e-3)
    n=cv2.GaussianBlur(nor[...,:3]/An*2-1,(0,0),1.6*scale); n/=np.linalg.norm(n,axis=2,keepdims=True)+1e-6
    yy,xx=np.mgrid[0:h,0:w].astype(np.float32); f=lens/36*w; d=np.stack([(xx-w/2)/f,-(yy-h/2)/f,-np.ones_like(xx)],2); M=np.array(M)[:3,:3]; d=d@M.T.astype(np.float32); d/=np.linalg.norm(d,axis=2,keepdims=True)
    L=np.array(sun,np.float32); L/=np.linalg.norm(L); nl=(n@L); r=d-2*(d*n).sum(2,keepdims=True)*n; fres=np.clip(1+(d*n).sum(2),0,1)**3
    c=col[...,:3]/np.maximum(A,1e-3)[...,None]; c=cv2.bilateralFilter(c,5,.15,3); mx,mn=c.max(2),c.min(2); hue=cv2.cvtColor(c,cv2.COLOR_RGB2HSV)[...,0]; sat=(mx-mn)/(mx+1e-4)
    pur=cv2.GaussianBlur(((sat>.45)&(hue>240)&(hue<310)&(mx>.2)).astype(np.float32),(0,0),.9*scale); whi=cv2.GaussianBlur(((sat<.2)&(mx>.6)).astype(np.float32),(0,0),.9*scale); pur,whi=ss(.3,.7,pur),ss(.3,.7,whi)*(1-ss(.3,.7,pur))
    t=ss(-.02,.07,nl); t2=ss(.55,.63,nl); up=np.clip(n[...,2],0,1)
    def two(s,l,hi): s,l,hi=[np.array(q,np.float32) for q in(s,l,hi)]; q=s*(1-t[...,None])+l*t[...,None]; return q*(1-.75*t2[...,None])+hi*.75*t2[...,None]
    P=two((.20,.085,.43),(.47,.20,.86),(.70,.40,1.)); Wt=two((.55,.46,.76),(1.,.90,.84),(1,.98,.94)); lum=mx[...,None]; O=two((.035,.025,.07),(.10,.075,.15),(.20,.15,.24))+lum*np.array((.42,.38,.46),np.float32)*(.55+.45*t[...,None])*(sat<.35)[...,None]+c*(sat>=.35)[...,None]*.8
    P+=up[...,None]*np.array((.02,.05,.16)); g=P*pur[...,None]+Wt*whi[...,None]+O*(1-pur-whi)[...,None]
    # the evening sky in the lacquer: a hot band at the horizon, violet above
    el=r[...,2]; az=np.arctan2(r[...,0],r[...,1]); band=ss(-.02,.02,el)*(1-ss(.10,.17,el)); high=ss(.17,.30,el)*(1-ss(.8,1.,el)); blob=.5+.5*np.sin(az*5+shift)*np.sin(az*2.3-shift*1.7+1); gl=(mx<.03)
    car=(pur+whi*.55); body=ss(.35,.5,np.maximum(car,gl*.9)); g+=(band*(.35+.5*ss(.45,.6,blob))*body)[...,None]*np.array((1.,.58,.30)); g+=(high*(.10+.35*fres)*body)[...,None]*np.array((.62,.40,.95))
    hs=ss(.955,.975,(r@L)); g+=(hs*np.maximum(car,.5))[...,None]*np.array((1,.93,.8))
    rim=ss(.66,.82,np.clip(1+(d*n).sum(2),0,1))*ss(-.35,.1,n@np.array((-.8,.1,.5),np.float32)); g+=(rim*.55*np.maximum(car,.4))[...,None]*np.array((1,.62,.42))
    e=np.zeros((h,w),np.float32); nn=cv2.GaussianBlur(nor[...,:3],(0,0),.9*scale)
    for k in range(3): e=np.maximum(e,np.hypot(cv2.Sobel(nn[...,k],cv2.CV_32F,1,0),cv2.Sobel(nn[...,k],cv2.CV_32F,0,1)))
    b=np.zeros((h,w),np.float32)
    for m in(pur,whi): b=np.maximum(b,np.hypot(cv2.Sobel(m,cv2.CV_32F,1,0),cv2.Sobel(m,cv2.CV_32F,0,1))/4)
    ln=np.clip(ss(.45,.9,e)*np.maximum(pur,whi)*.75+ss(.25,.6,b)*.8,0,1)[...,None]; g=g*(1-ln)+np.array((.10,.04,.18))*ln
    em=emi[...,:3]; red=(em[...,0]>em[...,2]*2); E=cv2.GaussianBlur(em.max(2),(0,0),.8); g=np.where((red&(E>.2))[...,None],np.array((1.,.22,.25))*(.7+.5*E[...,None]),g); wl=(~red)*ss(.2,.5,E); g=g*(1-wl[...,None])+wl[...,None]*(np.array((1.,.98,.92))*lamp+np.array((.34,.30,.42))*(1-lamp))
    a=np.clip(cv2.GaussianBlur(A,(0,0),.6)*1.0,0,1); ed=np.clip(a*(1-cv2.erode(A,np.ones((3,3))))*1.6,0,1)[...,None]; g=g*(1-ed)+np.array((.09,.04,.16))*ed
    cv2.imwrite(D+out,(np.dstack([g[...,[2,1,0]],a]).clip(0,1)*255).astype(np.uint8))
if __name__=='__main__':
    if sys.argv[1]=='still':
        C=json.load(open(D+'cams_still.json')); cel('back',C['back'],50,'c_back.png',1,0,(-.3,.75,.4)); cel('lamp',C['lamp'],75,'c_lamp1.png',1); cel('lamp',C['lamp'],75,'c_lamp0.png',0)
    else:
        C=json.load(open(D+'cams_drive.json')); N=48
        for f in range(N): cel(f'd/{f:02d}',C[str(f)],44,f'd/c{f:02d}.png',1,f*.55,scale=.75)
