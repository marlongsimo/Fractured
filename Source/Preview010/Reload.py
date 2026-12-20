# Blender approximation of first-person Rift reload, VEX arms. Set FRAMES to a writable directory.
import bpy as b, os, math
from mathutils import Vector,Matrix,Euler
s=b.context.scene
s.render.film_transparent=False;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG'
s.render.resolution_x=1280;s.render.resolution_y=720;s.render.engine='CYCLES'
s.cycles.samples=10;s.cycles.use_denoising=False;s.cycles.max_bounces=2;s.cycles.seed=42
cam=s.camera;cam.constraints.clear();cam.animation_data_clear()
cam.data.clip_start=.01;cam.data.type='PERSP';cam.data.sensor_fit='VERTICAL';cam.data.sensor_height=24;cam.data.shift_x=cam.data.shift_y=0
cam.data.lens=12/math.tan(math.radians(45.7/2))
pitch=-.073;angle=.065
cam.location=(7,-5.7,1.55)
cam.rotation_euler=(math.pi/2+pitch,0,angle)
b.ops.object.empty_add()
rig=b.context.object
rig.location=cam.location;rig.rotation_euler=(pitch,0,angle)
def asset(path,model,matname):
 old=set(s.objects)
 b.ops.import_scene.fbx(filepath=path+'/Models/'+model+'.fbx',anim_offset=0)
 objs=set(s.objects)-old
 mat=b.data.materials.new(matname);mat.use_nodes=True;t=mat.node_tree;bs=t.nodes.get('Principled BSDF')
 for tex,slot in [('BaseColor','Base Color'),('Emission','Emission Color'),('Normal','Normal')]:
  a=t.nodes.new('ShaderNodeTexImage');a.image=b.data.images.load(path+'/Textures/'+matname+'_'+tex+'.png')
  if tex=='Normal':
   a.image.colorspace_settings.name='Non-Color'; n=t.nodes.new('ShaderNodeNormalMap');t.links.new(a.outputs[0],n.inputs[1]);t.links.new(n.outputs[0],bs.inputs[slot])
  else:t.links.new(a.outputs[0],bs.inputs[slot])
 bs.inputs['Emission Strength'].default_value=2.3
 bs.inputs['Roughness'].default_value=.4
 bs.inputs['Metallic'].default_value=.29
 for o in objs:
  if o.type=='MESH':o.data.materials.clear();o.data.materials.append(mat)
 return [o for o in objs if not o.parent]
for o in asset('Assets/Resources/Vex_FP','Vex_FP_Arms_Motion','Vex_FP_Arms'):o.parent=rig
socket=s.objects['WeaponSocket'];target=s.objects['MagazineTarget']
for o in asset(os.path.abspath('Assets/Resources/Rift'),'Rift','Rift'):o.parent=socket
s.frame_set(76)
mag=s.objects['Magazine']; maghome=target.matrix_world.inverted()@mag.matrix_world
mag.parent=target;mag.matrix_basis=maghome
b.ops.object.light_add(type='AREA');light=b.context.object;light.data.energy=4;light.data.size=.6;light.location=cam.location+Vector((-.20,.15,.4));light.data.color=(.8,.87,1)
def move(o):return (a.matrix_world@o.matrix).translation
def reach(side,dest):
 upper,lower,palm=[bones[side+n] for n in ['UpperArm','LowerArm','Hand']]
 start,mid,end=map(move,[upper,lower,palm])
 rest=palm.matrix.copy()
 axis=(dest-start).normalized()
 x=(mid-start).length
 y=(end-mid).length
 d=min((dest-start).length,x+y-.0001)
 h=(d*d+x*x-y*y)/(2*d)
 bend=((mid-start)-axis*(mid-start).dot(axis)).normalized()
 if belt>0:
  pole=basis@Vector((-.6,-.35,-1))
  bend=bend.slerp((pole-axis*pole.dot(axis)).normalized(),min(1,4*belt))
 elbow=start+axis*h+bend*math.sqrt(max(0,x*x-h*h))
 def point(o,v,w):
  q=v.rotation_difference(w)
  mat=a.matrix_world@o.matrix
  m=q.to_matrix().to_4x4()@mat
  m.translation=mat.translation
  o.matrix=a.matrix_world.inverted()@m
  b.context.view_layer.update()
 point(upper,mid-start,elbow-start)
 point(lower,move(palm)-move(lower),dest-move(lower))
 rest.translation=palm.matrix.translation;palm.matrix=rest
 b.context.view_layer.update()

