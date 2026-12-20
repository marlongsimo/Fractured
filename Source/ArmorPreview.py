import os,bpy as b,math
from mathutils import Vector,Matrix
b.ops.wm.read_factory_settings(use_empty=True)
s=b.context.scene
s.render.film_transparent=False;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG'
s.render.resolution_x=1152;s.render.resolution_y=720;s.render.engine='CYCLES'
s.cycles.samples=48;s.cycles.use_denoising=False;s.cycles.max_bounces=2;s.cycles.seed=42
s.world=b.data.worlds.new('Studio');s.world.color=(.12,.16,.22)
s.view_settings.view_transform='AgX';s.view_settings.look='AgX - Medium High Contrast'
def val(inp,v):
 if isinstance(v,(int,float,list,tuple)):inp.default_value=v
 else:t.links.new(v,inp)
def node(kind,*args):
 n=t.nodes.new('ShaderNode'+kind)
 for i,a in enumerate(args):val(n.inputs[i],a)
 return n
def calc(op,x,y):
 n=node('Math',x,y);n.operation=op;return n.outputs[0]
def smooth(x,l,h):
 n=node('MapRange',x,l,h,0,1);n.interpolation_type='SMOOTHSTEP';return n.outputs[0]
def mul(x,y):return calc('MULTIPLY',x,y)
def add(x,y):return calc('ADD',x,y)
def max2(x,y):return calc('MAXIMUM',x,y)
def min2(x,y):return calc('MINIMUM',x,y)
def scale(color,k):
 n=node('VectorMath',color);n.operation='SCALE';val(n.inputs['Scale'],k);return n.outputs[0]
def armor(hero,hair):
 global t
 mat=b.data.materials.new(hero+'-armor');mat.use_nodes=True;t=mat.node_tree;bs=t.nodes.get('Principled BSDF')
 prefix='Assets/Resources/'+('Vex/Vex' if hero=='Vex' else hero+'Rig/Textures/'+hero)
 def tex(name,raw=False):
  n=node('TexImage');n.image=b.data.images.load(os.path.abspath(prefix+'_'+name+'.png'),check_existing=True)
  if raw:n.image.colorspace_settings.name='Non-Color'
  if name=='TeamMask' and hero=='Vex':
   uv=node('UVMap');uv.uv_map='TeamUV';val(n.inputs[0],uv.outputs[0])
  return n
 base=tex('BaseColor').outputs[0];mask=tex('TeamMask',True).outputs[0]
 band=node('SeparateColor',mask).outputs[0]
 r,g,blue=node('SeparateColor',base).outputs
 cool=max2(g,blue)
 plate=smooth(calc('DIVIDE',calc('SUBTRACT',cool,r),max2(.003,cool)),.04,.22)
 ceramic=smooth(min2(r,min2(g,blue)),.48,.82)
 dark=node('MixRGB',0 if hair else plate,base,scale((1,1,1),mul(.6,cool))).outputs[0]
 plate=mul(plate,smooth(cool,.016,.052))
 paint=0 if hair else max2(band,max2(plate,mul(.88,ceramic)))
 team=(1,.107,.00193)
 painted=node('MixRGB',paint,dark,scale(team,add(.38,mul(.62,cool)))).outputs[0]
 val(bs.inputs['Base Color'],painted)
 er,eg,eb=node('SeparateColor',tex('Emission').outputs[0]).outputs
 light=max2(er,max2(eg,eb))
 lit=add(mul(1.6,light),add(mul(.6,band),mul(.10,paint)))
 val(bs.inputs['Emission Color'],scale(team,lit));bs.inputs['Emission Strength'].default_value=1
 ms=tex('MetalSmooth',True);ms.image.alpha_mode='CHANNEL_PACKED'
 val(bs.inputs['Metallic'],node('SeparateColor',ms.outputs[0]).outputs[0])
 val(bs.inputs['Roughness'],calc('SUBTRACT',1,ms.outputs[1]))
 val(bs.inputs['Normal'],node('NormalMap',.9,tex('Normal',True).outputs[0]).outputs[0])
 return mat
