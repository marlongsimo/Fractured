import bpy as b, os, random, math
from math import radians as rad,sin,pi
from mathutils import Vector
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.render.engine='CYCLES';s.cycles.samples=3;s.cycles.max_bounces=1;s.cycles.use_denoising=False
s.render.resolution_percentage=100;s.render.film_transparent=True
s.world=b.data.worlds.new('World');s.world.color=(.52,.68,.94)
s.view_settings.look='AgX - Medium High Contrast'
b.ops.object.camera_add(rotation=(pi/2,0,0));cam=s.camera=b.context.object;cam.data.lens=20;cam.data.clip_start=.01
b.ops.object.light_add(type='SUN',rotation=(rad(27),rad(-38),rad(-12)))
sun=b.context.object;sun.data.energy=4;sun.data.angle=.045;sun.data.color=(1,.86,.72)
root=os.path.abspath('Assets/Resources/')
def asset(file,name):
 old=set(s.objects);b.ops.import_scene.fbx(filepath=root+'/'+file+'.fbx')
 objs=set(s.objects)-old
 m=b.data.materials.new(name);m.use_nodes=True;n=m.node_tree;bs=n.nodes.get('Principled BSDF')
 for tex,slot in [('BaseColor','Base Color'),('Emission','Emission Color')]:
  a=n.nodes.new('ShaderNodeTexImage');a.image=b.data.images.load(root+'/'+name+('/Textures/' if name=='Spark' else '/')+name+'_'+tex+'.png')
  n.links.new(a.outputs[0],bs.inputs[slot])
 bs.inputs['Emission Strength'].default_value=3
 bs.inputs['Roughness'].default_value=.38
 for o in objs:
  if o.type=='MESH':o.data.materials.clear();o.data.materials.append(m)
 return [o for o in objs if not o.parent]
pivot=b.data.objects.new('pivot',None);s.collection.objects.link(pivot)
for o in asset('Spark/Models/Spark','Spark')+asset('Vex/Grips','Vex'):o.parent=pivot
s.render.film_transparent=False
s.render.resolution_x=800;s.render.resolution_y=450
s.cycles.samples=14
obj=b.data.objects
for mode in ['Hip','ADS','Reload']:
 ads=mode=='ADS'; reload=mode=='Reload'
 cam.data.lens=18/((16/9)*math.tan(rad(50 if ads else 62)/2))
 pivot.location=(0,.37,-.087) if ads else ((.06,.42,.001) if reload else (.125,.355,-.115))
 pivot.rotation_euler=(rad(10),rad(42),rad(38)) if reload else (0,0,rad(0 if ads else 10))
 obj['RightGrip'].location=(-.02,.079,.068)
 slide=Vector((0,-.0275,-.1065)) if reload else Vector()
 obj['LeftGrip'].location=Vector((.017,-.2,.043))+slide+Vector((0,.012,-.025) if reload else (0,0,0))
 obj['Magazine'].location=obj['MagSocket'].location+slide
 s.render.filepath='Media/Spark-'+mode+'.png';b.ops.render.render(write_still=True)