from mathutils import Quaternion
a=s.objects['Armature']
bones=a.pose.bones
s.frame_set(0)
digits=[x for x in bones if x.name.startswith('Left') and x.name not in ['LeftHand','LeftLowerArm','LeftUpperArm']]
relaxed=[x.rotation_quaternion.copy() for x in digits]
spent=mag.copy();spent.parent=None;s.collection.objects.link(spent)
centre=sum((Vector(x) for x in mag.bound_box),Vector())/8
s.render.resolution_percentage=50;s.cycles.samples=4;s.render.use_persistent_data=True
basis=Euler((pitch,0,angle)).to_matrix()
def ease(t,a,b):
 u=max(0,min(1,(t-a)/(b-a)))
 return u*u*(3-2*u)
action=a.animation_data.action
for i in range(47):
 t=max(0,min(1,(i-4)/36))
 phase=t if t<=.2 or t>=.8 else .2+.28*(t-.2)/.17 if t<.37 else .48+.05*(t-.37)/.17 if t<.54 else .53+.27*(t-.54)/.26
 lift=math.sin(math.pi*phase)
 rig.rotation_euler=(pitch+lift*math.radians(26),0,angle+lift*math.radians(10))
 f=88+54*phase
 a.animation_data_create()
 a.animation_data.action=action
 s.frame_set(int(f),subframe=f-int(f))
 # Freeze the sampled pose so Cycles does not replace the IK edits.
 pose={bone.name:bone.matrix_basis.copy() for bone in bones}
 a.animation_data_clear()
 for name,matrix in pose.items():bones[name].matrix_basis=matrix
 mag.matrix_basis=maghome
 b.context.view_layer.update()
 flick=max(0,min(1,(t-.27)/.14))**2*(1-ease(t,.41,.51))
 belt=ease(t,.405,.515)*(1-ease(t,.54,.668))
 relax=ease(t,.355,.399)*(1-ease(t,.49,.54))
 present=ease(t,.54,.64)*(1-ease(t,.66,.755))
 turn=Quaternion(basis@Vector((0,1,0)),math.radians(-24*flick+12*belt+14*present)).to_matrix().to_4x4()
 palm=bones['LeftHand']
 start=move(palm)
 goal=(start+basis@Vector((-.155,.026,.068))*flick).lerp(cam.location+basis@Vector((-.218,.13,-.58)),belt)
 goal+=basis@Vector((-.085,.012,.018))*present
 m=mag.matrix_world.copy()
 if .27<t<.8:
  reach('Left',goal)
  pr=a.matrix_world@palm.matrix
  pr=Matrix.Translation(pr.translation)@turn@Matrix.Translation(-pr.translation)@pr
  palm.matrix=a.matrix_world.inverted()@pr
  for x,q in zip(digits,relaxed):x.rotation_quaternion=x.rotation_quaternion.slerp(q,relax)
  b.context.view_layer.update()
  m=Matrix.Translation(move(palm))@turn@Matrix.Translation(-start)@m
  mag.matrix_world=m
 mag.hide_render=.37<=t<.54
 dt=(t-.37)*1.8
 spent.hide_render=not 0<=dt<=.32
 if not spent.hide_render:
  if dt<.05:
   launch=m.copy()
   launch.translation=previous.translation.lerp(m.translation,(.37-(i-5)/36)*36)
  rot=Quaternion(basis@Vector((-.35,-1,.25)),math.radians(740*dt)).to_matrix().to_4x4()
  shift=basis@Vector((-2.45*dt,.52*dt,.64*dt-4.905*dt*dt))
  pivot=launch@centre
  spent.matrix_world=Matrix.Translation(pivot+shift)@rot@Matrix.Translation(-pivot)@launch
 previous=m.copy()
 s.render.filepath=os.path.join(os.environ['FRAMES'],f'{i:03}.png')
 b.ops.render.render(write_still=True)
