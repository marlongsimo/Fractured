"""Generate an inspectable Blender turntable scene and render the FBX, Cycles CPU."""
import bpy, math, os
from mathutils import Vector
from pathlib import Path
src=Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(src/'HeroArt/Vex/SK_Vex_Body.fbx'))
o=bpy.data.objects['SK_Vex_Body']
print(o.data.materials[:])
for mat in o.data.materials:
    mat.use_nodes=True
    nodes=mat.node_tree.nodes
    link=mat.node_tree.links.new
    nodes.clear()
    def node(t,x,y):
        q=nodes.new(t)
        q.location=(x,y)
        return q
    def tex(file,y,raw=False):
        q=node('ShaderNodeTexImage',-840,y)
        q.image=bpy.data.images.load(str(file))
        if raw:q.image.colorspace_settings.name='Non-Color'
        return q
    bs=node('ShaderNodeBsdfPrincipled',0,0)
    link(bs.outputs[0],node('ShaderNodeOutputMaterial',350,0).inputs[0])
    if mat.name=='VexFace':
        link(tex(src/'SharedArt/Maps/T_Vex_Face.png',0).outputs[0],bs.inputs[0])
        bs.inputs['Roughness'].default_value=.55
        bs.inputs['Specular IOR Level'].default_value=.21
        continue
    base,norm,ms,em=[tex(src/('HeroArt/Vex/Maps/T_Vex_'+role+'.png'),420-i*345,i in (1,2)) for i,role in enumerate(['BaseColor','Normal','MetalSmooth','Emission'])]
    mask=tex(src/'SharedArt/Maps/T_Vex_TeamMask.png',785,True)
    tint=node('ShaderNodeMixRGB',-300,420)
    tint.name='TeamTint'
    tint.inputs[2].default_value=(1,.24,.035,1) if os.getenv('ORANGE') else (.045,.94,.9,1)
    link(mask.outputs[0],tint.inputs[0])
    link(base.outputs[0],tint.inputs[1])
    link(tint.outputs[0],bs.inputs[0])
    normal=node('ShaderNodeNormalMap',-315,-450)
    link(norm.outputs[0],normal.inputs['Color'])
    link(normal.outputs[0],bs.inputs['Normal'])
    inv=node('ShaderNodeMath',-300,-230)
    inv.operation='SUBTRACT'
    inv.inputs[0].default_value=1
    link(ms.outputs[1],inv.inputs[1])
    link(inv.outputs[0],bs.inputs['Roughness'])
    sep=node('ShaderNodeSeparateColor',-315,50)
    link(ms.outputs[0],sep.inputs[0])
    link(sep.outputs[0],bs.inputs['Metallic'])
    glow=node('ShaderNodeMixRGB',-330,-830)
    glow.inputs[1].default_value=(0,0,0,1)
    glow.inputs[2].default_value=tint.inputs[2].default_value
    link(em.outputs[0],glow.inputs[0])
    link(glow.outputs[0],bs.inputs['Emission Color'])
    bs.inputs['Emission Strength'].default_value=2.4
s=bpy.context.scene
s.world=bpy.data.worlds.new('Dusk')
s.world.color=(.033,.058,.094)
s.render.engine='CYCLES'
s.cycles.samples=int(os.getenv('SAMPLES','5'))
s.cycles.max_bounces=3
s.cycles.use_denoising=False
s.render.resolution_percentage=100
s.render.resolution_x=int(os.getenv('SIZE','512'))
s.render.resolution_y=int(s.render.resolution_x*1.21)
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
def aim(o,pos,target):
    o.location=pos
    o.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add()
s.camera=bpy.context.object
s.camera.data.lens=83
if os.getenv('CLOSE'):
    aim(s.camera,(.13,-.77,1.70),(0,-.045,1.70))
else:aim(s.camera,(float(os.getenv('AZ','.29')),-1.48,1.63),(0,-.045,1.57))
def lamp(pos,power,size,col):
    bpy.ops.object.light_add(type='AREA')
    o=bpy.context.object
    aim(o,pos,(0,0,1.59))
    o.data.energy=power
    o.data.shape='DISK'
    o.data.size=size
    o.data.color=col
lamp((-.85,-1.2,2.38),38,.79,(1,.78,.62))
lamp((.87,.35,2.18),26,.47,(.12,.68,1))
lamp((.66,-1.64,1.76),23,1,(.61,.78,1))
lamp((-.7,.45,1.76),31,.41,(1,.31,.095))
if os.getenv('WIDE'):
    s.render.resolution_y=int(s.render.resolution_x/1.5)
    aim(s.camera,(.66,-2.16,1.665),(0,-.045,1.585))
# Broad pool of cool light behind the face and two warmer practicals.
s.world.color=(.019,.032,.054)
bpy.ops.mesh.primitive_plane_add(size=7,location=(0,1.25,1.6),rotation=(math.pi/2,0,0))
wall=bpy.context.object
wall.name='Slate backdrop'
mat=bpy.data.materials.new('Slate')
mat.use_nodes=True
p=mat.node_tree.nodes.get('Principled BSDF')
p.inputs[0].default_value=(.014,.028,.052,1)
p.inputs['Roughness'].default_value=1
wall.data.materials.append(mat)
def pool(pos,pow,col):
    bpy.ops.object.light_add(type='POINT',location=pos)
    q=bpy.context.object
    q.data.energy=pow
    q.data.color=col
    q.data.shadow_soft_size=.26
pool((-.46,.83,1.82),25,(.23,.49,.88))
pool((-.97,.88,1.41),36,(1,.4,.13))
if os.getenv('SAVE'):
    bpy.ops.file.pack_all()
    s.render.filepath='//Vex_Studio.png'
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=='VIEW_3D':
                space=area.spaces.active
                space.overlay.show_overlays=False
                space.region_3d.view_perspective='CAMERA'
                space.shading.color_type='TEXTURE'
    bpy.ops.object.select_all(action='DESELECT')
    bpy.context.view_layer.objects.active=o
    o.select_set(True)
    bpy.ops.wm.save_as_mainfile(filepath=str(src/'Preview/Vex_Studio.blend'),compress=True)
s.render.filepath=os.getenv("OUT","//Vex_Studio.png")
bpy.ops.render.render(write_still=True)
