#!/usr/bin/env python3
"""Blender-compatible procedural (run inside Blender Python or plain Python; profiles identical).
Procedural car builder for Never Lift Rebels .bytes format.
Format (from Art.cs loader): JSON header line + per part float32 verts
(pos3,normal3,uv2,uv2b2) + int32 indices. Loader flips winding, so we
emit Blender-style CCW-outward and let it flip.
Also usable as reference for Blender Python (same profiles)."""
import json, math, struct, os
import numpy as np
from PIL import Image, ImageDraw

OUT = os.path.expanduser("~/workspace/never-lift-rebels/cars")
os.makedirs(OUT, exist_ok=True)

# UV zones in generated atlas: paint(red) glass(green) trim(black) light(cyan-green) tail
UV = {"paint":(0.10,0.90),"glass":(0.10,0.55),"trim":(0.55,0.55),"light":(0.55,0.90),"tail":(0.85,0.90),"plate":(0.85,0.55)}

MATS = [
 ("CarBody",[0.8,0.8,0.8,1],0.4,0.3),("Trim_Black",[0.01,0.01,0.011,1],0,0.6),
 ("Chrome",[0.75,0.75,0.77,1],1,0.18),("Lamp_Head",[0.9,0.95,1,1],0.2,0.1),
 ("Lamp_Tail",[0.6,0.02,0.02,1],0.2,0.2),("Tyre_Rubber",[0.02,0.02,0.022,1],0,0.82),
 ("Wheel_Alloy",[0.62,0.64,0.66,1],1,0.22),("Brake_Disc",[0.45,0.45,0.46,1],1,0.35),
 ("Brake_Caliper",[0.75,0.05,0.03,1],0.3,0.4),("Aero_Carbon",[0.012,0.013,0.015,1],0.2,0.55),
 ("Kit_Paint",[0.8,0.8,0.8,1],0.4,0.3),("Kit_Carbon",[0.02,0.02,0.02,1],0.3,0.3),
 ("Kit_Steel",[0.6,0.6,0.62,1],1,0.3),("Kit_Burnt",[0.35,0.3,0.55,1],1,0.25),
 ("Cabin_Lining",[0.05,0.05,0.06,1],0,0.9),("Cabin_Soft",[0.08,0.08,0.09,1],0,0.8),
 ("Cabin_Leather",[0.12,0.07,0.05,1],0,0.6),("Cabin_Grip",[0.03,0.03,0.03,1],0,0.7),
 ("Cabin_Metal",[0.5,0.5,0.52,1],1,0.35),
]
MID = {m[0]:i for i,m in enumerate(MATS)}

class Part:
    def __init__(s,name,wheel="",pivot=(0,0,0)):
        s.name,s.wheel,s.pivot=name,wheel,pivot
        s.v=[];s.n=[];s.uv=[];s.subs={}  # mat -> indices
    def vert(s,p,n,uv):
        s.v.append(p);s.n.append(n);s.uv.append(uv);return len(s.v)-1
    def tri(s,mat,a,b,c):
        s.subs.setdefault(mat,[]).extend([a,b,c])
    def quad(s,mat,pts,uvkey="paint",n=None):
        # pts 4 CCW from outside
        a,b,c,d=[np.array(p,float) for p in pts]
        nn=n or np.cross(b-a,d-a); L=np.linalg.norm(nn); nn=nn/L if L>1e-9 else np.array([0,1,0.])
        uv=UV[uvkey]; ids=[s.vert(tuple(p),tuple(nn),uv) for p in pts]
        s.tri(mat,ids[0],ids[1],ids[2]);s.tri(mat,ids[0],ids[2],ids[3])
    def box(s,mat,c,size,uvkey="trim",ry=0,rz=0,rx=0):
        cx,cy,cz=c;hx,hy,hz=[x/2 for x in size]
        corners=[(x,y,z) for x in(-hx,hx) for y in(-hy,hy) for z in(-hz,hz)]
        def rot(p):
            x,y,z=p
            for ang,ax in [(rx,'x'),(ry,'y'),(rz,'z')]:
                if not ang: continue
                co,si=math.cos(ang),math.sin(ang)
                if ax=='x': y,z=y*co-z*si,y*si+z*co
                if ax=='y': x,z=x*co+z*si,-x*si+z*co
                if ax=='z': x,y=x*co-y*si,x*si+y*co
            return (x+cx,y+cy,z+cz)
        P=[rot(p) for p in corners]
        faces=[(1,3,7,5),(4,6,2,0),(2,6,7,3),(0,1,5,4),(5,7,6,4),(0,2,3,1)]
        for f in faces: s.quad(mat,[P[i] for i in f],uvkey)
    def cyl(s,mat,c,r,h,axis='x',seg=20,uvkey="trim",cap=True):
        cx,cy,cz=c; rings=[]
        for end in(-h/2,h/2):
            ring=[]
            for i in range(seg):
                a=2*math.pi*i/seg; co,si=math.cos(a)*r,math.sin(a)*r
                p={'x':(cx+end,cy+si,cz+co),'y':(cx+co,cy+end,cz+si),'z':(cx+co,cy+si,cz+end)}[axis]
                ring.append(p)
            rings.append(ring)
        for i in range(seg):
            j=(i+1)%seg
            s.quad(mat,[rings[0][i],rings[0][j],rings[1][j],rings[1][i]],uvkey)
        if cap:
            for ring,flip in [(rings[0],True),(rings[1],False)]:
                cen=s.vert(c,( -1 if flip else 1,0,0) if axis=='x' else (0,1,0),UV[uvkey])
                ids=[s.vert(p,(0,0,1),UV[uvkey]) for p in ring]
                for i in range(seg):
                    j=(i+1)%seg
                    s.tri(mat,cen,ids[j],ids[i]) if flip else s.tri(mat,cen,ids[i],ids[j])

