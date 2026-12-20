"""Run once in the Unreal 5.5 editor before cook. No external marketplace content."""
import unreal as ue
path='/Game/Prototype/M_Harbor'
if ue.EditorAssetLibrary.does_asset_exist(path):
    mat=ue.EditorAssetLibrary.load_asset(path)
    ue.MaterialEditingLibrary.delete_all_material_expressions(mat)
else:
    mat=ue.AssetToolsHelpers.get_asset_tools().create_asset('M_Harbor','/Game/Prototype',ue.Material,ue.MaterialFactoryNew())
edit=ue.MaterialEditingLibrary
mat.set_editor_property('two_sided',True)
color=edit.create_material_expression(mat,ue.MaterialExpressionVertexColor,-500,0)
ambient=edit.create_material_expression(mat,ue.MaterialExpressionMultiply,-210,170)
ambient.set_editor_property('const_b',0.32)
if not (edit.connect_material_property(color,'',ue.MaterialProperty.MP_BASE_COLOR)
        and edit.connect_material_expressions(color,'',ambient,'A')
        and edit.connect_material_property(ambient,'',ue.MaterialProperty.MP_EMISSIVE_COLOR)):
    raise RuntimeError('Could not wire vertex color material')
edit.recompile_material(mat)
if not ue.EditorAssetLibrary.save_loaded_asset(mat,False):
    raise RuntimeError('Could not save M_Harbor')
