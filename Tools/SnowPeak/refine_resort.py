import bpy, ast, math, random, bmesh
from mathutils import Vector
BASE='/Users/eiryama7/Unity/DroneGit'
sc=bpy.data.scenes['ALPINE_EXPRESS'];bpy.context.window.scene=sc
cols={c.name.removeprefix('AE_'):c for c in sc.collection.children}
M={k.removeprefix('AE_'):bpy.data.materials[k] for k in bpy.data.materials.keys() if k.startswith('AE_')}
R=random.Random(91726);count=0
path=BASE+'/Tools/SnowPeak/build_resort.py'
source=open(path,encoding='utf8').read();tree=ast.parse(source)
nodes=[n for n in tree.body if isinstance(n,ast.FunctionDef) or (isinstance(n,ast.Assign) and any(isinstance(t,ast.Name) and t.id in ['cube_faces','hubs','routes'] for t in n.targets))]
exec(compile(ast.Module(body=nodes,type_ignores=[]),path,'exec'))
lots=[]
for i,(n,x,y,z,c) in enumerate(hubs):
    lots.extend([(x,y,10.8,10.8,z-.32),(x,y+18,12 if i==1 else 9,8,z-.32)])

# Resolve names shared with the preserved old scene.
for o in list(sc.objects):
    if o.name.startswith(('GoalSocket_','PlayerSpawn','RecoveryVolume')) and '.' in o.name:
        wanted=o.name.split('.')[0]
        prior=bpy.data.objects.get(wanted)
        if prior and prior!=o:prior.name='ARCHIVE_'+wanted
        o.name=wanted
# The gallery side posts and the summit lift tower encroached on two approach columns.
for o in list(sc.objects):
    if any(o.name.startswith(p) for p in ['SAFE_Gallery','OBSTACLE_Gallery','DECOR_Gallery','ROUTE_ICE_GALLERY']):o.location.x+=4
for o in list(sc.objects):
    if any(o.name.startswith(p) for p in ['OBSTACLE_Lift','DECOR_Lift','OBSTACLE_Gondola','DECOR_Gondola']):bpy.data.objects.remove(o,do_unlink=True)
section=source.split('# Gondola infrastructure')[1].split('# Survey dome')[0]
section=section[section.index('liftpoints='):].replace('(46,109,80)','(34,109,80)')
exec(section)

# Different facility silhouettes give every district a navigational identity.
# A second hotel wing and a glazed entrance define a proper resort centre.
building('HOTEL WEST',-42,-25,16.5,w=15,d=10,h=8.5,wall='Cream',hotel=True)
box('HotelLink',(-30,-25,20.1),(7,5,5),'Glass','02_Architecture','OBSTACLE')
box('HotelLinkSnow',(-30,-25,22.7),(7.6,5.6,.4),'SnowBright','02_Architecture','SAFE')
# Chalet log beams, chimneys and decks already have distinct cargo-safe setbacks.
for i in [3,4,5,13]:
    _,x,y,z,c=hubs[i]
    for s in [-1,1]:
        beam('ChaletGableTrim',(x+s*6.8,y+12.4,z+6.4),(x,y+12.4,z+9.65),.23,'TimberLight')
    for a in range(4):box('PorchSteps',(x,y+11-a*.55,z-.3+a*.12),(3.5,.58,.2),'TimberLight','02_Architecture','SAFE')
# Rescue garage and solar utility yard.
box('RescueGarage',(94,23,33),(14,11,7),'Red','02_Architecture','OBSTACLE')
roof('GarageRoof',94,23,36.5,15,12,2,'SnowBright')
for x in [90.5,97.5]:
    box('GarageDoor',(x,17.43,32),(5,.12,4.8),'Steel')
    for j in range(5):box('GarageDoorStripe',(x,17.34,30+j*.8),(4.9,.06,.07),'RockLight')
    box('GarageWindow',(x,17.3,33),(4,.06,.65),'Glass')
box('GarageCross',(94,17.3,35.5),(1.4,.1,.35),'Cream');box('GarageCross',(94,17.3,35.5),(.35,.1,1.4),'Cream')
for i in [6,8]:
    _,x,y,z,c=hubs[i]
    # Open cable-station canopy remains behind the building, clear of landing pads.
    box('LiftStationCanopy',(x,y+28,z+9),(18,9,.9),'Red','02_Architecture','OBSTACLE')
    box('LiftStationSnow',(x,y+28,z+9.55),(18.4,9.4,.22),'SnowBright')
    for dx in [-8,8]:
        for dy in [-3,3]:beam('StationLeg',(x+dx,y+28+dy,height(x+dx,y+28+dy)),(x+dx,y+28+dy,z+9),.5,'Steel','02_Architecture','OBSTACLE')
    text('CableStation','CABLE EXPRESS',(x,y+23.42,z+8.75),.9,'Cream')