def loft(part,mat,stations,uvkey="paint",cap_front=True,cap_rear=True):
    """stations: list of (z, [(x,y),...] ring CCW seen from front(+z))"""
    rings=[]
    for z,ring in stations:
        ids=[]
        for (x,y) in ring:
            ids.append(part.vert((x,y,z),(0,0,1),UV[uvkey]))
        rings.append(ids)
    # smooth normals later via recompute
    for a,b in zip(rings,rings[1:]):
        n=len(a)
        for i in range(n):
            j=(i+1)%n
            part.tri(mat,a[i],b[i],b[j]);part.tri(mat,a[i],b[j],a[j])
    for ring,front in [(rings[0],True),(rings[-1],False)]:
        if front and not cap_front: continue
        if not front and not cap_rear: continue
        pts=[part.v[i] for i in ring]; cen=tuple(np.mean(pts,axis=0))
        ci=part.vert(cen,(0,0,1 if front else -1),UV[uvkey]); n=len(ring)
        for i in range(n):
            j=(i+1)%n
            part.tri(mat,ci,ring[i],ring[j]) if front else part.tri(mat,ci,ring[j],ring[i])

def ring(w,top,shoulder,bottom,roofw=0.62):
    """Half profile mirrored. Points CCW from front: start top centre go right/down/left/up."""
    hw=w/2
    half=[(0,top),(hw*roofw,top-0.015),(hw*0.92,shoulder+(top-shoulder)*0.45),
          (hw,shoulder),(hw*0.99,(shoulder+bottom)/2),(hw*0.94,bottom+0.06),(hw*0.78,bottom),(0,bottom)]
    pts=half+ [(-x,y) for x,y in reversed(half[1:-1])]
    return pts

def smooth_normals(part):
    v=np.array(part.v,float); n=np.zeros_like(v)
    for idx in part.subs.values():
        for i in range(0,len(idx),3):
            a,b,c=idx[i:i+3]; fn=np.cross(v[b]-v[a],v[c]-v[a])
            for k in(a,b,c): n[k]+=fn
    L=np.linalg.norm(n,axis=1,keepdims=True); L[L==0]=1; part.n=[tuple(x) for x in n/L]

