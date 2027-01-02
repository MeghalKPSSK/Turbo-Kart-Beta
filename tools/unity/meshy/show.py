"""Pictures of a car as the game holds it, with the chosen parts on. show.py out id [name=choice ...] [explode]"""
import sys, os; sys.path.insert(0,'/home/claude/mw/tools/unity/meshy'); from car import *; from mathutils import Vector
out,id_=sys.argv[1:3]; opt=dict(a.split('=') for a in sys.argv[3:] if '=' in a); boom=.35 if 'explode' in sys.argv else 0
bpy.ops.wm.read_factory_settings(use_empty=True); s=bpy.context.scene; paint=V([float(x) for x in opt.get('paint','.17,.012,.36').split(',')]); white=V([.80,.80,.78])
M={}
def mat(k,d):
    if k in M: return M[k]
    m=bpy.data.materials.new(k); m.use_nodes=True; b=m.node_tree.nodes['Principled BSDF']; M[k]=m; n=d['name']; b.inputs['Base Color'].default_value=(*d['color'][:3],1); b.inputs['Roughness'].default_value=d['rough']; b.inputs['Metallic'].default_value=d['metal']
    if n=='CarBody':
        nt=m.node_tree; a=nt.nodes.new('ShaderNodeVertexColor'); a.layer_name='c'; nt.links.new(a.outputs[0],b.inputs['Base Color']); b.inputs['Metallic'].default_value=.1; b.inputs['Coat Weight'].default_value=1; b.inputs['Coat Roughness'].default_value=.02; b.inputs['Roughness'].default_value=.25; e=nt.nodes.new('ShaderNodeVertexColor'); e.layer_name='e'; nt.links.new(e.outputs[0],b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value=2
    if n in('Kit_Steel','Kit_Dish','Kit_Alloy'): b.inputs['Metallic'].default_value=.95; b.inputs['Roughness'].default_value=.3
    if n=='Kit_Carbon': b.inputs['Roughness'].default_value=.35; b.inputs['Coat Weight'].default_value=.6
    return m
def skin(k):
    if 'skin' in M: return M['skin']
    from PIL import Image as I; a=np.asarray(I.open(RES/f'Textures/{k}.png')).astype(float)/255; g=np.asarray(I.open(RES/f'Textures/{k}_glow.png')).astype(float)/255; st=lambda x:np.clip((x-.35)/.3,0,1)[...,None]; P=V([float(x) for x in opt.get('paint','.02,.10,.5').split(',')]); P2=V([float(x) for x in opt.get('second','.8,.8,.78').split(',')]); r,gr,b=a[...,0],a[...,1],a[...,2]; col=st(r)*np.where((b>.5)[...,None],P2,P)+(1-st(r))*((1-st(gr))*(b[...,None]**2.2)+st(gr)*.004); em=g[...,[1]]*V([1,.95,.85])+g[...,[0]]*V([1,.03,.02]); M['skin']=m=bpy.data.materials.new('skin'); m.use_nodes=True; nt=m.node_tree; B=nt.nodes['Principled BSDF']; B.inputs['Coat Weight'].default_value=1; B.inputs['Coat Roughness'].default_value=.02; B.inputs['Roughness'].default_value=.28; B.inputs['Metallic'].default_value=.1; B.inputs['Emission Strength'].default_value=2
    for nm_,arr,sock in (('c',col,'Base Color'),('e',em,'Emission Color'),('w',np.repeat(np.maximum(st(r),st(gr))**2.2,3,2),'Coat Weight')): I.fromarray((np.clip(arr,0,1)**(1/2.2)*255).astype(np.uint8)).save(f'/tmp/ns/_{nm_}{os.getpid()}.png'); im=bpy.data.images.load(f'/tmp/ns/_{nm_}{os.getpid()}.png',check_existing=False); tx=nt.nodes.new('ShaderNodeTexImage'); tx.image=im; nt.links.new(tx.outputs[0],B.inputs[sock])
    f=RES/f'Textures/{k}_shape.png'
    if f.exists():
        im=bpy.data.images.load(str(f),check_existing=False); im.colorspace_settings.name='Non-Color'; N_=nt.nodes.new; tx=N_('ShaderNodeTexImage'); tx.image=im; se=N_('ShaderNodeSeparateColor'); nt.links.new(tx.outputs[0],se.inputs[0]); ge=N_('ShaderNodeNewGeometry'); sp=N_('ShaderNodeSeparateXYZ'); nt.links.new(ge.outputs['Position'],sp.inputs[0]); sg=N_('ShaderNodeMath'); sg.operation='SIGN'; nt.links.new(sp.outputs[0],sg.inputs[0]); co=N_('ShaderNodeCombineXYZ')
        for src,dst in ((0,0),(2,1),(1,2)):
            q=N_('ShaderNodeMath'); q.operation='MULTIPLY_ADD'; q.inputs[1].default_value=2; q.inputs[2].default_value=-1; nt.links.new(se.outputs[src],q.inputs[0]); o_=q
            if dst==0: o_=N_('ShaderNodeMath'); o_.operation='MULTIPLY'; nt.links.new(q.outputs[0],o_.inputs[0]); nt.links.new(sg.outputs[0],o_.inputs[1])
            nt.links.new(o_.outputs[0],co.inputs[dst])
        no=N_('ShaderNodeVectorMath'); no.operation='NORMALIZE'; nt.links.new(co.outputs[0],no.inputs[0]); nt.links.new(no.outputs[0],B.inputs['Normal']); nt.links.new(no.outputs[0],B.inputs['Coat Normal'])
    return m
names=list(SW); flow={'hood_':(0,1,.4),'front':(0,0,2),'rear':(0,0,-2),'Door_R':(2,0,0),'Door_L':(-2,0,0),'Boot':(0,1.6,-.5),'wing':(0,2,-.8),'skirt':(0,-.6,0),'Mirror_R':(1,.8,.4),'Mirror_L':(-1,.8,.4),'exh':(0,0,-3)}
def put(l,want):
    for nm,w,pv,ps in l:
        if not want(nm): continue
        off=V(next((x for k,x in flow.items() if nm.startswith(k)),(0,0,0)))*boom
        for d,v,n,t,uv,sh in ps:
            u,i=np.unique(t,return_inverse=True); v,n,uv,sh=v[u]+pv+off,n[u],uv[u],sh[u]; t=i.reshape(-1,3); me=bpy.data.meshes.new(nm); me.from_pydata(np.stack([v[:,0],v[:,2],v[:,1]],1).tolist(),[],t[:,::-1].tolist()); me.polygons.foreach_set('use_smooth',[True]*len(me.polygons)); me.normals_split_custom_set_from_vertices(np.stack([n[:,0],n[:,2],n[:,1]],1).tolist())
            if d['name']=='CarBody' and d.get('map')=='cut':
                ul=me.uv_layers.new(name='UVMap'); lv=np.empty(len(me.loops),np.int32); me.loops.foreach_get('vertex_index',lv); ul.data.foreach_set('uv',uv[lv].astype(np.float32).ravel()); me.materials.append(skin(('far_' if 'farcar' in sys.argv else '')+id_)); o=bpy.data.objects.new(nm,me); s.collection.objects.link(o); continue
            if d['name']=='CarBody':
                k=(np.clip(uv[:,0]*4,0,3).astype(int)+np.clip((1-uv[:,1])*3,0,2).astype(int)*4); P=np.tile(paint,(len(v),1)); col=np.array([{'glass':(.004,.005,.007),'trim':(.008,.008,.009),'gap':(.002,.002,.002),'lens':(.03,.03,.035),'led':(.9,.9,.85),'tail':(.05,.002,.003),'tailled':(.6,.01,.01),'paint':(0,0,0),'paint2':tuple(white) if opt.get('livery','2')=='2' else tuple(paint)}[names[j]] for j in k]); col=np.where((k==0)[:,None],P,col)*np.clip(sh,.55,1)[:,None]; em=np.array([{'led':(1,.95,.85),'tailled':(1,.02,.02)}.get(names[j],(0,0,0)) for j in k])
                for q,c in(('c',col),('e',em)): a=me.color_attributes.new(q,'FLOAT_COLOR','POINT'); a.data.foreach_set('color',np.c_[c,np.ones(len(c))].ravel())
            me.materials.append(mat(d['name'],d)); o=bpy.data.objects.new(nm,me); s.collection.objects.link(o)
(put(old('far_'+id_)[1], lambda n: True) if 'farcar' in sys.argv else None); put([] if 'farcar' in sys.argv else old(id_)[1],lambda n:n not in opt.get('off','').split(',')); fit=dict(front='stock',hood='',skirt='stock',rear='stock',wing='stock',exh='stock'); fit.update({k:v for k,v in opt.items() if k in('front','hood','skirt','rear','wing','exh','roof','arch')}); fit = {} if 'farcar' in sys.argv else fit; put([] if id_.startswith('traffic') else old('kit_'+id_)[1],lambda n:n in [f'{a}_{b}' for a,b in fit.items()] and n not in opt.get('off','').split(','))
w=bpy.data.worlds.new('w'); s.world=w; w.use_nodes=True; e=w.node_tree.nodes.new('ShaderNodeTexEnvironment')
if 'studio' in sys.argv:
    w.node_tree.nodes['Background'].inputs[0].default_value=(.42,.43,.45,1)
    for at,sz,pw in (((0,0,7),(3,9),520),((6,1,3.5),(1.2,8),170),((-6,1,3.5),(1.2,8),170),((0,9,3),(6,1.2),170),((0,-9,3),(6,1.2),170)):
        l=bpy.data.lights.new('L','AREA'); l.shape='RECTANGLE'; l.size,l.size_y=sz; l.energy=pw; lo=bpy.data.objects.new('L',l); s.collection.objects.link(lo); lo.location=at; lo.rotation_euler=(Vector((0,0,.5))-Vector(at)).to_track_quat('-Z','Y').to_euler()
else:
    e.image=bpy.data.images.load('/home/claude/mw/public/sky/day_1k.hdr'); w.node_tree.links.new(e.outputs[0],w.node_tree.nodes['Background'].inputs[0])

bpy.ops.mesh.primitive_plane_add(size=80); g=bpy.data.materials.new('g'); g.use_nodes=True; g.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=(.1,.1,.11,1); bpy.context.object.data.materials.append(g)
c=bpy.data.objects.new('c',bpy.data.cameras.new('c')); s.collection.objects.link(c); s.camera=c; c.data.lens=50; s.render.engine='CYCLES'; s.cycles.samples=24; s.cycles.use_denoising=True; s.render.resolution_x,s.render.resolution_y=(700,407) if 'small' in sys.argv else (1100,640)
from PIL import Image; ims=[]
s.cycles.samples=10 if 'small' in sys.argv else 24
for i,(x,y,z) in enumerate([(3.0,3.4,1.7),(3.4,-1.0,1.3),(2.2,-4.2,1.6),(1.2,4.6,2.6)] if 'close' in sys.argv else [(1.5,-4.6,.75)] if 'rearview' in sys.argv else [(3.9,5.2,1.5),(3.9,-5.2,1.9)]+([(6.6,.3,.9),(-.5,6.3,.9)] if 'four' in sys.argv else [])):
    f=1.45 if boom else float(opt.get('far',1)); c.location=(x*f,y*f,z*f); c.rotation_euler=(Vector((0,0,.55))-c.location).to_track_quat('-Z','Y').to_euler(); s.render.filepath=f'/tmp/ns/_s{os.getpid()}_{i}.png'; bpy.ops.render.render(write_still=True); ims.append(Image.open(f'/tmp/ns/_s{os.getpid()}_{i}.png').convert('RGB'))
o=Image.new('RGB',(2200,640*((len(ims)+1)//2))); [o.paste(q,((i%2)*1100,i//2*640)) for i,q in enumerate(ims)]; o.save(out,quality=90)
