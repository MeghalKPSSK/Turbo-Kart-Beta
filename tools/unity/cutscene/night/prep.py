import cv2,numpy as np
rd=lambda f,g=0:cv2.imread(f,0 if g else 1); H,W=2880,1620
def poly(p): m=np.zeros((H,W),np.uint8); cv2.fillPoly(m,[np.array(p,np.int32)],255,cv2.LINE_AA); return m
ma,mb=[np.maximum(rd(f'm{k}_a.png',1),0).astype(float) for k in 'AB']; gA=rd('mA_g.png',1).astype(float)
hd=np.maximum(ma,gA*(np.mgrid[0:H,0:W][1]>1010)); hd[2240:]=0; A=np.maximum(np.clip((hd-50)*1.6,0,255),poly([(478,2880),(500,2760),(560,2640),(640,2540),(720,2497),(890,2442),(906,2400),(960,2322),(1140,2187),(1240,2235),(1390,2190),(1560,2000),(1620,1850),(1620,2880)]))
B=np.clip((mb-50)*1.6,0,255); B[2760:]=np.maximum(B[2760:],B[2740:2741]); B=np.maximum(B,poly([(0,2880),(0,2760),(27,2640),(70,2505),(275,2272),(545,2170),(748,2035),(905,1950),(1000,2060),(1200,2270),(1620,2100),(1620,2880)]))
C=np.maximum(np.clip(rd('mC_g.png',1).astype(float)*1.5-20,0,255),poly([(300,2240),(450,2297),(700,2312),(900,2312),(1340,2288),(1552,2240),(1500,2100),(440,2100),(300,2120)]))
d=np.maximum(rd('mD_a.png',1),rd('mD_g.png',1)).astype(float)*1.35; yy,xx=np.mgrid[0:H,0:W]; e=((xx-548)/150)**2+((yy-1655)/185)**2; lum=cv2.GaussianBlur(rd('pD.png'),(0,0),5).max(2); d[(yy<1805)&((e>1)|((lum>105)&(e>.45)))]=0; d[(yy>2640)&(xx<330)]*=0; D=np.clip(d-30,0,255)
for k,m in zip('ABCD',(A,B,C,D)):
    p=rd(f'p{k}.png').astype(np.float32); m=cv2.GaussianBlur(m.astype(np.float32),(0,0),1.3); cv2.imwrite(f'a{k}.png',m)
    s=4; q=cv2.resize(p,(W//s,H//s),interpolation=cv2.INTER_AREA).clip(0,255).astype(np.uint8); mk=(cv2.dilate(cv2.resize(m,(W//s,H//s)),np.ones((15,15)))>20).astype(np.uint8)*255; f=cv2.inpaint(q,mk,9,cv2.INPAINT_TELEA); f=np.where(mk[...,None]>0,cv2.GaussianBlur(f,(0,0),5),f); f=cv2.resize(f.astype(np.float32),(W,H),interpolation=cv2.INTER_CUBIC); w=cv2.GaussianBlur(cv2.dilate(m,np.ones((41,41))),(0,0),9)[...,None]/255; bg=p*(1-w)+f*w
    if k!='C': bg[:40]=bg[40]; bg[-44:]=bg[-45:-44]; p[:40]=p[40:41]; p[-44:]=p[-45:-44]
    if k=='B':
        import scipy.ndimage as N
        v=N.median_filter(p[2280:2400],size=(25,1,1)); w=(np.abs(p[2280:2400]-v).max(2)>7); hh=cv2.blur(w.astype(np.float32),(90,1))>.55; hh=cv2.dilate(hh.astype(np.uint8),np.ones((5,9))); hh[:,:150]=0; p[2280:2400]=np.where(hh[...,None]>0,v,p[2280:2400]); print('line rows',np.where(hh.mean(1)>.2)[0]+2280)
    cv2.imwrite(f'b{k}.png',bg.clip(0,255).astype(np.uint8)); cv2.imwrite(f'p{k}2.png',p.clip(0,255).astype(np.uint8))
o=[]
for k in 'ABCD':
    a=rd(f'a{k}.png',1)[...,None]/255.; o.append(np.vstack([cv2.resize((rd(f'p{k}2.png')*a+np.array((60,200,60))*(1-a)).astype(np.uint8),(480,853)),cv2.resize(rd(f'b{k}.png'),(480,853))]))
cv2.imwrite('mm.jpg',np.hstack(o))
