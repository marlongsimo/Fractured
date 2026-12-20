import os,bpy as b,math
from mathutils import Vector
s=b.context.scene
s.render.film_transparent=False;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG'
s.render.resolution_x=1200;s.render.resolution_y=800;s.render.engine='CYCLES'
s.cycles.samples=38;s.cycles.use_denoising=False;s.cycles.max_bounces=2;s.cycles.seed=42
cam=s.camera;cam.constraints.clear();cam.animation_data_clear()
cam.data.clip_start=.01;cam.data.type='PERSP';cam.data.sensor_fit='HORIZONTAL';cam.data.sensor_width=36;cam.data.shift_x=cam.data.shift_y=0
cam.data.lens=54
base=os.getcwd()+'/'
with b.data.libraries.load(base+'Source/LyraRig/Lyra.blend',link=False) as (src,dst):
 dst.objects=src.objects;dst.actions=['Grip_Rift']
for o in dst.objects:s.collection.objects.link(o)
rig=next(o for o in dst.objects if o.type=='ARMATURE')
rig.animation_data_create();rig.animation_data.action=dst.actions[0]
socket=next(o for o in dst.objects if o.name.startswith('DroneSocket'))
print('socket',socket.matrix_world,flush=True)
def asset(path,model):
 old=set(s.objects)
 b.ops.import_scene.fbx(filepath=path+'/Models/'+model+'.fbx',anim_offset=0)
 objs=set(s.objects)-old
 mat=b.data.materials.new(model);mat.use_nodes=True;t=mat.node_tree;bs=t.nodes.get('Principled BSDF')
 for tex,slot in [('BaseColor','Base Color'),('Emission','Emission Color'),('Normal','Normal')]:
  a=t.nodes.new('ShaderNodeTexImage');a.image=b.data.images.load(path+'/Textures/'+model+'_'+tex+'.png')
  if tex=='Normal':
   a.image.colorspace_settings.name='Non-Color'; n=t.nodes.new('ShaderNodeNormalMap');t.links.new(a.outputs[0],n.inputs[1]);t.links.new(n.outputs[0],bs.inputs[slot])
  else:t.links.new(a.outputs[0],bs.inputs[slot])
 bs.inputs['Emission Strength'].default_value=3.0
 bs.inputs['Roughness'].default_value=.4
 bs.inputs['Metallic'].default_value=.29
 for o in objs:
  if o.type=='MESH':o.data.materials.clear();o.data.materials.append(mat)
 return [o for o in objs if not o.parent]
for o in asset(os.path.abspath('Assets/Resources/Rift'),'Rift'):
 o.parent=rig;o.location=(-.066,-.313,1.215);o.rotation_euler.z+=math.pi
drone=asset(base+'Assets/Resources/LyraDrone','Lyra_Drone')
s.frame_set(1)
print('Drone root',[(o.name,o.matrix_world) for o in drone],'Socket',socket.matrix_world,flush=True)
for o in drone:
 o.parent=socket;o.matrix_parent_inverse=socket.matrix_world.inverted()
 o.location=socket.matrix_world.translation+Vector((.115,-.12,.10))
rig.location=(7,-4.75,.025)
rig.rotation_euler.z=-.39
origin=rig.location.copy()
focus=origin+Vector((.02,0,1.22))
cam.location=origin+Vector((.065,-2.72,1.77))
cam.rotation_euler=(focus-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.dof.use_dof=True;cam.data.dof.focus_distance=(focus-cam.location).length-.1;cam.data.dof.aperture_fstop=2.7
for loc,col,e in [((1,-1.7,2.25),(.85,.95,1),50),((-.85,.6,2.1),(1,.72,.48),120)]:
 b.ops.object.light_add(type='AREA');light=b.context.object;light.data.energy=e;light.data.size=1.2;light.location=origin+Vector(loc);light.data.color=col
 light.rotation_euler=(focus-light.location).to_track_quat('-Z','Y').to_euler()
if os.getenv('DRAFT'):
 s.render.resolution_percentage=45;s.cycles.samples=3
s.render.filepath=base+'Media/'+os.getenv('SHOT','Lyra')+'.png';b.ops.render.render(write_still=True)
