import sys; src=open('/tmp/cars/glb.py').read(); a,b=src.split("s=bpy.context.scene;",1)
exec(a); col=[float(x) for x in sys.argv[3].split(',')]
m=o.data.materials[0]; nt=m.node_tree; B=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED'); T=next(n for n in nt.nodes if n.type=='TEX_IMAGE'); N=nt.nodes.new; lk=nt.links.new
bw=N('ShaderNodeRGBToBW'); lk(T.outputs[0],bw.inputs[0]); r=N('ShaderNodeMapRange'); r.interpolation_type='SMOOTHSTEP'; r.inputs[1].default_value=float(sys.argv[4]); r.inputs[2].default_value=float(sys.argv[5]); lk(bw.outputs[0],r.inputs[0])
mx=N('ShaderNodeMix'); mx.data_type='RGBA'; lk(r.outputs[0],mx.inputs[0]); dk=N('ShaderNodeMix'); dk.data_type='RGBA'; dk.blend_type='MULTIPLY'; dk.inputs[0].default_value=1; lk(T.outputs[0],dk.inputs[6]); dk.inputs[7].default_value=(.12,.12,.13,1); lk(dk.outputs[2],mx.inputs[6]); mx.inputs[7].default_value=(*col,1)
for l in list(nt.links):
    if l.to_node==B: nt.links.remove(l)
lk(mx.outputs[2],B.inputs['Base Color']); B.inputs['Roughness'].default_value=.28; B.inputs['Metallic'].default_value=.1; B.inputs['Coat Weight'].default_value=1; B.inputs['Coat Roughness'].default_value=.02
exec("s=bpy.context.scene;"+b)
