# Blender -b -P Source/MakeArms.py from project root
import bpy, bmesh, os
from mathutils import Vector, Matrix
from math import radians
bpy.ops.wm.read_factory_settings(use_empty=True)
folder=os.path.abspath('Assets/Resources/Vex')
bpy.ops.import_scene.fbx(filepath=folder+'/Vex.fbx')
mesh=bpy.data.objects['Vex']
rig=bpy.data.objects['Armature']
def point(name):return rig.matrix_world@rig.pose.bones[name].head
def group(v):return mesh.vertex_groups[max(v.groups,key=lambda g:g.weight).group].name
# Working coordinates: x right, y forward, z up. Use rigid transforms per finger segment.
bpy.ops.object.select_all(action='DESELECT')
for side,s in [('Left',-1),('Right',1)]:
 wrist=point(side+'Hand')
 elbow=point(side+'LowerArm')
 origin=Vector((s*.062,.143 if s<0 else -.151,-.087 if s<0 else -.097))
 armDir=Vector((.68,.54,.49) if s<0 else (-.48,.67,.57)).normalized()
 armRot=(wrist-elbow).rotation_difference(armDir).to_matrix()
 # Hand forward, index finger uppermost
 forward=(point(side+'MiddleProximal')-wrist).normalized()
 up=Vector((0,-1,0))
 across=forward.cross(up).normalized()
 base=Matrix([across,forward,across.cross(forward)])
 rot=Matrix.Rotation(radians(13 if s<0 else 9),3,'X')@base
 transforms={side+'LowerArm':(armRot,origin-armRot@wrist),side+'Hand':(rot,origin-rot@wrist)}
 for finger in ['Index','Middle','Ring','Little','Thumb']:
  r,t=transforms[side+'Hand']
  angles=[16,51,43] if finger!='Thumb' else [-34,20,20]
  if s==1 and finger=='Index':angles=[8,18,22]
  for joint,angle in zip(['Proximal','Intermediate','Distal'],angles):
   name=side+finger+joint
   p=point(name)
   nr=Matrix.Rotation(radians(s*angle),3,'Z')@r
   t=r@p+t-nr@p
   r=nr
   transforms[name]=(r,t)
 data=mesh.data.copy()
 remove=[]
 for v in data.vertices:
  name=group(v)
  if name not in transforms:remove.append(v.index);continue
  r,t=transforms[name]
  v.co=r@(mesh.matrix_world@v.co)+t
 bm=bmesh.new();bm.from_mesh(data);bm.verts.ensure_lookup_table()
 bmesh.ops.delete(bm,geom=[bm.verts[i] for i in remove],context='VERTS')
 bm.to_mesh(data);bm.free()
 data.materials.clear()
 obj=bpy.data.objects.new(side+'Grip',data)
 bpy.context.collection.objects.link(obj)
 obj.select_set(True)
 print(side,len(data.vertices),len(data.polygons))
for name,pos in [('FrontRef',(0,1,0)),('RightRef',(1,0,0))]:
 obj=bpy.data.objects.new(name,None)
 bpy.context.collection.objects.link(obj)
 obj.location=pos;obj.select_set(True)
bpy.ops.export_scene.fbx(filepath=folder+'/Grips.fbx',use_selection=True,bake_anim=False)
