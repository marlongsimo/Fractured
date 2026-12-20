"""Run inside Unreal Editor after compiling TideEditor. Writes only missing assets."""
from pathlib import Path
import unreal as u
root=Path(u.Paths.convert_relative_path_to_full(u.Paths.project_dir()))
if not (root/"HeroArt/Vex/SK_Vex_FP.fbx").exists() or len(list((root/"HeroArt").rglob("*.fbx")))!=196 or len(list((root/"HeroArt").rglob("*.png")))!=48:raise RuntimeError("Extract Crew 1.1 and Orion-12 cumulative update into one clean folder.")
src=root/'SourceArt'
assets=u.EditorAssetLibrary
tools=u.AssetToolsHelpers.get_asset_tools()
mel=u.MaterialEditingLibrary
dest='/Game/Tide/'
for d in ['Mesh','Materials','Maps','Audio','Textures']:
 if not assets.does_directory_exist(dest+d):assets.make_directory(dest+d)
def get(p):
 return assets.load_asset(p) if assets.does_asset_exist(p) else None
def task(path,category):
 t=u.AssetImportTask()
 for prop,v in dict(filename=str(path),destination_path=dest+category,destination_name=path.stem,automated=True,replace_existing=False,save=True).items():t.set_editor_property(prop,v)
 if category=='Mesh':
  ui=u.FbxImportUI()
  ui.set_editor_property('automated_import_should_detect_type',False)
  ui.set_editor_property('import_as_skeletal',False)
  ui.set_editor_property('mesh_type_to_import',u.FBXImportType.FBXIT_STATIC_MESH)
  ui.set_editor_property('import_materials',False)
  ui.set_editor_property('import_textures',False)
  data=ui.get_editor_property('static_mesh_import_data')
  data.set_editor_property('combine_meshes',True)
  data.set_editor_property('auto_generate_collision',False)
  t.set_editor_property('options',ui)
 return t
tasks=[];paths=[]
for cat,files in [('Mesh',sorted((src/'Models').glob('*.fbx'))),('Textures',sorted(src.glob('*.png'))),('Audio',sorted(src.glob('*.wav')))]:
 for f in files:
  p=dest+cat+'/'+f.stem
  paths.append(p)
  if not get(p):tasks.append(task(f,cat))
if tasks:tools.import_asset_tasks(tasks)
# Request results explicitly in case Interchange scheduled work asynchronously.
for t in tasks:
 if hasattr(t,'get_objects'):t.get_objects()
missing=[p for p in paths if not get(p)]
if missing or len(paths)!=47:raise RuntimeError('Source assets missing or renamed: '+str(missing)+' count='+str(len(paths)))
def material(key,c=None,glow=False,window=False):
 path=dest+'Materials/M_'+key
 if get(path):return
 m=tools.create_asset('M_'+key,dest+'Materials',u.Material,u.MaterialFactoryNew())
 if not m:raise RuntimeError(path)
 def node(typ,x,y):return mel.create_material_expression(m,typ,x,y)
 def connect(n,pin,output=''):
  if not mel.connect_material_property(n,output,pin):raise RuntimeError('Connection failed '+path+' '+str(pin))
 prop=u.MaterialProperty
 if c:
  rgb=[(int(c[i:i+2],16)/255.)**2.2 for i in [0,2,4]]
  n=node(u.MaterialExpressionConstant3Vector,-470,0);n.set_editor_property('constant',u.LinearColor(*rgb,1))
  connect(n,prop.MP_BASE_COLOR)
  if glow:connect(n,prop.MP_EMISSIVE_COLOR)
  if window:
   m.set_editor_property('blend_mode',u.BlendMode.BLEND_TRANSLUCENT)
   m.set_editor_property('two_sided',True)
   alpha=node(u.MaterialExpressionConstant,-470,210);alpha.set_editor_property('r',.48)
   connect(alpha,prop.MP_OPACITY)
 else:
  for j,(k,pin) in enumerate([('BaseColor',prop.MP_BASE_COLOR),('Normal',prop.MP_NORMAL),('Roughness',prop.MP_ROUGHNESS),('Metallic',prop.MP_METALLIC),('Emission',prop.MP_EMISSIVE_COLOR)]):
   tex=get(dest+'Textures/Harbor_'+k)
   is_color=k in ('BaseColor','Emission')
   tex.set_editor_property('srgb',is_color)
   if k=='Normal':
    tex.set_editor_property('compression_settings',u.TextureCompressionSettings.TC_NORMALMAP)
    tex.set_editor_property('flip_green_channel',True)
   assets.save_loaded_asset(tex,False)
   n=node(u.MaterialExpressionTextureSample,-510,j*310-440)
   n.set_editor_property('texture',tex)
   st=u.MaterialSamplerType
   n.set_editor_property('sampler_type',st.SAMPLERTYPE_NORMAL if k=='Normal' else st.SAMPLERTYPE_COLOR if is_color else st.SAMPLERTYPE_LINEAR_COLOR)
   connect(n,pin,'R' if k in ('Roughness','Metallic') else 'RGB')
 mel.recompile_material(m);assets.save_loaded_asset(m,False)
for key,c in dict(Navy='152A46',Ice='E5F1EF',Lagoon='1392AC',Cyan='23E9FA',Gold='FF8822',Slate='476782',Ceramic='FFBE69',Chip='C76931',Crack='622F27',Glass='7EBFD9',Dark='222735').items():
 material(key,c,key in ('Gold','Cyan'),key=='Glass')
material('Harbor')
material('RelayLaser','FF0806',True)
assets.save_directory(dest,only_if_is_dirty=True,recursive=True)
exec(compile((root/'Tools/HeroImport.py').read_text(encoding='utf-8'),'HeroImport.py','exec'),{})
# The runtime mode spawns the arena on Entry as well. Cook the generated map explicitly.
level=u.get_editor_subsystem(u.LevelEditorSubsystem)
actors=u.get_editor_subsystem(u.EditorActorSubsystem)
path=dest+'Maps/NeoHarbor'
if assets.does_asset_exist(path):
 if not level.load_level(path):raise RuntimeError('Could not open '+path)
elif not level.new_level(path):raise RuntimeError('Could not create '+path)
cls=u.load_class(None,'/Script/Tide.TideArena')
if not cls:raise RuntimeError('Build TideEditor first')
arena=next((x for x in actors.get_all_level_actors() if x.get_class()==cls),None)
if not arena:arena=actors.spawn_actor_from_class(cls,u.Vector(0,0,0))
if not arena:raise RuntimeError('TideArena not spawned')
arena.set_actor_label('Neo Harbor - Tide')
arena.rebuild_harbor()
if not level.save_current_level():raise RuntimeError('Could not save NeoHarbor')
u.log('TIDE_OK: '+path)
(root/'Saved').mkdir(exist_ok=True)
(root/'Saved/TideReady.txt').write_text(path)
