# Run from the project root using blender -b -P Source/Hud/RenderWeapons.py
import bpy, os, math
from mathutils import Vector
for i,name in enumerate(['Spark','Rift','Vesper72']):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    root='Assets/Resources/'+(name if i<2 else 'Vesper')+'/'
    bpy.ops.import_scene.fbx(filepath=root+('Models/' if i<2 else '')+name+'.fbx')
    s=bpy.context.scene
    s.render.engine='CYCLES'
    s.cycles.samples=4
    s.cycles.use_denoising=False
    s.render.film_transparent=True
    s.render.resolution_x=960
    s.render.resolution_y=480
    s.render.resolution_percentage=100
    s.world=bpy.data.worlds.new("Sky")
    s.world.color=(.72,.8,1)
    mat=bpy.data.materials.new('Atlas')
    mat.use_nodes=True
    t=mat.node_tree
    bs=t.nodes.get('Principled BSDF')
    for key,socket in [('BaseColor','Base Color'),('Emission','Emission Color')]:
        tex=t.nodes.new('ShaderNodeTexImage')
        tex.image=bpy.data.images.load(root+('Textures/'+name if i<2 else 'Vesper')+'_'+key+'.png')
        t.links.new(tex.outputs[0],bs.inputs[socket])
    bs.inputs['Emission Strength'].default_value=3
    points=[]
    for o in s.objects:
        if o.type=='MESH':
            o.data.materials.clear()
            o.data.materials.append(mat)
            points.extend(o.matrix_world@v.co for v in o.data.vertices)
    v=Vector((1,-.19,.16) if i<2 else (-.19,-1,.16)).normalized()
    rot=(-v).to_track_quat('-Z','Y')
    pts=[rot.inverted()@p for p in points]
    box=[(min(p[j] for p in pts),max(p[j] for p in pts)) for j in range(3)]
    center=rot@Vector([(a+b)/2 for a,b in box])
    bpy.ops.object.camera_add(location=center+v*2)
    s.camera=bpy.context.object
    s.camera.rotation_euler=rot.to_euler()
    s.camera.data.type='ORTHO'
    s.camera.data.ortho_scale=max((b-a)*(j+1) for j,(a,b) in enumerate(box[:2]))*1.04
    for d,e in [(v+Vector((0,0,1.3)),3),(-v+Vector((0,0,.4)),5)]:
        bpy.ops.object.light_add(type='SUN')
        sun=bpy.context.object
        sun.rotation_euler=(-d).to_track_quat('-Z','Y').to_euler()
        sun.data.energy=e
    s.render.filepath=os.path.abspath('Assets/Resources/Hud/Gun'+str(i)+'.png')
    bpy.ops.render.render(write_still=True)
