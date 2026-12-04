"""Snow View's rides from the owner's photos (4 Dec 2026): blender -b --factory-startup -P make_rides.py -- <out folder>
kart.fbx, bumpcar.fbx, ring360.fbx, cabin.fbx + a preview PNG each. All sizes in metres, written in UNITY axes
(x right, y up, z forward); U() turns them into Blender's. Material names = RideModels.cs (Unity) gives them their look."""
import bpy, bmesh, sys, os, math
from mathutils import Vector
OUT = sys.argv[sys.argv.index("--") + 1]
os.makedirs(OUT, exist_ok=True)
COL = {"Body": (.85, .55, .03), "Red": (.75, .02, .02), "Yellow": (.95, .6, .02), "Cream": (.9, .85, .65), "Black": (.015, .015, .018),
       "Rubber": (.05, .05, .05), "Steel": (.55, .56, .58), "White": (.85, .85, .82), "Glass": (.25, .35, .38), "Grey": (.18, .18, .19),
       "Green": (.02, .35, .18), "Chrome": (.8, .8, .82), "Wood": (.35, .2, .1), "Lamp": (1, .9, .6)}


def U(p): return Vector((-p[0], -p[2], p[1]))


def start():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    for n, c in COL.items():
        m = bpy.data.materials.new(n); m.use_nodes = True
        b = m.node_tree.nodes["Principled BSDF"]
        b.inputs["Base Color"].default_value = (*c, 1); m.diffuse_color = (*c, 1)
        b.inputs["Roughness"].default_value = .25 if n in ("Body", "Red", "Yellow", "Cream", "Glass", "Chrome") else .6
        b.inputs["Metallic"].default_value = 1 if n in ("Steel", "Chrome") else 0


def obj(name, verts, faces, mat, smooth=True, bevel=0, solid=0, sub=0):
    me = bpy.data.meshes.new(name); me.from_pydata([U(v) for v in verts], [], faces)
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o)
    me.materials.append(bpy.data.materials[mat])
    if sub: m = o.modifiers.new("s", "SUBSURF"); m.levels = m.render_levels = sub
    if solid: m = o.modifiers.new("t", "SOLIDIFY"); m.thickness = solid; m.offset = 0
    if bevel: m = o.modifiers.new("b", "BEVEL"); m.width = bevel; m.segments = 2; m.limit_method = "ANGLE"
    for p in me.polygons: p.use_smooth = smooth
    return o


def box(c, s, mat, bevel=.012, taper=(1, 1), shift=(0, 0)):
    """taper / shift: the top face's size and offset (x, z)"""
    x, y, z = (v / 2 for v in s); v = []
    for sy in (-1, 1):
        tx, tz = taper if sy > 0 else (1, 1); ox, oz = shift if sy > 0 else (0, 0)
        for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1)): v.append((c[0] + sx * x * tx + ox, c[1] + sy * y, c[2] + sz * z * tz + oz))
    return obj("box", v, [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)], mat, True, bevel)


def tube(pts, r, mat, closed=False, seg=8):
    cu = bpy.data.curves.new("t", "CURVE"); cu.dimensions = "3D"; cu.bevel_depth = r; cu.bevel_resolution = seg // 4 - 1; cu.use_fill_caps = True
    sp = cu.splines.new("POLY"); sp.points.add(len(pts) - 1)
    for q, p in zip(sp.points, pts): q.co = (*U(p), 1)
    sp.use_cyclic_u = closed
    o = bpy.data.objects.new("tube", cu); bpy.context.scene.collection.objects.link(o); cu.materials.append(bpy.data.materials[mat])
    return o


