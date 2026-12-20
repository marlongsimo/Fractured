"""Called by BuildHarbor in UE 5.9. Assets use names unique within their respective folders."""
import unreal as u
from pathlib import Path
import csv
root=Path(u.Paths.convert_relative_path_to_full(u.Paths.project_dir()))
src=root/'HeroArt'
dest='/Game/Tide/Crew/'
lib=u.EditorAssetLibrary
tools=u.AssetToolsHelpers.get_asset_tools()
mel=u.MaterialEditingLibrary
def load(path):
 return lib.load_asset(path) if lib.does_asset_exist(path) else None
def check(asset,kind,path):
 if not isinstance(asset,kind):raise RuntimeError('Expected '+str(kind)+' at '+path)
 return asset
def folder(d):
 if not lib.does_directory_exist(d):lib.make_directory(d)
def put(o,**kwargs):
 for k,v in kwargs.items():o.set_editor_property(k,v)
 return o
def run(f,d,kind,skeleton=None):
 folder(d)
 path=d+'/'+f.stem
 existing=load(path)
 if existing:return check(existing,kind,path)
 t=put(u.AssetImportTask(),filename=str(f),destination_path=d,destination_name=f.stem,automated=True,replace_existing=False,save=True)
 if f.suffix=='.fbx':
  anim=kind==u.AnimSequence;mesh=kind==u.SkeletalMesh
  enum=u.FBXImportType
  ft=enum.FBXIT_ANIMATION if anim else enum.FBXIT_SKELETAL_MESH if mesh else enum.FBXIT_STATIC_MESH
  ui=put(u.FbxImportUI(),automated_import_should_detect_type=False,import_as_skeletal=anim or mesh,import_mesh=not anim,import_materials=False,import_textures=False,create_physics_asset=False,import_animations=anim,mesh_type_to_import=ft)
  if anim:
   put(ui,skeleton=skeleton,override_animation_name=f.stem)
   data=ui.get_editor_property('anim_sequence_import_data')
   put(data,use_default_sample_rate=True,import_bone_tracks=True,import_custom_attribute=False,animation_length=u.FBXAnimationLengthImportType.FBXALIT_EXPORTED_TIME)
  elif mesh:
   data=ui.get_editor_property('skeletal_mesh_import_data')
   put(data,import_meshes_in_bone_hierarchy=True,import_morph_targets=False,use_t0_as_ref_pose=False)
  else:
   data=ui.get_editor_property('static_mesh_import_data')
   put(data,combine_meshes=True,auto_generate_collision=False)
  put(data,convert_scene=True,convert_scene_unit=True,force_front_x_axis=False)
  put(t,options=ui)
 tools.import_asset_tasks([t])
 objects=t.get_objects() if hasattr(t,'get_objects') else [load(p) for p in t.get_editor_property('imported_object_paths')]
 got=load(path)
 if not got:
  matches=[a for a in objects if isinstance(a,kind)]
  if len(matches)==1:
   if lib.rename_loaded_asset(matches[0],path):got=load(path)
 return check(got,kind,path)
def make_material(key,tex):
 p=dest+'Materials/M_'+key
 if load(p):return
 m=tools.create_asset('M_'+key,dest+'Materials',u.Material,u.MaterialFactoryNew())
 def link(n,channel,prop):
  if not mel.connect_material_property(n,channel,prop):raise RuntimeError(p)
 mp=u.MaterialProperty
 for j,role in enumerate(['BaseColor','Normal','MetalSmooth','Emission']):
  img=tex[role]
  put(img,srgb=role in ('BaseColor','Emission'))
  if role=='Normal':put(img,compression_settings=u.TextureCompressionSettings.TC_NORMALMAP,flip_green_channel=True)
  if role=='MetalSmooth':put(img,compression_settings=u.TextureCompressionSettings.TC_MASKS)
  lib.save_loaded_asset(img,False)
  st=u.MaterialSamplerType
  sample=st.SAMPLERTYPE_NORMAL if role=='Normal' else st.SAMPLERTYPE_MASKS if role=='MetalSmooth' else st.SAMPLERTYPE_COLOR
  n=put(mel.create_material_expression(m,u.MaterialExpressionTextureSample,-650,-470+310*j),texture=img,sampler_type=sample)
  if role=='MetalSmooth':
   link(n,'R',mp.MP_METALLIC)
   inv=mel.create_material_expression(m,u.MaterialExpressionOneMinus,-310,250)
   if not mel.connect_material_expressions(n,'A',inv,''):raise RuntimeError('Smoothness '+key)
   link(inv,'',mp.MP_ROUGHNESS)
  elif role=='BaseColor' and key in ('Lyra','Vex','Pulse'):
   mask=run(root/'SharedArt/Maps'/('T_'+key+'_TeamMask.png'),dest+'Maps',u.Texture2D)
   put(mask,srgb=False,compression_settings=u.TextureCompressionSettings.TC_MASKS)
   lib.save_loaded_asset(mask,False)
   t=put(mel.create_material_expression(m,u.MaterialExpressionTextureSample,-900,-1050),texture=mask,sampler_type=st.SAMPLERTYPE_MASKS)
   tint=put(mel.create_material_expression(m,u.MaterialExpressionVectorParameter,-900,-730),parameter_name='TeamTint',default_value=u.LinearColor(.02,.77,.82,1))
   mix=mel.create_material_expression(m,u.MaterialExpressionLinearInterpolate,-290,-660)
   for node,channel,pin in [(n,'RGB','A'),(tint,'','B'),(t,'R','Alpha')]:
    if not mel.connect_material_expressions(node,channel,mix,pin):raise RuntimeError('Team tint '+key)
   link(mix,'',mp.MP_BASE_COLOR)
  elif role=='Emission' and key=='Vex':
   # Only light cells emit team colour. The face is a separate slot.
   glow=mel.create_material_expression(m,u.MaterialExpressionMultiply,-290,600)
   for node,channel,pin in [(n,'B','A'),(tint,'','B')]:
    if not mel.connect_material_expressions(node,channel,glow,pin):raise RuntimeError('Vex lights')
   link(glow,'',mp.MP_EMISSIVE_COLOR)
  else:link(n,'RGB',{'BaseColor':mp.MP_BASE_COLOR,'Normal':mp.MP_NORMAL,'Emission':mp.MP_EMISSIVE_COLOR}[role])
 mel.recompile_material(m);lib.save_loaded_asset(m,False)
