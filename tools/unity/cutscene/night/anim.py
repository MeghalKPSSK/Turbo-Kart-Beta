import cv2,numpy as np,json,sys,subprocess,os
from PIL import Image,ImageDraw,ImageFont
cv2.setNumThreads(1); FPS=24; W,H=1080,1920; PW,PH=1620,2880; f32=np.float32
ss=lambda a,b,x:np.clip((x-a)/(b-a),0,1)**2*(3-2*np.clip((x-a)/(b-a),0,1)); ease=lambda t:float(ss(0,1,t)); out=lambda t:1-(1-min(1,max(0,t)))**3; mix=lambda a,b,t:a+(b-a)*t
T=dict(B=2.8,D=7.4,C=9.5,on=10.0,go=11.55,R=12.05,L=14.75,end=17.3)
ld=lambda f:cv2.imread(f).astype(f32)/255; al=lambda f:cv2.imread(f,0).astype(f32)/255
YY,XX=np.mgrid[0:H,0:W].astype(f32); PY,PX=np.mgrid[0:PH,0:PW].astype(f32); rng=np.random.default_rng(3)
def nz(w,h,s,sd): r=np.random.default_rng(sd).random((int(h/s)+3,int(w/s)+3)).astype(f32); return cv2.resize(r,(w,h),interpolation=cv2.INTER_CUBIC)
# rain: three depths, wrapped so it can fall for ever
def sheet(n,l0,l1,th,a,blur,sl=.13):
    im=np.zeros((H+400,W+200),f32); r=np.random.default_rng(n)
    for _ in range(n):
        x,y,l=r.integers(0,W+200),r.integers(0,H+400),r.uniform(l0,l1); c=r.uniform(.4,1)*a
        for ox in(0,-W-200):
            for oy in(0,-H-400): cv2.line(im,(int(x+ox),int(y+oy)),(int(x+ox-l*sl),int(y+oy+l)),float(c),th,cv2.LINE_AA)
    return cv2.GaussianBlur(im,(0,0),blur) if blur else im
RN=[(sheet(520,14,34,1,.30,.5),1100),(sheet(170,46,100,2,.42,.7),1900),(sheet(26,190,360,4,.40,2.6),3300)]
def rain(f,t,k=(1,1,1)):
    for (im,v),g in zip(RN,k):
        if g<=0: continue
        d=int(t*v)%(H+400); e=int(t*v*.13)%(W+200); q=np.roll(np.roll(im,d,0),-e,1)[200:200+H,100:100+W]; f+=(q*g)[...,None]*np.array((1.,.86,.80),f32)
    return f
def splashes(f,t,mask,n=70):
    o=np.zeros((H,W),f32)
    for i in range(n):
        p=(t*2.6+i*.618)%1; c=int(t*2.6+i*.618); r=np.random.default_rng(i*977+c*31); x,y=int(r.integers(0,W)),int(r.integers(1150,H)); s=.4+1.3*(y-1100)/(H-1100)
        cv2.ellipse(o,(x,y),(int(3+26*p*s),int(1+8*p*s)),0,0,360,float((1-p)*.55),1,cv2.LINE_AA)
        if p<.35: cv2.line(o,(x,y),(x+int(r.integers(-5,6)*s),y-int(18*s*p/.35)),float(.6*(1-p)),1,cv2.LINE_AA)
    return f+(o*mask)[...,None]*np.array((1,.8,.85),f32)
def cam(cx,cy,z,ox=0,oy=0,rot=0): # screen -> plate
    x,y=(XX-W/2-ox)*1.5/z,(YY-H/2-oy)*1.5/z
    if rot: c,s=np.cos(rot),np.sin(rot); x,y=x*c+y*s,-x*s+y*c
    return x+cx,y+cy