def lathe(c, prof, mat, axis="y", seg=28):
    """prof: (radius, along the axis)"""
    v, f = [], []
    for r, h in prof:
        for k in range(seg):
            a = 2 * math.pi * k / seg; q = (r * math.cos(a), r * math.sin(a))
            v.append((c[0] + q[0], c[1] + h, c[2] + q[1]) if axis == "y" else (c[0] + h, c[1] + q[0], c[2] + q[1]) if axis == "x" else (c[0] + q[0], c[1] + q[1], c[2] + h))
    for i in range(len(prof) - 1):
        for k in range(seg): f.append((i * seg + k, i * seg + (k + 1) % seg, (i + 1) * seg + (k + 1) % seg, (i + 1) * seg + k))
    return obj("lathe", v, f, mat)


def sheet(rows, mat, solid=0, sub=1, closed=False):
    n = len(rows[0]); v = [p for r in rows for p in r]; f = []
    for i in range(len(rows) - 1):
        for k in range(n if closed else n - 1): f.append((i * n + k, i * n + (k + 1) % n, (i + 1) * n + (k + 1) % n, (i + 1) * n + k))
    return obj("sheet", v, f, mat, True, 0, solid, sub)


def text(s, at, size, mat, yaw=0, tilt=0, depth=.004, name=None):
    """faces +z (yaw turns it about y, tilt leans it back)"""
    cu = bpy.data.curves.new("x", "FONT"); cu.body = s; cu.size = size; cu.extrude = depth; cu.align_x = "CENTER"; cu.align_y = "CENTER"; cu.resolution_u = 2 if depth else 1
    o = bpy.data.objects.new(name or "text", cu); bpy.context.scene.collection.objects.link(o); cu.materials.append(bpy.data.materials[mat])
    o.location = U(at); o.rotation_mode = "XYZ"; o.rotation_euler = (math.radians(90 - tilt), 0, math.radians(-yaw))
    return o


def rounded(hx, hz, r, n=6):
    p = []
    for cx, cz, a0 in ((hx - r, hz - r, 0), (-hx + r, hz - r, 90), (-hx + r, -hz + r, 180), (hx - r, -hz + r, 270)):
        for k in range(n + 1): a = math.radians(a0 + 90 * k / n); p.append((cx + r * math.cos(a), cz + r * math.sin(a)))
    return p


def bucket(c, w, h, mat, d=.42):
    """a moulded racing seat: the sides curl forward; c = the seat pan's middle"""
    prof = [(d * .55, .05, .10), (d * .25, 0, .12), (-d * .2, .0, .14), (-d * .48, .07, .16), (-d * .62, h * .4, .14), (-d * .72, h * .75, .10), (-d * .78, h, .04)]
    rows = []
    for z, y, curl in prof:
        rows.append([(c[0] + w * t, c[1] + y + (curl if y < .06 else curl * .3) * abs(2 * t) ** 3, c[2] + z + (curl * abs(2 * t) ** 3 if y >= .06 else 0)) for t in (-.5, -.4, -.2, 0, .2, .4, .5)])
    return sheet(rows, mat, .018)