def write_bytes(path,parts,bones=None):
    for p in parts: smooth_normals(p)
    header={"parts":[],"materials":[{"name":m[0],"color":m[1],"metal":m[2],"rough":m[3],"map":"","cut":False} for m in MATS]}
    if bones: header["bones"]=[{"name":k,"at":list(v)} for k,v in bones.items()]
    blob=b""
    for p in parts:
        subs=[];indices=[]
        for mat,idx in p.subs.items():
            subs += [MID[mat],len(idx)]; indices+=idx
        header["parts"].append({"name":p.name,"wheel":p.wheel,"pivot":list(p.pivot),
            "verts":len(p.v),"subs":subs,"indices":len(indices)})
        arr=np.zeros((len(p.v),10),dtype='<f4')
        arr[:,:3]=p.v;arr[:,3:6]=p.n;arr[:,6:8]=p.uv;arr[:,8:10]=p.uv
        blob+=arr.tobytes()+np.array(indices,dtype='<i4').tobytes()
    open(path,'wb').write(json.dumps(header).encode()+b"\n"+blob)
    return os.path.getsize(path)

def wheel(name,pivot,r,width,spokes=5):
    p=Part(name,"WheelPivot_"+name.split("WheelMesh_")[1],pivot)
    # tyre: torus-like loft around x axis
    seg=28; prof=[(-width/2,r*0.82),(-width/2,r*0.97),(-width*0.32,r),(width*0.32,r),(width/2,r*0.97),(width/2,r*0.82)]
    rings=[]
    for x,rr in prof:
        ring=[]
        for i in range(seg):
            a=2*math.pi*i/seg
            ring.append(p.vert((x,math.sin(a)*rr,math.cos(a)*rr),(0,math.sin(a),math.cos(a)),UV["trim"]))
        rings.append(ring)
    for a,b in zip(rings,rings[1:]):
        for i in range(seg):
            j=(i+1)%seg; p.tri("Tyre_Rubber",a[i],b[i],b[j]);p.tri("Tyre_Rubber",a[i],b[j],a[j])
    side=1 if pivot[0]>0 else -1
    # brake disc + caliper inboard
    p.cyl("Brake_Disc",(-side*width*0.18,0,0),r*0.52,0.03,'x',24)
    p.box("Brake_Caliper",(-side*width*0.18,r*0.28,-r*0.30),(0.07,r*0.34,r*0.22))
    # rim lip + spokes + hub, face outboard
    xo=side*width*0.42
    p.cyl("Wheel_Alloy",(xo,0,0),r*0.80,0.035,'x',28)
    # cut look: dark inner disc slightly inboard of lip, spokes over it
    p.cyl("Trim_Black",(xo-side*0.025,0,0),r*0.76,0.02,'x',28)
    for i in range(spokes):
        a=2*math.pi*i/spokes
        cy,cz=math.sin(a)*r*0.42,math.cos(a)*r*0.42
        p.box("Wheel_Alloy",(xo+side*0.012,cy,cz),(0.045,r*0.78,r*0.20),rx=-a)
    p.cyl("Wheel_Alloy",(xo+side*0.02,0,0),r*0.20,0.06,'x',16)
    return p

# car params: id,name,wb,track,r,L,W,roof,spd,acc,hnd,arm,paint, shape dict
CARS=[
 ("car_piccolo","Piccolo S",2.51,.74,.305,4.03,1.69,1.49,3,4,5,2,0xc01818,dict(nose=.72,cab=.18,cabw=.78,deck=.95,hatch=1,flare=.02)),
 ("car_umbra","Umbra GT",2.54,.78,.33,4.31,1.84,1.32,4,4,4,3,0x243b8f,dict(nose=.66,cab=.05,cabw=.70,deck=.88,hatch=.4,flare=.05)),
 ("car_ronin_rx","Ronin RX",2.70,.79,.335,4.47,1.77,1.34,4,4,6,2,0x8f1020,dict(nose=.62,cab=.02,cabw=.68,deck=.86,hatch=.3,flare=.06)),
 ("car_orbit","Orbit TT",2.47,.78,.33,4.18,1.84,1.35,4,5,5,3,0xb9bdc2,dict(nose=.68,cab=-.02,cabw=.72,deck=.90,hatch=.7,flare=.04,round=1)),
 ("car_rallye_e8","Rallye E8",2.62,.76,.325,4.49,1.77,1.45,5,5,5,3,0xd8d8d8,dict(nose=.74,cab=.10,cabw=.76,deck=1.02,hatch=0,flare=.07,wing=1)),
 ("car_rallye_s9","Rallye S9",2.54,.76,.325,4.46,1.74,1.44,5,5,5,3,0x1b4fae,dict(nose=.73,cab=.10,cabw=.76,deck=1.0,hatch=0,flare=.07,wing=1,scoop=1)),
 ("car_ronin_fd","Ronin FD",2.42,.76,.33,4.28,1.76,1.23,5,5,6,2,0xe8b400,dict(nose=.55,cab=-.05,cabw=.66,deck=.80,hatch=.5,flare=.08,popup=1)),
 ("car_venom","Venom V10",2.51,.82,.35,4.46,1.94,1.21,6,5,3,4,0x101114,dict(nose=.58,cab=-.12,cabw=.64,deck=.84,hatch=.2,flare=.10,longnose=1)),
 ("car_rebel_gtr","Rebel GTR",2.73,.84,.35,4.61,1.98,1.37,6,6,5,4,0x2a5cff,dict(nose=.70,cab=.06,cabw=.74,deck=.96,hatch=0,flare=.13,wing=1,wide=1)),
]