for i,hero in enumerate(['Vex','Lyra','Pulse']):
 old=set(s.objects)
 file='Vex/Vex_LOD0' if i==0 else hero+'Rig/Models/'+hero
 b.ops.import_scene.fbx(filepath=os.path.abspath('Assets/Resources/'+file+'.fbx'),anim_offset=0)
 objs=set(s.objects)-old
 rig=next(o for o in objs if o.type=='ARMATURE')
 mat=armor(hero,False)
 for o in objs:
  if o.type=='MESH':
   o.data.materials.clear();o.data.materials.append(armor(hero,True) if o.name.startswith('Hair') else mat)
   for poly in o.data.polygons:poly.material_index=0
 rig.location=((i-1)*.92,.17 if i!=1 else -.07,0)
 rig.rotation_euler.z=[.30,-.025,-.27][i]
 b.context.view_layer.update()
 def point(name,tgt):
  p=rig.pose.bones[name]
  delta=(p.tail-p.head).rotation_difference(Vector(tgt))
  p.matrix=Matrix.Translation(p.head)@delta.to_matrix().to_4x4()@Matrix.Translation(-p.head)@p.matrix
  b.context.view_layer.update()
 point('RightUpperArm',(-.22,-.13,-1))
 point('RightLowerArm',(.06,-.47,-1))
 point('RightHand',(.01,-.23,-1))
 point('LeftUpperArm',(.29,-.15,-1))
 point('LeftLowerArm',(.09,-.42,-1))
 point('LeftHand',(.01,-.26,-1))
 point('Head',([-.06,0,.06][i],.10,1))
 if i==2:
  point('LeftUpperArm',(.44,-.64,-1))
  point('LeftLowerArm',(-.91,-.44,.36))
  point('LeftHand',(-.88,-.41,.2))
  p=rig.pose.bones['LeftLowerArm']
  p.matrix=Matrix.Translation(p.head)@Matrix.Rotation(math.radians(-38),4,(p.tail-p.head).normalized())@Matrix.Translation(-p.head)@p.matrix
def panel(at,sz,color,lum=0,tilt=0):
 b.ops.mesh.primitive_cube_add(size=1,location=at);ob=b.context.object;ob.scale=sz;ob.rotation_euler.y=tilt
 mat=b.data.materials.new('stage');mat.use_nodes=True
 bs=mat.node_tree.nodes.get('Principled BSDF');bs.inputs['Base Color'].default_value=(*color,1)
 bs.inputs['Emission Color'].default_value=(*color,1);bs.inputs['Emission Strength'].default_value=lum
 bs.inputs['Roughness'].default_value=.58;ob.data.materials.append(mat)
panel((0,0,-.08),(12,12,.16),(.025,.038,.06))
panel((0,2.4,1.9),(15,.1,9),(.019,.046,.078))
for i in [-1,1]:
 for j in range(3):panel((i*(2.08+j*.095),2.3,1),(.042,.05,5),(.05,.46,.66),1.25,-i*.38)
 panel((i*.70,2.31,1),(.006,.02,6),(.07,.22,.29),.72)
focus=Vector((0,-.02,.939))
b.ops.object.camera_add(location=(0,-4.82,1.25));cam=b.context.object;s.camera=cam
cam.rotation_euler=(focus-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.lens=50
for loc,col,e,sz in [((-2.2,-2.7,3.8),(1,.85,.77),177,3),((2.3,-1.7,2.6),(.73,.84,1),105,2.1),((0,1.62,3.35),(.29,.77,1),300,2.7)]:
 b.ops.object.light_add(type='AREA');light=b.context.object;light.data.energy=e;light.data.size=sz;light.location=loc;light.data.color=col
 light.rotation_euler=(focus-light.location).to_track_quat('-Z','Y').to_euler()
if os.getenv('DRAFT'):
 s.render.resolution_percentage=42;s.cycles.samples=3
s.render.filepath='/tmp/'+os.getenv('SHOT','Fractured-Armor')+'.png';b.ops.render.render(write_still=True)
