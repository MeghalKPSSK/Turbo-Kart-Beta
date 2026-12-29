"""Every sound in the game that is not an engine: made here from noise, struck metal and air. No recordings. Engines are Motor.cs."""
import numpy as np, scipy.signal as S, scipy.io.wavfile as W, os
R=44100; OUT=os.path.join(os.path.dirname(__file__),'../../../UnityGame/Assets/Game/Resources/Sounds'); os.makedirs(OUT,exist_ok=True); g=np.random.default_rng(7)
T=lambda s:np.arange(int(s*R))/R
def noise(s): return g.standard_normal(int(s*R))
def band(x,lo,hi,o=2): return S.sosfilt(S.butter(o,[lo,min(hi,R*.49)],'band',fs=R,output='sos'),x)
def low(x,f,o=2): return S.sosfilt(S.butter(o,f,'low',fs=R,output='sos'),x)
def high(x,f,o=2): return S.sosfilt(S.butter(o,f,'high',fs=R,output='sos'),x)
def modes(s,f0,f1,n,d0,d1,tilt=.6):
    t=T(s); y=np.zeros_like(t)
    for f in np.exp(g.uniform(np.log(f0),np.log(f1),n)): d=np.exp(g.uniform(np.log(d0),np.log(d1))); y+=(f0/f)**tilt*g.uniform(.4,1)*np.sin(2*np.pi*f*t+g.uniform(0,6.28))*np.exp(-t/d)
    return y/np.sqrt(n)
def grains(s,rate,f0,f1,decay,fall):
    y=np.zeros(int(s*R)); t=0
    while True:
        t+=g.exponential(1/rate)/max(.02,np.exp(-t/fall)); i=int(t*R)
        if i>=len(y)-200: return y
        L=min(len(y)-i,int(R*decay*6)); q=np.arange(L)/R; f=np.exp(g.uniform(np.log(f0),np.log(f1))); y[i:i+L]+=g.uniform(.2,1)**2*np.exp(-t/fall)*np.sin(2*np.pi*f*q)*np.exp(-q/decay)
def loop(x,fade=.35):
    n=int(fade*R); w=np.linspace(0,1,n); a=x[:n]*np.sqrt(w)+x[-n:]*np.sqrt(1-w); return np.concatenate([a,x[n:-n]])
def save(name,x,peak=.9,rms=None,clean=False):
    x=x-x.mean(); x=x/np.abs(x).max()*peak
    if rms: x=np.tanh(x*(10**(rms/20)/np.sqrt((x**2).mean())))*.98 if 10**(rms/20)/np.sqrt((x**2).mean())>1 else x*(10**(rms/20)/np.sqrt((x**2).mean()))
    if not clean: n=int(.012*R); x[-n:]*=np.linspace(1,0,n)
    W.write(os.path.join(OUT,name+'.wav'),R,(x*32700).astype(np.int16)); print(name.ljust(12),f'{len(x)/R:5.2f}s rms {20*np.log10(np.sqrt((x**2).mean())):.0f}')

# ---- things being hit
def thump(s,f,d,drop=.5): t=T(s); return np.sin(2*np.pi*np.cumsum(f*(1+drop*np.exp(-t/.02)))/R)*np.exp(-t/d)
for k in range(3):   # light, hard, wreck
    s=[.6,1.2,2.2][k]; t=T(s); x=thump(s,[95,72,55][k]*g.uniform(.95,1.05),[.05,.1,.17][k])*[.8,1.3,1.8][k]
    x+=low(noise(s),[2600,3400,4200][k])*np.exp(-t/[.02,.045,.08][k])*[.7,1.1,1.5][k]
    x+=modes(s,[380,260,170][k],[3800,4600,5200][k],[22,40,60][k],.015,[.09,.2,.34][k])*[.7,1.3,1.6][k]
    if k: x+=grains(s,[0,45,110][k],700,5200,.012,[0,.3,.55][k])*.45; c=np.roll(low(noise(s),1900)*np.exp(-t/.05),int(.055*R)); c[:int(.05*R)]=0; x+=c*.7   # the metal folds just after the hit
    if k==2: x+=grains(s,170,3800,11000,.01,.5)*.5
    save(f'crash{k+1}',np.tanh(x*1.6))
