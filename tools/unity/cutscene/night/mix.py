import wave,numpy as np,subprocess,json
SR=44100; S='/home/claude/mw/UnityGame/Assets/Game/Resources/Sounds/'; D=17.3; n=int(D*SR); M=np.zeros(n)
def rd(f):
    b=subprocess.run(['ffmpeg','-v','error','-i',f,'-ac','1','-ar',str(SR),'-f','f32le','-'],capture_output=True).stdout; return np.frombuffer(b,np.float32).astype(float)
def put(x,t,g=1,fi=.005,fo=.05,ln=None):
    x=x[:int(ln*SR)] if ln else x; x=x.copy(); i=int(t*SR); x=x[:n-i]; a,b=int(fi*SR),int(fo*SR); x[:a]*=np.linspace(0,1,a); x[-b:]*=np.linspace(1,0,b); M[i:i+len(x)]+=x*g
nm=lambda x:x/max(1e-6,np.abs(x).max())

t=np.arange(n)/SR
put(np.tile(nm(rd(S+'rain.wav')),4),0,.20,.3,.8,17.2); put(np.tile(nm(rd(S+'city.wav')),2),0,.09,.3,.8,12)
put(nm(rd(S+'thunder1.wav')),1.72,.55); put(nm(rd(S+'thunder2.wav')),10.0,.30)
def note(f0,d,kind):
    u=np.arange(int(d*SR))/SR
    if kind=='pad': return sum(np.sin(2*np.pi*f0*h*(1+e)*u+h)/h**1.5 for h in(1,2,3,4,5) for e in(-.0022,.0022))*np.clip(u/.6,0,1)*np.clip((d-u)/.8,0,1)
    if kind=='sub': return np.sin(2*np.pi*f0*u+1.2*np.exp(-u*18))*np.exp(-u*1.9)
    return sum(np.sin(2*np.pi*f0*h*u)/h**1.4*np.exp(-u*(2.4+h*1.2)) for h in(1,2,3,4,5))*np.clip(u/.004,0,1)
hz=lambda k:440*2**((k-69)/12); mu=np.zeros(n)
def add(x,a,g): i=int(a*SR); x=x[:max(0,n-i)]; mu[i:i+len(x)]+=x*g
for a,ch in((0,(38,45,53,57)),(2.4,(34,46,53,58)),(4.8,(41,48,53,57)),(7.2,(36,48,52,55))):
    for k in ch: add(note(hz(k),3.1,'pad'),a,.045)
    add(note(hz(ch[0]),2.6,'sub'),a,.20)
for i,k in enumerate((69,74,77,76,74,69,70,74,77,81,79,77,72,77,76,72)): add(note(hz(k),1.9,'pl'),.3+i*.6,.075)
for i in range(4): add(note(hz(38),.5,'sub'),7.6+i*.526,.24)
e=mu.copy()
for d,g in((.3,.36),(.6,.22),(.9,.12)): z=int(d*SR); e[z:]+=mu[:-z]*g
M+=e*np.interp(t,[0,9.9,10.1],[1,1,0])
for a in(7.55,8.08,8.60,9.13): put(nm(rd(S+'stamp.wav')),a,.10)
for a in(.45,.85,3.95,5.55,10.65): put(nm(rd(S+'paper.wav')),a,.13)
for a in(2.8,7.4): put(nm(rd(S+'stamp.wav')),a,.26)
put(nm(rd(S+'lamp.wav')),9.98,.30); env=np.zeros(n)
for k,a in((0,3.95),(1,5.55),(2,10.65)):
    v=nm(rd(f'/tmp/anime/v_lewis{k}.wav')); q=np.arange(0,len(v)-1,.95); v=np.interp(q,np.arange(len(v)),v); i=int(a*SR); w=np.zeros(n); w[i:i+len(v)]=v; env+=np.abs(w); r=w.copy()
    for d,g in((.021,.14),(.043,.10),(.071,.06)): z=int(d*SR); r[z:]+=w[:-z]*g
    duck=np.convolve(np.abs(w)[::441],np.ones(30)/8,'same').repeat(441)[:n]; duck=np.pad(duck,(0,n-len(duck))); M*=1-.5*np.clip(duck,0,1); M+=r*.82
cr=(t>9.62)&(t<10.0); M+=cr*np.sin(2*np.pi*(95*t+1.6*np.sin(2*np.pi*9*t)))*(.5+.5*np.sign(np.sin(2*np.pi*9*t)))*.18
rpm=np.interp(t,[10.,10.1,10.3,11.,11.5,11.56,12.05,13.3,13.37,14.75],[1,7,7.2,2.8,2.6,4,8.2,8.7,5.6,8.9]); eng=nm(rd(S+'hum_v8.wav')); L=len(eng)-1; e=np.interp(np.cumsum(rpm/2.6)%L,np.arange(L+1),eng)+.35*np.interp(np.cumsum(rpm/1.3)%L,np.arange(L+1),eng); M+=np.tanh(e*2.2)*np.interp(t,[9.99,10.03,14.65,14.85],[0,1,1,0])*(.20+.016*rpm)*np.where((t>10.6)&(t<11.5),.5,1)
put(nm(rd(S+'squeal.wav')),11.55,.28,.01,.15,.8); put(nm(rd(S+'spray.wav')),12.05,.25,.05,.3,2.6); put(nm(rd(S+'wind.wav')),12.05,.16,.05,.3,2.7); put(nm(rd(S+'shift.wav')),13.31,.4); put(nm(rd(S+'nitro.wav')),13.7,.26,.05,.2,1.05); put(nm(rd(S+'crash2.wav')),14.74,.2,.002,.3,.8)
th=rd('/home/claude/mw/UnityGame/Assets/Game/Resources/Music/theme.mp3'); put(nm(th[int(2.7*SR):]),14.75,.62,.01,.8,2.5)
M=np.tanh(M*1.05); M*=.89/np.abs(M).max(); w=wave.open('mix.wav','wb'); w.setparams((1,2,SR,0,'NONE','')); w.writeframes((M*32767).astype('<i2').tobytes()); w.close()
F=int(D*24); f=np.array([env[int(i/24*SR):int((i+1.4)/24*SR)].mean() for i in range(F)]); f=np.clip(f/np.percentile(f[f>.01],85),0,1); f=np.where(f<.08,0,f); json.dump(np.repeat(f[::2],2)[:F].tolist(),open('env.json','w')); print('frames',F)
