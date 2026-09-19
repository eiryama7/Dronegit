"""Alpine Express: deterministic, editable Blender stage generator.
Run inside the connected Blender. Existing scenes remain in the blend.
Coordinates are local metres, Z up; Unity placement is (714.5, 0, 88.5).
"""
import bpy, math, random, json, os, bmesh
from mathutils import Vector
from mathutils.bvhtree import BVHTree
R = random.Random(91726)
BASE = '/Users/eiryama7/Unity/DroneGit'
NAME = 'ALPINE_EXPRESS'
assert bpy.data.filepath == BASE + '/grok.blend'
if NAME in bpy.data.scenes:
    raise RuntimeError('ALPINE_EXPRESS already exists; inspect before rebuilding')
sc = bpy.data.scenes.new(NAME)
bpy.context.window.scene = sc
sc.unit_settings.system = 'METRIC'
sc.unit_settings.scale_length = 1
sc.render.engine = 'BLENDER_EEVEE'
sc.render.resolution_x, sc.render.resolution_y = 1600, 1200
sc.render.resolution_percentage = 100
sc.view_settings.view_transform = 'AgX'
sc.world = bpy.data.worlds.new('AE_AlpineSky')
sc.world.use_nodes = True
bg=next(n for n in sc.world.node_tree.nodes if n.type=='BACKGROUND')
bg.inputs[0].default_value = (.43,.61,.8,1)
bg.inputs[1].default_value = .65
cols = {}
for n in ['01_Terrain','02_Architecture','03_Routes','04_Forest','05_Props','06_Cargo','07_Delivery','08_Markers','09_Presentation']:
    c=bpy.data.collections.new('AE_'+n);sc.collection.children.link(c);cols[n]=c
M={}
def mat(k, rgb, rough=.75, metal=0, emission=0):
    m=bpy.data.materials.new('AE_'+k);m.diffuse_color=(*rgb,1);m.use_nodes=True
    bs=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');bs.inputs['Base Color'].default_value=(*rgb,1)
    bs.inputs['Roughness'].default_value=rough;bs.inputs['Metallic'].default_value=metal
    bs.inputs['Emission Color'].default_value=(*rgb,1);bs.inputs['Emission Strength'].default_value=emission
    M[k]=m;return m