def body_part(c):
    cid,name,wb,tr,r,L,W,roof,sp,ac,hd,ar,paint,sh=c
    p=Part("Body"); hl=L/2; cab=sh['cab']*L; nose=sh['nose']; deck=sh['deck']
    # stations front->rear: (z, widthF, top, shoulder, bottom)
    st=[
      (hl, .86, nose, nose-.18, .16),
      (hl-.18, .97, nose+.05, nose-.10, .13),
      (wb/2+.25, 1.0, nose+.14, nose+.02, .12),
      (cab+L*.16, .99, roof-.10, nose+.20, .12),
      (cab+L*.05, sh['cabw']+.18, roof, roof-.28, .12),
      (cab-L*.14, sh['cabw']+.16, roof, roof-.28, .12),
      (cab-L*.26, .99, max(deck+.12, roof-.22) if sh['hatch'] else deck+.16, deck-.02, .12),
      (-wb/2-.2, 1.0+sh['flare'], deck+.05, deck-.16, .13),
      (-hl+.15, .96, deck, deck-.20, .16),
      (-hl, .88, deck-.04, deck-.30, .22),
    ]
    loft(p,"CarBody",[(z,ring(W*wf,top,sho,bot,roofw=.60)) for z,wf,top,sho,bot in st])
    # glasshouse inset
    gw=W*sh['cabw']
    gst=[(cab+L*.17,gw*.86,roof-.13),(cab+L*.05,gw,roof-.01),(cab-L*.14,gw,roof-.01),
         (cab-L*.27,gw*.88, (deck+.18 if not sh['hatch'] else roof-.08))]
    loft(p,"CarBody",[(z,ring(w,top,top-.34,top-.40,roofw=.72)) for z,w,top in gst],uvkey="glass")
    # grille, intakes, lights, tail, mirrors, handles, exhausts
    p.box("Trim_Black",(0,nose-.22,hl+.01),(W*.52,.20,.05))
    for s in(-1,1):
        p.box("Trim_Black",(s*W*.34,.30,hl+.005),(W*.24,.20,.05))
        p.box("CarBody",(s*W*.33,nose-.06,hl-.02),(W*.30,.11,.10),uvkey="light",ry=s*.18)
        p.box("CarBody",(s*W*.32,deck-.16,-hl-.01),(W*.30,.10,.06),uvkey="tail")
        p.box("Trim_Black",(s*(W/2+.07),roof-.32,cab+L*.10),(.16,.09,.06))
        p.box("Trim_Black",(s*W*.495,roof-.48,cab-L*.02),(.02,.035,.20))
        p.cyl("Chrome",(s*W*.30,.24,-hl-.03),.045,.10,'z',12)
    if sh.get('wing'):
        for s in(-1,1): p.box("Aero_Carbon",(s*W*.30,deck+.22,-hl+.22),(.05,.34,.16))
        p.box("Aero_Carbon",(0,deck+.40,-hl+.20),(W*.92,.045,.34),rx=.18)
    if sh.get('scoop'): p.box("CarBody",(0,nose+.17,wb/2+.05),(.42,.09,.55))
    if sh.get('wide'):
        for s in(-1,1):
            for z in(wb/2,-wb/2): p.box("CarBody",(s*(W/2+.015),r+.22,z),(.07,.55,.95))
    # aero splitter/diffuser
    a=Part(cid+"_Aero")
    a.box("Aero_Carbon",(0,.14,hl-.05),(W*.92,.06,.42))
    a.box("Aero_Carbon",(0,.18,-hl+.02),(W*.86,.16,.30))
    for s in(-1,1): a.box("Aero_Carbon",(s*W*.49,.16,0),(.05,.14,L*.55))
    return [p,a]

