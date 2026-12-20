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
for o in asset('Assets/Resources/PulseRig','Pulse_FP_Arms_Motion','Pulse'):o.parent=rig
socket=s.objects['WeaponSocket'];target=s.objects['MagazineTarget']
for o in asset(os.path.abspath('Assets/Resources/Rift'),'Rift','Rift'):o.parent=socket
s.frame_set(76)
mag=s.objects['Magazine']; maghome=target.matrix_world.inverted()@mag.matrix_world
mag.parent=target;mag.matrix_basis=maghome
b.ops.object.light_add(type='AREA');light=b.context.object;light.data.energy=4;light.data.size=.6;light.location=cam.location+Vector((-.20,.15,.4));light.data.color=(.8,.87,1)
for frame,name in [(76,'Pulse-Grip'),(113,'Pulse-Reload')]:
 lift=math.sin(math.pi*(frame-88)/54) if frame>=88 else 0
 rig.rotation_euler=(pitch+lift*math.radians(26),0,angle+lift*math.radians(10))
 s.frame_set(frame)
 print('Render frame',frame,mag.matrix_world.translation,socket.matrix_world.translation,flush=True)
 s.render.filepath=os.path.abspath('Media/')+'/'+name+'.png';b.ops.render.render(write_still=True)
