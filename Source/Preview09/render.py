import bpy as b, os, random, math
from math import radians as rad,sin,pi
from mathutils import Vector
s=b.context.scene
s.render.film_transparent=False;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG'
s.cycles.use_denoising=False;s.cycles.max_bounces=1;s.cycles.seed=42
cam=s.camera;cam.data.clip_start=.01;cam.data.type='PERSP';cam.data.sensor_width=36;cam.data.shift_x=cam.data.shift_y=0
cam.constraints.clear();cam.animation_data_clear()
root=os.path.abspath('Assets/Resources/')
def asset(file,name):
 old=set(s.objects);b.ops.import_scene.fbx(filepath=root+'/'+file+'.fbx')
 objs=set(s.objects)-old
 m=b.data.materials.new(name);m.use_nodes=True;n=m.node_tree;bs=n.nodes.get('Principled BSDF')
 for tex,slot in [('BaseColor','Base Color'),('Emission','Emission Color')]:
  a=n.nodes.new('ShaderNodeTexImage');a.image=b.data.images.load(root+'/'+name+'/'+name+'_'+tex+'.png')
  n.links.new(a.outputs[0],bs.inputs[slot])
 bs.inputs['Emission Strength'].default_value=3
 bs.inputs['Roughness'].default_value=.38
 for o in objs:
  if o.type=='MESH':o.data.materials.clear();o.data.materials.append(m)
 return [o for o in objs if not o.parent]
def render(name,w=800,ns=10):
 s.render.resolution_x=w;s.render.resolution_y=w*9//16;s.cycles.samples=ns
 s.render.filepath=os.environ.get('FRAMES','/tmp/nh9/')+'/'+name+'.png';b.ops.render.render(write_still=True)
def empty():
 o=b.data.objects.new('pivot',None);s.collection.objects.link(o);return o
rig=empty();gun=asset('Vesper/Vesper72','Vesper')[0];gun.parent=rig;gun.rotation_euler.z+=pi/2
for o in asset('Vex/Grips','Vex'):o.parent=rig
mag=b.data.objects['Magazine'];home=mag.location.copy();left=b.data.objects['LeftGrip']
bots=[asset('Relay/Relay','Relay')[0] for i in range(5)]
b.ops.object.light_add(type='POINT');light=b.context.object;light.data.color=(1,.4,.06)
flames=[]
random.seed(13)
for j in range(10):
 b.ops.mesh.primitive_cone_add(vertices=6,radius1=.009 if j else .028,radius2=.001,depth=1)
 o=b.context.object;o.parent=rig;flames.append(o)
 v=Vector((random.uniform(-.084,.084),random.uniform(.045,.15),random.uniform(-.075,.082))) if j else Vector((0,.19,0))
 o.location=Vector((0,.356,.023))+v*.5;o.scale.z=v.length;o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
 m=b.data.materials.new('Fire');m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Emission Color'].default_value=(1,.4,.03,1);bs.inputs['Emission Strength'].default_value=9;o.data.materials.append(m)
def ramp(t):
 x=min(1,max(0,t));return x*x*(3-2*x)
for x in [-2.25,2.25]:
 for z,model in enumerate(['Crate_1','Crate_3']):
  ob=b.data.objects[model].copy();s.collection.objects.link(ob);ob.location=(x,-2.25,z)
from mathutils import Euler
def luminous(color):
 m=b.data.materials.new('team');m.use_nodes=True;bs=m.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1);bs.inputs['Emission Color'].default_value=(*color,1);bs.inputs['Emission Strength'].default_value=1.3
 return m
mint=luminous((.012,.21,.32));gold=luminous((1,.36,.01))
for j,bot in enumerate(bots):
 if j<2:
  for ob in bot.children_recursive:
   if ob.type=='MESH' and ob.name.startswith(('Torso','Hover')):ob.data.materials[0]=mint
for x in [-7,7]:
 b.ops.mesh.primitive_torus_add(major_radius=1.65,minor_radius=.047,location=(x,0,.05));b.context.object.data.materials.append(gold)
b.ops.mesh.primitive_cylinder_add(vertices=8,radius=.32,depth=.87,location=(7,0,.45));core=b.context.object;core.data.materials.append(gold)
b.ops.mesh.primitive_torus_add(major_radius=.42,minor_radius=.035,location=(7,0,1.05));ring=b.context.object;ring.data.materials.append(mint)
vex=asset('Vex/Vex','Vex')
rows=open('Source/Trace9.txt').readlines()
for i,row in enumerate(rows):
 vals=row.split()
 def unit(j):
  x,y,h,f=map(float,vals[5+4*j:9+4*j]);return Vector((-x,y,1.4)),h,int(f)
 t=i/10;player=unit(0)[0];player.z=1.55
 for j,bot in enumerate(bots,1):
  p,h,f=unit(j);bot.location=(p.x,p.y,0 if h else -20)
  d=unit(max(0,f))[0]-p
  bot.rotation_euler.z=math.atan2(d.x,-d.y)
 core.hide_render=ring.hide_render=i<50
 ring.rotation_euler.x=.4*sin(t*8)
 fire=i>=52 and i%3!=0 and i<72
 k=.45 if fire else 0
 overhead=30<=i<=50
 for o in vex:
  o.location=(7,-1.3,0 if overhead else -30);o.rotation_euler.z=pi
 if overhead:
  cam.location=(10,-6,9)
  cam.rotation_euler=(Vector((6,0,.5))-cam.location).to_track_quat('-Z','Y').to_euler()
  cam.data.lens=27
  rig.location=(0,0,-18)
 else:
  angle=-.64*(1-ramp((t-.7)/1.25))
  if i>=51:
   angle=-.45*(1-ramp((t-5.75)/.22))+.93*ramp((t-6.32)/.34)
  pitch=-.05-.12*ramp((t-2.2)/.8) if i<28 else -.085+rad(k)
  cam.location=player;cam.rotation_euler=(pi/2+pitch,0,angle);cam.data.lens=16.5
  q=Euler((pitch,0,angle)).to_quaternion()
  rig.location=cam.location+q@Vector((.153,.51-.022*k,-.163+.011*sin(14*t)))
  rig.rotation_mode='QUATERNION';rig.rotation_quaternion=q@Euler((rad(1.7*k),0,rad(9))).to_quaternion()
 for o in flames:o.hide_render=not fire
 light.location=rig.location+rig.rotation_quaternion@Vector((0,.38,.07));light.data.energy=4 if fire else 0
 render('%03d'%i,672,3)
