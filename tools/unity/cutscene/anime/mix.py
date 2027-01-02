import wave,numpy as np,subprocess,json
SR=44100; S='/home/claude/mw/UnityGame/Assets/Game/Resources/Sounds/'; D=14.9; n=int(D*SR); M=np.zeros(n)
def rd(f):
    b=subprocess.run(['ffmpeg','-v','error','-i',f,'-ac','1','-ar',str(SR),'-f','f32le','-'],capture_output=True).stdout; return np.frombuffer(b,np.float32).astype(float)
def put(x,t,g=1,fi=.005,fo=.05,ln=None):
    x=x[:int(ln*SR)] if ln else x; x=x.copy(); i=int(t*SR); x=x[:n-i]; a,b=int(fi*SR),int(fo*SR); x[:a]*=np.linspace(0,1,a); x[-b:]*=np.linspace(1,0,b); M[i:i+len(x)]+=x*g
nm=lambda x:x/max(1e-6,np.abs(x).max())

t=np.arange(n)/SR
put(np.tile(nm(rd(S+'sea.wav')),3),0,.15,.4,.6,9.2); put(nm(rd(S+'wind.wav')),0,.10,.4,.6,6); put(nm(rd(S+'wind.wav')),9.2,.20,.05,.3,3.2)
# a soft warm chord bed with a plucked line over it: Am F C G
def note(f0,d,kind):
    u=np.arange(int(d*SR))/SR
    if kind=='pad': return sum(np.sin(2*np.pi*f0*h*(1+e)*u+h)/h**1.7 for h in(1,2,3,4) for e in(-.0016,.0016))*np.clip(u/.7,0,1)*np.clip((d-u)/.8,0,1)
    return sum(np.sin(2*np.pi*f0*h*u)/h**1.5*np.exp(-u*(2.2+h*1.1)) for h in(1,2,3,4,5))*np.clip(u/.004,0,1)
hz=lambda k:440*2**((k-69)/12); mu=np.zeros(n)
def add(x,a,g): 
    i=int(a*SR); x=x[:max(0,n-i)]; mu[i:i+len(x)]+=x*g
for a,ch in((0,(45,57,60,64)),(2.1,(41,57,60,65)),(4.2,(48,55,60,64)),(6.3,(43,55,59,62))):
    for k in ch: add(note(hz(k),2.7,'pad'),a,.05)
for i,k in enumerate((76,72,69,72,77,72,69,72,76,72,67,72,74,71,67,79)): add(note(hz(k),1.8,'pl'),.25+i*.525,.085)
e=mu.copy()
for d,g in((.31,.34),(.62,.2),(.93,.1)): z=int(d*SR); e[z:]+=mu[:-z]*g
M+=e*np.interp(t,[0,8.2,8.5],[1,1,0])
put(nm(rd(S+'lamp.wav')),8.38,.25); put(nm(rd(S+'stamp.wav')),6.0,.22); put(nm(rd(S+'stamp.wav')),9.2,.34)
env=np.zeros(n)
for k,a in((0,4.3),(1,6.35),(2,9.95)):
    v=nm(rd(f'../anime/v_lewis{k}.wav')); q=np.arange(0,len(v)-1,.97); v=np.interp(q,np.arange(len(v)),v); i=int(a*SR); w=np.zeros(n); w[i:i+len(v)]=v; env+=np.abs(w); r=w.copy()
    for d,g in((.021,.12),(.043,.08)): z=int(d*SR); r[z:]+=w[:-z]*g
    duck=np.convolve(np.abs(w)[::441],np.ones(30)/8,'same').repeat(441)[:n]; duck=np.pad(duck,(0,n-len(duck))); M*=1-.5*np.clip(duck,0,1); M+=r*.78
cr=(t>8.0)&(t<8.4); M+=cr*np.sin(2*np.pi*(95*t+1.6*np.sin(2*np.pi*9*t)))*(.5+.5*np.sign(np.sin(2*np.pi*9*t)))*.18
rpm=np.interp(t,[8.4,8.5,8.7,9.15,9.2,10.75,10.82,12.4],[1,7,7.2,4.2,5,8.6,5.6,8.8]); eng=nm(rd(S+'hum_v8.wav')); L=len(eng)-1; e=np.interp(np.cumsum(rpm/2.6)%L,np.arange(L+1),eng)+.35*np.interp(np.cumsum(rpm/1.3)%L,np.arange(L+1),eng); M+=np.tanh(e*2.2)*np.interp(t,[8.39,8.43,12.3,12.5],[0,1,1,0])*(.20+.016*rpm)*np.where((t>9.9)&(t<11.1),.55,1)
put(nm(rd(S+'squeal.wav')),9.2,.22,.01,.15,.6); put(nm(rd(S+'shift.wav')),10.76,.4); put(nm(rd(S+'nitro.wav')),11.3,.26,.05,.2,1.1)
th=rd('/home/claude/mw/UnityGame/Assets/Game/Resources/Music/theme.mp3'); put(nm(th[int(2.7*SR):]),12.4,.62,.01,.7,2.45)
M=np.tanh(M*1.05); M*=.89/np.abs(M).max(); w=wave.open('mix.wav','wb'); w.setparams((1,2,SR,0,'NONE','')); w.writeframes((M*32767).astype('<i2').tobytes()); w.close()
F=int(D*30); f=np.array([env[int(i/30*SR):int((i+1.6)/30*SR)].mean() if i/30<D-.1 else 0 for i in range(F)]); f=np.clip(f/np.percentile(f[f>.01],85),0,1); json.dump(np.repeat(f[::2],2)[:F].tolist(),open('env.json','w'))
for a,b in((0,4),(4.3,5.6),(8.5,9.2),(9.95,10.9),(12.5,14)): print(a,b,'rms',round(M[int(a*SR):int(b*SR)].std(),3))