def kit_parts(c):
    cid,name,wb,tr,r,L,W,roof,sp,ac,hd,ar,paint,sh=c; hl=L/2; parts=[]
    def P(n): p=Part(n);parts.append(p);return p
    for key,dep,mat in [("stock",.10,"Kit_Paint"),("street",.22,"Kit_Paint"),("race",.34,"Kit_Carbon")]:
        p=P("front_"+key); p.box(mat,(0,.30,hl+dep/2-.04),(W*.96,.34,dep))
        p.box("Trim_Black",(0,.26,hl+dep-.03),(W*.55,.18,.04))
        if key=="race":
            for s in(-1,1): p.box("Kit_Carbon",(s*W*.48,.30,hl+.18),(.04,.22,.40))
    for key in ["carbon","vent","scoop","ram","cowl","blower"]:
        p=P("hood_"+key); y=sh['nose']+.16; z=wb/2-.15
        p.box("Kit_Carbon" if key=="carbon" else "Kit_Paint",(0,y,z),(W*.62,.05,L*.30),rx=-.06)
        if key=="vent":
            for i in range(4): p.box("Trim_Black",(0,y+.035,z-.25+i*.16),(W*.44,.02,.07))
        if key in("scoop","ram","cowl","blower"):
            p.box("Kit_Paint",(0,y+.09,z+.05),(.46 if key!="ram" else .62,.14,.55))
            p.box("Trim_Black",(0,y+.09,z+.34),(.38,.09,.04))
        if key=="blower":
            for s in(-1,1): p.cyl("Kit_Steel",(s*.13,y+.20,z+.05),.07,.30,'z',12)
    for key,h in [("stock",.12),("street",.20),("blade",.26)]:
        p=P("skirt_"+key)
        for s in(-1,1): p.box("Kit_Paint" if key!="blade" else "Kit_Carbon",(s*W*.50,.16,0),(.06,h,wb*.92))
    for key,ex in [("flare",.05),("bolt",.09)]:
        p=P("arch_"+key)
        for s in(-1,1):
            for z in(wb/2,-wb/2): p.box("Kit_Paint",(s*(W/2+ex/2),r+.20,z),(ex,.58,r*2.25))
    for key,dep,mat in [("stock",.10,"Kit_Paint"),("street",.20,"Kit_Paint"),("race",.30,"Kit_Carbon")]:
        p=P("rear_"+key); p.box(mat,(0,.38,-hl-dep/2+.04),(W*.96,.42,dep))
        if key=="race":
            for i in range(5): p.box("Kit_Carbon",(-W*.3+i*W*.15,.20,-hl-.16),(.03,.22,.30))
    deck=sh['deck']
    for key in ["stock","lip","duck","gt","swan","drag"]:
        p=P("wing_"+key)
        if key=="stock": p.box("Kit_Paint",(0,deck+.03,-hl+.10),(W*.80,.05,.22))
        elif key in("lip","duck"): p.box("Kit_Paint",(0,deck+.07,-hl+.08),(W*.84,.07,.30),rx=.25)
        else:
            h=.34 if key!="drag" else .48
            for s in(-1,1): p.box("Kit_Carbon",(s*W*.30,deck+h/2,-hl+.22),(.05,h,.16))
            p.box("Kit_Carbon",(0,deck+h+.03,-hl+.20),(W*.94,.045,.36),rx=.20)
    for key in ["scoop","fins","rack"]:
        p=P("roof_"+key)
        if key=="scoop": p.box("Kit_Paint",(0,roof+.05,sh['cab']*L+L*.08),(.40,.10,.45))
        if key=="fins":
            for i in range(5): p.box("Kit_Carbon",(-.3+i*.15,roof+.04,sh['cab']*L-L*.16),(.025,.09,.28))
        if key=="rack":
            p.box("Kit_Steel",(0,roof+.14,sh['cab']*L+L*.10),(W*.70,.06,.10))
            for i in range(4): p.cyl("Kit_Light" if False else "Chrome",(-W*.24+i*W*.16,roof+.14,sh['cab']*L+L*.16),.055,.05,'z',12)
    for key in ["stock","single","quad","centre","side","stub"]:
        p=P("exh_"+key); mat="Kit_Burnt" if key in("single","quad") else "Kit_Steel"
        pos={"stock":[(-.3,.24),( .3,.24)],"single":[(.32,.24)],"quad":[(-.38,.24),(-.24,.24),(.24,.24),(.38,.24)],
             "centre":[(-.09,.26),(.09,.26)],"side":[],"stub":[(-.3,.24),(.3,.24)]}[key]
        for x,y in pos: p.cyl(mat,(x*W/1.8,y,-hl-.06),.05 if key!="single" else .075,.16,'z',14)
        if key=="side":
            for s in(-1,1): p.cyl(mat,(s*(W/2+.03),.18,-.4),.045,1.1,'z',12)
    return parts

