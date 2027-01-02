import cv2,numpy as np
S=1.5; W,H=1080,1920
# shot: reference frame, frames used, caption boxes (x0,y0,x1,y1, from frame)
shots={'A':(1,list(range(1,79,4)),[(150,120,930,245,9),(60,1600,1020,1730,9)]),'B':(86,list(range(86,161,4)),[(140,1540,940,1640,88),(140,1640,980,1760,124)]),'C':(170,[168,169]+list(range(172,244,3)),[(130,1500,960,1700,170)]),'D':(247,list(range(246,281,2)),[])}
orb=cv2.SIFT_create(5000)
for k,(ref,fr,caps) in shots.items():
    R=cv2.imread(f'f/{ref:03d}.png'); m0=np.full((H,W),255,np.uint8); m0[:24]=0; m0[-24:]=0; kr,dr=orb.detectAndCompute(cv2.cvtColor(R,7),m0); stack=[]; info=[]
    for i in fr:
        I=cv2.imread(f'f/{i:03d}.png'); m=m0.copy()
        for x0,y0,x1,y1,a in caps:
            if i>=a: m[y0:y1,x0:x1]=0
        kp,d=orb.detectAndCompute(cv2.cvtColor(I,7),m); ma=cv2.BFMatcher().knnMatch(d,dr,2); ma=[a for a,b in ma if a.distance<.7*b.distance]
        M,inl=cv2.estimateAffinePartial2D(np.float32([kp[a.queryIdx].pt for a in ma]),np.float32([kr[a.trainIdx].pt for a in ma]),ransacReprojThreshold=1.2,maxIters=5000)
        info.append((i,round(float(np.hypot(M[0,0],M[1,0])),4),int(inl.sum()),len(ma))); M2=M.copy()*S; w=cv2.warpAffine(I,M2,(int(W*S),int(H*S)),flags=cv2.INTER_LANCZOS4,borderValue=(0,0,0)); mm=cv2.warpAffine(m,M2,(int(W*S),int(H*S)),flags=cv2.INTER_NEAREST); stack.append((w,mm))
    print(k,info[::6]); out=np.zeros_like(stack[0][0])
    for y in range(0,out.shape[0],96):
        a=np.stack([s[0][y:y+96] for s in stack]); mk=np.stack([s[1][y:y+96] for s in stack])>128; n=mk.sum(0); z=a.astype(np.int16); z[~mk]=999; z.sort(axis=0); ix=np.clip((n*.38).astype(int),0,len(stack)-1); g=np.take_along_axis(z,ix[None,:,:,None].repeat(3,3),0)[0]; g[n==0]=0; out[y:y+96]=g.clip(0,255)
    cv2.imwrite(f'p{k}.png',out)