# Summit terrace viewpoint with generous 8m side approach.
box('SummitViewingDeck',(77,137,60),(16,13,1),'Timber','03_Routes','SAFE')
for dx in [-7,7]:
    for dy in [-5,5]:beam('ViewingDeckLeg',(77+dx,137+dy,height(77+dx,137+dy)),(77+dx,137+dy,59.5),.6,'Timber','03_Routes','OBSTACLE')
for x in range(70,85,2):beam('ViewingRail',(x,143,60.5),(x,143,61.7),.12,'Steel')
beam('ViewingRailTop',(70,143,61.7),(84,143,61.7),.16,'Steel')
beam('TelescopeStand',(79,139,60.5),(79,139,62),.2,'Steel')
beam('Telescope',(79,138.5,62),(79,140.5,62.5),.42,'Cream')

# Extend the lake forward so ice is visible from the village and underpass approach.
for o in sc.objects:
    if o.name=='SAFE_FrozenLake' or o.name.startswith('DECOR_IceVein'):o.location.y-=15
# Sculpt the exact lake footprint into the terrain; preserve all neighbouring pads.
terr=bpy.data.objects['SAFE_ContinuousSnow']
for v in terr.data.vertices:
    x,y,z=v.co
    d=math.sqrt(((x+18)/24)**2+((y-12)/18)**2)
    if d<1.3 and not any(abs(x-cx)<rx and abs(y-cy)<ry for cx,cy,rx,ry,h in lots):
        w=1-smooth((d-.85)/.45);v.co.z=z*(1-w)+26.65*w
terr.data.update()

# Unique snow-capped cliff masses instead of repeating regular pyramids.
for o in list(sc.objects):
    if o.name.startswith(('DECOR_Mountain_','DECOR_MountainSnow_')):bpy.data.objects.remove(o,do_unlink=True)
for band in range(2):
    n=45;v=[];f=[];mi=[]
    ridge=[]
    for i in range(n):
        x=-166+i*7.6;top=83+R.uniform(5,48)+band*15
        ridge.append(top)
        for y,z in [(167+band*20,48),(183+band*20,top*.8),(197+band*20,top),(211+band*20,top*.67),(228+band*20,43)]:
            v.append((x+R.uniform(-2,2),y+R.uniform(-5,5),z))
    for i in range(n-1):
        for j in range(4):
            a=i*5+j;f.extend([(a,a+5,a+6),(a,a+6,a+1)])
            mi.extend([1 if j in [1,2] else (0 if R.random()<.6 else 2)]*2)
    mesh('AlpineMassif_'+str(band),v,f,['RockLight','SnowBright','SnowShade'],'01_Terrain','DECOR',mi)

# Snap every cargo footprint above actual collision surfaces, including uneven snow.
bpy.context.view_layer.update()
from mathutils.bvhtree import BVHTree
verts=[];faces=[]
for o in sc.objects:
    if o.type=='MESH' and o.name.startswith('SAFE_'):
        off=len(verts);verts.extend([o.matrix_world@v.co for v in o.data.vertices]);faces.extend([tuple(off+i for i in p.vertices) for p in o.data.polygons])
bvh=BVHTree.FromPolygons(verts,faces)
for o in list(sc.objects):
    if not o.name.startswith('CARGO_'):continue
    pts=[o.matrix_world@Vector(v) for v in o.bound_box]
    xmin,xmax=min(p.x for p in pts),max(p.x for p in pts);ymin,ymax=min(p.y for p in pts),max(p.y for p in pts);zmin=min(p.z for p in pts)
    floors=[]
    for x in [xmin,(xmin+xmax)/2,xmax]:
        for y in [ymin,(ymin+ymax)/2,ymax]:
            hit=bvh.ray_cast(Vector((x,y,zmin+5)),Vector((0,0,-1)),30)
            if hit[0]:floors.append(hit[0].z)
    if floors:o.location.z+=max(floors)+.08-zmin

# Uniform material values are used by both Blender and the Unity import manifest.
for o in sc.objects:
    if o.type=='MESH':
        bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free()
sc.camera=bpy.data.objects['AE_Overview']
sc.camera.data.ortho_scale=385
bpy.context.view_layer.update()
txt=bpy.data.texts.new('AlpineExpress_Refine.py');txt.write(open(__file__,encoding='utf8').read())
bpy.ops.wm.save_as_mainfile(filepath=BASE+'/grok.blend')
result={'objects':len(sc.objects),'scene':sc.name}
