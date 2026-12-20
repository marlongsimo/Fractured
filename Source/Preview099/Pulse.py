import os,bpy as b,math
from mathutils import Vector
s=b.context.scene
s.render.film_transparent=False;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG'
s.render.resolution_x=1200;s.render.resolution_y=800;s.render.engine='CYCLES'
s.cycles.samples=26;s.cycles.use_denoising=False;s.cycles.max_bounces=2;s.cycles.seed=42
cam=s.camera;cam.constraints.clear();cam.animation_data_clear()
cam.data.clip_start=.01;cam.data.type='PERSP';cam.data.sensor_fit='HORIZONTAL';cam.data.sensor_width=36;cam.data.shift_x=cam.data.shift_y=0
cam.data.lens=54
base=os.path.abspath('Assets/Resources')+'/'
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

rig=next(o for o in asset(base+'PulseRig','Pulse') if o.type=='ARMATURE')
sensor=asset(base+'PulseGear','Pulse_Sensor')[0]
probe=asset(base+'PulseGear','Pulse_Probe')[0]
rig.location=(7,-4.75,.025)
rig.rotation_euler.z=.17
s.frame_set(1)
b.context.view_layer.update()
from mathutils import Matrix
def point(name,tgt):
 p=rig.pose.bones[name]
 delta=(p.tail-p.head).rotation_difference(Vector(tgt))
 p.matrix=Matrix.Translation(p.head)@delta.to_matrix().to_4x4()@Matrix.Translation(-p.head)@p.matrix
 b.context.view_layer.update()
point('RightUpperArm',(-.25,-.06,-1))
point('RightLowerArm',(-.08,-.28,-1))
point('RightHand',(.01,-.16,-1))
point('LeftUpperArm',(.45,-.58,-1))
point('LeftLowerArm',(-.88,-.47,.35))
point('LeftHand',(-.87,-.59,.23))
point('Head',(.04,.21,1))
p=rig.pose.bones['LeftLowerArm']
r=Matrix.Rotation(math.radians(-36),4,(p.tail-p.head).normalized())
p.matrix=Matrix.Translation(p.head)@r@Matrix.Translation(-p.head)@p.matrix
b.context.view_layer.update()
origin=rig.location.copy()
crate=s.objects['Crate_1'].copy();s.collection.objects.link(crate)
crate.location=origin+Vector((.47,-1.03,.095))
sensor.location=origin+Vector((.54,-.88,1.097))
sensor.rotation_euler.z=-.42
probe.location=origin+Vector((.31,-.95,1.117))
probe.rotation_euler.z=-1.24
focus=origin+Vector((.155,-.34,1.37))
cam.location=origin+Vector((.41,-2.86,1.71))
cam.rotation_euler=(focus-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.dof.use_dof=True;cam.data.dof.focus_distance=(focus-cam.location).length-.11;cam.data.dof.aperture_fstop=23
for loc,col,e in [((1,-1.7,2.25),(.85,.95,1),50),((-.85,.6,2.1),(1,.72,.48),120)]:
 b.ops.object.light_add(type='AREA');light=b.context.object;light.data.energy=e;light.data.size=1.2;light.location=origin+Vector(loc);light.data.color=col
 light.rotation_euler=(focus-light.location).to_track_quat('-Z','Y').to_euler()
if os.getenv('DRAFT'):
 s.render.resolution_percentage=45;s.cycles.samples=3
s.render.filepath=os.path.join(os.getenv('FRAMES', '/tmp/pulseqa'), '')+os.getenv('SHOT','Pulse')+'.png';b.ops.render.render(write_still=True)
