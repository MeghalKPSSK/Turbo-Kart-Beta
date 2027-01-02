"""Turns the soft banks along the steeper coast into cliffs, straight in the baked island.
Keeps clear of every road, house and place; trees on moved ground move with it. Run once on a fresh bake."""
import json,sys,numpy as np
from scipy.ndimage import maximum_filter,gaussian_filter,distance_transform_edt,zoom,map_coordinates
path='UnityGame/Assets/Game/Resources/World/island.bytes'
d=open(path,'rb').read();c=d.index(b'\n');h=json.loads(d[:c]);W,H,s,x0,z0=h['width'],h['height'],h['step'],h['x0'],h['z0'];n=W*H;at=c+1
if h.get('cliffs'): sys.exit('cliffs are already cut')
land=np.frombuffer(d,np.uint16,n,at).reshape(H,W)*.01-60;rest=at+(n+n%2)*2;tail=bytearray(d[rest:])
P=np.frombuffer(d,np.float32,h['points']*3,rest).reshape(-1,3);o=h['points']*12+h['joins']*8;hs=np.frombuffer(d,np.float32,h['buildings']*10,rest+o).reshape(-1,10);to=o+h['buildings']*40;tr=np.frombuffer(d,np.float32,h['trees']*4,rest+to).reshape(-1,4).copy()
print('house row',hs[0],'tree row',tr[0])
keep=np.ones((H,W),bool)
def mark(x,z):
    i=np.clip(((x-x0)/s).round().astype(int),0,W-1);j=np.clip(((z-z0)/s).round().astype(int),0,H-1);keep[j,i]=False
mark(P[:,0],P[:,2]);mark(hs[:,0],hs[:,2]);mark(np.array([q['x'] for q in h['sites']]),np.array([q['z'] for q in h['sites']]))
clear=np.clip((distance_transform_edt(keep)*s-45)/40,0,1)
shore=distance_transform_edt(land>0)*s                       # metres inland
r=np.random.default_rng(5);f=lambda k:zoom(r.random((H//k+3,W//k+3)),k,order=1)[:H,:W]
top=gaussian_filter(maximum_filter(land,7),1.2);w=clear*np.clip((top-6)/5,0,1)*np.clip((f(9)-.22)/.2,0,1)*np.clip((75-shore)/30,0,1)*np.clip((shore-6)/6,0,1)*(land>.3)
new=land+(top-land).clip(0,13)*w*.92+(f(2)-.5)*5*w
X,Z=np.meshgrid(x0+np.arange(W)*s,z0+np.arange(H)*s);new=np.where(w>0,np.maximum(new,land),land)
i=(tr[:,0]-x0)/s;j=(tr[:,2]-z0)/s;dy=map_coordinates(new-land,[j,i],order=1,mode='nearest');tr[:,1]+=dy
print('cells lifted',(new-land>1).sum(),'most',(new-land).max(),'trees moved',(dy>.2).sum())
h['cliffs']=1;tail[to:to+tr.nbytes]=tr.astype(np.float32).tobytes();q=((new+60)*100).round().astype(np.uint16).tobytes()+(b'\0\0' if n%2 else b'')
open(path,'wb').write(json.dumps(h,separators=(',',':')).encode()+b'\n'+q+bytes(tail));np.save('/tmp/land2.npy',new)