def finish(name, cam, at, keep=("Num", "Carriage")):
    dg = bpy.context.evaluated_depsgraph_get(); groups = {}
    for o in [o for o in bpy.context.scene.objects if o.type in ("MESH", "CURVE", "FONT")]:
        me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), depsgraph=dg); me.transform(o.matrix_world)
        n = o.name.split(".")[0] if o.name.startswith(keep) else name
        groups.setdefault(n, []).append((me, o))
    new = []
    for n, l in groups.items():
        for _, o in l: bpy.data.objects.remove(o)
        os_ = []
        for me, _ in l: q = bpy.data.objects.new("p", me); bpy.context.scene.collection.objects.link(q); os_.append(q)
        bpy.ops.object.select_all(action="DESELECT")
        for q in os_: q.select_set(True)
        bpy.context.view_layer.objects.active = os_[0]
        if len(os_) > 1: bpy.ops.object.join()
        o = bpy.context.view_layer.objects.active; o.name = n; o.data.name = n; new.append(o)
        bpy.ops.object.material_slot_remove_unused()
    print("RIDE", name, {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in new})
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=f"{OUT}/{name}.fbx", use_selection=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, mesh_smooth_type="FACE", bake_anim=False, object_types={"MESH"})
    for o in new:
        if o.name.startswith("Num") and o.name != "Num4": o.hide_render = True
    sc = bpy.context.scene
    w = bpy.data.worlds.new("W"); sc.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.6, .68, .75, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .7
    l = bpy.data.lights.new("S", "SUN"); l.energy = 3.2; lo = bpy.data.objects.new("S", l); sc.collection.objects.link(lo); lo.rotation_euler = (.7, .25, -.6)
    c = bpy.data.cameras.new("C"); co = bpy.data.objects.new("C", c); sc.collection.objects.link(co); sc.camera = co; c.lens = 42
    co.location = U(cam); co.rotation_euler = (U(at) - U(cam)).to_track_quat("-Z", "Y").to_euler()
    sc.render.engine = "BLENDER_EEVEE"; sc.render.resolution_x = 900; sc.render.resolution_y = 700; sc.view_settings.view_transform = "Standard"
    sc.render.filepath = f"{OUT}/{name}.png"; bpy.ops.render.render(write_still=True)


# ------------------------------------------------------------------ the go-kart (photo: yellow no. 4)
start()
rim = rounded(.63, .95, .36)
sheet([[(x * s, y, z * s) for x, z in rim] for s, y in ((1, .07), (1.012, .10), (1.012, .20), (1, .23), (.955, .23), (.955, .07), (1, .07))], "Rubber", 0, 0, True)
for x in (-.3, .3): tube([(x, .13, -.85), (x, .13, -.1), (x * .8, .13, .5), (x * .8, .13, .88)], .018, "Body")
for z in (-.62, -.05, .48): tube([(-.6, .13, z), (.6, .13, z)], .016, "Body")
tube([(-.42, .17, .6), (-.36, .25, .8), (.36, .25, .8), (.42, .17, .6)], .017, "Body")
box((0, .1, .3), (.56, .012, .95), "Grey", .003)
for x, z, r, w in ((-.5, -.55, .15, .2), (.5, -.55, .15, .2), (-.49, .52, .135, .14), (.49, .52, .135, .14)):
    lathe((x, r + .005, z), [(r * .5, -w / 2 + .02), (r * .62, -w / 2), (r * .93, -w / 2 + .004), (r, -w / 2 + .03), (r, w / 2 - .03), (r * .93, w / 2 - .004), (r * .62, w / 2), (r * .5, w / 2 - .02)], "Rubber", "x")
    lathe((x, r + .005, z), [(.001, -w / 2 + .035), (r * .5, -w / 2 + .025), (r * .5, w / 2 - .025), (.001, w / 2 - .035)], "Steel", "x", 16)
tube([(-.5, .155, -.55), (.5, .155, -.55)], .016, "Steel")
bucket((0, .2, -.2), .44, .5, "Black")
for s in (-1, 1):   # the side pods with their black stripes
    box((s * .42, .25, -.05), (.17, .2, .58), "Body", .03, (.8, .94))
    for k in range(3): box((s * .42, .353, -.13 + k * .09), (.137, .006, .03), "Black", 0)
