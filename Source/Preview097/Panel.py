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
a=s.objects['Armature']
bones=a.pose.bones
s.frame_set(0)
fingers=[bones['RightIndex'+n] for n in ('Proximal','Intermediate','Distal')]
rot=[f.matrix_basis.copy() for f in fingers]
s.frame_set(10)
pose={bone.name:bone.matrix_basis.copy() for bone in bones}
a.animation_data_clear()
for bone in bones: bone.matrix_basis=pose[bone.name]
for f,r in zip(fingers,rot):f.matrix_basis=r
b.context.view_layer.update()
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
progress=.5
hand=bones['RightHand']
aim=rig.matrix_world.to_quaternion()@Vector((-.09,.11,.055))
rot=(move(fingers[2])-move(hand)).rotation_difference(aim)
m=rot.to_matrix().to_4x4()@a.matrix_world@hand.matrix
m.translation=move(hand)
hand.matrix=a.matrix_world.inverted()@m
b.context.view_layer.update()
reach('Right',rig.matrix_world@Vector((.028*math.sin(progress*11),.496,-.04))+move(bones['RightHand'])-move(fingers[2]))
reach('Left',rig.matrix_world@Vector((-.18,.464,-.098)))
for o in asset(os.path.abspath('Assets/Resources/Core'),'Core_Device','Core_Device'):
 o.parent=rig
b.context.view_layer.update()
point=s.objects['UsePoint']
root=point
while root.parent!=rig:root=root.parent
root.location+=Vector((0,.51,-.04))-rig.matrix_world.inverted()@point.matrix_world.translation
b.ops.object.light_add(type='AREA');light=b.context.object;light.data.energy=4;light.data.size=.6;light.location=cam.location+Vector((-.20,.15,.4));light.data.color=(.8,.87,1)
s.render.filepath=os.path.abspath('Media/Vex-Panel.png')
b.ops.render.render(write_still=True)
