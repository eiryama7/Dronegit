"""Final art corrections; run once after refine, before export."""
import bpy
from mathutils import Vector
sc=bpy.data.scenes['ALPINE_EXPRESS']
for o in list(sc.objects):
    if 'HOTEL WEST' in o.name:o.location+=Vector((9,9,6.5))
    if 'HotelLink' in o.name or o.name.startswith('SAFE_HotelFooting'):
        bpy.data.objects.remove(o,do_unlink=True)
    elif any(k in o.name for k in ['RescueGarage','GarageRoof','GarageDoor','GarageWindow','GarageCross']):o.location.z+=5
    elif any(k in o.name for k in ['LiftStationCanopy','LiftStationSnow','CableStation']):o.location.z+=4
    elif o.name.startswith('OBSTACLE_StationLeg'):
        o.scale.z*=(o.dimensions.z+4)/o.dimensions.z;o.location.z+=2
for o in list(sc.objects):
    if o.name.startswith(('OBSTACLE_Pine','DECOR_Pine')):
        x,y=o.location.x,o.location.y
        if ((x+18)/25)**2+((y-12)/19)**2<1 or (abs(x+33)<12 and abs(y+16)<9) or (83<x<105 and 16<y<30):
            bpy.data.objects.remove(o,do_unlink=True)
for v in bpy.data.objects['SAFE_ContinuousSnow'].data.vertices:
    x,y,z=v.co;d=max(abs(x+33)-11,abs(y+16)-8)
    if d<4:
        t=max(0,min(1,d/4));w=1-t*t*(3-2*t);v.co.z=z*(1-w)+22.5*w
bpy.context.view_layer.update()