t=T(2.4); x=sum(a*np.sin(2*np.pi*150*q*t+q)*np.exp(-t/d) for q,a,d in ((1,.8,.5),(2.76,1,.75),(5.4,.8,.5),(8.93,.5,.3),(13.3,.35,.16)))*(1+.25*np.sin(2*np.pi*5.3*t)); save('lamp',np.tanh(1.3*(x+low(noise(2.4),3000)*np.exp(-t/.03)*1.3+thump(2.4,85,.08)+np.roll(grains(2.4,30,900,4500,.02,.8)*.3,int(.2*R)))))
t=T(2.6); x=thump(2.6,70,.12)*1.4
for at in np.sort(g.uniform(0,.55,9)): i=int(at*R); L=int(.09*R); q=np.arange(L)/R; x[i:i+L]+=band(g.standard_normal(L),500,3200)*np.exp(-q/g.uniform(.006,.025))*g.uniform(.6,2.4)
env=np.exp(-((t-.75)/.42)**2); x+=high(noise(2.6),2200)*env*.16*(1+.6*low(noise(2.6),14)*20); i=int(1.15*R); x[i:]+=thump(2.6,58,.13)[:len(x)-i]*1.1; save('tree',np.tanh(x*1.2))
t=T(1.5); x=np.zeros_like(t)
for at,a in ((0,1),(.23,.6),(.41,.45),(.62,.3),(.77,.2)): i=int(at*R); x[i:]+=(modes(1.5,330,3900,26,.02,.16)*1.5+low(noise(1.5),2500)*np.exp(-t/.012))[:len(x)-i]*a
save('bin',np.tanh(x))
t=T(.7); save('land',np.tanh(1.5*(thump(.7,62,.1)*1.5+low(noise(.7),700)*np.exp(-t/.05)*2+np.roll(modes(.7,220,2200,18,.01,.07)*.5,int(.03*R)))))
t=T(.16); save('shift',thump(.16,130,.02)+modes(.16,600,3000,10,.004,.02)*.5+high(noise(.16),1500)*np.exp(-t/.004)*.4,.7)
s=3.2; x=np.zeros(int(s*R)); src=noise(s)*(1+.8*np.abs(low(noise(s),30)*18))
for f in np.exp(g.uniform(np.log(420),np.log(5200),26)): b,a=S.iirpeak(f,g.uniform(18,50),fs=R); x+=S.lfilter(b,a,src)*(420/f)**.35
save('scrape',loop(x),rms=-17,clean=True)

# ---- tyres, road, air
def squeal(s,f,wob,seed):
    q=np.random.default_rng(seed); n=int(s*R); slow=low(q.standard_normal(n),7)*70; fast=low(q.standard_normal(n),180)*9; ph=2*np.pi*np.cumsum(f*(1+wob*(slow*.02+fast*.012)))/R; y=sum(np.sin(h*ph+h)/h**.9 for h in range(1,8)); am=1+.5*low(q.standard_normal(n),22)*22
    return S.sosfilt(S.butter(2,[f*.8,f*4.2],'band',fs=R,output='sos'),y*np.clip(am,.15,2.2))
s=4.3; save('squeal',loop(squeal(s,690,1,1)+.7*squeal(s,905,1.2,2)+.45*squeal(s,1120,1.4,3)+band(noise(s),500,2600)*1.1),rms=-17,clean=True)
s=4.3; save('scrub',loop(band(noise(s),160,1300,1)*(1+.5*low(noise(s),18)*22)+band(noise(s),1500,4200,1)*.35),rms=-18,clean=True)
s=5.3; save('road',loop(low(noise(s),190,1)*3+band(noise(s),240,820,1)*.8+high(noise(s),2200,1)*.06),rms=-18,clean=True)
s=5.3; stones=np.zeros(int(s*R))
for i in (g.uniform(0,s-.02,2600)*R).astype(int): L=min(400,len(stones)-i); q=np.arange(L)/R; stones[i:i+L]+=g.uniform(.1,1)**3*np.sin(2*np.pi*np.exp(g.uniform(6.2,8.5))*q)*np.exp(-q/.0016)
save('gravel',loop(stones*2.2+low(noise(s),260,1)*2+band(noise(s),900,4200,1)*.35),rms=-18,clean=True)
s=7.3; m=1+.35*low(noise(s),.9)*110; save('wind',loop(band(noise(s),180,900,1)*np.clip(m,.4,1.8)+high(noise(s),2600,1)*.1),rms=-19,clean=True)
s=3.3; save('nitro',loop(band(noise(s),90,620,1)*2+band(noise(s),2400,8500,1)*.55*(1+.3*low(noise(s),40)*15)),rms=-16,clean=True)
t=T(.9); save('nitro_on',np.tanh(thump(.9,58,.16)*1.3+band(noise(.9),300,6500,1)*np.exp(-t/.22)*np.minimum(1,t/.012)*2.2))

