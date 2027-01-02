import sherpa_onnx as so, wave, numpy as np
def sw(f,x,r):
    w=wave.open(f,'wb'); w.setparams((1,2,r,0,'NONE','')); w.writeframes((np.clip(x,-1,1)*32767).astype('<i2').tobytes()); w.close()
def pitch(x,r):
    o=[]
    for i in range(0,len(x)-2048,512):
        s=x[i:i+2048]; 
        if np.abs(s).max()<.08: continue
        c=np.correlate(s,s,'full')[2047:]; a,b=int(r/300),int(r/60); k=a+c[a:b].argmax()
        if c[k]>.5*c[0]: o.append(r/k)
    return round(float(np.median(o))) if o else 0
R='/home/claude/tts/kokoro-en-v0_19/'; t=so.OfflineTts(so.OfflineTtsConfig(model=so.OfflineTtsModelConfig(kokoro=so.OfflineTtsKokoroModelConfig(model=R+'model.onnx',voices=R+'voices.bin',tokens=R+'tokens.txt',data_dir=R+'espeak-ng-data'),num_threads=2)))
W='/home/claude/tts/sherpa-onnx-whisper-base.en/'; r=so.OfflineRecognizer.from_whisper(W+'base.en-encoder.int8.onnx',W+'base.en-decoder.int8.onnx',W+'base.en-tokens.txt')
for sid,nm in ((5,'adam'),(6,'michael'),(9,'george'),(10,'lewis')):
    for k,tx in enumerate(("He's my brother.","I find him, first.","I don't lift.")):
        a=t.generate(tx,sid=sid,speed=.85); x=np.array(a.samples); sw(f'v_{nm}{k}.wav',x,a.sample_rate); s=r.create_stream(); s.accept_waveform(a.sample_rate,x); r.decode_stream(s); print(nm,k,a.sample_rate,round(len(x)/a.sample_rate,2),s.result.text,pitch(x,a.sample_rate))