def take(im,mx,my): return cv2.remap(im,mx.astype(f32),my.astype(f32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE)
def over(bg,im,a): return bg*(1-a[...,None])+im*a[...,None]
def bloom(f,a=.35,th=.62):
    s=cv2.resize(f,(W//4,H//4),interpolation=cv2.INTER_AREA); b=np.clip(s-th,0,1); g=cv2.GaussianBlur(b,(0,0),7)+cv2.GaussianBlur(b,(0,0),26)*.8; return f+cv2.resize(g,(W,H))*a*2.2
VG=1-.38*ss(.45,1.15,np.hypot((XX-W/2)/W*1.25,(YY-H/2)/H*1.25)); 
def finish(f): return np.clip(f*VG[...,None],0,1)
def glow(f,x,y,r,c,a):
    d=np.hypot(XX-x,YY-y)/r; g=np.exp(-d*d*3.2)*.55+np.exp(-d*9)*1.2; st=np.exp(-np.abs(YY-y)/(r*.018))*np.exp(-np.abs(XX-x)/(r*1.1))*.9; return f+((g+st)*a)[...,None]*np.array(c[::-1],f32)
# hair moves most at the tips, never at the roots
def hairmask(p,a,ymax,root,rad):
    hs=cv2.cvtColor(p,cv2.COLOR_BGR2HSV); dark=(p.max(2)<.30)|((hs[...,0]>245)&(hs[...,0]<300)&(hs[...,1]>.45)); m=(dark&(a>.5)).astype(f32)*ss(ymax,ymax-160,PY); m=cv2.resize(cv2.GaussianBlur(cv2.resize(m,(PW//4,PH//4)),(0,0),9),(PW,PH)); return m*ss(rad*.25,rad,np.hypot(PX-root[0],(PY-root[1])*1.0))
P={};
def need(k):
    if k in P: return P[k]
    p,b,a=ld(f'p{k}2.png'),ld(f'b{k}.png'),al(f'a{k}.png'); d=dict(p=p,b=b,a=a)
    if k=='A': d['h']=hairmask(p,a,1760,(1480,1060),950)
    if k=='B': d['h']=hairmask(p,a,1330,(1480,260),1400)
    P.clear(); P[k]=d; return d
WN=nz(PW,PH,9,5)
def water(mx,my,t,y0,y1,amp=5):
    w=ss(y0,y1,my); s=.5+1.2*ss(y0,PH,my); return mx+w*s*amp*(np.sin(my/(7*s)+t*6+np.sin(mx/90)*2)+.6*np.sin(my/(15*s)-t*4.3+mx/60)), my+w*s*1.6*np.sin(mx/30+t*5)
def spark(f,mx,my,t,y0,y1):
    n=np.sin(mx/7+np.sin(my/5)*2+t*7)*np.sin(my/3.2-t*9+mx/40); return f*(1+(ss(y0,y1,my)*ss(.55,.95,n)*.45)[...,None])
# ---- face acting on the close-up
XL=np.arange(PW,dtype=f32); cv=lambda xs,ys:np.interp(XL,xs,ys).astype(f32)
EY=[dict(x0=1186,x1=1500,U=cv([1186,1200,1250,1300,1350,1400,1450,1500],[1372,1346,1322,1300,1281,1263,1255,1250]),L=cv([1186,1220,1260,1300,1350,1400,1450,1480,1500],[1374,1385,1391,1392,1389,1376,1346,1302,1256]),c=(1361,1302)),
    dict(x0=644,x1=890,U=cv([644,700,740,780,820,850,890],[1352,1351,1353,1363,1386,1403,1433]),L=cv([644,670,700,740,780,820,860,890],[1354,1388,1426,1456,1464,1461,1449,1436]),c=(806,1392))]
def face(p,t,lid,talk,look):
    SKIN=np.median(p[1440:1520,1150:1400].reshape(-1,3),0); SKINL=np.median(p[1490:1560,740:860].reshape(-1,3),0)
    y0,y1,x0,x1=1180,2480,600,1560; f=p[y0:y1,x0:x1].copy(); yy,xx=PY[y0:y1,x0:x1],PX[y0:y1,x0:x1]; src=p
    for e in EY:
        U,L=e['U'][None,x0:x1],e['L'][None,x0:x1]; ins=ss(-1,3,yy-U)*ss(-1,3,L-yy)*(xx>e['x0'])*(xx<e['x1'])
        if abs(look[0])+abs(look[1])>.01:
            cx,cy=e['c']; w=np.exp(-(((xx-cx)/95)**2+((yy-cy)/80)**2)**2); q=cv2.remap(src,(xx-look[0]*w).astype(f32),(yy-look[1]*w).astype(f32),cv2.INTER_LINEAR); f=f*(1-ins[...,None])+q*ins[...,None]
        pul=1+.16*np.sin(t*3.2); cx,cy=e['c']; f*=1+(ins*np.exp(-((xx-cx)**2+(yy-cy)**2)/5200)*(pul-.92)*.9)[...,None]
        c=1-lid
        if c>.01:
            Y=U+(L-U)*c; taper=ss(0,26,xx-e['x0'])*ss(0,26,e['x1']-xx); skin=(SKIN if x0+0 and e['x0']>1000 else SKINL)*(1+.06*(WN[y0:y1,x0:x1]-.5))[...,None]; dep=np.clip((yy-U)/np.maximum(L-U,1),0,1); skin=skin*(.80+.20*dep)[...,None]; lb=(30 if e['x0']>1000 else 22)*taper*min(1,c*4); m=ss(-5,3,yy-(U-3-lb))*ss(1,-2,yy-Y)*(xx>e['x0'])*(xx<e['x1']); f=f*(1-m[...,None])+skin*m[...,None]
            th=13*taper+2; lm=ss(-th,-th+4,yy-Y)*ss(5,1,yy-Y)*(xx>e['x0']-4)*(xx<e['x1']+10)*min(1,c*5); f=f*(1-lm[...,None])+np.array((.10,.02,.06),f32)*lm[...,None]; cr=np.exp(-((yy-(U-6+(Y-U)*.18))/2.4)**2)*taper*c*.55; f=f*(1-cr[...,None]*m[...,None])
    if talk>.01:
        o=46*talk; M=cv([1010,1040,1090,1150,1200,1250,1300,1325],[1965,1953,1956,1951,1951,1953,1958,1962])[None,x0:x1]; u=np.clip(1-((xx-1168)/(150-10*talk))**2,0,1)**.5; gap=o*u; top,bot=M-gap*.16,M+gap*.84; s=np.where(yy>bot,gap*.84*np.exp(-(yy-bot)/90)+o*.46*(1-np.exp(-(yy-bot)/90))*np.exp(-((xx-1190)/300)**4)*ss(2470,2300,yy),0); s2=np.where(yy<top,-gap*.16*np.exp(-(top-yy)/40),0)
        q=cv2.remap(f,(xx-x0).astype(f32),(yy-y0-s-s2).astype(f32),cv2.INTER_LINEAR,borderMode=cv2.BORDER_REPLICATE); ins=ss(-1.5,1.5,yy-top)*ss(-1.5,1.5,bot-yy)*(gap>1.5); v=(yy-top)/np.maximum(bot-top,1); inn=np.ones_like(q)*np.array((.13,.055,.17),f32); te=ss(.40,.34,v)*ss(.0,.10,v)*ss(.2,.5,u); inn=inn*(1-te[...,None])+np.array((.74,.68,.78),f32)*te[...,None]; tg=ss(.62,.8,v)*ss(.35,.8,u)*.8; inn=inn*(1-tg[...,None])+np.array((.34,.22,.55),f32)*tg[...,None]; f=q*(1-ins[...,None])+inn*ins[...,None]
    r=p.copy(); r[y0:y1,x0:x1]=f; return r
def char(k,mx,my,t,amp,img=None):
    d=P[k]; w=take(d['h'],mx,my); g=.5+.5*np.sin(t*1.1); q=np.sin(t*2.3+my/260)+.5*np.sin(t*4.1+mx/170+1); dx=-w*amp*(.55+.6*q*.6+.5*g); dy=w*amp*.35*np.sin(t*2.9+mx/210); return take(d['p'] if img is None else img,mx-dx,my-dy),take(d['a'],mx-dx,my-dy)
ENV=json.load(open('env.json')) if os.path.exists('env.json') else []; TALK=lambda t:ENV[int(t*FPS)] if int(t*FPS)<len(ENV) else 0
F1=lambda s:ImageFont.truetype('anton.ttf',s)
def cap(f,txt,y,s,bg,fg,t,a,b,under=(224,0,122)):
    if t<a or t>b: return f
    k=out((t-a)*7); kk=min(1,(b-t)*8); im=Image.new('RGBA',(W,H)); d=ImageDraw.Draw(im); fo=F1(s); w=d.textlength(txt,font=fo); x=(W-w)/2+(1-k)*-260; p,q=s*.42,s*.62; d.polygon([(x-p,y-q-4),(x+w+p+10,y-q+4),(x+w+p,y+q+2),(x-p+8,y+q)],fill=bg+(238,)); d.polygon([(x-p+8,y+q+4),(x+w+p,y+q+6),(x+w+p,y+q+12),(x-p+8,y+q+9)],fill=under+(255,)); d.text((x,y),txt,font=fo,fill=fg+(255,),anchor='lm'); n=np.asarray(im,f32)/255; return over(f,n[...,2::-1],n[...,3]*k*kk)
BLK,WH,YE,PK=(10,8,16),(255,255,255),(226,212,12),(224,0,122)
LG=None
def shotA(t):
    d=need('A'); k=t/T['B']; e=ease(k); z=mix(1.04,1.12,e); cx,cy=mix(790,830,e),mix(1430,1470,e); li=max(0,1-abs(t-1.72)/.05)+max(0,.75-abs(t-1.9)*5)*(t>1.8); mx,my=cam(cx,cy,z); bx,by=water(mx,my,t,2080,2200); sk=ss(1000,300,my); bx=bx+sk*(-t*7); b=take(d['b'],bx,by); b=spark(b,mx,my,t,2120,2300); fl=.55+.45*(np.sin(t*41)>-.75)*(1 if t%1.9>.12 else .3); b*=1+(np.exp(-(((mx-320)/70)**2+((my-1200)/190)**2))*(fl-.72)*1.6)[...,None]; b*=1+(np.exp(-(((mx-560)/120)**2+((my-1870)/60)**2))*.35*np.sin(t*17))[...,None]; b=b*(1+li*.9)+li*.10*np.array((1,.75,.8),f32)*ss(1500,200,my)[...,None]; b=rain(b,t,(1,.6,0)); b=splashes(b,t,ss(2120,2250,my))
    zz=z*1.05; qx,qy=cam(cx-8-10*e,cy+14-10*e+3*np.sin(t*1.9),zz,rot=-.012*e); br=ss(2250,2700,qy)*6*np.sin(t*1.9); q,a=char('A',qx,qy+br,t,26); q=q*(1+li*.35); f=over(b,q,a); f=rain(f,t+5,(0,.7,1)); f=bloom(f); f=cap(f,'PORT VARDHAN',180,66,BLK,WH,t,.45,2.72); return cap(f,'2:14 AM. STILL NO SIGN OF VIKRAM.',1670,44,YE,BLK,t,.85,2.72,(224,0,122))
DR=[(930+i*47%560,(i*.37)%1,.35+.25*((i*7)%5)/5) for i in range(9)]
def shotB(t):
    d=need('B'); q0=t-T['B']; k=q0/(T['D']-T['B']); z=mix(1.03,1.15,ease(k)); cx,cy=mix(800,850,ease(k)),mix(1480,1560,ease(k)); lid=ease((q0-.55)/.20)
    for c in(2.35,4.02): lid=min(lid,min(1,abs(q0-c)/.10)**1.3 if abs(q0-c)<.10 else 1)
    sac=(0,0) if q0<1.5 else ((-7,1) if q0<2.1 else ((4,-1) if q0<3.1 else (0,0))); im=face(d['p'],t,lid,TALK(t),sac); mx,my=cam(cx,cy,z*.985,ox=14*np.sin(t*.7)); b=take(d['b'],mx,my); b=rain(b*.96,t,(1.1,.8,0)); rk=.004*np.sin(t*1.3); qx,qy=cam(cx,cy+4*np.sin(t*2),z,rot=rk); br=ss(2150,2700,qy)*7*np.sin(t*2); q,a=char('B',qx,qy+br,t,34,im); f=over(b,q,a)
    # water running down his face
    o=np.zeros((H,W),f32)
    for i,(x,ph,v) in enumerate(DR):
        u=((t*v+ph)%1)**1.6; y=1420+u*760; X=(x+14*np.sin(y/60+i)-cx)*z/1.5+W/2; Y=(y-cy)*z/1.5+H/2; cv2.line(o,(int(X),int(Y-26)),(int(X+2),int(Y)),.22,2,cv2.LINE_AA); cv2.ellipse(o,(int(X+2),int(Y+3)),(3,6),0,0,360,.75,-1,cv2.LINE_AA)
    for i,(x,y) in enumerate([(1190,2290),(1330,2268),(1085,2215),(640,1010),(560,1240),(1010,1060)]):
        u=(t*.8+i*.29)%1
        if u>.35: s=(u-.35)/.65; X=(x-cx)*z/1.5+W/2; Y=(y-cy)*z/1.5+H/2+s*s*900; cv2.ellipse(o,(int(X),int(Y)),(3,int(7+s*12)),0,0,360,.8,-1,cv2.LINE_AA)
    f=f+cv2.GaussianBlur(o,(0,0),.8)[...,None]*np.array((1,.85,.85),f32); f=rain(f,t+3,(0,.55,1)); f=bloom(f); f=cap(f,"HE'S MY BROTHER.",1610,70,BLK,WH,t,T['B']+1.15,T['D']-.05); f=cap(f,'I FIND HIM FIRST.',1735,70,PK,WH,t,T['B']+2.75,T['D']-.05,(255,255,255)); return f+max(0,.5-q0*5)
def shotD(t):
    d=need('D'); q=t-T['D']; k=q/(T['C']-T['D']); z=mix(1.16,1.34,ease(k)); cx,cy=mix(740,700,k),mix(1560,1600,k); mx,my=cam(cx,cy,z); bx,by=water(mx,my,t,1560,1800); bx=bx-ss(1000,200,my)*t*6; b=take(d['b'],bx,by); b=spark(b,mx,my,t,1600,1900); b=rain(b,t,(1,.7,0)); b=splashes(b,t,ss(1750,1950,my)); st=q*2*np.pi*.95; zz=z*mix(1.10,1.0,k); qx,qy=cam(545+(cx-545)*z/zz,cy+mix(-20,34,k),zz,ox=7*np.sin(st),oy=-9*abs(np.sin(st)),rot=.010*np.sin(st)); u=ss(1830,2600,qy); arm=ss(140,260,abs(qx-548))*ss(1900,2600,qy); qy=qy+arm*16*np.sin(st)*np.sign(qx-548); qx=qx+u*3*np.sin(st+1); h=ss(1720,1500,qy); qx=qx+h*6*np.sin(t*3+qy/40); ch,a=take(d['p'],qx,qy),take(d['a'],qx,qy); f=over(b,ch,a); f=rain(f,t+9,(0,.7,1)); return bloom(f)+max(0,.35-q*4)
def shotC(t):
    d=need('C'); q=t-T['C']; on=t>=T['on']; e=t-T['on']; g=max(0,(t-T['go'])/(T['R']-T['go'])); sh=(3*np.sin(t*88) if on else 0)*(1+g*3); z=mix(1.05,1.13,ease(q/2)); cx,cy=805,1600; mx,my=cam(cx,cy,z*(1+.18*g*g)); bx,by=water(mx,my,t,2280,2400); b=take(d['b'],bx,by); 
    if g>0: b=np.mean([cv2.resize(b,None,fx=s,fy=s)[int((s-1)*H*.55):int((s-1)*H*.55)+H,int((s-1)*W*.5):int((s-1)*W*.5)+W] for s in(1,1+.05*g,1+.10*g,1+.15*g,1+.2*g)],0)
    b=spark(b,mx,my,t,2320,2500); off=1-min(1,e*20) if on else 1; w=(off*ss(2300,2420,my)*(np.exp(-(((mx-540)/330)**2))+np.exp(-(((mx-1440)/190)**2))).clip(0,1))[...,None]; b=b*(1-w)+b*w*.42*np.array((1.1,.62,.85),f32); b=rain(b,t,(1,.7,0)); b=splashes(b,t,ss(2330,2420,my),90); zc=z*(1+1.9*g**2.3); qx,qy=cam(790+(cx-790)/ (1+1.5*g),mix(cy,1985,ease(g*1.2)),zc,ox=sh*.6,oy=sh*.5-(8*out(e*5)*np.exp(-e*4)*np.sin(e*30) if on else 0)); a=take(d['a'],qx,qy); c=take(d['p'],qx,qy)
    lm=np.exp(-(((qx-470)/150)**2+((qy-1905)/80)**2)**1.4)+np.exp(-(((qx-1400)/95)**2+((qy-1920)/90)**2)**1.4); halo=np.exp(-(((qx-480)/330)**2+((qy-1920)/190)**2))+np.exp(-(((qx-1405)/190)**2+((qy-1920)/170)**2)); w=(off*np.clip(lm*.95+halo*.45,0,1))[...,None]; lu=c.max(2,keepdims=True); c=c*(1-w)+np.minimum(c,.9)*w*(.20+.25*(1-lu))*np.array((1.15,.62,.85),f32); f=over(b,c,a)
    if on:
        fl=1+1.3*np.exp(-e*7)+.06*np.sin(t*60)
        for X,Y,r in((470,1900,330),(1402,1915,220)): sx,sy=(X-(790+(cx-790)/(1+1.5*g)))*zc/1.5+W/2,(Y-mix(cy,1985,ease(g*1.2)))*zc/1.5+H/2; f=glow(f,sx,sy,r*fl*(1+g*1.2),(.82,.90,1.),.75*fl)
    f=rain(f,t+2,(0,.7,1.1)); f=bloom(f,.4); f=cap(f,"I DON'T LIFT.",1610,92,YE,BLK,t,T['on']+.65,T['go']+.1); return f+(max(0,.85-e*6) if on else 0)+max(0,g-.72)*3.4
CM=json.load(open('/tmp/an2/cams_drive.json')); ST={}
def strips():
    if ST: return ST
    a=ld('bC.png')[250:1600]; b=ld('bD.png')[250:1480]; b=cv2.resize(b,(1620,1350)); p=np.hstack([a,b[:,::-1],b,a[:,::-1]]); p=cv2.resize(p,None,fx=.9,fy=.9,interpolation=cv2.INTER_AREA); ST['far']=cv2.blur(p,(38,1)); ST['near']=cv2.blur(p,(260,1)); return ST
def shotR(t):
    q=t-T['R']; s=strips(); fi=min(47,int(q*17.5)); M=np.array(CM[str(fi)]); th=np.arctan2(M[0][3],M[1][3]); th0=.21; sh=(th-th0)*2100+q*2600; hz=985+30*np.sin(q*1.4); f=np.zeros((H,W,3),f32); far=s['far']; fh=far.shape[0]; x=int(700+q*700+(th-th0)*900)%far.shape[1]; u=np.roll(far,-x,1)[:,:W]; hb=int(hz)+60; n0=min(fh,hb); f[hb-n0:hb]=u[fh-n0:]; 
    top=hb-n0; f[:max(0,top)]=f[top] if top>0 else 0
    if top>0: f[:top]*=np.linspace(.75,1,top)[:,None,None]
    nr=s['near']; x=int(sh*1.3)%nr.shape[1]; v=np.roll(nr,-x,1)[-430:,:W]; w=ss(0,160,np.arange(430))[:,None,None]*.85; y0=int(hz)+60-430; f[y0:y0+430]=f[y0:y0+430]*(1-w)+v*1.05*w; y0=int(hz)+60; rf=f[:y0][::-1]; rf=cv2.resize(rf,(W,int(y0*1.15)))[:H-y0]; rf=cv2.blur(rf,(9,90)); r=np.random.default_rng(int(t*FPS)); f[y0:y0+len(rf)]=rf*.62+.012; gr=YY[y0:]
    st=nz(W*2,H-y0,1,9) if 'st' not in ST else None
    if st is not None: n=np.random.default_rng(4).random((H-y0,W*3)).astype(f32); n=cv2.blur(n,(240,1)); n=(n-n.mean())/n.std(); ST['st']=cv2.GaussianBlur(n,(0,0),1)
    n=ST['st']; n=np.roll(n,int(q*5200),1)[:len(gr),:W]; f[y0:y0+len(n)]*=np.clip(1+n*.34,.3,2.4)[...,None]
    for yy,th_,l in((1690,17,460),(1150,4,200)):
        for i in range(4): xx=int((i*950-q*4200*(.5 if th_<9 else 1))%3800-900); cv2.line(f,(xx,yy),(xx+l,yy-int(l*.03)),(.80,.72,.78),th_,cv2.LINE_AA)
    g=cv2.imread(f'n/{fi:02d}.png',-1).astype(f32)/255; lm=cv2.imread(f'n/l{fi:02d}.png',0).astype(f32)/255; S=mix(.70,.60,ease(q/2.4)); g[...,:3]*=.84; g=cv2.resize(g,None,fx=S,fy=S,interpolation=cv2.INTER_AREA); lm=cv2.resize(lm,None,fx=S,fy=S); h,w=g.shape[:2]; ox=(W-w)//2+int(mix(-30,20,q/2.6)); oy=1235-h//2+int(2*np.sin(t*60)); full=np.zeros((H,W,4),f32); xa,xb=max(0,-ox),min(w,W-ox); full[oy:oy+h,ox+xa:ox+xb]=g[:,xa:xb]; LM=np.zeros((H,W),f32); LM[oy:oy+h,ox+xa:ox+xb]=lm[:,xa:xb]
    A=full[...,3]; bt=np.where((A>.5).any(0),H-1-np.argmax((A>.5)[::-1],0),0).astype(f32); ok=bt>0; 
    if ok.any(): bt=np.interp(np.arange(W),np.where(ok)[0],bt[ok]).astype(f32); bt=cv2.GaussianBlur(bt[None],(0,0),30)[0]
    my=2*bt[None]-YY+2; rf=cv2.remap(full,XX+5*np.sin(YY/6+t*30),my.astype(f32),cv2.INTER_LINEAR,borderValue=0); rf=cv2.blur(rf,(7,26)); w_=(rf[...,3]*(YY>bt[None]-4)*ss(420,0,YY-bt[None])*.72); f=f*(1-w_[...,None])+rf[...,:3]*(w_*.62)[...,None]; sd=np.exp(-np.abs(YY-bt[None]+4)/20)*ok[None]; f*=1-.75*cv2.GaussianBlur(sd.astype(f32),(0,0),8)[...,None]; f=rain(f,t,(0,0,0)); f=over(f,full[...,:3],A)
    # spray off the tyres
    mist=np.zeros((H,W),f32)
    for i in range(60): u=(t*3.1+i*.137)%1; r=np.random.default_rng(i); b0=.24 if i%2 else .62; x=W*b0-u*520*(.5+r.random())-40; y=np.interp(W*b0,np.arange(W),bt)-u*130*r.random()-4; cv2.circle(mist,(int(x),int(y)),int(6+u*44),float(.16*(1-u)),-1,cv2.LINE_AA)
    f=f+cv2.GaussianBlur(mist,(0,0),12)[...,None]*np.array((1,.62,.72),f32); m=cv2.moments((LM>.4).astype(np.uint8)); nlab,_,stt,cen=cv2.connectedComponentsWithStats(cv2.dilate((LM>.4).astype(np.uint8),np.ones((25,25))))
    for j in range(1,nlab):
        if stt[j][4]>500: f=glow(f,cen[j][0],cen[j][1],110+min(110,stt[j][4]**.5),(.82,.9,1.),.5)
    if 'rs' not in ST: ST['rs']=sheet(70,60,200,2,.45,1.0,sl=-2.4)
    rs=np.roll(np.roll(ST['rs'],int(t*1500)%(H+400),0),-int(t*5200)%(W+200),1)[200:200+H,100:100+W]; f=f+(rs*.55)[...,None]*np.array((1,.85,.85),f32); f=bloom(f,.42); return f+max(0,1-q*5)+max(0,(t-T['L']+.16)*6)
def shotL(t):
    global LG
    d=need('D'); q=t-T['L']; z=2.02+q*.03; mx,my=cam(900,735,z); bx,by=water(mx,my,t,1560,1800); bx=bx-ss(1000,200,my)*q*9; f=take(d['b'],bx,by); f=spark(f,mx,my,t,1600,1900)
    f=cv2.GaussianBlur(f,(0,0),1.6)*.85; f=rain(f,t,(1,.8,0)); f=bloom(f)
    if LG is None: LG=cv2.imread('logo.png',-1).astype(f32)/255
    s=.72*mix(1.5,1,out(q*3.2))*(1+.012*q); g=cv2.resize(LG,None,fx=s,fy=s,interpolation=cv2.INTER_AREA); h,w=g.shape[:2]; can=np.zeros((H,W,4),f32); x0,y0=(W-w)//2,820-h//2; xa=max(0,-x0); xb=min(w,W-x0); can[y0:y0+h,x0+xa:x0+xb]=g[:,xa:xb]; sh=cv2.GaussianBlur(np.roll(can[...,3],16,0),(0,0),18); k=min(1,q*7); f=f*(1-.75*k*sh[...,None]); f=over(f,can[...,:3],can[...,3]*k); f=rain(f,t+4,(0,.35,.9)); return f*min(1,max(0,(T['end']-t)*3))+max(0,1-q*4)
def frame(t):
    f=shotA(t) if t<T['B'] else shotB(t) if t<T['D'] else shotD(t) if t<T['C'] else shotC(t) if t<T['R'] else shotR(t) if t<T['L'] else shotL(t); return (finish(f)*255).astype(np.uint8)
if __name__=='__main__':
    if sys.argv[1]=='snap':
        o=[cv2.resize(frame(float(x)),(540,960),interpolation=cv2.INTER_AREA) for x in sys.argv[2:]]; cv2.imwrite('snap.jpg',np.hstack(o),[1,92])
    else:
        a,b=int(sys.argv[1]),int(sys.argv[2]); pr=subprocess.Popen(f'ffmpeg -y -v error -f rawvideo -pix_fmt bgr24 -s {W}x{H} -r {FPS} -i - -c:v libx264 -crf 18 -preset veryfast -pix_fmt yuv420p part_{a}.tmp.mp4'.split(),stdin=subprocess.PIPE)
        for i in range(a,b): pr.stdin.write(frame(i/FPS).tobytes())
        pr.stdin.close(); assert pr.wait()==0; os.rename(f'part_{a}.tmp.mp4',f'part_{a}.mp4')