# ---- horns: a steady second that can be held
def horn(fs,rich,edge,rough=.0,s=1.3):
    t=T(s); y=0
    for f in fs: f=round(f); ph=2*np.pi*f*t+rough*np.sin(2*np.pi*31*t); y=y+sum(np.sin(h*ph+h*h*.7)*h**-rich*(1+edge*np.exp(-((h*f-2600)/1100)**2)) for h in range(1,int(15000/f)))
    return y
def held(name,x,r=-15): n=R; save(name,x[:n],rms=r,clean=True)   # whole numbers of hertz, so one second loops without a seam
held('horn_car',horn((415,520),.75,2.4)); held('horn_deep',horn((335,420),.7,2.2)); held('horn_small',horn((470,),.7,2.6)); held('horn_bike',horn((520,),.55,3.2)); held('horn_truck',horn((148,185,222),.55,1.1,.25)); held('horn_rebel',horn((233,294,349,440),.6,1.6,.1))

# ---- places
def room(x,s=2.2): t=T(s); ir=g.standard_normal(len(t))*np.exp(-t/.5); return S.fftconvolve(x,low(ir,1800),'full')[:len(x)]/12
s=14.5; x=low(noise(s),130,1)*5+band(noise(s),200,700,1)*.6*np.clip(1+.8*low(noise(s),.5)*150,.2,2.4); far=np.zeros(int(s*R))
for at,f in ((2.1,(415,520)),(6.6,(335,420)),(7.2,(335,420)),(11.3,(470,))): h=horn(f,1,.6,s=.35)[:int(.35*R)]; i=int(at*R); far[i:i+len(h)]+=h*np.hanning(len(h))
save('city',loop(x+room(far)*.35,1.2),rms=-23,clean=True)
s=14.5; x=band(noise(s),250,1500,1)*.5*np.clip(1+low(noise(s),.4)*160,.25,2.2); birds=np.zeros(int(s*R))
for b in range(9):
    f=g.uniform(2300,5200); at=g.uniform(.3,3); 
    while at<s-1.2:
        for c in range(g.integers(2,6)): d=g.uniform(.04,.13); q=T(d); sweep=g.uniform(-.25,.3); y=np.sin(2*np.pi*np.cumsum(f*(1+sweep*q/d+.03*np.sin(2*np.pi*28*q)))/R)*np.hanning(len(q))*g.uniform(.2,1); i=int(at*R); birds[i:i+len(y)]+=y*(.15+.85*g.random()); at+=d+g.uniform(.03,.09)
        at+=g.uniform(1.5,5)
save('country',loop(x+birds*.5+room(birds)*.6,1.2),rms=-25,clean=True)
s=17.2; t=T(s); sw=np.clip(np.sin(2*np.pi*t/8),0,1)**1.5+.35*np.clip(np.sin(2*np.pi*t/5.33+2),0,1)**2+.18; save('sea',loop(band(noise(s),120,1400,1)*sw*2+high(noise(s),2200,1)*sw**2*.3,1.2),rms=-22,clean=True)

# ---- paper and ink
t=T(.09); save('tick',band(noise(.09),900,5000)*np.exp(-t/.007)+thump(.09,220,.012)*.4,.55)
t=T(.42); save('paper',band(noise(.42),1100,7500,1)*np.exp(-((t-.11)/.08)**2)*(1+.8*np.sign(low(noise(.42),130)))+np.roll(thump(.42,140,.03)*.8,int(.21*R)),.6)
t=T(.6); save('stamp',np.tanh(thump(.6,105,.06)*1.6+band(noise(.6),400,3800)*np.exp(-t/.018)*1.2+np.roll(band(noise(.6),1800,7000)*np.exp(-t/.05)*.25,int(.04*R))),.8)
t=T(.5); save('lost',np.tanh(thump(.5,150,.13,-.2)+band(noise(.5),300,1600)*np.exp(-t/.06)),.7)
t=T(1.1); save('spray',band(noise(1.1),2300,9500,1)*np.minimum(1,t/.05)*np.minimum(1,(1.1-t)/.12)*(1+.2*np.sin(2*np.pi*17*t)),.5)
t=T(.75); save('wrench',np.concatenate([modes(.75,900,5200,14,.01,.05)[:int(.13*R)]*a for a in (1,.7,.9,.75,1)]),.6)

# ---- other people's cars: loops written out by Motor.cs (/tmp/snd/*.raw), with tyres mixed in
for n in ('hum_small','hum_diesel','hum_v8'):
    f=f'/tmp/snd/{n}.raw'
    if not os.path.exists(f): continue
    x=np.fromfile(f,np.float32)[R:R*4+int(.35*R)].astype(float); s=len(x)/R; x=x/np.sqrt((x**2).mean()); y=band(noise(s),350,2400,1); save(n,loop(x+.55*y/np.sqrt((y**2).mean())),rms=-15,clean=True)