box((0, .36, .47), (.3, .42, .3), "Body", .04, (.72, .42), (0, -.12))    # the tall fairing in front of the wheel
box((0, .2, .72), (.46, .13, .3), "Body", .04, (.8, .6), (0, -.06))
for n in range(1, 5): text(str(n), (0, .40, .507), .2, "Black", 0, 26, .004, "Num%d" % n)
tube([(0, .2, .42), (0, .55, .2)], .014, "Steel")
wh = [(0 + .155 * math.cos(a), .56 + .155 * math.sin(a) * .78, .19 + .155 * math.sin(a) * .62) for a in [2 * math.pi * k / 24 for k in range(24)]]
tube(wh, .015, "Black", True)
for k in (2, 10, 18): tube([(0, .555, .195), wh[k]], .009, "Steel")
# the engine on the left behind: fins, red shroud, white tank, black filter
box((-.27, .23, -.6), (.24, .1, .24), "Steel", .01)
for k in range(5): box((-.27, .29 + k * .022, -.6), (.22, .008, .22), "Grey", 0)
lathe((-.15, .34, -.6), [(.001, 0), (.1, 0), (.11, .02), (.1, .06), (.04, .07), (.001, .07)], "Red", "x", 18)
box((-.27, .47, -.6), (.27, .11, .23), "White", .035)
lathe((-.27, .525, -.6), [(.03, 0), (.03, .02), (.001, .022)], "Black", "y", 12)
box((-.3, .38, -.77), (.15, .13, .09), "Black", .02)
tube([(-.37, .33, -.62), (-.46, .3, -.72), (-.46, .28, -.86)], .022, "Steel")
for s in (-.13, .13): box((s, .16, .62), (.07, .1, .015), "Steel", .003)
finish("kart", (1.9, 1.5, 2.1), (0, .25, 0))

# ------------------------------------------------------------------ the bumping car
start()
def sup(a, hx, hz, e=.62):
    c, s = math.cos(a), math.sin(a); return (hx * math.copysign(abs(c) ** e, c), hz * math.copysign(abs(s) ** e, s))
A = [2 * math.pi * k / 36 for k in range(36)]
sheet([[(*sup(a, .78 * s, .95 * s),)[0:1] + (y,) + (*sup(a, .78 * s, .95 * s),)[1:] for a in A] for s, y in ((.86, .06), (.97, .07), (1.0, .13), (1.0, .24), (.97, .30), (.86, .31))], "Rubber", 0, 0, True)
def top(z): t = max(0., min(1., (.35 - z) / 1.1)); return .58 + .34 * t * t * (3 - 2 * t)      # the tub's edge: low nose, high back
def ring(s, f, inner=0):
    r = []
    for a in A:
        x, z = sup(a, .7 * s, .86 * s); y = .28 + (top(z) - .28) * f; r.append((x, y, z - .04 * f + inner))
    return r
sheet([ring(.98, 0), ring(1.03, .3), ring(1.0, .7), ring(.93, 1)], "Body", 0, 1, True)
def cock(s, f, y0=None):
    r = []
    for a in A:
        x, z = sup(a, .52 * s, .5 * s); z -= .18; r.append((x, (top(z) + .01) if y0 is None else y0, z))
    return r
sheet([ring(.93, 1), [((p[0] + q[0]) / 2, max(p[1], q[1]) + .035, (p[2] + q[2]) / 2) for p, q in zip(ring(.93, 1), cock(1, 1))], cock(1, 1), cock(.96, 1, .42), cock(.9, 1, .33)], "Body", 0, 1, True)
obj("floor", cock(.91, 1, .335), [tuple(range(36))], "Black")
tube([(p[0], p[1] + .012, p[2]) for p in cock(1.0, 1)], .016, "Chrome", True)
stripe = ring(1.035, .42); tube([(p[0] * 1.0, p[1], p[2]) for p in stripe], .02, "White", True)
box((0, .46, -.38), (.82, .14, .4), "Black", .05); box((0, .74, -.57), (.8, .46, .13), "Black", .05, (.9, .9), (0, -.05))
for k in (-.2, 0, .2): box((k, .76, -.5), (.012, .4, .012), "Grey", 0)
tube([(0, .45, .22), (0, .78, .02)], .02, "Chrome")
wh = [(.17 * math.cos(a), .79 + .17 * math.sin(a) * .75, .01 + .17 * math.sin(a) * .66) for a in [2 * math.pi * k / 24 for k in range(24)]]
tube(wh, .018, "Black", True)
for k in (2, 10, 18): tube([(0, .785, .015), wh[k]], .01, "Chrome")
for s in (-1, 1):
    lathe((s * .33, .46, .745), [(.075, 0), (.085, .03), (.07, .05), (.001, .055)], "Chrome", "z", 18)
    lathe((s * .33, .46, .79), [(.06, 0), (.05, .018), (.001, .024)], "Lamp", "z", 18)
