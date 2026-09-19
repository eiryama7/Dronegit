"""Read-only geometric checks using actual world-space static collision meshes."""
import bpy, json, math
from mathutils import Vector
from mathutils.bvhtree import BVHTree
sc=bpy.data.scenes['ALPINE_EXPRESS']
vs=[];fs=[];names=[]
for o in sc.objects:
    if o.type!='MESH' or not o.name.startswith(('SAFE_','OBSTACLE_')):continue
    offset=len(vs);vs.extend([o.matrix_world@v.co for v in o.data.vertices])
    fs.extend([tuple(offset+i for i in p.vertices) for p in o.data.polygons]);names.extend([o.name]*len(o.data.polygons))
bvh=BVHTree.FromPolygons(vs,fs)
goals=sorted([o for o in sc.objects if o.name.startswith('GoalSocket_')],key=lambda o:o.name)
issues=[];maxgap=0;clearchecks=0
for o in goals:
    p=o.matrix_world.translation
    for dx,dy in [(x,y) for x in [-1.9,0,1.9] for y in [-1.9,0,1.9]]:
        start=Vector((p.x+dx,p.y+dy,p.z+.04));hit=bvh.ray_cast(start,Vector((0,0,-1)),2)
        if hit[0] is None:issues.append((o.name,'missing floor',dx,dy))
        else:
            gap=start.z-hit[0].z;maxgap=max(maxgap,gap)
            if gap>.3:issues.append((o.name,'floor gap',round(gap,3)))
        hit=bvh.ray_cast(Vector((p.x+dx,p.y+dy,p.z+.12)),Vector((0,0,1)),10)
        clearchecks+=1
        if hit[0] is not None:issues.append((o.name,'blocked overhead',names[hit[2]],round(hit[3],2)))
# Existing random cargo spawn range in local Blender coordinates.
spawn_misses=[];spawn_overlap=[]
for j in range(41):
    for i in range(41):
        x=637-714.5+155*i/40;y=23-88.5+131*j/40
        hit=bvh.ray_cast(Vector((x,y,63)),Vector((0,0,-1)),70)
        if hit[0] is None:spawn_misses.append((x,y))
        above=bvh.ray_cast(Vector((x,y,63)),Vector((0,0,1)),8)
        if above[0] is not None:spawn_overlap.append((x,y,names[above[2]]))
meshes=[o for o in sc.objects if o.type=='MESH']
report={'scene':sc.name,'goals':len(goals),'goal_footprint_samples':clearchecks,'goal_issues':issues,'maximum_floor_gap':round(maxgap,4),'random_spawn_samples':1681,'random_spawn_misses':spawn_misses,'geometry_above_spawn':spawn_overlap,'mesh_objects':len(meshes),'triangles':sum(sum(max(0,len(p.vertices)-2) for p in o.data.polygons) for o in meshes),'cargo':sum(o.name.startswith('CARGO_') for o in sc.objects)}
result=report