folder(dest+'Materials')
groups={}
for f in sorted(src.glob('*/Maps/*.png')):
 _,name,role=f.stem.split('_')
 groups.setdefault(name,{})[role]=run(f,dest+'Maps',u.Texture2D)
assert len(groups)==12, 'Unpack Crew 1.1 and Orion-12 cumulative update into the same folder'
for key,tex in groups.items():make_material(key,tex)
for f in sorted((src/'Gear').glob('*.fbx')):
 m=run(f,dest+'Gear',u.StaticMesh)
 key=f.stem.split('_')[1]
 if key=='Spark':make_material('Spark',{role:run(root/'SharedArt/Maps'/('T_Spark_'+role+'.png'),dest+'Maps',u.Texture2D) for role in ['BaseColor','Normal','MetalSmooth','Emission']})
 m.set_material(0,load(dest+'Materials/M_'+key));lib.save_loaded_asset(m,False)
def vex_face():
 name='M_VexFace'
 path=dest+'Materials/'+name
 if load(path):return load(path)
 face=run(root/'SharedArt/Maps/T_Vex_Face.png',dest+'Maps',u.Texture2D)
 put(face,srgb=True)
 lib.save_loaded_asset(face,False)
 m=tools.create_asset(name,dest+'Materials',u.Material,u.MaterialFactoryNew())
 sampler=put(mel.create_material_expression(m,u.MaterialExpressionTextureSample,-460,-220),texture=face,sampler_type=u.MaterialSamplerType.SAMPLERTYPE_COLOR)
 if not mel.connect_material_property(sampler,'RGB',u.MaterialProperty.MP_BASE_COLOR):raise RuntimeError(name)
 for prop,value,y in [(u.MaterialProperty.MP_ROUGHNESS,.55,100),(u.MaterialProperty.MP_SPECULAR,.21,240)]:
  node=put(mel.create_material_expression(m,u.MaterialExpressionConstant,-320,y),r=value)
  if not mel.connect_material_property(node,'',prop):raise RuntimeError(name)
 mel.recompile_material(m)
 lib.save_loaded_asset(m,False)
 return m

total=0
for hero in ['Vex','Lyra','Pulse']:
 sub=src/hero
 clips=list(csv.DictReader((sub/'Clips.csv').open()))
 for rig in ['Body','FP']:
  prefix=dest+hero
  sk=run(sub/('SK_'+hero+'_'+rig+'.fbx'),prefix,u.SkeletalMesh)
  key='VexFP' if hero=='Vex' and rig=='FP' else hero
  slots=sk.get_editor_property('materials')
  suit=load(dest+'Materials/M_'+key)
  if key=='Vex':
   if len(slots)!=2:raise RuntimeError('VEX needs two slots. Extract into a fresh folder and run Start.command.')
   face_index=next((i for i,slot in enumerate(slots) if 'vexface' in str(slot.get_editor_property('material_slot_name')).lower()),1)
   put(slots[face_index],material_interface=vex_face())
   put(slots[1-face_index],material_interface=suit)
  else:
   for slot in slots:put(slot,material_interface=suit)
  put(sk,materials=slots);lib.save_loaded_asset(sk,False)
  skeleton=sk.get_editor_property('skeleton')
  for row in clips:
   if row['Rig']!=rig:continue
   f=sub/rig/(row['Clip']+'.fbx')
   a=run(f,prefix+'/'+rig,u.AnimSequence,skeleton)
   if a.get_editor_property('skeleton')!=skeleton:raise RuntimeError('Wrong skeleton '+str(f))
   total+=1
if total!=175:raise RuntimeError('Missing animations')
lib.save_directory(dest,only_if_is_dirty=True,recursive=True)
u.log('TIDE_CREW_OK: 175 sequences')

shared=root/'SharedArt'
for f in sorted((shared/'Hud').glob('*.png')):
 run(f,'/Game/Tide/Hud',u.Texture2D)
for f in sorted((shared/'Audio').glob('*.wav')):
 run(f,'/Game/Tide/Audio',u.SoundWave)
for name in ['Core','Relay']:
 textures={role:run(shared/'Maps'/('T_'+name+'_'+role+'.png'),dest+'Maps',u.Texture2D) for role in ['BaseColor','Normal','MetalSmooth','Emission']}
 make_material(name,textures)
 mesh=run(shared/'Gear'/('SM_'+name+'.fbx'),'/Game/Tide/Gear',u.StaticMesh)
 for i in range(max(1,len(mesh.get_editor_property('static_materials')))):
  mesh.set_material(i,load(dest+'Materials/M_'+name))
 lib.save_loaded_asset(mesh,False)
lib.save_directory('/Game/Tide',only_if_is_dirty=True,recursive=True)