tube([(0, .86, -.74), (0, 2.6, -.74), (0, 3.4, -.66)], .022, "Steel"); box((0, 3.42, -.6), (.06, .03, .26), "Steel", .005)
finish("bumpcar", (2.0, 1.9, 2.4), (0, .5, 0))

# ------------------------------------------------------------------ Tower 360's ring of seats (photo: MOUNTAIN MAGIC)
start()
lathe((0, 0, 0), [(1.55, 0), (2.75, 0), (2.8, .03), (2.8, .09), (2.75, .12), (1.55, .12), (1.55, 0)], "Cream", "y", 48)
lathe((0, 0, 0), [(1.55, .1), (1.95, .1), (1.95, 1.5), (1.9, 1.56), (1.55, 1.56), (1.55, .1)], "Grey", "y", 48)
lathe((0, 0, 0), [(1.5, 1.55), (2.02, 1.55), (2.05, 1.6), (2.02, 1.65), (1.5, 1.65), (1.5, 1.55)], "Steel", "y", 48)
N = 12
for k in range(N):
    yaw = 2 * math.pi * k / N; cs, sn = math.cos(yaw), math.sin(yaw)
    def W(x, y, z): return (x * cs + z * sn, y, -x * sn + z * cs)       # z = outwards from the mast
    mat = "Red" if k % 3 else "Yellow"
    prof = [(1.55, 2.02, .33), (1.42, 2.03, .36), (1.1, 2.08, .34), (.82, 2.14, .33), (.62, 2.24, .33), (.56, 2.42, .34), (.54, 2.6, .34), (.44, 2.7, .34), (.2, 2.72, .31)]
    sheet([[W(hw * t, y + (.06 * abs(t) ** 3 if y < .6 else 0), z + (.1 * abs(t) ** 3 if y > .6 else 0)) for t in (-1, -.7, -.3, 0, .3, .7, 1)] for y, z, hw in prof], mat, .03)
    for s in (-1, 1):
        tube([W(s * (hw + .01), y + (.07 if y < .6 else 0), z + (.11 if y > .6 else 0)) for y, z, hw in prof], .026, "Cream", False, 4)
        sheet([[W(s * (hw + .03 + .07 * t), y - .02 * t, z - .05 * t) for t in (0, .5, 1)] for y, z, hw in prof[:8]], "Black", .02, 0)
    text("MOUNTAIN\nMAGIC", W(0, 1.28, 2.105), .085, "Cream" if mat == "Red" else "Red", math.degrees(yaw), 6, 0)
    tube([W(-.25, 1.2, 2.14), W(-.12, .85, 2.22), W(0, .66, 2.42), W(.12, .85, 2.22), W(.25, 1.2, 2.14)], .012, "Black", False, 4)   # the belt
    tube([W(-.4, 1.5, 2.0), W(-.36, 1.72, 2.3), W(-.3, 1.7, 2.62), W(.3, 1.7, 2.62), W(.36, 1.72, 2.3), W(.4, 1.5, 2.0)], .018, "Chrome", False, 4)   # the lap bar, up
finish("ring360", (4.2, 2.2, 5.4), (0, .75, 0))

# ------------------------------------------------------------------ the ropeway cabin (photo: KMVN, red and silver); y = 0 the cable
start()
F, T = -3.2, -1.0      # floor, roof
def band(y0, y1, mat, g=1., g1=None):
    g1 = g1 or g; p = rounded(1.1, 1.3, .22)
    sheet([[(x * g, y0, z * g) for x, z in p], [(x * g1, y1, z * g1) for x, z in p]], mat, .03, 0, True)