for k,col in {'Snow':(.82,.9,.96),'SnowShade':(.62,.75,.85),'SnowBright':(.94,.97,1),'Rock':(.19,.26,.31),'RockLight':(.29,.36,.4),'Timber':(.27,.13,.065),'TimberLight':(.52,.28,.12),'Cream':(.76,.69,.5),'Red':(.55,.035,.035),'Roof':(.055,.12,.15),'Steel':(.12,.19,.23),'Glass':(.06,.24,.3),'Pine':(.025,.13,.095),'Bark':(.18,.085,.035),'Ice':(.19,.53,.67),'IceLight':(.38,.75,.85),'Plaza':(.23,.31,.34),'Green':(.12,.52,.32),'Blue':(.025,.34,.7),'Orange':(.96,.31,.035),'CargoYellow':(.93,.61,.08),'CargoCyan':(.05,.59,.65),'CargoRed':(.7,.065,.08)}.items():mat(k,col)
mat('Warm', (1,.53,.15),emission=1.3);mat('Beacon',(.18,.83,1),emission=1.6)
next(n for n in M['Ice'].node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Roughness'].default_value=.3
count=0
def mesh(name,vs,fs,material,coll,kind='DECOR',mi=None):
    global count
    count+=1;me=bpy.data.meshes.new(name+'_Mesh');me.from_pydata(vs,[],fs);me.update()
    mats=material if isinstance(material,list) else [material]
    for m in mats:me.materials.append(M[m] if isinstance(m,str) else m)
    if mi:
        for p,i in zip(me.polygons,mi):p.material_index=i
    o=bpy.data.objects.new(kind+'_'+name,me);cols[coll].objects.link(o)
    o['unity_collider']='none' if kind=='DECOR' else ('BoxCollider' if kind in ('CARGO','BOOM') else 'MeshCollider non-convex')
    o['unity_tag']='safe' if kind=='SAFE' else ''
    o['unity_static']=kind not in ('CARGO','DYNAMIC')
    return o
cube_faces=[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]
def box(name,pos,size,m='Timber',coll='05_Props',kind='DECOR',rot=0):
    x,y,z=[s/2 for s in size]
    o=mesh(name,[(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)],cube_faces,m,coll,kind)
    o.location=pos;o.rotation_euler.z=rot;return o
def beam(name,a,b,width,m='Steel',coll='05_Props',kind='DECOR'):
    a,b=Vector(a),Vector(b);o=box(name,(a+b)/2,(width,width,(b-a).length),m,coll,kind)
    o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();return o
def cone(name,pos,r1,r2,height,m,coll='05_Props',kind='DECOR',n=10):
    vs=[(math.cos(i*math.tau/n)*r,math.sin(i*math.tau/n)*r,z) for z,r in [(0,r1),(height,r2)] for i in range(n)]
    fs=[tuple(reversed(range(n))),tuple(range(n,2*n))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    o=mesh(name,vs,fs,m,coll,kind);o.location=pos;return o
def marker(name,p,**props):
    o=bpy.data.objects.new(name,None);cols['08_Markers'].objects.link(o);o.location=p;o.empty_display_size=.65
    for k,v in props.items():o[k]=v
    return o
def text(name,body,pos,size,m='Cream',rotation=(math.pi/2,0,0)):
    cu=bpy.data.curves.new(name,'FONT');cu.body=body;cu.size=size;cu.align_x='CENTER';cu.extrude=.007
    o=bpy.data.objects.new('DECOR_'+name,cu);cols['05_Props'].objects.link(o);o.location=pos;o.rotation_euler=rotation;cu.materials.append(M[m]);o['unity_collider']='none';return o
def distseg(x,y,a,b):
    dx,dy=b[0]-a[0],b[1]-a[1];t=max(0,min(1,((x-a[0])*dx+(y-a[1])*dy)/(dx*dx+dy*dy)))
    return math.hypot(x-a[0]-t*dx,y-a[1]-t*dy)
def smooth(t):t=max(0,min(1,t));return t*t*(3-2*t)
def natural(x,y):
    t=smooth((y+55)/190)
    return 16.6+43*t+4*math.sin(x*.025)*t+5*math.exp(-((x-88)/30)**2-((y-35)/48)**2)

# Destination terraces: 14 hubs, each with nine distinct safe delivery slots.
hubs=[('01 DEPOT',-51.65,-45.65,16.65,'Green'),('02 HOTEL',-18,-55,17,'Green'),
('03 MARKET',20,-55,18,'Green'),('04 CHALET',-72,-6,24,'Green'),
('05 FOREST',-66,36,31,'Green'),('06 LOOKOUT',-66,87,44,'Blue'),
('07 LIFT BASE',8,-12,24,'Blue'),('08 LAKE',-20,28,28,'Blue'),
('09 MID STATION',18,67,40,'Blue'),('10 RESCUE',74,8,29,'Orange'),
('11 ICE PASS',85,56,41,'Orange'),('12 SUMMIT',54,116,57,'Orange'),
('13 OBSERVATORY',8,119,58,'Orange'),('14 RIDGE',-32,112,54,'Blue')]
lots=[]
# Buildings sit north of their terraces, outside the approach volume.
for i,(n,x,y,z,c) in enumerate(hubs):
    lots.append((x,y,10.8,10.8,z-.32))
    lots.append((x,y+18,12 if i==1 else 9,8,z-.32))
routes=[('GREEN', 'Green', [(-52,-46),(-79,-28),(-88,7),(-84,48),(-75,75),(-60,99),(-32,112)],7.5),
('BLUE','Blue',[(8,-12),(36,15),(35,44),(18,67),(37,91),(54,116)],10),
('ORANGE','Orange',[(74,8),(96,28),(101,58),(83,89),(54,116)],7)]
def height(x,y):
    h=natural(x,y)
    # Low frozen basin and a sheltered passage adjacent to the eastern wall.
    d=math.sqrt(((x+18)/25)**2+((y-27)/20)**2)
    h=h*(smooth((d-.75)/.5)) + 26.8*(1-smooth((d-.75)/.5))
    for cx,cy,rx,ry,z in lots:
        d=max(abs(x-cx)-rx,abs(y-cy)-ry)
        w=1-smooth(d/5)
        h=h*(1-w)+z*w
    return h

# A single continuous triangulated surface removes cracks between separate snow tiles.
vs=[];fs=[];ids=[];nx=101;ny=109
for j in range(ny):
    y=-94+j*2.5
    for i in range(nx):
        x=-125+i*2.5;vs.append((x,y,height(x,y)))
for j in range(ny-1):
    for i in range(nx-1):
        a=j*nx+i
        fs.extend([(a,a+1,a+nx+1),(a,a+nx+1,a+nx)])
        shade=1 if R.random()<.025 else (2 if R.random()<.06 else 0);ids.extend([shade,shade])
terrain=mesh('ContinuousSnow',vs,fs,['Snow','SnowShade','SnowBright'],'01_Terrain','SAFE',ids)
# Vertical perimeter is visible as layered rock and has a closed recovery ground below.
edge=[i for i in range(nx)]+[j*nx+nx-1 for j in range(1,ny)]+[(ny-1)*nx+i for i in range(nx-2,-1,-1)]+[j*nx for j in range(ny-2,0,-1)]
sv=[];sf=[]
for v in edge:sv.extend([vs[v],(vs[v][0],vs[v][1],3)])
for i in range(len(edge)):a=i*2;b=((i+1)%len(edge))*2;sf.append((a,a+1,b+1,b))
mesh('BedrockCliffs',sv,sf,'Rock','01_Terrain','OBSTACLE')
box('RecoveryFloor',(0,41,2),(250,270,2),'Rock','01_Terrain','SAFE')
marker('RecoveryVolume',(0,41,0),unity_size='252,4,272',unity_role='recover_cargo')

def ribbon(name,points,width,m):
    verts=[]
    dense=[]
    for a,b in zip(points,points[1:]):
        steps=max(2,int(math.dist(a,b)/2))
        for i in range(steps):dense.append((a[0]+(b[0]-a[0])*i/steps,a[1]+(b[1]-a[1])*i/steps))
    dense.append(points[-1])
    for i,(x,y) in enumerate(dense):
        a=dense[max(i-1,0)];b=dense[min(i+1,len(dense)-1)];d=Vector((b[0]-a[0],b[1]-a[1]));d.normalize()
        for s in [-1,1]:
            xx=x-d.y*width/2*s;yy=y+d.x*width/2*s;verts.append((xx,yy,height(xx,yy)+.09))
    return mesh(name,verts,[(2*i,2*i+1,2*i+3,2*i+2) for i in range(len(dense)-1)],m,'03_Routes')
for name,c,pts,width in routes:
    ribbon('Trail_'+name,pts,width,'SnowShade')
    for i,(x,y) in enumerate(pts):
        for sign in [-1,1]:
            px=x+sign*(width/2+1.2);z=height(px,y)
            cone('TrailPole_'+name,(px,y,z),.12,.12,2.5,c,'03_Routes',n=6)
            box('TrailFlag_'+name,(px+.55,y,z+2.15),(1.1,.07,.65),c,'03_Routes')
        marker('ROUTE_'+name+'_'+str(i),(x,y,height(x,y)+8),clear_width=width,recommended_cargo='fragile' if name=='GREEN' else 'express')
# Broad, continuous ski runs, providing visually readable speed lanes.
for i,pts in enumerate([[(45,103),(48,83),(49,58),(44,32),(26,0)],[(68,102),(70,78),(67,56),(65,35),(53,12)]]):
    ribbon('Piste_'+str(i),pts,12,'SnowBright')
    for j,(x,y) in enumerate(pts):
        for s in [-1,1]:
            z=height(x+s*6.8,y)
            cone('SlalomPole',(x+s*6.8,y,z),.07,.07,2.1,'Blue' if i==0 else 'Orange','03_Routes',n=5)
            box('SlalomBanner',(x+s*6.2,y,z+1.65),(1.2,.07,.65),'Blue' if i==0 else 'Orange','03_Routes')

# Lake: irregular shoreline, opaque ice with visible cracks, safe under the cargo.
lv=[(-18,27,27.04)]+[(-18+21*math.cos(a*math.tau/24),27+15*math.sin(a*math.tau/24),27.04) for a in range(24)]
mesh('FrozenLake',lv,[(0,i+1,(i+1)%24+1) for i in range(24)],'Ice','01_Terrain','SAFE')
for i in range(9):
    x,y=-18+R.uniform(-14,14),27+R.uniform(-9,9)
    beam('IceVein',(x,y,27.07),(x+R.uniform(2,7),y+R.uniform(-4,4),27.07),.045,'IceLight')

def roof(name,x,y,z,w,d,rise,material='Roof'):
    v=[(-w/2,-d/2,0),(w/2,-d/2,0),(0,-d/2,rise),(-w/2,d/2,0),(w/2,d/2,0),(0,d/2,rise)]
    o=mesh(name,v,[(0,2,1),(3,4,5),(0,3,5,2),(2,5,4,1),(0,1,4,3)],material,'02_Architecture','SAFE');o.location=(x,y,z);return o
def building(name,x,y,z,w=13,d=10,h=7,wall='Timber',hotel=False):
    box(name+'_Foundation',(x,y,z-.7),(w+1,d+1,1.4),'RockLight','02_Architecture','SAFE')
    box(name+'_Body',(x,y,z+h/2),(w,d,h),wall,'02_Architecture','OBSTACLE')
    roof(name+'_Roof',x,y,z+h,w+1.8,d+1.8,3.2)
    roof(name+'_SnowCap',x,y,z+h+.22,w+1.6,d+1.6,3.2,'SnowBright')
    for side in [-1,1]:
        beam(name+'_Eave',(x+side*(w/2+.8),y-d/2-.85,z+h),(x+side*(w/2+.8),y+d/2+.85,z+h),.25,'TimberLight')
    # Strong timber framing; front and back glazing and balcony rails.
    for side in [-1,1]:
        yy=y+side*(d/2+.08)
        for xx in [x-w/2+.2,x,x+w/2-.2]:box(name+'_Post',(xx,yy,z+h/2),(.25,.2,h),'TimberLight')
        for zz in [z+.4,z+h*.52,z+h-.2]:box(name+'_Belt',(x,yy,zz),(w,.2,.18),'TimberLight')
        for fl in range(2 if h>=7 else 1):
            for j in range(max(2,int(w/3))):
                xx=x-w/2+1.6+j*(w-3.2)/max(1,int(w/3)-1);zz=z+1.5+fl*3.1
                box(name+'_WindowFrame',(xx,yy+side*.05,zz),(1.5,.13,1.8),'Roof')
                box(name+'_Window',(xx,yy+side*.13,zz),(1.15,.08,1.42),'Warm')
                box(name+'_Mullion',(xx,yy+side*.18,zz),(.08,.06,1.42),'TimberLight')
    # Front door and entrance canopy positioned away from delivery apron.
    box(name+'_Door',(x,y-d/2-.2,z+1.15),(1.5,.25,2.3),'Roof')
    box(name+'_DoorGlass',(x,y-d/2-.35,z+1.5),(1.1,.05,1.1),'Glass')
    box(name+'_Canopy',(x,y-d/2-1.3,z+3),(3.8,2.6,.25),'Snow','02_Architecture','SAFE')
    for dx in [-1.6,1.6]:beam(name+'_PorchPost',(x+dx,y-d/2-2.2,z),(x+dx,y-d/2-2.2,z+3),.18,'TimberLight')
    box(name+'_Chimney',(x+w*.28,y+d*.2,z+h+2.3),(1,1,3),'RockLight','02_Architecture','OBSTACLE')
    box(name+'_ChimneyCap',(x+w*.28,y+d*.2,z+h+3.9),(1.5,1.5,.3),'SnowBright')
    if hotel:
        for s in [-1,1]:
            box(name+'_Balcony',(x+s*(w/2+1.2),y,z+3.8),(2.4,d,.25),'Timber','02_Architecture','SAFE')
            for j in range(7):beam(name+'_Baluster',(x+s*(w/2+2.3),y-d/2+j*d/6,z+3.8),(x+s*(w/2+2.3),y-d/2+j*d/6,z+5),.12,'TimberLight')
            beam(name+'_Handrail',(x+s*(w/2+2.3),y-d/2,z+5),(x+s*(w/2+2.3),y+d/2,z+5),.17,'TimberLight')
    text(name+'_Sign',name.replace('_',' '),(x,y-d/2-.26,z+h-.8),.58)

for i,(n,x,y,z,c) in enumerate(hubs):
    label=['POST OFFICE','PEAK HOTEL','ALPINE MARKET','CHALET 04','FOREST LODGE','LOOKOUT','VALLEY LIFT','LAKE HOUSE','MID STATION','RESCUE','GLACIER LAB','SUMMIT LODGE','OBSERVATORY','RIDGE CAFE'][i]
    building(label,x,y+18,z-.25,w=20 if i==1 else 12,d=11 if i==1 else 9,h=10 if i==1 else 6.5,wall='Red' if i in [0,5,9,11] else 'Timber',hotel=i==1)
    box('Apron_'+str(i),(x,y,z-.16),(18,18,.32),'Plaza','07_Delivery','SAFE')
    for dx,dy,sx,sy in [(0,-8.65,17.6,.24),(0,8.65,17.6,.24),(-8.65,0,.24,17.6),(8.65,0,.24,17.6)]:box('PadStripe',(x+dx,y+dy,z+.025),(sx,sy,.035),c)
    # One large identifying symbol per apron; sockets remain unobtrusive authoring markers.
    text('Destination_'+str(i),n,(x,y-7.8,z+.055),.85,c,rotation=(0,0,0))
    for j,(dx,dy) in enumerate([(a,b) for b in [-5,0,5] for a in [-5,0,5]]):
        o=marker('GoalSocket_'+str(i*9+j).zfill(3),(x+dx,y+dy,z+.06),unity_role='delivery',hub=i,label=label,clearance_height=10.0)
        for ex,ey in [(-1.7,-1.7),(1.7,1.7)]:box('DockCorner',(x+dx+ex,y+dy+ey,z+.03),(.3,.3,.04),c)
    for dx in [-9.6,9.6]:
        cone('DockLamp',(x+dx,y-8,z),.15,.15,1.3,'Steel')
        cone('DockLampLens',(x+dx,y-8,z+1.3),.22,.22,.28,'Beacon')
    # Benches and cargo staging are on the side, outside 4x4 goal footprints.
    for dx in [-12,12]:
        box('Bench',(x+dx,y+5,z+.65),(1.2,3,.22),'TimberLight')
        for dy in [-1,1]:box('BenchLeg',(x+dx,y+5+dy,z+.3),(.8,.18,.6),'Steel')

# Village details: covered shopping stalls, deck stairs, skis and rescue crosses.
for i in range(4):
    x=14+i*5;y=-80;z=height(x,y)
    box('MarketCounter',(x,y,z+.8),(3.5,2,1.6),'Timber','05_Props','OBSTACLE')
    box('MarketAwning',(x,y,z+3.4),(4,3,.22),'Red' if i%2 else 'Cream')
    for dx in [-1.7,1.7]:beam('MarketPost',(x+dx,y,z),(x+dx,y,z+3.4),.15,'TimberLight')
    for j in range(4):cone('MarketParcel',(x-1.1+j*.7,y,z+1.6),.22,.22,.45,'CargoYellow',n=6)
for i in [0,3,4,9]:
    _,x,y,z,c=hubs[i]
    for j in range(5):
        o=box('SkiRack',(x-7+j*.5,y+12.8,z+1.1),(.18,.12,2.1),'Red' if j%2 else 'Blue');o.rotation_euler.y=.14
for x,y,z in [(74,21,33),(74,21,33)][:1]:
    box('RescueCrossV',(x,y,z),(.5,.15,2.2),'Cream');box('RescueCrossH',(x,y-.02,z),(1.8,.15,.5),'Cream')

# A bridge across the central approach offers an obvious over/under decision.
bridge_y=50;bridge_z=49
box('ViaductDeck',(-20,bridge_y,bridge_z),(62,7,1),'Timber','03_Routes','SAFE')
for x in [-49,-34,-7,9]:
    z=height(x,bridge_y)
    for y in [bridge_y-2.5,bridge_y+2.5]:
        beam('ViaductPier',(x,y,z),(x,y,bridge_z),.85,'RockLight','03_Routes','OBSTACLE')
for s in [-1,1]:
    y=bridge_y+s*3.3
    for x in range(-50,12,3):beam('BridgePost',(x,y,bridge_z+.5),(x,y,bridge_z+1.8),.15,'TimberLight')
    beam('BridgeRail',(-51,y,bridge_z+1.8),(11,y,bridge_z+1.8),.2,'TimberLight')
    beam('BridgeRailSnow',(-51,y,bridge_z+1.96),(11,y,bridge_z+1.96),.14,'SnowBright')
marker('ROUTE_UNDER_VIADUCT',(-20,50,40),clear_width=24,clear_height=12)
text('BridgeName','ALPINE EXPRESS',(-20,46.42,49.15),1.2,'Cream')

# Avalanche gallery: a genuinely open, generous tunnel with two exit directions.
tunnel_x=100;tunnel_y=51;floor_z=height(100,51)+.35
box('GalleryFloor',(100,51,floor_z-.25),(15,26,.5),'Ice','03_Routes','SAFE')
box('GalleryRoof',(100,51,floor_z+12.8),(17,28,1.5),'SnowBright','03_Routes','OBSTACLE')
for x in [92.2,107.8]:
    for y in [39,47,55,63]:beam('GalleryColumn',(x,y,floor_z),(x,y,floor_z+12),.6,'IceLight','03_Routes','OBSTACLE')
for y in [37,65]:
    beam('GalleryLintel',(92.2,y,floor_z+12),(107.8,y,floor_z+12),.8,'Ice','03_Routes','OBSTACLE')
    text('GalleryWarning','ICE PASS  /  12m',(100,y-.45,floor_z+10.7),.8,'Orange')
marker('ROUTE_ICE_GALLERY',(100,51,floor_z+6),clear_width=14.8,clear_height=12)

# Gondola infrastructure follows the blue lane but leaves cargo clearance below the cables.
liftpoints=[(8,-1,41),(21,30,55),(24,68,67),(46,109,80)]
for i,(x,y,z) in enumerate(liftpoints):
    g=height(x,y)
    for dx in [-3,3]:beam('LiftSupport',(x+dx,y,g),(x+dx*.7,y,z),.45,'Steel','03_Routes','OBSTACLE')
    box('LiftCrossbar',(x,y,z),(10,1,.5),'Steel','03_Routes','OBSTACLE')
    for dx in [-4,4]:cone('LiftWheel',(x+dx,y,z+.2),.7,.7,.2,'Roof')
for side in [-3.8,3.8]:
    for a,b in zip(liftpoints,liftpoints[1:]):
        prev=None
        for i in range(13):
            t=i/12;p=(a[0]*(1-t)+b[0]*t+side,a[1]*(1-t)+b[1]*t,a[2]*(1-t)+b[2]*t-1.8*math.sin(math.pi*t)+.4)
            if prev:beam('LiftCable',prev,p,.085,'Steel')
            prev=p
        t=.48;x=a[0]*(1-t)+b[0]*t+side;y=a[1]*(1-t)+b[1]*t;z=a[2]*(1-t)+b[2]*t-1.8
        beam('GondolaHanger',(x,y,z),(x,y,z-2),.12,'Steel')
        box('Gondola',(x,y,z-3.2),(2.8,2.4,2.8),'Red','03_Routes','OBSTACLE')
        box('GondolaGlass',(x,y-1.23,z-2.9),(2.4,.08,1.4),'Glass')
        box('GondolaSnow',(x,y,z-1.72),(3,2.6,.22),'SnowBright')

# Survey dome and helipad are unmistakable skyline landmarks.
cone('ObservatoryDrum',(8,139,65),4,4,4,'Cream','02_Architecture','OBSTACLE',24)
bpy.ops.mesh.primitive_uv_sphere_add(segments=24,ring_count=12,radius=4,location=(8,139,69))
o=bpy.context.object;o.name='OBSTACLE_ObservatoryDome'
for c in list(o.users_collection):c.objects.unlink(o)
cols['02_Architecture'].objects.link(o);o.data.materials.append(M['IceLight']);o['unity_collider']='MeshCollider non-convex'
for v in o.data.vertices:
    if v.co.z<0:v.co.z=0
beam('RadioMast',(-1,140,58),(-1,140,82),.38,'Steel','02_Architecture','OBSTACLE')
for z in [70,76,80]:beam('Antenna',(-4,140,z),(2,140,z),.12,'Steel')
cone('Helipad',(88,-20,height(88,-20)),8,8,.45,'Plaza','03_Routes','SAFE',12)
text('HeliH','H',(88,-20,height(88,-20)+.48),6,'Cream',rotation=(0,0,0))

# Dense evergreen groves are placed only in unoccupied spaces, away from flight lanes.
def reserved(x,y,r=3):
    if any(abs(x-cx)<rx+r and abs(y-cy)<ry+r for cx,cy,rx,ry,z in lots):return True
    if ((x+18)/27)**2+((y-27)/23)**2<1:return True
    if -57<x<17 and 42<y<58:return True
    if 88<x<112 and 32<y<70:return True
    if 20<x<78 and -3<y<110:return True
    for _,_,ps,w in routes:
        if any(distseg(x,y,a,b)<w/2+r for a,b in zip(ps,ps[1:])):return True
    return False
trees=[]
for k in range(1800):
    x,y=R.uniform(-120,120),R.uniform(-85,163)
    if reserved(x,y,3.3) or any(math.hypot(x-a,y-b)<5 for a,b in trees):continue
    trees.append((x,y))
    if len(trees)>=185:break
for i,(x,y) in enumerate(trees):
    h=R.uniform(6.5,11.5);z=height(x,y);s=h/9
    cone('PineTrunk_'+str(i),(x,y,z),.24*s,.15*s,3*s,'Bark','04_Forest','OBSTACLE',7)
    for j,(r,zz,hh) in enumerate([(2.3,1.5,4),(1.8,3.5,3.6),(1.2,5.5,3.3)]):
        cone('PineCrown_'+str(i),(x,y,z+zz*s),r*s,.05,hh*s,'Pine','04_Forest','OBSTACLE',7)
        cone('PineSnow_'+str(i),(x,y,z+(zz+.65)*s),r*.87*s,.01,(hh-.5)*s,'SnowBright','04_Forest',n=7)

# Jagged ridges with snow caps, clustered behind the playable silhouette.
for i in range(19):
    x=-140+i*16;y=186+R.uniform(-8,15);z=height(max(-125,min(125,x)),165)-8
    h=R.uniform(35,75);r=R.uniform(18,29)
    o=cone('Mountain_'+str(i),(x,y,z),r,0,h,'Rock','01_Terrain',n=7);o.scale.y=.75
    o=cone('MountainSnow_'+str(i),(x,y,z+h*.35),r*.67,0,h*.66,'SnowShade','01_Terrain',n=7);o.scale.y=.75
for i in range(32):
    x=R.choice([-1,1])*R.uniform(112,125);y=R.uniform(-50,170);z=height(x,y)
    cone('RockOutcrop',(x,y,z-.8),R.uniform(2,5),.4,R.uniform(3,9),'RockLight','01_Terrain','OBSTACLE',6)

# Cargo: integrated single meshes with clear silhouettes and a flat collision footprint.
def cargo(name,p,category,style):
    components=[]
    def cb(s,pos,sz,m):
        o=box(name+s,pos,sz,m,'06_Cargo','CARGO');components.append(o);return o
    x,y,z=p
    if category=='Tree':
        components.append(cone(name,(x,y,z),.22,.22,1.3,'Bark','06_Cargo','CARGO',7))
        for r,zz,h in [(1.1,.7,1.6),(.8,1.5,1.4),(.5,2.3,1.2)]:components.append(cone(name,(x,y,z+zz),r,.02,h,'Pine','06_Cargo','CARGO',7))
    elif category=='Car':
        cb('Chassis',(x,y,z+.45),(1.4,2.5,.55),'CargoRed');cb('Seat',(x,y+.25,z+.9),(.8,1,.35),'Roof')
        for dx in [-.7,.7]:cb('Ski',(x+dx,y-.4,z+.12),(.22,3,.18),'Steel')
        cb('Windshield',(x,y-.7,z+1.05),(1,.14,.6),'Glass');cb('Lamp',(x,y-1.3,z+.6),(.7,.06,.2),'Warm')
    elif category=='Bigthings':
        cb('Generator',(x,y,z+1),(2.2,1.6,2),'CargoCyan');cb('Top',(x,y,z+2.08),(2.3,1.7,.18),'Steel')
        for j in range(5):cb('Vent',(x-.7+j*.35,y-.83,z+1),(.15,.04,1.3),'Roof')
    else:
        cb('Box',(x,y,z+.55),(1.2,1,1.1),'CargoYellow' if style%3 else 'Cream')
        for dx in [-.4,.4]:cb('Strap',(x+dx,y,z+.565),(.09,1.04,1.14),'Timber')
        if style%3==0:
            cb('Cross',(x,y-.53,z+.6),(.16,.03,.6),'CargoRed');cb('Cross',(x,y-.54,z+.6),(.6,.03,.16),'CargoRed')
    bpy.ops.object.select_all(action='DESELECT')
    for o in components:o.select_set(True)
    bpy.context.view_layer.objects.active=components[0];bpy.ops.object.join()
    o=bpy.context.object;o.name='CARGO_'+category+'_'+name
    o['unity_tag']=category;o['unity_static']=False;o['unity_collider']='BoxCollider';o['unity_component']='TestLuggega'
    return o
for i in range(42):
    h=hubs[i%14];x,y,z=h[1:4];x+=12.5 if (i//14)%2==0 else -12.5;y+=-5+(i//14)*4
    z=height(x,y)+.15
    category='Smallthings' if i<24 else ('Bigthings' if i<32 else ('Tree' if i<38 else 'Car'))
    cargo(str(i).zfill(2),(x,y,z),category,i)

marker('PlayerSpawn',(-51.6489,-45.6491,17.5426),unity_role='spawn')
marker('StageOrigin',(0,0,0),unity_placement='714.5,0,88.5',coordinate_note='Blender local x,y,z maps to Unity local x,z,y; verify FBX axes')
# Weather is kept off the essential route; base layout is playable without added systems.
marker('WIND_ZONE_Ridge',(38,98,70),unity_size='65,20,25',suggested_force=1.0)
marker('WIND_ZONE_Summit',(54,116,68),unity_size='26,18,26',suggested_force=.7)

# Presentation cameras are excluded from the game export.
def camera(name,pos,target,ortho):
    data=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,data);cols['09_Presentation'].objects.link(o)
    o.location=pos;o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler();data.type='ORTHO';data.ortho_scale=ortho;data.clip_end=1500;return o
sc.camera=camera('AE_Overview',(270,-330,295),(0,40,35),380)
camera('AE_Village',(-120,-190,120),(-20,-20,26),155)
camera('AE_Adventure',(210,-30,155),(30,65,40),205)
ld=bpy.data.lights.new('AE_Sun','SUN');lo=bpy.data.objects.new('AE_Sun',ld);cols['09_Presentation'].objects.link(lo);ld.energy=2.5;ld.angle=.18;lo.rotation_euler=(.55,-.5,-.45)
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        sp=area.spaces.active;sp.clip_end=2000;sp.region_3d.view_perspective='CAMERA';sp.overlay.show_overlays=False;sp.shading.type='MATERIAL'
sc['Design']='Three route choices: protected forest, fast pistes, technical ice gallery. 14 readable hubs, 126 clear sockets, 42 cargo.'
sc['Version']='Alpine Express 1.0'
bpy.context.view_layer.update()
for o in sc.objects:
    if o.type=='MESH':
        bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(o.data);bm.free();o.data.update()
source=bpy.data.texts.new('AlpineExpress_Generate.py');source.write(open(__file__,encoding='utf8').read())
bpy.ops.wm.save_as_mainfile(filepath=BASE+'/grok.blend')
result={'scene':sc.name,'objects':len(sc.objects),'trees':len(trees),'hubs':len(hubs),'goals':126,'cargo':42}
