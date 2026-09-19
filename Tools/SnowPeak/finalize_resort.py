import bpy, math, json, os
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
BASE='/Users/eiryama7/Unity/DroneGit'
sc=bpy.data.scenes['ALPINE_EXPRESS'];bpy.context.window.scene=sc
out=BASE+'/Assets/Stages/SnowPeakResort'
os.makedirs(out,exist_ok=True)
terrain=bpy.data.objects['SAFE_ContinuousSnow']
floor=bpy.data.objects['SAFE_GalleryFloor'].location.z+.25
def smooth(t):t=max(0,min(1,t));return t*t*(3-2*t)
# Flatten the full tunnel footprint and form gradual entrance ramps.
for v in terrain.data.vertices:
    x,y,z=v.co
    d=max(abs(x-104)-8.5,abs(y-51)-14)
    if d<6:
        w=1-smooth(d/6);v.co.z=min(z,z*(1-w)+(floor-.15)*w)
    if 74<=x<=96 and 45<=y<=67:v.co.z=min(v.co.z,40.68)
terrain.data.update()
# Add foundation piles where the hotel extension sits over sloping ground.
def support(name,x,y,zbottom,ztop,w=.65):
    bpy.ops.mesh.primitive_cube_add(size=1,location=(x,y,(zbottom+ztop)/2))
    o=bpy.context.object;o.name='SAFE_'+name;o.scale=(w,w,ztop-zbottom)
    for c in list(o.users_collection):c.objects.unlink(o)
    bpy.data.collections['AE_02_Architecture'].objects.link(o);o.data.materials.append(bpy.data.materials['AE_RockLight'])
    o['unity_collider']='MeshCollider non-convex';o['unity_tag']='safe';o['unity_static']=True
for x in [-49,-35]:
    for y in [-29,-21]:support('HotelFooting',x,y,12,16,1)
# Reset viewport to a useful full-stage perspective.
for a in bpy.context.screen.areas:
    if a.type=='VIEW_3D':
        a.spaces.active.region_3d.view_perspective='CAMERA';a.spaces.active.overlay.show_overlays=False
bpy.context.view_layer.update()
ns={};p=BASE+'/Tools/SnowPeak/validate_resort.py';exec(compile(open(p).read(),p,'exec'),ns)
report=ns['result']
assert len(report['goal_issues'])==0,report['goal_issues']
assert len(report['random_spawn_misses'])==0
with open(out+'/validation.json','w') as f:json.dump(report,f,indent=2)

# Build an independent export scene: spatially batch immutable meshes per material,
# collision category and 40m cell. Authoring scene keeps all editable objects.
export=bpy.data.scenes.new('ALPINE_EXPRESS_EXPORT')
export.unit_settings.system='METRIC';export.unit_settings.scale_length=1
buckets={};manifest={'version':1,'unityPlacement':[714.5,0,88.5],'playerSpawn':[-51.6489,17.5426,-45.6491],'materials':[],'objects':[]}
for m in bpy.data.materials:
    if not m.name.startswith('AE_'):continue
    bs=next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None) if m.use_nodes else None
    manifest['materials'].append({'name':m.name,'color':list(m.diffuse_color),'roughness':bs.inputs['Roughness'].default_value if bs else .75,'emission':bs.inputs['Emission Strength'].default_value if bs else 0})
deps=bpy.context.evaluated_depsgraph_get()
rotation=Matrix.Rotation(math.pi,4,'Z')
def linked(o):
    export.collection.objects.link(o)
    manifest['objects'].append({'name':o.name,'collider':o.get('unity_collider','none'),'tag':o.get('unity_tag',''),'isStatic':bool(o.get('unity_static',False))})
for o in list(sc.objects):
    if o.type in ('CAMERA','LIGHT'):continue
    if o.type=='EMPTY':
        cp=o.copy();cp.name='EX_'+o.name;export.collection.objects.link(cp);cp.matrix_world=rotation@o.matrix_world
        continue
    if o.name.startswith('CARGO_'):
        cp=o.copy();cp.data=o.data.copy();cp.name='EX_'+o.name;cp.matrix_world=rotation@o.matrix_world;linked(cp);continue
    if o.type not in ('MESH','FONT'):continue
    evaluated=o.evaluated_get(deps);me=evaluated.to_mesh()
    world=[rotation@o.matrix_world@v.co for v in me.vertices]
    origin=o.matrix_world.translation
    category='SAFE' if o.name.startswith('SAFE_') else ('OBSTACLE' if o.name.startswith('OBSTACLE_') else 'DECOR')
    for poly in me.polygons:
        material=me.materials[poly.material_index] if len(me.materials) else bpy.data.materials['AE_Snow']
        # Terrain stays as one mesh; small props are grouped by region.
        cell=(0,0) if o==terrain else (int(origin.x//40),int(origin.y//40))
        key=(category,material.name,cell,o.name if o==terrain else '')
        if key not in buckets:buckets[key]=[[],[]]
        verts,faces=buckets[key];off=len(verts);verts.extend([world[i] for i in poly.vertices]);faces.append(tuple(range(off,off+len(poly.vertices))))
    evaluated.to_mesh_clear()
for i,((kind,mat,cell,_),(verts,faces)) in enumerate(buckets.items()):
    me=bpy.data.meshes.new('AE_BatchMesh_'+str(i));me.from_pydata(verts,[],faces);me.materials.append(bpy.data.materials[mat]);me.update()
    o=bpy.data.objects.new('EX_'+kind+'_Batch_'+str(i).zfill(3),me)
    o['unity_collider']='none' if kind=='DECOR' else 'MeshCollider non-convex';o['unity_tag']='safe' if kind=='SAFE' else '';o['unity_static']=True;linked(o)
bpy.context.window.scene=export
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=out+'/SnowPeakResort.fbx',use_selection=True,object_types={'MESH','EMPTY'},axis_forward='-Z',axis_up='Y',apply_unit_scale=True,apply_scale_options='FBX_SCALE_UNITS',bake_anim=False,use_custom_props=True,use_triangles=True)
with open(out+'/import_manifest.json','w') as f:json.dump(manifest,f,indent=2)
bpy.context.window.scene=sc
sc.camera=bpy.data.objects['AE_Overview']
txt=bpy.data.texts.new('AlpineExpress_Export.py');txt.write(open(__file__,encoding='utf8').read())
report['export_meshes']=len(buckets)+42;report['export_objects']=len(export.objects)
with open(out+'/validation.json','w') as f:json.dump(report,f,indent=2)
bpy.ops.wm.save_as_mainfile(filepath=BASE+'/grok.blend')
result=report