def cabin_part(c):
    cid,name,wb,tr,r,L,W,roof,sp,ac,hd,ar,paint,sh=c; cab=sh['cab']*L
    p=Part("Cabin")
    p.box("Cabin_Lining",(0,.55,cab),(W*.72,.08,L*.42))
    p.box("Cabin_Soft",(0,roof-.42,cab+L*.17),(W*.70,.22,.30))  # dash
    for s in(-1,1):
        x=s*W*.19
        p.box("Cabin_Leather",(x,.62,cab-L*.04),(.52,.12,.52))
        p.box("Cabin_Leather",(x,.92,cab-L*.17),(.52,.62,.13),rx=-.18)
        p.box("Cabin_Leather",(x,1.22 if roof>1.3 else roof-.18,cab-L*.20),(.30,.16,.10))
    p.box("Cabin_Soft",(0,.66,cab+L*.02),(.24,.18,L*.30))  # console
    # steering wheel torus approx: cylinder ring segments
    for i in range(16):
        a=2*math.pi*i/16
        p.box("Cabin_Grip",(-W*.19+math.cos(a)*.19,roof-.48+math.sin(a)*.19,cab+L*.13),(.045,.045,.045))
    p.box("Cabin_Metal",(0,roof-.50,cab+L*.15),(.30,.10,.03))  # screen
    return p

def atlas(cid):
    im=Image.new('RGB',(1024,1024),(255,0,0)); d=ImageDraw.Draw(im)
    # v: uv y up, image y down. zones: glass y .4-.7, trim, light, tail, plate
    def rect(u0,v0,u1,v1,col): d.rectangle([u0*1024,(1-v1)*1024,u1*1024,(1-v0)*1024],fill=col)
    rect(0,.40,.35,.70,(0,255,6))      # glass
    rect(.40,.40,.70,.70,(0,0,6))      # trim
    rect(.40,.75,.70,1.0,(0,255,30))   # headlight
    rect(.75,.75,1.0,1.0,(0,200,0))    # tail (shader tints)
    rect(.75,.40,1.0,.70,(0,0,255))    # plate
    im.save(f"{OUT}/{cid}.png")
    glow=Image.new('RGB',(512,512),(0,0,0)); gd=ImageDraw.Draw(glow)
    gd.rectangle([.40*512,0,.70*512,.25*512],fill=(255,255,255))
    gd.rectangle([.75*512,0,512,.25*512],fill=(255,0,0))
    glow.save(f"{OUT}/{cid}_glow.png")

for c in CARS:
    cid=c[0]; wb,tr,r=c[2],c[3],c[4]
    parts=body_part(c)
    for nm,sx,sz in [("WheelMesh_Wheel_Front_L",-tr,wb/2),("WheelMesh_Wheel_Front_R",tr,wb/2),
                     ("WheelMesh_Wheel_Rear_L",-tr,-wb/2),("WheelMesh_Wheel_Rear_R",tr,-wb/2)]:
        parts.append(wheel(nm,(sx,r,sz),r,.26,spokes=5 if 'rallye' not in cid else 6))
    print(cid, write_bytes(f"{OUT}/{cid}.bytes",parts))
    print(" kit", write_bytes(f"{OUT}/kit_{cid}.bytes",kit_parts(c),bones={"Plate":(0,.52,-c[5]/2-.06)}))
    print(" cabin", write_bytes(f"{OUT}/cabin_{cid}.bytes",[cabin_part(c)]))
    atlas(cid)
print("done")