band(F, F + .12, "Grey", .97); band(F + .1, F + .62, "Red"); band(F + .62, F + .7, "White", 1.004); band(F + .7, F + .92, "Red"); band(T - .28, T - .04, "Steel")
p = rounded(1.1, 1.3, .22)
obj("floor", [(x * .99, F + .06, z * .99) for x, z in p], [tuple(range(len(p)))], "Steel", False, 0, .12)     # a solid floor, seen from inside and from below
for k in range(9): box((0, F + .124, -1.0 + k * .26), (1.9, .012, .05), "Black", 0)                                # its rubber ribs
sheet([[(x * s, y, z * s) for x, z in p] for s, y in ((1.0, T - .05), (1.05, T - .03), (1.05, T + .03), (.9, T + .1), (.4, T + .13), (.001, T + .13))], "Steel", 0, 0, True)
sheet([[(x * .985, y, z * .985) for x, z in p] for y in (F + .9, T - .26)], "Glass", 0, 0, True)
for x, z in ((1, 1.2), (-1, 1.2), (1, -1.2), (-1, -1.2), (1.1, .42), (1.1, -.42), (-1.1, .42), (-1.1, -.42), (0, 1.3), (0, -1.3)):
    box((x, (F + .9 + T - .26) / 2, z), (.09, T - F - 1.1, .09), "Steel", .012)
for s in (-1, 1):
    tube([(s * 1.13, F + .12, .4), (s * 1.13, T - .2, .4), (s * 1.13, T - .2, -.4), (s * 1.13, F + .12, -.4)], .014, "Black")     # the doors
    tube([(s * 1.15, F + .85, .3), (s * 1.15, F + 1.15, .3)], .014, "Chrome")
    yaw = 0 if s > 0 else 180
    o = lathe((0, F + .38, s * 1.315), [(.3, 0), (.3, s * .012), (.001, s * .012)], "White", "z", 28)
    lathe((0, F + .38, s * 1.325), [(.25, 0), (.25, s * .01), (.001, s * .01)], "Green", "z", 28)
    text("KMVN", (0, F + .38, s * 1.34), .15, "White", yaw, 0, .003); text("NAINITAL ROPEWAY", (0, F + .8, s * 1.325), .13, "White", yaw, 0, .003)
box((0, F + .26, -.98), (1.8, .4, .4), "Grey", .03); box((0, F + .49, -.96), (1.8, .07, .46), "Black", .03)                  # the bench
tube([(-.85, T - .35, .5), (.85, T - .35, .5)], .016, "Chrome")
for z in (-.75, .75): tube([(-.95, T + .02, z), (-.95, T + .22, z), (.95, T + .22, z), (.95, T + .02, z)], .016, "Steel")
for s in (-1, 1): tube([(s * .95, T + .22, -.75), (s * .95, T + .22, .75)], .016, "Steel")
for z in (-.3, .3): tube([(0, T + .08, z), (0, -.1, z * .4)], .05, "Steel")
box((0, T + .16, 0), (.5, .1, .9), "Steel", .02)
# the carriage on the cable: its own object, turned with the cable's slope (RopewayRide)
car = [box((0, -.12, 0), (.22, .24, 1.7), "Steel", .03)]
for z in (-.7, -.25, .25, .7):
    for s in (-.3, .3): car += [lathe((s, .13, z), [(.05, -.04), (.13, -.04), (.1, 0), (.13, .04), (.05, .04)], "Black", "x", 18), tube([(0, .13, z), (s, .13, z)], .02, "Steel")]
    car.append(tube([(0, -.02, z), (0, .13, z)], .03, "Steel"))
for o in car: o.name = "Carriage"
finish("cabin", (3.6, -.6, 5.2), (0, -1.7, 0))
