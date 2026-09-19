# Snow Peak Resort stage generator for grok.blend
# Blender (x, y, z) == Unity (x, z, y). 1 BU = 1 m.
# Prefab root Unity (714.5, 0, 88.5) -> Blender (714.5, 88.5, 0)
# PlayerSpawn Unity (662.8511, 17.5426, 42.8509) -> Blender (662.8511, 42.8509, 17.5426)

import math
import random
import bpy
from mathutils import Vector, Matrix, Euler

SEED = 20260914
random.seed(SEED)

ROOT_U = (714.5, 0.0, 88.5)
SPAWN_U = (662.8511, 17.5426, 42.8509)
CARGO_X = (637.0, 792.0)
CARGO_Z = (23.0, 154.0)
PLAY_H_MAX = 58.0
GROUND_SPAWN = 17.4826  # PlayerSpawn Y - 0.06


def U(x, y, z):
    return (float(x), float(z), float(y))


def clamp(v, a, b):
    return a if v < a else b if v > b else v


def lerp(a, b, t):
    return a + (b - a) * t


def smooth(t):
    t = clamp(t, 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def gauss(x, y, cx, cy, rx, ry):
    return math.exp(-(((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2))


def playfield_h(x, y):
    sx, sy = SPAWN_U[0], SPAWN_U[2]
    dspawn = math.hypot(x - sx, y - sy)
    plaza = gauss(x, y, sx, sy, 32.0, 24.0)
    forest = gauss(x, y, 668.0, 98.0, 34.0, 30.0)
    ski_t = smooth((y - 50.0) / 100.0) * smooth((x - 672.0) / 55.0)
    glac = gauss(x, y, 772.0, 122.0, 24.0, 28.0)
    h = 17.6
    h = lerp(h, GROUND_SPAWN, clamp(plaza * 1.15, 0.0, 1.0))
    h = lerp(h, 22.4 + 1.8 * math.sin(x * 0.11) + 1.4 * math.cos(y * 0.09), forest * 0.85)
    h_ski = 19.0 + (y - 48.0) * 0.22 + max(0.0, x - 700.0) * 0.06
    h = lerp(h, min(h_ski, 52.0), ski_t * 0.9)
    h = lerp(h, 25.5 - 3.5 * math.sin((x - 770.0) * 0.08) ** 2, glac * 0.7)
    h += max(0.0, (y - 23.0) / 131.0) * 3.2
    if dspawn < 24.0:
        h = lerp(h, GROUND_SPAWN, 1.0 - dspawn / 24.0)
    return clamp(h, 14.5, PLAY_H_MAX)


def extended_h(x, y):
    if CARGO_X[0] <= x <= CARGO_X[1] and CARGO_Z[0] <= y <= CARGO_Z[1]:
        return playfield_h(x, y)
    h = 16.0
    if y > 154.0:
        t = smooth((y - 154.0) / 70.0)
        ridge = 48.0 + t * 42.0 + 6.0 * math.sin((x - 714.0) * 0.04)
        if 690.0 < x < 790.0:
            ridge += 8.0 * gauss(x, y, 740.0, 195.0, 28.0, 22.0)
        h = max(h, ridge)
    if x < 637.0:
        h = max(h, 20.0 + (637.0 - x) * 0.18 + 4.0 * math.sin(y * 0.05))
    if x > 792.0:
        h = max(h, 22.0 + (x - 792.0) * 0.12)
    if y < 23.0:
        h = max(12.0, 16.0 - (23.0 - y) * 0.08)
    h += 10.0 * gauss(x, y, 560.0, 200.0, 40.0, 35.0)
    h += 18.0 * gauss(x, y, 860.0, 230.0, 36.0, 30.0)
    h += 22.0 * gauss(x, y, 740.0, 250.0, 30.0, 24.0)
    return h


# ---------------------------------------------------------------------------
# Scene
# ---------------------------------------------------------------------------
old = bpy.context.window.scene if bpy.context.window else bpy.context.scene
if "SNOW_PEAK_RESORT" in bpy.data.scenes:
    scn = bpy.data.scenes["SNOW_PEAK_RESORT"]
    bpy.context.window.scene = scn
    for obj in list(scn.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
else:
    scn = bpy.data.scenes.new("SNOW_PEAK_RESORT")
    bpy.context.window.scene = scn
sc = scn
for block in (bpy.data.meshes, bpy.data.cameras, bpy.data.lights, bpy.data.curves):
    for datablock in list(block):
        if datablock.users == 0:
            block.remove(datablock)

for c in list(sc.collection.children):
    sc.collection.children.unlink(c)

world = bpy.data.worlds.get("SPR_World") or bpy.data.worlds.new("SPR_World")
sc.world = world
world.use_nodes = True
nt = world.node_tree
bg = nt.nodes.get("Background")
if bg:
    bg.inputs[0].default_value = (0.62, 0.76, 0.90, 1.0)
    bg.inputs[1].default_value = 0.85

sc.render.engine = "BLENDER_EEVEE"
try:
    sc.eevee.use_bloom = True
except Exception:
    pass
try:
    sc.view_settings.view_transform = "Standard"
except Exception:
    pass


def ensure_coll(name, parent=None):
    col = bpy.data.collections.get(name) or bpy.data.collections.new(name)
    dest = parent or sc.collection
    if col.name not in dest.children:
        dest.children.link(col)
    return col


col_root = ensure_coll("SnowPeakResort_EXPORT")
col_safe = ensure_coll("01_SAFE", col_root)
col_obs = ensure_coll("02_OBSTACLE", col_root)
col_decor = ensure_coll("03_DECOR", col_root)
col_boom = ensure_coll("04_BOOM", col_root)
col_cargo = ensure_coll("05_CARGO", col_root)
col_goal = ensure_coll("06_GoalSockets", col_root)
col_mark = ensure_coll("07_Markers", col_root)

root = bpy.data.objects.new("SnowPeakResort_Stage", None)
root.empty_display_type = "PLAIN_AXES"
root.empty_display_size = 8.0
root.location = U(*ROOT_U)
col_mark.objects.link(root)
bpy.context.view_layer.update()


def link_obj(obj, coll):
    coll.objects.link(obj)


def parent_to_root(obj):
    obj.parent = root
    obj.matrix_parent_inverse = root.matrix_world.copy().inverted()


def mat(name, color, rough=0.72, spec=0.18, metallic=0.0, emit=0.0, alpha=1.0):
    m = bpy.data.materials.get(name)
    if m is None:
        m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    bsdf.location = (0, 0)
    out.location = (280, 0)
    bsdf.inputs["Base Color"].default_value = (*color, 1.0)
    bsdf.inputs["Roughness"].default_value = rough
    if "Specular" in bsdf.inputs:
        bsdf.inputs["Specular"].default_value = spec
    elif "Specular IOR Level" in bsdf.inputs:
        bsdf.inputs["Specular IOR Level"].default_value = spec
    bsdf.inputs["Metallic"].default_value = metallic
    if emit > 0.0 and "Emission Strength" in bsdf.inputs:
        bsdf.inputs["Emission Color"].default_value = (*color, 1.0)
        bsdf.inputs["Emission Strength"].default_value = emit
    if alpha < 1.0:
        bsdf.inputs["Alpha"].default_value = alpha
        m.blend_method = "BLEND"
        if hasattr(m, "shadow_method"):
            m.shadow_method = "NONE"
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])
    m.diffuse_color = (*color, alpha)
    return m


M = {
    "snow": mat("SPR_Snow", (0.93, 0.95, 0.98), 0.78, 0.22),
    "ice": mat("SPR_Ice", (0.55, 0.80, 0.94), 0.18, 0.55),
    "navy": mat("SPR_Navy", (0.10, 0.16, 0.30), 0.62),
    "navy2": mat("SPR_NavyLight", (0.18, 0.28, 0.46), 0.58),
    "wood": mat("SPR_Wood", (0.42, 0.28, 0.16), 0.8),
    "bark": mat("SPR_Bark", (0.22, 0.15, 0.10), 0.86),
    "pine": mat("SPR_Pine", (0.10, 0.26, 0.16), 0.84),
    "pinesnow": mat("SPR_PineSnow", (0.82, 0.88, 0.90), 0.8),
    "rock": mat("SPR_Rock", (0.34, 0.36, 0.40), 0.9),
    "rockd": mat("SPR_RockDark", (0.22, 0.24, 0.28), 0.88),
    "asphalt": mat("SPR_Asphalt", (0.20, 0.22, 0.26), 0.92),
    "metal": mat("SPR_Metal", (0.45, 0.48, 0.52), 0.38, 0.5, 0.55),
    "orange": mat("SPR_Orange", (0.92, 0.42, 0.10), 0.55),
    "red": mat("SPR_Red", (0.82, 0.10, 0.10), 0.5),
    "warm": mat("SPR_WarmLight", (1.0, 0.72, 0.32), 0.35, emit=6.0),
    "guide": mat("SPR_GuideLight", (0.25, 0.85, 1.0), 0.25, emit=8.0),
    "warn": mat("SPR_WarnLight", (1.0, 0.12, 0.06), 0.25, emit=10.0),
    "cyel": mat("SPR_CargoYellow", (1.0, 0.84, 0.08), 0.45),
    "ccyan": mat("SPR_CargoCyan", (0.08, 0.82, 0.95), 0.45),
    "cmag": mat("SPR_CargoMagenta", (0.95, 0.18, 0.42), 0.45),
    "corange": mat("SPR_CargoOrange", (1.0, 0.48, 0.05), 0.45),
    "cgreen": mat("SPR_CargoGreen", (0.25, 0.85, 0.32), 0.45),
    "glass": mat("SPR_Glass", (0.55, 0.72, 0.85), 0.12, 0.8, 0.0, 0.0, 0.35),
    "fog": mat("SPR_Fog", (0.85, 0.90, 0.95), 1.0, 0.0, 0.0, 0.0, 0.18),
    "roof": mat("SPR_RoofNavy", (0.08, 0.14, 0.28), 0.7),
    "flagb": mat("SPR_FlagBlue", (0.12, 0.38, 0.78), 0.6),
    "flagk": mat("SPR_FlagBlack", (0.08, 0.08, 0.10), 0.6),
    "flagg": mat("SPR_FlagGreen", (0.12, 0.55, 0.22), 0.6),
}


def apply_mats(obj, mats):
    obj.data.materials.clear()
    if not isinstance(mats, (list, tuple)):
        mats = [mats]
    for m in mats:
        obj.data.materials.append(m)


def new_mesh(name, verts, faces, coll, mat=None, props=None, loc=(0, 0, 0), rot=(0, 0, 0), scale=(1, 1, 1)):
    me = bpy.data.meshes.new(name + "_Mesh")
    me.from_pydata(verts, [], faces)
    me.update()
    for p in me.polygons:
        p.use_smooth = False
    obj = bpy.data.objects.new(name, me)
    obj.location = loc
    obj.rotation_euler = rot
    obj.scale = scale
    if mat is not None:
        apply_mats(obj, mat)
    if props:
        for k, v in props.items():
            obj[k] = v
    link_obj(obj, coll)
    return obj


def box_vf(sx, sy, sz, z0=0.0):
    hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
    zc = z0 + hz
    v = [
        (-hx, -hy, zc - hz), (hx, -hy, zc - hz), (hx, hy, zc - hz), (-hx, hy, zc - hz),
        (-hx, -hy, zc + hz), (hx, -hy, zc + hz), (hx, hy, zc + hz), (-hx, hy, zc + hz),
    ]
    f = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    return v, f


def cyl_vf(r, h, segs=8, z0=0.0):
    v = []
    for ring in (z0, z0 + h):
        for i in range(segs):
            a = 2 * math.pi * i / segs
            v.append((math.cos(a) * r, math.sin(a) * r, ring))
    f = []
    for i in range(segs):
        j = (i + 1) % segs
        f.append((i, j, j + segs, i + segs))
    f.append(tuple(range(segs - 1, -1, -1)))
    f.append(tuple(range(segs, 2 * segs)))
    return v, f


def cone_vf(r, h, segs=8, z0=0.0):
    v = [(math.cos(2 * math.pi * i / segs) * r, math.sin(2 * math.pi * i / segs) * r, z0) for i in range(segs)]
    v.append((0.0, 0.0, z0 + h))
    apex = segs
    f = [tuple(range(segs - 1, -1, -1))]
    for i in range(segs):
        f.append((i, (i + 1) % segs, apex))
    return v, f


def wedge_vf(sx, sy, sz):
    hx, hy = sx * 0.5, sy * 0.5
    v = [
        (-hx, -hy, 0), (hx, -hy, 0), (hx, hy, 0), (-hx, hy, 0),
        (-hx, -hy, 0.15), (hx, -hy, sz), (hx, hy, sz), (-hx, hy, 0.15),
    ]
    f = [(0, 1, 2, 3), (4, 7, 6, 5), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)]
    return v, f


def oct_pad_vf(r, h):
    v = []
    for z in (0.0, h):
        for i in range(8):
            a = 2 * math.pi * i / 8 + math.pi / 8
            v.append((math.cos(a) * r, math.sin(a) * r, z))
    f = []
    for i in range(8):
        j = (i + 1) % 8
        f.append((i, j, j + 8, i + 8))
    f.append(tuple(range(7, -1, -1)))
    f.append(tuple(range(8, 16)))
    return v, f


P_SAFE = {"unity_collider": "MeshCollider non-convex", "unity_tag": "safe", "unity_static": 1}
P_OBS = {"unity_collider": "MeshCollider non-convex", "unity_tag": "", "unity_static": 1}
P_DEC = {"unity_collider": "none", "unity_static": 1}
P_BOOM = {"unity_collider": "BoxCollider", "unity_static": 1}
P_CARGO = {"unity_collider": "BoxCollider", "unity_static": 0}


def add_box(name, sx, sy, sz, loc, coll, mat, props, z_from_bottom=True, rot=(0, 0, 0)):
    if z_from_bottom:
        loc = (loc[0], loc[1], loc[2])
        v, f = box_vf(sx, sy, sz, 0.0)
    else:
        v, f = box_vf(sx, sy, sz, -sz * 0.5)
    return new_mesh(name, v, f, coll, mat, props, loc, rot)


def add_cyl(name, r, h, loc, coll, mat, props, segs=8):
    v, f = cyl_vf(r, h, segs)
    return new_mesh(name, v, f, coll, mat, props, loc)


def add_cone(name, r, h, loc, coll, mat, props, segs=8):
    v, f = cone_vf(r, h, segs)
    return new_mesh(name, v, f, coll, mat, props, loc)


def empty(name, loc, coll, size=1.5, dtype="PLAIN_AXES"):
    e = bpy.data.objects.new(name, None)
    e.empty_display_type = dtype
    e.empty_display_size = size
    e.location = loc
    link_obj(e, coll)
    return e


# ---------------------------------------------------------------------------
# Terrain playfield
# ---------------------------------------------------------------------------
def make_grid(name, x0, x1, y0, y1, step, hfn, coll, mat, props):
    nx = int(round((x1 - x0) / step)) + 1
    ny = int(round((y1 - y0) / step)) + 1
    verts = []
    for j in range(ny):
        y = y0 + j * (y1 - y0) / (ny - 1)
        for i in range(nx):
            x = x0 + i * (x1 - x0) / (nx - 1)
            verts.append((x, y, hfn(x, y)))
    faces = []
    for j in range(ny - 1):
        for i in range(nx - 1):
            a = j * nx + i
            faces.append((a, a + 1, a + 1 + nx, a + nx))
    obj = new_mesh(name, verts, faces, coll, mat, props, (0, 0, 0))
    return obj


make_grid("SAFE_Snow_Playfield", 637.0, 792.0, 23.0, 154.0, 3.0, playfield_h, col_safe, M["snow"], P_SAFE)
make_grid("SAFE_Snow_NorthApron", 630.0, 800.0, 154.0, 168.0, 5.0, extended_h, col_safe, M["snow"], P_SAFE)
make_grid("SAFE_Snow_WestApron", 610.0, 637.0, 20.0, 168.0, 6.0, extended_h, col_safe, M["snow"], P_SAFE)
make_grid("SAFE_Snow_EastApron", 792.0, 820.0, 20.0, 168.0, 6.0, extended_h, col_safe, M["snow"], P_SAFE)
make_grid("SAFE_Snow_SouthApron", 610.0, 820.0, 8.0, 23.0, 6.0, extended_h, col_safe, M["snow"], P_SAFE)
make_grid("SAFE_Summit_Ridge", 680.0, 800.0, 168.0, 230.0, 6.0, extended_h, col_safe, M["snow"], P_SAFE)


def mountain(name, loc, sx, sy, sz, mat=None):
    v, f = cone_vf(max(sx, sy) * 0.5, sz, 7)
    for i in range(len(v)):
        x, y, z = v[i]
        v[i] = (x * (sx / max(sx, sy)), y * (sy / max(sx, sy)), z)
    return new_mesh(name, v, f, col_decor, mat or M["snow"], P_DEC, loc)


mountain("DECOR_Mountain_NW", (560.0, 210.0, 18.0), 90, 80, 110)
mountain("DECOR_Mountain_N", (740.0, 255.0, 40.0), 70, 60, 130)
mountain("DECOR_Mountain_NE", (880.0, 235.0, 22.0), 80, 70, 120)
mountain("DECOR_Mountain_E", (900.0, 140.0, 16.0), 55, 70, 70)
mountain("DECOR_Mountain_W", (540.0, 90.0, 14.0), 60, 80, 55)
mountain("DECOR_Mountain_SW", (560.0, -10.0, 10.0), 70, 50, 45)

for i, loc in enumerate([
    (700.0, 210.0, 78.0), (760.0, 200.0, 82.0), (720.0, 188.0, 74.0),
    (780.0, 215.0, 88.0), (690.0, 225.0, 80.0),
]):
    v, f = cone_vf(14.0, 6.0, 6)
    new_mesh(f"DECOR_Fog_{i:02d}", v, f, col_decor, M["fog"], P_DEC, loc)

# ---------------------------------------------------------------------------
# Buildings helpers
# ---------------------------------------------------------------------------
def building(name, loc_xyh, sx, sy, sz, wall, roof_h=1.4, roof_over=0.6):
    x, y, z = loc_xyh
    body = add_box(f"SAFE_{name}_Body", sx, sy, sz, (x, y, z), col_safe, wall, P_SAFE)
    roof = add_box(f"SAFE_{name}_Roof", sx + roof_over, sy + roof_over, roof_h, (x, y, z + sz), col_safe, M["snow"], P_SAFE)
    return body, roof, z + sz + roof_h


def windows(name, loc, sx, sy, floors, wall_h, start_z):
    x, y, z0 = loc[0], loc[1], start_z
    verts, faces = [], []
    ww, wh, d = 1.1, 1.3, 0.08
    nx = max(2, int(sx / 3.2))
    ny = max(2, int(sy / 3.2))
    idx = 0

    def add_quad(pts):
        nonlocal idx
        base = len(verts)
        verts.extend(pts)
        faces.append((base, base + 1, base + 2, base + 3))

    for fl in range(floors):
        cz = z0 + 1.4 + fl * (wall_h / floors)
        for i in range(nx):
            px = -sx * 0.5 + 1.6 + i * ((sx - 3.2) / max(1, nx - 1))
            add_quad([(px - ww * 0.5, -sy * 0.5 - d, cz), (px + ww * 0.5, -sy * 0.5 - d, cz),
                      (px + ww * 0.5, -sy * 0.5 - d, cz + wh), (px - ww * 0.5, -sy * 0.5 - d, cz + wh)])
            add_quad([(px + ww * 0.5, sy * 0.5 + d, cz), (px - ww * 0.5, sy * 0.5 + d, cz),
                      (px - ww * 0.5, sy * 0.5 + d, cz + wh), (px + ww * 0.5, sy * 0.5 + d, cz + wh)])
        for i in range(ny):
            py = -sy * 0.5 + 1.6 + i * ((sy - 3.2) / max(1, ny - 1))
            add_quad([(-sx * 0.5 - d, py + ww * 0.5, cz), (-sx * 0.5 - d, py - ww * 0.5, cz),
                      (-sx * 0.5 - d, py - ww * 0.5, cz + wh), (-sx * 0.5 - d, py + ww * 0.5, cz + wh)])
            add_quad([(sx * 0.5 + d, py - ww * 0.5, cz), (sx * 0.5 + d, py + ww * 0.5, cz),
                      (sx * 0.5 + d, py + ww * 0.5, cz + wh), (sx * 0.5 + d, py - ww * 0.5, cz + wh)])
    if verts:
        new_mesh(f"DECOR_{name}_Windows", verts, faces, col_decor, M["warm"], P_DEC, (x, y, 0.0))


def lamp(name, loc, mat=None):
    add_cyl(name, 0.18, 0.55, loc, col_decor, mat or M["guide"], P_DEC, 6)


def signpost(name, loc, color_mat):
    add_cyl(f"BOOM_{name}_Pole", 0.08, 2.4, loc, col_boom, M["metal"], P_BOOM, 6)
    add_box(f"BOOM_{name}_Board", 1.6, 0.12, 0.9, (loc[0], loc[1], loc[2] + 2.1), col_boom, color_mat, P_BOOM)


# ---------------------------------------------------------------------------
# 1. Resort plaza
# ---------------------------------------------------------------------------
sx, sy = SPAWN_U[0], SPAWN_U[2]
pad_v, pad_f = oct_pad_vf(6.5, 0.25)
new_mesh("SAFE_Pad_Start", pad_v, pad_f, col_safe, M["asphalt"], P_SAFE, (sx, sy, GROUND_SPAWN - 0.20))

hotel_pos = (678.0, 52.0, GROUND_SPAWN)
building("Hotel", hotel_pos, 28.0, 16.0, 14.0, M["navy"], 1.6, 1.0)
windows("Hotel", hotel_pos, 28.0, 16.0, 3, 14.0, GROUND_SPAWN)
add_box("SAFE_Hotel_EntranceDeck", 10.0, 8.0, 0.2, (678.0, 41.5, GROUND_SPAWN), col_safe, M["asphalt"], P_SAFE)
add_box("SAFE_Hotel_RoofPad", 12.0, 10.0, 0.2, (678.0, 52.0, GROUND_SPAWN + 15.6), col_safe, M["asphalt"], P_SAFE)
lamp("DECOR_Hotel_RoofLight_00", (673.0, 48.0, GROUND_SPAWN + 15.85))
lamp("DECOR_Hotel_RoofLight_01", (683.0, 48.0, GROUND_SPAWN + 15.85))
lamp("DECOR_Hotel_RoofLight_02", (673.0, 56.0, GROUND_SPAWN + 15.85))
lamp("DECOR_Hotel_RoofLight_03", (683.0, 56.0, GROUND_SPAWN + 15.85))
signpost("HotelSign", (668.0, 36.0, GROUND_SPAWN), M["orange"])

rest_pos = (655.0, 58.0, GROUND_SPAWN)
building("Restaurant", rest_pos, 12.0, 10.0, 5.0, M["navy2"], 1.2, 0.5)
windows("Restaurant", rest_pos, 12.0, 10.0, 1, 5.0, GROUND_SPAWN)
add_box("SAFE_Restaurant_Deck", 8.0, 8.0, 0.18, (655.0, 50.5, GROUND_SPAWN), col_safe, M["asphalt"], P_SAFE)

rent_pos = (648.0, 36.0, GROUND_SPAWN)
building("RentalShop", rent_pos, 8.0, 8.0, 4.2, M["navy2"], 1.1, 0.4)
windows("RentalShop", rent_pos, 8.0, 8.0, 1, 4.2, GROUND_SPAWN)

dep_pos = (700.0, 38.0, GROUND_SPAWN)
building("Depot", dep_pos, 16.0, 10.0, 6.0, M["navy"], 1.2, 0.4)
add_box("SAFE_Depot_Yard", 18.0, 14.0, 0.16, (700.0, 28.0, GROUND_SPAWN), col_safe, M["asphalt"], P_SAFE)
signpost("DepotSign", (700.0, 22.5, GROUND_SPAWN), M["orange"])

add_box("SAFE_Parking", 30.0, 18.0, 0.14, (648.0, 68.0, GROUND_SPAWN), col_safe, M["asphalt"], P_SAFE)
for i in range(5):
    add_box(f"DECOR_ParkingLine_{i:02d}", 0.12, 5.5, 0.02, (638.0 + i * 5.0, 68.0, GROUND_SPAWN + 0.15), col_decor, M["snow"], P_DEC)

add_box("SAFE_Plaza_Open", 22.0, 16.0, 0.12, (662.0, 52.0, GROUND_SPAWN), col_safe, M["snow"], P_SAFE)

# snowman
sm = (640.0, 32.0, GROUND_SPAWN)
add_cyl("BOOM_Snowman_Base", 0.7, 0.9, sm, col_boom, M["snow"], P_BOOM, 8)
add_cyl("BOOM_Snowman_Head", 0.45, 0.7, (sm[0], sm[1], sm[2] + 0.9), col_boom, M["snow"], P_BOOM, 8)

# ---------------------------------------------------------------------------
# 2. Forest cottages + winding road
# ---------------------------------------------------------------------------
cottage_sites = [
    (646.0, 82.0), (658.0, 94.0), (644.0, 108.0), (662.0, 118.0),
    (650.0, 132.0), (672.0, 86.0), (678.0, 104.0), (670.0, 128.0),
]
cottage_roofs = []
for i, (cx, cy) in enumerate(cottage_sites):
    cz = playfield_h(cx, cy)
    building(f"Cottage_{i:02d}", (cx, cy, cz), 6.4, 5.4, 4.0, M["wood"], 1.3, 0.5)
    windows(f"Cottage_{i:02d}", (cx, cy, cz), 6.4, 5.4, 1, 4.0, cz)
    add_box(f"SAFE_CottageDeck_{i:02d}", 5.5, 5.5, 0.16, (cx, cy + 7.6, cz), col_safe, M["wood"], P_SAFE)
    cottage_roofs.append((cx, cy, cz + 5.3))
    lamp(f"DECOR_CottageLamp_{i:02d}", (cx + 3.4, cy + 3.6, cz + 0.05), M["warm"])

road_pts = [
    (662.0, 70.0), (656.0, 80.0), (652.0, 92.0), (654.0, 104.0),
    (660.0, 114.0), (666.0, 124.0), (672.0, 134.0), (680.0, 142.0),
]
for i in range(len(road_pts) - 1):
    x0, y0 = road_pts[i]
    x1, y1 = road_pts[i + 1]
    mx, my = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    dz = math.atan2(y1 - y0, x1 - x0)
    length = math.hypot(x1 - x0, y1 - y0) + 1.2
    z = playfield_h(mx, my) + 0.04
    add_box(f"SAFE_SnowRoad_{i:02d}", length, 6.5, 0.18, (mx, my, z), col_safe, M["snow"], P_SAFE, True, (0, 0, dz))


def pine_mesh():
    verts, faces = [], []

    def append(vf, zoff=0.0, scale=1.0):
        base = len(verts)
        vv, ff = vf
        for x, y, z in vv:
            verts.append((x * scale, y * scale, z * scale + zoff))
        for face in ff:
            faces.append(tuple(i + base for i in face))

    tv, tf = cyl_vf(0.28, 1.6, 6)
    append((tv, tf), 0.0, 1.0)
    for k, (rr, hh, zo) in enumerate([(2.1, 3.4, 1.4), (1.55, 2.8, 3.2), (1.0, 2.2, 4.8)]):
        cv, cf = cone_vf(rr, hh, 7)
        append((cv, cf), zo, 1.0)
    return verts, faces


pv, pf = pine_mesh()
pine_data = bpy.data.meshes.new("SPR_PineShared")
pine_data.from_pydata(pv, [], pf)
pine_data.update()
pine_data.materials.append(M["bark"])
pine_data.materials.append(M["pine"])
pine_data.materials.append(M["pinesnow"])
for p in pine_data.polygons:
    p.use_smooth = False
    if p.center.z < 1.5:
        p.material_index = 0
    elif p.center.z > 6.2:
        p.material_index = 2
    else:
        p.material_index = 1

tree_obs = []
tree_dec = []
for i in range(48):
    tx = 642.0 + (i % 8) * 5.8 + random.uniform(-1.2, 1.2)
    ty = 78.0 + (i // 8) * 9.5 + random.uniform(-1.4, 1.4)
    if any(math.hypot(tx - cx, ty - cy) < 7.5 or math.hypot(tx - cx, ty - (cy + 7.6)) < 6.5 for cx, cy in cottage_sites):
        continue
    on_road = False
    for (x0, y0), (x1, y1) in zip(road_pts, road_pts[1:]):
        # distance to segment
        vx, vy = x1 - x0, y1 - y0
        l2 = vx * vx + vy * vy or 1.0
        t = clamp(((tx - x0) * vx + (ty - y0) * vy) / l2, 0.0, 1.0)
        if math.hypot(tx - (x0 + t * vx), ty - (y0 + t * vy)) < 5.5:
            on_road = True
            break
    if on_road:
        continue
    if not (CARGO_X[0] + 3 < tx < 710 and 74 < ty < 150):
        continue
    tree_obs.append((tx, ty, playfield_h(tx, ty), random.uniform(0.85, 1.25)))

for i, (tx, ty, tz, tscale) in enumerate(tree_obs):
    obj = bpy.data.objects.new(f"OBSTACLE_Pine_{i:02d}", pine_data)
    obj.location = (tx, ty, tz)
    obj.scale = (tscale, tscale, tscale)
    obj.rotation_euler.z = random.uniform(0, 6.28)
    for k, v in P_OBS.items():
        obj[k] = v
    link_obj(obj, col_obs)

for i in range(36):
    tx = 620.0 + random.uniform(0, 40)
    ty = 70.0 + random.uniform(0, 90)
    if CARGO_X[0] <= tx <= CARGO_X[1] and CARGO_Z[0] <= ty <= CARGO_Z[1]:
        continue
    obj = bpy.data.objects.new(f"DECOR_PineFar_{i:02d}", pine_data)
    obj.location = (tx, ty, extended_h(tx, ty))
    s = random.uniform(0.7, 1.4)
    obj.scale = (s, s, s)
    for k, v in P_DEC.items():
        obj[k] = v
    link_obj(obj, col_decor)

for i in range(18):
    bx = 645.0 + random.uniform(0, 30)
    by = 80.0 + random.uniform(0, 50)
    if any(math.hypot(bx - cx, by - cy) < 6 for cx, cy in cottage_sites):
        continue
    add_cone(f"DECOR_Shrub_{i:02d}", 0.7, 0.9, (bx, by, playfield_h(bx, by)), col_decor, M["pine"], P_DEC, 6)

# ---------------------------------------------------------------------------
# 3. Ski resort
# ---------------------------------------------------------------------------
def slope_strip(name, x, y0, y1, w, z_extra=0.05):
    steps = 8
    for i in range(steps):
        t0 = i / steps
        t1 = (i + 1) / steps
        y = lerp(y0, y1, (t0 + t1) * 0.5)
        length = abs(y1 - y0) / steps + 0.4
        z = playfield_h(x, y) + z_extra
        add_box(name + f"_{i:02d}", w, length, 0.16, (x, y, z), col_safe, M["snow"], P_SAFE)


slope_strip("SAFE_Slope_Beginner", 718.0, 55.0, 100.0, 22.0)
slope_strip("SAFE_Slope_Intermediate", 742.0, 70.0, 130.0, 18.0)
slope_strip("SAFE_Slope_Advanced", 762.0, 95.0, 154.0, 16.0)

# lift pylons (gates between pairs)
pylon_pairs = []
for i in range(6):
    t = i / 5.0
    x = lerp(708.0, 755.0, t)
    y = lerp(58.0, 150.0, t)
    z = playfield_h(x, y)
    gap = 7.5
    pylon_pairs.append((x, y, z, gap))
    add_cyl(f"OBSTACLE_LiftPylon_L_{i:02d}", 0.45, 9.5, (x - gap * 0.5, y, z), col_obs, M["metal"], P_OBS, 8)
    add_cyl(f"OBSTACLE_LiftPylon_R_{i:02d}", 0.45, 9.5, (x + gap * 0.5, y, z), col_obs, M["metal"], P_OBS, 8)
    add_box(f"DECOR_LiftBeam_{i:02d}", gap + 0.4, 0.25, 0.25, (x, y, z + 9.3), col_decor, M["metal"], P_DEC)

# cables
for i in range(len(pylon_pairs) - 1):
    x0, y0, z0, g0 = pylon_pairs[i]
    x1, y1, z1, g1 = pylon_pairs[i + 1]
    mx, my = (x0 + x1) * 0.5, (y0 + y1) * 0.5
    length = math.hypot(x1 - x0, y1 - y0)
    ang = math.atan2(y1 - y0, x1 - x0)
    dz = math.atan2((z1 + 9.3) - (z0 + 9.3), length)
    add_cyl(f"DECOR_LiftCable_{i:02d}", 0.06, length, (mx, my, (z0 + z1) * 0.5 + 9.3), col_decor, M["metal"], P_DEC, 5)
    # leave as visual approx

st_lo = (708.0, 56.0, playfield_h(708.0, 56.0))
st_hi = (756.0, 150.0, playfield_h(756.0, 150.0))
building("GondolaLower", st_lo, 10.0, 8.0, 6.0, M["navy2"], 1.1, 0.4)
building("GondolaUpper", st_hi, 10.0, 8.0, 6.0, M["navy2"], 1.1, 0.4)
windows("GondolaLower", st_lo, 10.0, 8.0, 1, 6.0, st_lo[2])
windows("GondolaUpper", st_hi, 10.0, 8.0, 1, 6.0, st_hi[2])
add_box("SAFE_GondolaLower_Deck", 12.0, 10.0, 0.2, (708.0, 48.5, st_lo[2]), col_safe, M["asphalt"], P_SAFE)
add_box("SAFE_GondolaUpper_Deck", 12.0, 10.0, 0.2, (756.0, 142.0, st_hi[2]), col_safe, M["asphalt"], P_SAFE)

# jump
jx, jy = 728.0, 88.0
jz = playfield_h(jx, jy)
wv, wf = wedge_vf(8.0, 6.0, 3.2)
new_mesh("SAFE_SkiJump", wv, wf, col_safe, M["snow"], P_SAFE, (jx, jy, jz), (0, 0, math.radians(90)))

# snowcat decorative (not cargo)
add_box("DECOR_SnowcatParked", 3.6, 2.2, 1.6, (734.0, 64.0, playfield_h(734.0, 64.0)), col_decor, M["orange"], P_DEC)

# ski gates (flags) as fly-through
flag_rows = [
    (710.0, 70.0, M["flagg"]),
    (712.0, 82.0, M["flagg"]),
    (748.0, 98.0, M["flagb"]),
    (752.0, 114.0, M["flagb"]),
    (770.0, 122.0, M["flagk"]),
    (772.0, 140.0, M["flagk"]),
]
for i, (fx, fy, fm) in enumerate(flag_rows):
    fz = playfield_h(fx, fy)
    gap = 8.0
    add_cyl(f"OBSTACLE_FlagPole_L_{i:02d}", 0.1, 3.2, (fx - gap * 0.5, fy, fz), col_obs, M["metal"], P_OBS, 6)
    add_cyl(f"OBSTACLE_FlagPole_R_{i:02d}", 0.1, 3.2, (fx + gap * 0.5, fy, fz), col_obs, M["metal"], P_OBS, 6)
    add_box(f"DECOR_FlagBanner_{i:02d}", gap - 0.4, 0.08, 0.7, (fx, fy, fz + 2.6), col_decor, fm, P_DEC)

# ---------------------------------------------------------------------------
# 4. Summit / observatory (north of cargo box, can exceed Y=60)
# ---------------------------------------------------------------------------
sum_h = extended_h(740.0, 198.0)
obs_pos = (740.0, 198.0, sum_h)
building("Observatory", obs_pos, 10.0, 10.0, 5.5, M["navy"], 1.2, 0.5)
windows("Observatory", obs_pos, 10.0, 10.0, 1, 5.5, sum_h)
add_cyl("DECOR_ObservatoryDome", 3.2, 2.4, (740.0, 198.0, sum_h + 6.7), col_decor, M["metal"], P_DEC, 10)
add_box("SAFE_Observatory_Deck", 10.0, 8.0, 0.2, (740.0, 188.0, extended_h(740.0, 188.0)), col_safe, M["asphalt"], P_SAFE)

twx, twy = 758.0, 208.0
twz = extended_h(twx, twy)
add_box("OBSTACLE_CommTower_Base", 4.0, 4.0, 2.0, (twx, twy, twz), col_obs, M["metal"], P_OBS)
add_cyl("OBSTACLE_CommTower", 0.55, 28.0, (twx, twy, twz + 2.0), col_obs, M["metal"], P_OBS, 6)
add_box("DECOR_CommDish", 3.4, 0.25, 3.4, (twx + 1.6, twy, twz + 22.0), col_decor, M["metal"], P_DEC, True, (0, math.radians(25), 0))

hel_x, hel_y = 722.0, 188.0
hel_z = extended_h(hel_x, hel_y)
hv, hf = oct_pad_vf(8.0, 0.28)
new_mesh("SAFE_Heliport", hv, hf, col_safe, M["asphalt"], P_SAFE, (hel_x, hel_y, hel_z))
add_box("DECOR_HeliMark_H", 3.2, 0.5, 0.04, (hel_x, hel_y, hel_z + 0.3), col_decor, M["orange"], P_DEC)
for i in range(4):
    a = i * math.pi * 0.5 + math.pi / 4
    lamp(f"DECOR_HeliportLight_{i:02d}", (hel_x + math.cos(a) * 7.2, hel_y + math.sin(a) * 7.2, hel_z + 0.3), M["guide"])

srx, sry = 772.0, 192.0
srz = extended_h(srx, sry)
building("SummitRestaurant", (srx, sry, srz), 12.0, 8.0, 5.0, M["navy2"], 1.2, 0.5)
windows("SummitRestaurant", (srx, sry, srz), 12.0, 8.0, 1, 5.0, srz)
add_box("SAFE_SummitRestaurant_Deck", 10.0, 8.0, 0.2, (srx, sry - 7.0, srz), col_safe, M["asphalt"], P_SAFE)

# ridge pads
for i, (rx, ry) in enumerate([(700.0, 180.0), (715.0, 210.0), (748.0, 220.0), (780.0, 205.0)]):
    rz = extended_h(rx, ry)
    add_box(f"SAFE_SummitPad_{i:02d}", 8.0, 8.0, 0.22, (rx, ry, rz), col_safe, M["snow"], P_SAFE)

# wind snow dust
for i in range(8):
    wx = 700.0 + i * 12.0
    wy = 185.0 + (i % 3) * 10.0
    wz = extended_h(wx, wy) + 4.0 + (i % 2) * 3.0
    add_cone(f"DECOR_SnowDust_{i:02d}", 3.5, 5.0, (wx, wy, wz), col_decor, M["fog"], P_DEC, 6)

# ---------------------------------------------------------------------------
# 5. Glacier / rescue
# ---------------------------------------------------------------------------
res_x, res_y = 778.0, 108.0
res_z = playfield_h(res_x, res_y)
building("RescueBase", (res_x, res_y, res_z), 12.0, 8.0, 4.5, M["orange"], 1.1, 0.4)
windows("RescueBase", (res_x, res_y, res_z), 12.0, 8.0, 1, 4.5, res_z)
add_box("SAFE_RescueBase_Deck", 14.0, 12.0, 0.2, (res_x, res_y - 8.5, res_z), col_safe, M["asphalt"], P_SAFE)
signpost("RescueSign", (res_x, res_y - 14.0, res_z), M["red"])
for i in range(4):
    lamp(f"DECOR_RescueWarn_{i:02d}", (res_x - 6 + i * 4.0, res_y - 13.5, res_z + 0.05), M["warn"])

iso_x, iso_y = 784.0, 138.0
iso_z = playfield_h(iso_x, iso_y)
building("IsolatedCabin", (iso_x, iso_y, iso_z), 6.0, 5.0, 3.8, M["wood"], 1.2, 0.4)
windows("IsolatedCabin", (iso_x, iso_y, iso_z), 6.0, 5.0, 1, 3.8, iso_z)
add_box("SAFE_IsolatedCabin_Deck", 6.0, 6.0, 0.16, (iso_x - 9.5, iso_y, iso_z), col_safe, M["wood"], P_SAFE)

# ice cave: SAFE floor + OBSTACLE walls, 7m wide corridor
cave_y = 128.0
cave_x0, cave_x1 = 752.0, 786.0
cave_z = playfield_h(770.0, cave_y) - 0.2
add_box("SAFE_IceCave_Floor", 34.0, 8.0, 0.35, ((cave_x0 + cave_x1) * 0.5, cave_y, cave_z), col_safe, M["ice"], P_SAFE)
add_box("OBSTACLE_IceCave_WallN", 34.0, 1.2, 5.5, ((cave_x0 + cave_x1) * 0.5, cave_y + 4.2, cave_z), col_obs, M["ice"], P_OBS)
add_box("OBSTACLE_IceCave_WallS", 34.0, 1.2, 5.5, ((cave_x0 + cave_x1) * 0.5, cave_y - 4.2, cave_z), col_obs, M["ice"], P_OBS)
add_box("SAFE_IceCave_Roof", 34.0, 8.0, 0.6, ((cave_x0 + cave_x1) * 0.5, cave_y, cave_z + 5.5), col_safe, M["ice"], P_SAFE)
# entrance gate ~7m
add_box("OBSTACLE_IceCave_EntryL", 1.2, 2.2, 5.5, (cave_x0, cave_y - 3.0, cave_z), col_obs, M["ice"], P_OBS)
add_box("OBSTACLE_IceCave_EntryR", 1.2, 2.2, 5.5, (cave_x0, cave_y + 3.0, cave_z), col_obs, M["ice"], P_OBS)
for i in range(3):
    add_box(f"SAFE_IceCave_InnerPad_{i:02d}", 6.0, 5.0, 0.12, (758.0 + i * 10.0, cave_y, cave_z + 0.35), col_safe, M["ice"], P_SAFE)
    lamp(f"DECOR_CaveGuide_{i:02d}", (758.0 + i * 10.0, cave_y - 3.4, cave_z + 4.4), M["guide"])

# crevasse ditch with SAFE floor (no hole in cargo range)
cr_x, cr_y = 768.0, 92.0
cr_z = playfield_h(cr_x, cr_y)
add_box("SAFE_Crevasse_Floor", 16.0, 5.0, 0.3, (cr_x, cr_y, cr_z - 6.5), col_safe, M["ice"], P_SAFE)
add_box("OBSTACLE_Crevasse_WallW", 1.4, 5.0, 6.5, (cr_x - 8.0, cr_y, cr_z - 6.5), col_obs, M["ice"], P_OBS)
add_box("OBSTACLE_Crevasse_WallE", 1.4, 5.0, 6.5, (cr_x + 8.0, cr_y, cr_z - 6.5), col_obs, M["ice"], P_OBS)
add_box("OBSTACLE_Crevasse_WallN", 16.0, 1.2, 6.5, (cr_x, cr_y + 2.8, cr_z - 6.5), col_obs, M["ice"], P_OBS)
add_box("OBSTACLE_Crevasse_WallS", 16.0, 1.2, 6.5, (cr_x, cr_y - 2.8, cr_z - 6.5), col_obs, M["ice"], P_OBS)
for i in range(4):
    lamp(f"DECOR_CrevasseWarn_{i:02d}", (cr_x - 6 + i * 4.0, cr_y + 3.4, cr_z + 0.1), M["warn"])

# ice pillars
for i, (px, py) in enumerate([(760.0, 100.0), (794.0, 122.0), (754.0, 142.0), (788.0, 150.0)]):
    pz = playfield_h(px, py)
    add_cyl(f"OBSTACLE_IcePillar_{i:02d}", 1.1, 6.5 + i * 0.4, (px, py, pz), col_obs, M["ice"], P_OBS, 7)

# rock walls / cliffs at east edge and ski sides
for i, (px, py, sx_, sy_, sz_) in enumerate([
    (788.0, 70.0, 8.0, 14.0, 9.0),
    (790.0, 88.0, 7.0, 12.0, 8.0),
    (686.0, 140.0, 6.0, 10.0, 7.0),
    (702.0, 148.0, 7.0, 8.0, 8.5),
    (640.0, 148.0, 8.0, 9.0, 7.0),
]):
    pz = playfield_h(px, py)
    add_box(f"OBSTACLE_RockWall_{i:02d}", sx_, sy_, sz_, (px, py, pz), col_obs, M["rock"], P_OBS)

# rock arch gate
ax, ay = 732.0, 118.0
az = playfield_h(ax, ay)
add_box("OBSTACLE_RockArch_L", 1.6, 2.2, 6.0, (ax - 4.5, ay, az), col_obs, M["rock"], P_OBS)
add_box("OBSTACLE_RockArch_R", 1.6, 2.2, 6.0, (ax + 4.5, ay, az), col_obs, M["rock"], P_OBS)
add_box("OBSTACLE_RockArch_Top", 10.5, 2.4, 1.6, (ax, ay, az + 6.0), col_obs, M["rock"], P_OBS)

# avalanche debris (boom / obstacle)
for i in range(6):
    dx = 770.0 + random.uniform(-8, 10)
    dy = 148.0 + random.uniform(-6, 6)
    dz = playfield_h(dx, dy)
    add_box(f"OBSTACLE_AvalancheRock_{i:02d}", random.uniform(1.6, 2.8), random.uniform(1.4, 2.4), random.uniform(1.2, 2.2),
            (dx, dy, dz), col_obs, M["rockd"], P_OBS)
for i in range(5):
    dx = 762.0 + i * 3.5
    dy = 146.0
    dz = playfield_h(dx, dy)
    add_box(f"BOOM_FallenLog_{i:02d}", 3.4, 0.45, 0.45, (dx, dy, dz), col_boom, M["bark"], P_BOOM, True, (0, 0, random.uniform(-0.4, 0.4)))

# fences / crates plaza
for i in range(6):
    add_box(f"BOOM_PlazaCrate_{i:02d}", 1.1, 1.1, 1.1, (688.0 + (i % 3) * 1.4, 22.8 + (i // 3) * 1.4, GROUND_SPAWN), col_boom, M["wood"], P_BOOM)
for i in range(8):
    add_box(f"BOOM_Fence_{i:02d}", 2.4, 0.12, 1.1, (636.0 + i * 2.5, 26.0, GROUND_SPAWN), col_boom, M["wood"], P_BOOM)

# ---------------------------------------------------------------------------
# Goal decks + sockets (126)
# ---------------------------------------------------------------------------
goals = []  # (x, y, z_surface, area)


def add_goal_site(x, y, z_surf, n, spread=3.2):
    # n sockets on a flat  around
    cols = int(math.ceil(math.sqrt(n)))
    rows = int(math.ceil(n / cols))
    placed = 0
    ox = - (cols - 1) * spread * 0.5
    oy = - (rows - 1) * spread * 0.5
    for r in range(rows):
        for c in range(cols):
            if placed >= n:
                return
            gx = x + ox + c * spread
            gy = y + oy + r * spread
            goals.append((gx, gy, z_surf))
            placed += 1


# Plaza 30
add_goal_site(678.0, 41.5, GROUND_SPAWN + 0.2, 4, 3.5)          # hotel entrance
add_goal_site(678.0, 52.0, GROUND_SPAWN + 15.8, 4, 3.6)         # hotel roof
add_goal_site(655.0, 50.5, GROUND_SPAWN + 0.18, 4, 3.4)         # restaurant
add_goal_site(648.0, 36.0, GROUND_SPAWN + 0.05, 3, 3.4)         # rental
add_goal_site(700.0, 28.0, GROUND_SPAWN + 0.16, 5, 3.6)         # depot yard
add_goal_site(648.0, 68.0, GROUND_SPAWN + 0.14, 4, 4.0)         # parking
add_goal_site(662.0, 52.0, GROUND_SPAWN + 0.12, 6, 3.8)         # plaza open

# Forest 26
for i, (cx, cy) in enumerate(cottage_sites):
    cz = playfield_h(cx, cy)
    add_goal_site(cx, cy + 7.6, cz + 0.16, 2, 3.3)
for i, (rx, ry) in enumerate([(644.0, 78.0), (644.0, 90.0), (644.0, 102.0), (650.0, 114.0), (656.0, 122.0)]):
    add_goal_site(rx, ry, playfield_h(rx, ry) + 0.18, 2, 3.4)

# Ski 28
add_goal_site(708.0, 48.5, st_lo[2] + 0.2, 4, 3.5)
add_goal_site(756.0, 142.0, st_hi[2] + 0.2, 4, 3.5)
for y in (62.0, 74.0, 86.0, 96.0):
    add_goal_site(718.0, y, playfield_h(718.0, y) + 0.16, 2, 4.0)
for y in (80.0, 100.0, 118.0):
    add_goal_site(742.0, y, playfield_h(742.0, y) + 0.16, 2, 3.8)
for y in (110.0, 130.0):
    add_goal_site(762.0, y, playfield_h(762.0, y) + 0.16, 2, 3.8)
add_goal_site(728.0, 82.0, playfield_h(728.0, 82.0) + 0.16, 2, 3.6)

# Summit 20
add_goal_site(hel_x, hel_y, hel_z + 0.28, 4, 3.8)
add_goal_site(740.0, 188.0, extended_h(740.0, 188.0) + 0.2, 4, 3.5)
add_goal_site(srx, sry - 7.0, srz + 0.2, 4, 3.5)
add_goal_site(twx, twy - 6.0, twz + 0.05, 2, 3.6)
for rx, ry in [(700.0, 180.0), (715.0, 210.0), (748.0, 220.0)]:
    add_goal_site(rx, ry, extended_h(rx, ry) + 0.22, 2, 3.5)

# Glacier 22
add_goal_site(res_x, res_y - 8.5, res_z + 0.2, 6, 3.6)
add_goal_site(iso_x - 9.5, iso_y, iso_z + 0.16, 3, 3.3)
for i in range(3):
    add_goal_site(758.0 + i * 10.0, cave_y, cave_z + 0.47, 2, 3.2)
add_goal_site(cave_x0 - 9.0, cave_y, playfield_h(cave_x0 - 9.0, cave_y) + 0.05, 3, 3.4)
add_goal_site(770.0, 116.0, playfield_h(770.0, 116.0) + 0.05, 4, 3.5)

# Fix count to exactly 126
if len(goals) > 126:
    goals = goals[:126]
while len(goals) < 126:
    gx = 662.0 + (len(goals) % 7) * 4.0
    gy = 46.0 + (len(goals) % 5) * 4.0
    goals.append((gx, gy, GROUND_SPAWN + 0.12))

for i, (gx, gy, gz) in enumerate(goals):
    add_box(f"SAFE_Deck_{i:03d}", 4.2, 4.2, 0.12, (gx, gy, gz), col_safe, M["snow"], P_SAFE)
    e = empty(f"GoalSocket_{i:03d}", (gx, gy, gz + 0.18), col_goal, 1.2)
    e["unity_note"] = "place Goal here; BoxCollider 4x0.12x4; 0.06 above deck"
    lamp(f"DECOR_GoalLight_{i:03d}", (gx + 2.4, gy + 2.4, gz + 0.12), M["guide"] if i % 5 else M["warm"])

# ---------------------------------------------------------------------------
# Cargo 42
# ---------------------------------------------------------------------------
def crate(name, loc, size, mat, tag):
    obj = add_box(name, size[0], size[1], size[2], loc, col_cargo, mat, dict(P_CARGO, unity_tag=tag))
    return obj


def cargo_tree(name, loc):
    obj = bpy.data.objects.new(name, pine_data)
    obj.location = loc
    obj.scale = (0.55, 0.55, 0.55)
    obj["unity_collider"] = "BoxCollider"
    obj["unity_tag"] = "Tree"
    obj["unity_static"] = 0
    link_obj(obj, col_cargo)
    return obj


def cargo_car(name, loc, sx, sy, sz, mat):
    return add_box(name, sx, sy, sz, loc, col_cargo, mat, dict(P_CARGO, unity_tag="Car"))


small_specs = []
# 5 food, 4 med, 4 suitcase, 5 fuel
for i in range(5):
    small_specs.append((f"CARGO_Smallthings_FoodCrate_{i:02d}", M["cyel"], (1.1, 0.9, 0.9)))
for i in range(4):
    small_specs.append((f"CARGO_Smallthings_MedKit_{i:02d}", M["cmag"], (0.9, 0.7, 0.55)))
for i in range(4):
    small_specs.append((f"CARGO_Smallthings_Suitcase_{i:02d}", M["ccyan"], (0.85, 0.45, 0.6)))
for i in range(5):
    small_specs.append((f"CARGO_Smallthings_FuelCan_{i:02d}", M["corange"], (0.55, 0.4, 0.75)))

small_pos = [
    (696.0, 26.0), (698.5, 26.0), (701.0, 26.0), (703.5, 26.0), (706.0, 26.0),
    (646.0, 86.0), (660.0, 98.0), (646.0, 112.0), (664.0, 122.0),
    (650.0, 34.0), (652.5, 34.0), (655.0, 34.0), (657.5, 34.0),
    (774.0, 100.0), (776.5, 100.0), (779.0, 100.0), (770.0, 112.0), (782.0, 112.0),
]
for spec, pos in zip(small_specs, small_pos):
    name, mat_, size = spec
    x, y = pos
    z = playfield_h(x, y) + 0.02
    crate(name, (x, y, z), size, mat_, "Smallthings")

big_specs = [
    ("CARGO_Bigthings_Generator_00", (3.2, 2.2, 2.0), M["metal"]),
    ("CARGO_Bigthings_Generator_01", (3.2, 2.2, 2.0), M["metal"]),
    ("CARGO_Bigthings_Generator_02", (3.2, 2.2, 2.0), M["metal"]),
    ("CARGO_Bigthings_Heater_00", (2.6, 2.0, 2.2), M["corange"]),
    ("CARGO_Bigthings_Heater_01", (2.6, 2.0, 2.2), M["corange"]),
    ("CARGO_Bigthings_Heater_02", (2.6, 2.0, 2.2), M["corange"]),
    ("CARGO_Bigthings_PlowPart_00", (3.4, 1.6, 1.4), M["navy2"]),
    ("CARGO_Bigthings_PlowPart_01", (3.4, 1.6, 1.4), M["navy2"]),
]
big_pos = [
    (720.0, 60.0), (726.0, 68.0), (738.0, 78.0), (744.0, 92.0),
    (750.0, 108.0), (712.0, 70.0), (734.0, 54.0), (698.0, 32.0),
]
for spec, pos in zip(big_specs, big_pos):
    name, size, mat_ = spec
    x, y = pos
    z = playfield_h(x, y) + 0.02
    crate(name, (x, y, z), size, mat_, "Bigthings")

tree_pos = [(668.0, 48.0), (672.0, 54.0), (640.0, 90.0), (654.0, 110.0), (666.0, 130.0), (688.0, 44.0)]
for i, (x, y) in enumerate(tree_pos):
    cargo_tree(f"CARGO_Tree_{i:02d}", (x, y, playfield_h(x, y)))

car_items = [
    ("CARGO_Car_Snowmobile_00", (642.0, 64.0), (2.4, 1.1, 1.0), M["ccyan"]),
    ("CARGO_Car_Snowmobile_01", (646.0, 64.0), (2.4, 1.1, 1.0), M["ccyan"]),
    ("CARGO_Car_RescueSled_00", (772.0, 104.0), (2.8, 1.3, 0.7), M["cmag"]),
    ("CARGO_Car_Snowcat_00", (730.0, 58.0), (4.2, 2.4, 2.0), M["corange"]),
]
for name, (x, y), size, mat_ in car_items:
    cargo_car(name, (x, y, playfield_h(x, y) + 0.02), size[0], size[1], size[2], mat_)

other = [
    ("CARGO_Smallthings_RescueCrate_00", (774.0, 96.0), (1.2, 1.0, 1.0), M["cgreen"]),
    ("CARGO_Smallthings_RescueCrate_01", (777.0, 96.0), (1.2, 1.0, 1.0), M["cgreen"]),
    ("CARGO_Smallthings_RescueCrate_02", (780.0, 96.0), (1.2, 1.0, 1.0), M["cgreen"]),
    ("CARGO_Smallthings_SkiBag_00", (710.0, 50.0), (1.6, 0.4, 0.4), M["flagb"]),
    ("CARGO_Smallthings_SkiBag_01", (712.0, 50.0), (1.6, 0.4, 0.4), M["flagb"]),
    ("CARGO_Smallthings_SkiBag_02", (714.0, 50.0), (1.6, 0.4, 0.4), M["flagb"]),
]
for name, (x, y), size, mat_ in other:
    crate(name, (x, y, playfield_h(x, y) + 0.02), size, mat_, "Smallthings")

# ---------------------------------------------------------------------------
# Markers
# ---------------------------------------------------------------------------
ps = empty("PlayerSpawn", U(*SPAWN_U), col_mark, 3.0, "ARROWS")
ps["unity_world"] = f"{SPAWN_U}"

rv = empty("RecoveryVolume", U(714.5, 8.0, 88.5), col_mark, 6.0, "CUBE")
rv["unity_collider"] = "BoxCollider trigger"
rv["unity_size"] = "(280, 8, 260)"
rv["unity_component"] = "resporn"

for name, loc in [
    ("WIND_ZONE_SummitRidge", (740.0, 200.0, sum_h + 8.0)),
    ("WIND_ZONE_Heliport", (hel_x, hel_y, hel_z + 6.0)),
    ("WIND_ZONE_AdvancedSlope", (762.0, 140.0, playfield_h(762.0, 140.0) + 8.0)),
    ("AVALANCHE_ZONE_EastBowl", (776.0, 148.0, playfield_h(776.0, 148.0) + 4.0)),
    ("AVALANCHE_ZONE_NorthFace", (720.0, 160.0, extended_h(720.0, 160.0) + 4.0)),
]:
    e = empty(name, loc, col_mark, 4.0, "SPHERE")
    e["unity_note"] = "gameplay volume marker"

# parent all export objects to root, keeping world positions
bpy.context.view_layer.update()
for col in (col_safe, col_obs, col_decor, col_boom, col_cargo, col_goal, col_mark):
    for obj in list(col.objects):
        if obj == root:
            continue
        if obj.parent is None:
            parent_to_root(obj)
bpy.context.view_layer.update()

# camera
cam_data = bpy.data.cameras.new("SPR_PreviewCam")
cam_data.lens = 35
cam = bpy.data.objects.new("SPR_PreviewCam", cam_data)
cam.location = (600.0, -20.0, 70.0)
cam.rotation_euler = (math.radians(62), 0, math.radians(28))
col_mark.objects.link(cam)
sc.camera = cam

sun = bpy.data.lights.new("SPR_Sun", "SUN")
sun.energy = 3.2
sun.color = (1.0, 0.96, 0.88)
sun.angle = 0.15
sun_ob = bpy.data.objects.new("SPR_Sun", sun)
sun_ob.rotation_euler = (math.radians(40), math.radians(12), math.radians(30))
col_mark.objects.link(sun_ob)

# store generator in blend
txt = bpy.data.texts.get("SnowPeakResort_Generate.py") or bpy.data.texts.new("SnowPeakResort_Generate.py")
_src_path = "/Users/eiryama7/Unity/DroneGit/SnowPeakResort_Generate.py"
try:
    with open(_src_path, "r", encoding="utf-8") as f:
        txt.clear()
        txt.write(f.read())
except Exception:
    pass

# stats
def count_prefix(pref):
    return sum(1 for o in sc.objects if o.name.startswith(pref))


n_goal = count_prefix("GoalSocket_")
n_cargo = count_prefix("CARGO_")
n_safe = count_prefix("SAFE_")
n_obs = count_prefix("OBSTACLE_")
n_dec = count_prefix("DECOR_")
n_boom = count_prefix("BOOM_")

# height check cargo range
max_h = 0.0
min_h = 999.0
samples = 0
x = CARGO_X[0]
while x <= CARGO_X[1]:
    y = CARGO_Z[0]
    while y <= CARGO_Z[1]:
        h = playfield_h(x, y)
        max_h = max(max_h, h)
        min_h = min(min_h, h)
        samples += 1
        y += 8.0
    x += 8.0

sw = ps.matrix_world.translation
spawn_ok = (abs(sw.x - SPAWN_U[0]) < 0.05 and abs(sw.y - SPAWN_U[2]) < 0.05 and abs(sw.z - SPAWN_U[1]) < 0.05)

result = {
    "scene": sc.name,
    "objects": len(sc.objects),
    "goals": n_goal,
    "cargo": n_cargo,
    "safe": n_safe,
    "obstacle": n_obs,
    "decor": n_dec,
    "boom": n_boom,
    "playfield_h_min": round(min_h, 3),
    "playfield_h_max": round(max_h, 3),
    "playfield_samples": samples,
    "player_spawn": list(ps.matrix_world.translation),
    "spawn_ok": spawn_ok,
    "root": list(root.location),
}
