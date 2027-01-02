import wave,numpy as np,subprocess,json
SR=44100; S='/home/claude/mw/UnityGame/Assets/Game/Resources/Sounds/'; D=13.6; n=int(D*SR); M=np.zeros(n)
def rd(f):
    b=subprocess.run(['ffmpeg','-v','error','-i',f,'-ac','1','-ar',str(SR),'-f','f32le','-'],capture_output=True).stdout; return np.frombuffer(b,np.float32).astype(float)
def put(x,t,g=1,fi=.005,fo=.05,ln=None):
    x=x[:int(ln*SR)] if ln else x; x=x.copy(); i=int(t*SR); x=x[:n-i]; a,b=int(fi*SR),int(fo*SR); x[:a]*=np.linspace(0,1,a); x[-b:]*=np.linspace(1,0,b); M[i:i+len(x)]+=x*g
nm=lambda x:x/max(1e-6,np.abs(x).max())
put(np.tile(nm(rd(S+'rain.wav')),3),0,.17,.3,.5,11.15); put(nm(rd(S+'city.wav')),0,.10,.3,.6,7)
put(nm(rd(S+'thunder1.wav')),1.75,.50); 
for t in (.45,.85,2.9,3.75,4.1,5.15,5.4,5.75,7.15,7.31,7.95,9.45,11.15): put(nm(rd(S+'paper.wav')),t,.16)
for t in (2.9,5.15,5.4,7.15,7.31,9.0): put(nm(rd(S+'stamp.wav')),t,.34)
env=np.zeros(n)
for k,t in ((0,3.75),(1,5.45),(2,9.45)):
    v=nm(rd(f'v_lewis{k}.wav')); q=np.arange(0,len(v)-1,.95); v=np.interp(q,np.arange(len(v)),v); i=int(t*SR); w=np.zeros(n); w[i:i+len(v)]=v[:n-i]; env+=np.abs(w); r=w.copy()
    for d,g in ((.021,.16),(.043,.11),(.071,.07)): z=int(d*SR); r[z:]+=w[:-z]*g
    M*=1-.45*np.clip(np.convolve(np.abs(w)[::441],np.ones(30)/8,'same').repeat(441)[:n],0,1); M+=r*.72
# starter, then the V8 following the needle
t=np.arange(n)/SR; cr=(t>7.15)&(t<7.95); M+=cr*np.sin(2*np.pi*(95*t+1.6*np.sin(2*np.pi*9*t)))*(.5+.5*np.sign(np.sin(2*np.pi*9*t)))*.20
rpm=np.interp(t,[7.95,8.06,8.25,8.8,9.3,9.9,10.35,10.7,11.15],[1.,7.,7.2,3.4,2.4,2.6,2.8,6.6,8.5]); eng=nm(rd(S+'hum_v8.wav')); ph=np.cumsum(rpm/2.6)%(len(eng)-1); ph2=(np.cumsum(rpm/1.3))%(len(eng)-1); e=np.interp(ph,np.arange(len(eng)),eng)+.35*np.interp(ph2,np.arange(len(eng)),eng); gate=np.interp(t,[7.94,7.98,11.1,11.25],[0,1,1,0]); M+=np.tanh(e*2.2)*gate*(.22+.05*rpm/2)*np.where((t>9.45)&(t<10.4),.55,1)
put(nm(rd(S+'squeal.wav')),10.35,.30,.01,.1,.8); put(nm(rd(S+'nitro.wav')),10.4,.28,.02,.2,.9); put(nm(rd(S+'crash2.wav')),11.12,.22,.002,.3,.8)
th=rd('/home/claude/mw/UnityGame/Assets/Game/Resources/Music/theme.mp3'); h=SR//20; en=np.array([np.sqrt((th[i:i+h]**2).mean()) for i in range(0,len(th)-h,h)]); j=np.argmax([en[i:i+10].mean()-en[max(0,i-10):i].mean() if i>10 else 0 for i in range(len(en)-60)]); print('theme hit at',j/20); put(nm(th[j*h:]),11.15,.62,.01,.6,2.45)
M=np.tanh(M*1.05); M*=.89/np.abs(M).max(); w=wave.open('mix.wav','wb'); w.setparams((1,2,SR,0,'NONE','')); w.writeframes((M*32767).astype('<i2').tobytes()); w.close()
f=np.array([env[int(i/30*SR):int((i+1.6)/30*SR)].mean() if i/30<D-.1 else 0 for i in range(408)]); f=np.clip(f/ (np.percentile(f[f>.01],85)),0,1); f=np.repeat(f[::2],2)[:408]; json.dump(f.tolist(),open('env.json','w')); print('peak',np.abs(M).max(),'rms',M.std())
