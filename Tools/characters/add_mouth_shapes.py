"""
A real mouth and four mouth shape keys for a story character's FBX, in Blender (headless). Owner, 28 Nov 2026:
"blender se iske blendshape bnvaalo ... proper bnaake".

Usage:
  blender -b --factory-startup --python-exit-code 1 -P add_mouth_shapes.py -- <in.fbx> <texture.jpg> <out.fbx> <params json> [preview prefix]

params json: {"line": z of the lip line, "left": x of the right-hand corner seen from the front (smaller x),
              "right": x of the other corner, "cx": optional centre x}   (metres, Blender world: x right, -y forward, z up)
Tools/characters/mouths.json holds them per character (read off a texture map of the face, see make_mouths.py).

The Tripo faces are low-poly with the lips only painted on. On "Body" (LOD0) this:
1. cuts out the faces around the mouth (an ellipse in the front view) and fills the hole with a ring patch: spokes from
   the hole's edge to the lip line, rings that follow the lips, and a slit along the line (upper and lower lip are
   separate vertices that meet). Positions lie on the old surface (ray from the front), UVs and skin weights are taken
   from the old surface at that point, so the paint and the skinning do not change.
2. adds a mouth inside: a dark pocket behind the slit and upper / lower teeth (UVs on the texture's darkest and
   whitest pixels).
3. adds shape keys: Jaw_Open (lower face turned about a jaw hinge), Mouth_O (round, lips forward), Mouth_Wide
   (corners out), Mouth_Press (lips rolled in). Weight 0 = the face exactly as it was.
"Body_Low" (LOD1) and the armature are written back unchanged, with the rig script's FBX settings, so Unity keeps
the same avatar and the prefabs keep their mesh references (same object names).
"""
import bpy, bmesh, sys, os, math, json
import numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
from mathutils.geometry import closest_point_on_tri, barycentric_transform

argv = sys.argv[sys.argv.index("--") + 1:]
IN, TEX, OUT, PARAMS = argv[0], argv[1], argv[2], json.loads(argv[3])
PREVIEW = argv[4] if len(argv) > 4 else None

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=IN, automatic_bone_orientation=False)
for a in list(bpy.data.actions):
    bpy.data.actions.remove(a)
arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
arm.animation_data_clear()
body = bpy.data.objects["Body"]
low = next((o for o in bpy.context.scene.objects if o.type == "MESH" and o is not body), None)
mw = body.matrix_world.copy()
mwi = mw.inverted()
me = body.data
if me.shape_keys:
    raise SystemExit("Body already has shape keys: run on the original FBX")

# ---------------------------------------------------------------- the old surface (for positions, UVs, weights)
bm0 = bmesh.new(); bm0.from_mesh(me)
bm0.verts.ensure_lookup_table(); bm0.faces.ensure_lookup_table()
uvl0 = bm0.loops.layers.uv.active
dl0 = bm0.verts.layers.deform.verify()
W0 = [mw @ v.co for v in bm0.verts]
tris0 = []   # (a, b, c) loops of each triangle, world positions
for f in bm0.faces:
    ls = list(f.loops)
    for k in range(1, len(ls) - 1):
        tris0.append((ls[0], ls[k], ls[k + 1]))
bvh0 = BVHTree.FromPolygons(W0, [tuple(l.vert.index for l in t) for t in tris0])
# UV islands: the FBX mesh is split at its UV seams, so its connected pieces are the islands
isl_of_face = {}
_n = 0
for f in bm0.faces:
    if f in isl_of_face: continue
    st = [f]; isl_of_face[f] = _n
    while st:
        g = st.pop()
        for e in g.edges:
            for h in e.link_faces:
                if h not in isl_of_face: isl_of_face[h] = _n; st.append(h)
    _n += 1
tri_isl = [isl_of_face[t[0].face] for t in tris0]
isl_tris = {}
for ti, k in enumerate(tri_isl): isl_tris.setdefault(k, []).append(ti)
isl_bvh = {k: BVHTree.FromPolygons(W0, [tuple(l.vert.index for l in tris0[ti]) for ti in v]) for k, v in isl_tris.items()}


def island_at(p):
    return tri_isl[bvh0.find_nearest(p)[2]]


def uv_in_island(p, k):
    """UV of p on island k: barycentric on its nearest triangle, not clamped (runs on past the island's edge)"""
    q, n, li, d = isl_bvh[k].find_nearest(p)
    a, b, c = tris0[isl_tris[k][li]]
    A, B, C_ = (W0[l.vert.index] for l in (a, b, c))
    v0, v1, v2 = B - A, C_ - A, p - A
    d00, d01, d11, d20, d21 = v0.dot(v0), v0.dot(v1), v1.dot(v1), v2.dot(v0), v2.dot(v1)
    den = d00 * d11 - d01 * d01
    if abs(den) < 1e-14: return a[uvl0].uv.copy()
    v = (d11 * d20 - d01 * d21) / den; w = (d00 * d21 - d01 * d20) / den
    return a[uvl0].uv * (1 - v - w) + b[uvl0].uv * v + c[uvl0].uv * w


def surface(p):
    """closest point on the old surface: (point, uv, {group: weight})"""
    q, n, ti, d = bvh0.find_nearest(p)
    a, b, c = tris0[ti]
    A, B, C = (W0[l.vert.index] for l in (a, b, c))
    # barycentric weights
    def bary(P):
        v0, v1, v2 = B - A, C - A, P - A
        d00, d01, d11, d20, d21 = v0.dot(v0), v0.dot(v1), v1.dot(v1), v2.dot(v0), v2.dot(v1)
        den = d00 * d11 - d01 * d01
        if abs(den) < 1e-14: return (1.0, 0.0, 0.0)
        v = (d11 * d20 - d01 * d21) / den; w = (d00 * d21 - d01 * d20) / den
        return (1 - v - w, v, w)
    wa, wb, wc = bary(q)
    uv = a[uvl0].uv * wa + b[uvl0].uv * wb + c[uvl0].uv * wc
    g = {}
    for l, wt in ((a, wa), (b, wb), (c, wc)):
        for gi, gw in l.vert[dl0].items():
            g[gi] = g.get(gi, 0.0) + gw * wt
    s = sum(g.values()) or 1.0
    return q, uv.copy(), {k: v / s for k, v in g.items() if v / s > 0.002}


def front_hit(x, z, near=None):
    """the old surface seen from the front at (x, z): the hit nearest `near` in y, else the front-most"""
    hits = []
    o = Vector((x, -2.0, z))
    while True:
        h = bvh0.ray_cast(o, Vector((0, 1, 0)), 4.0)
        if h[0] is None: break
        hits.append(h[0])
        o = h[0] + Vector((0, 1e-4, 0))
        if len(hits) > 8: break
    if not hits: return None
    if near is not None:
        return min(hits, key=lambda p: abs(p.y - near))
    return hits[0]


# ---------------------------------------------------------------- the mouth
zl = PARAMS["line"]; xa, xb = PARAMS["left"], PARAMS["right"]
cx = PARAMS.get("cx", (xa + xb) / 2); a = (xb - xa) / 2
cy = front_hit(cx, zl).y
C = Vector((cx, cy, zl))
AX = a * 1.55                      # the patch's half width
AZU = min(0.55 * a, 0.017)         # up (under the nose)
AZD = min(0.85 * a, 0.026)         # down (towards the chin)
print(f"MOUTH centre {C} half width {a:.4f} patch {AX:.4f} up {AZU:.4f} down {AZD:.4f}")


def ell(p):
    u = (p.x - cx) / AX
    v = (p.z - zl) / (AZU if p.z > zl else AZD)
    return math.hypot(u, v), math.atan2(v, u)


bm = bmesh.new(); bm.from_mesh(me)
# the FBX mesh is split at every UV seam (98 islands): weld it so the face is one surface (UVs are per corner, kept)
nv0 = len(bm.verts)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
print(f"MOUTH welded {nv0} -> {len(bm.verts)} vertices")
bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
uvl = bm.loops.layers.uv.active
dl = bm.verts.layers.deform.verify()
smooth_ref = any(f.smooth for f in bm.faces)


def inside(v):
    p = mw @ v.co
    r, _ = ell(p)
    return r < 1.0 and p.y < cy + 0.02

def front_face(f):
    c = mw @ f.calc_center_median()
    return c.y < cy + 0.02 and (mw.to_3x3() @ f.normal).y < 0.3


def centre_in(f, lim=1.0):
    return ell(mw @ f.calc_center_median())[0] < lim and front_face(f)

# "knife": 1 in the params (5 Dec 2026): first cut the surface along the ellipse itself (a 20-sided ring of planes seen from
# the front; only what is still inside gets the next cut). Without it whole triangles go, and on faces with long cheek
# triangles the hole grew over the cheek and half the nose, which the patch then flattened.
if PARAMS.get("knife"):
    NK = 20
    mi3 = mw.to_3x3().transposed()
    inner = [f for f in bm.faces if (mw @ f.calc_center_median()).y < cy + 0.06 and ell(mw @ f.calc_center_median())[0] < 4.0]   # any normal: lips fold in
    for k in range(NK):
        th = 2 * math.pi * (k + 0.5) / NK
        c0, s0 = math.cos(th), math.sin(th)
        az = AZU if s0 > 0 else AZD
        pt = Vector((cx + AX * c0, cy, zl + az * s0))
        no = Vector((c0 / AX, 0, s0 / az)).normalized()
        geom = list({v for f in inner for v in f.verts}) + list({e for f in inner for e in f.edges}) + inner
        r = bmesh.ops.bisect_plane(bm, geom=geom, dist=1e-6, plane_co=mwi @ pt, plane_no=(mi3 @ no).normalized())
        inner = [f for f in r["geom"] if isinstance(f, bmesh.types.BMFace) and f.is_valid
                 and (mw @ f.calc_center_median() - pt).dot(no) < 0]
    bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    print(f"MOUTH knife: {len(inner)} faces inside the ring")

# the low-poly faces are big: cut every front face whose centre is in the ellipse, connected to the mouth
cand = set(inner) if PARAMS.get("knife") else set(f for f in bm.faces if centre_in(f))
seed = min(cand, key=lambda f: ((mw @ f.calc_center_median()) - C).length)
piece = {seed}; stack = [seed]
while stack:
    f = stack.pop()
    for e in f.edges:
        for g in e.link_faces:
            if g in cand and g not in piece:
                piece.add(g); stack.append(g)
# grow until the hole is a disc: no vertex where the cut touches itself, no kept face left inside it
for it in range(0 if PARAMS.get("knife") else 20):
    add = set()
    for f in piece:
        for v in f.verts:
            kept = [g for g in v.link_faces if g not in piece]
            if not kept: continue
            # boundary edges at this vertex
            nb = sum(1 for e in v.link_edges if sum(1 for g in e.link_faces if g in piece) == 1)
            if nb > 2:
                add.update(g for g in kept if centre_in(g, 2.2))
        for e in f.edges:
            for g in e.link_faces:
                if g in piece: continue
                # a kept face with two or more edges on the cut makes a notch: take it
                if sum(1 for e2 in g.edges if any(h in piece for h in e2.link_faces)) >= 2 and centre_in(g, 2.2):
                    add.add(g)
    if not add: break
    piece |= add


if PARAMS.get("knife"):   # islands of kept faces inside the ring (and loose bits joined by a corner only) go too
    ring = {g for f in piece for e in f.edges for g in e.link_faces if g not in piece}
    while ring:
        comp = {ring.pop()}; st = list(comp)
        while st and len(comp) < 400:
            for e in st.pop().edges:
                for g in e.link_faces:
                    if g not in piece and g not in comp: comp.add(g); st.append(g)
        ring -= comp
        if len(comp) < 60: piece |= comp


def piece_loop(piece):
    """the cut's edge as an ordered vertex loop (counter-clockwise from the smallest angle), or None if not one loop"""
    adj = {}
    for f in piece:
        for e in f.edges:
            if sum(1 for g in e.link_faces if g in piece) == 1 and len(e.link_faces) == 2:
                v0, v1 = e.verts
                adj.setdefault(v0, []).append(v1); adj.setdefault(v1, []).append(v0)
    if not adj or any(len(l) != 2 for l in adj.values()): return None
    start = next(iter(adj)); lp = [start]; prev = None; cur = start
    while True:
        nxt = [w for w in adj[cur] if w is not prev][0]
        if nxt is start: break
        lp.append(nxt); prev, cur = cur, nxt
        if len(lp) > len(adj): return None
    if len(lp) != len(adj): return None
    xz = [((mw @ v.co).x, (mw @ v.co).z) for v in lp]
    if sum(xz[i][0] * xz[(i + 1) % len(xz)][1] - xz[(i + 1) % len(xz)][0] * xz[i][1] for i in range(len(xz))) < 0: lp.reverse()
    k0 = min(range(len(lp)), key=lambda i: ell(mw @ lp[i].co)[1])
    return lp[k0:] + lp[:k0]

# grow the cut where its edge doubles back around the mouth (crossing spokes make fins)
for it in range(30):
    lp = piece_loop(piece)
    if lp is None: break
    an = [ell(mw @ v.co)[1] for v in lp]
    bad = set()
    for i in range(len(lp) - 1):
        if an[i + 1] < an[i] - 0.004: bad.update((lp[i], lp[i + 1]))
    if not bad: break
    # (relaxed: a beard's faces near the corners point sideways)
    add = set(g for v in bad for g in v.link_faces if g not in piece and (mw @ g.calc_center_median()).y < cy + 0.03
              and ell(mw @ g.calc_center_median())[0] < 3.5)
    if not add: break
    piece |= add
    # and keep it a disc
    for v in [v for f in piece for v in f.verts]:
        kept = [g for g in v.link_faces if g not in piece]
        if kept and all(any(h in piece for e in g.edges for h in e.link_faces) for g in kept) and sum(1 for e in v.link_edges if sum(1 for g in e.link_faces if g in piece) == 1) > 2:
            piece |= set(g for g in kept if centre_in(g, 3.0))
kill = list(piece)
ring_faces = set(kill)
print(f"MOUTH cut {len(kill)} faces")

# boundary edges after the cut = edges with one killed and one kept face
bverts_old = set()
for f in kill:
    for e in f.edges:
        if any(g not in ring_faces for g in e.link_faces):
            bverts_old.update(e.verts)
inner_verts = set(v for f in kill for v in f.verts) - bverts_old
bmesh.ops.delete(bm, geom=kill, context="FACES_ONLY")
for v in list(inner_verts):
    if v.is_valid and not v.link_faces:
        bm.verts.remove(v)
bm.verts.ensure_lookup_table()

# the hole's edge as one ordered loop
bedges = [e for e in bm.edges if e.is_boundary and all(v in bverts_old for v in e.verts)]
adj = {}
for e in bedges:
    v0, v1 = e.verts
    adj.setdefault(v0, []).append((v1, e)); adj.setdefault(v1, []).append((v0, e))
bad = [v for v, l in adj.items() if len(l) != 2]
if bad:
    for v in bad:
        print("BRANCH", tuple(round(c, 4) for c in (mw @ v.co)), "ell", [round(x, 2) for x in ell(mw @ v.co)], "edges", len(adj[v]), "faces", len(v.link_faces))
    pre = [e for e in bm0.edges if e.is_boundary and ell((W0[e.verts[0].index] + W0[e.verts[1].index]) / 2)[0] < 3]
    print("PRE-EXISTING open edges near the mouth:", len(pre))
    raise SystemExit(f"hole edge is not one simple loop ({len(bad)} branch vertices) - adjust the params")
# more than one hole (5 Dec 2026, goan faces): keep the biggest loop as the mouth, close the small ones with a face
comps = []; seen = set()
for v0 in adj:
    if v0 in seen: continue
    comp = [v0]; seen.add(v0); st = [v0]
    while st:
        c = st.pop()
        for w, e in adj[c]:
            if w not in seen: seen.add(w); comp.append(w); st.append(w)
    comps.append(comp)
if len(comps) > 1:
    comps.sort(key=len, reverse=True)
    for comp in comps[1:]:
        cs = set(comp); lp = [comp[0]]; pv = None; cu = comp[0]
        while True:
            w = [x for x, e in adj[cu] if x is not pv][0]
            if w is comp[0]: break
            lp.append(w); pv, cu = cu, w
        print("MOUTH extra hole", len(lp), "verts, span mm", round(max((mw@a.co - mw@b.co).length for a in lp for b in lp)*1000, 1), "at", tuple(round(x, 3) for x in sum(((mw @ v.co) for v in lp), Vector()) / len(lp)))
        # fan from a centre vertex on the old surface (an n-gon here is concave and triangulates folded)
        P = sum(((mw @ v.co) for v in lp), Vector()) / len(lp)
        q, uvc, g = surface(P)
        vc = bm.verts.new(mwi @ q)
        for gi, gw in g.items(): vc[dl][gi] = gw
        uvl = bm.loops.layers.uv.active
        for m in range(len(lp)):
            v0, v1 = lp[m], lp[(m + 1) % len(lp)]
            e = next((x for x in v0.link_edges if x.other_vert(v0) is v1), None)
            nb = e.link_faces[0] if e is not None and e.link_faces else None
            tri = [v0, v1, vc]
            if nb is not None:   # a shared edge runs the other way in the two faces
                ln = next(x for x in nb.loops if x.edge is e)
                if ln.vert is v0: tri = [v1, v0, vc]
            try:
                nf = bm.faces.new(tri)
            except ValueError:
                continue
            if nb is not None: nf.material_index = nb.material_index; nf.smooth = nb.smooth
            if uvl is not None:
                for l in nf.loops:
                    if l.vert is vc: l[uvl].uv = uvc.copy(); continue
                    src = next((m2 for m2 in l.vert.link_loops if m2.face is not nf), None)
                    if src is not None: l[uvl].uv = src[uvl].uv.copy()
        for v in comp: del adj[v]
    print(f"MOUTH closed {len(comps) - 1} small extra hole(s)")
start = max(adj, key=lambda v: 0) if False else next(iter(adj)); loop = [start]; prev = None; cur = start
while True:
    nxt = [w for w, e in adj[cur] if w is not prev]
    w = nxt[0]
    if w is start: break
    loop.append(w); prev, cur = cur, w
if len(loop) != len(adj):
    raise SystemExit(f"hole edge has {len(adj)} vertices but the loop has {len(loop)} - more than one hole")

# order by angle, counter-clockwise in the front view (x right, z up)
# walk order, counter-clockwise in the front view, starting at the smallest angle (so angles rise along the list)
def _xz(v): q = mw @ v.co; return (q.x, q.z)
area = sum(_xz(loop[i])[0] * _xz(loop[(i + 1) % len(loop)])[1] - _xz(loop[(i + 1) % len(loop)])[0] * _xz(loop[i])[1] for i in range(len(loop)))
if area < 0: loop.reverse()
k0 = min(range(len(loop)), key=lambda i: ell(mw @ loop[i].co)[1])
loop = loop[k0:] + loop[:k0]
_angs = [ell(mw @ v.co)[1] for v in loop]
if any(_angs[i + 1] < _angs[i] - 1e-6 for i in range(len(_angs) - 1)):
    print("MOUTH warning: the hole edge is not star-shaped around the mouth", [round(x, 2) for x in _angs])
print(f"MOUTH hole edge {len(loop)} vertices")

# more spokes: split long hole edges until the angle step is small, and put spokes at the two corners (angle 0, pi)
def split_edge_at(v0, v1, t):
    e = bm.edges.get((v0, v1))
    ne, nv = bmesh.utils.edge_split(e, v0, t)
    # UV of the new vertex on the kept face: interpolate on that face's loops
    for f in nv.link_faces:
        for l in f.loops:
            if l.vert is nv:
                u0 = next(x[uvl].uv for x in f.loops if x.vert is v0)
                u1 = next(x[uvl].uv for x in f.loops if x.vert is v1)
                l[uvl].uv = u0.lerp(u1, t)
    # weights
    g = {}
    for vv, wt in ((v0, 1 - t), (v1, t)):
        for gi, gw in vv[dl].items(): g[gi] = g.get(gi, 0) + gw * wt
    for gi, gw in g.items(): nv[dl][gi] = gw
    return nv


def ang(v): return ell(mw @ v.co)[1]


def insert_at(target):
    n = len(loop)
    for i in range(n):
        v0, v1 = loop[i], loop[(i + 1) % n]
        a0, a1 = ang(v0), ang(v1)
        if i == n - 1: a1 += 2 * math.pi
        tt = target if target >= a0 else target + 2 * math.pi
        if a0 <= tt <= a1:
            if min(abs(tt - a0), abs(a1 - tt)) < 0.02:
                return loop[i] if abs(tt - a0) < abs(a1 - tt) else loop[(i + 1) % n]
            t = (tt - a0) / (a1 - a0)
            nv = split_edge_at(v0, v1, t)
            loop.insert(i + 1, nv)
            return nv
    return None

MAXSTEP = 2 * math.pi / 44
changed = True
guard = 0
while changed and guard < 400:
    changed = False; guard += 1
    n = len(loop)
    for i in range(n):
        gap = (ang(loop[(i + 1) % n]) - ang(loop[i])) % (2 * math.pi)
        if MAXSTEP * 1.4 < gap < math.pi:            # (a gap over pi is the edge doubling back: leave it)
            nv = split_edge_at(loop[i], loop[(i + 1) % n], 0.5)
            loop.insert(i + 1, nv); changed = True
            break
if guard >= 400: print("MOUTH warning: edge splitting stopped at the guard")
# a vertex split into the last edge can land past pi: start at the smallest angle again, or the left corner goes to the
# wrong spoke (a torn corner; 5 Dec 2026)
k0 = min(range(len(loop)), key=lambda i: ang(loop[i]))
loop = loop[k0:] + loop[:k0]
cornerR = insert_at(0.0)
cornerL = insert_at(math.pi - 1e-6) or insert_at(-math.pi + 1e-6)
k0 = min(range(len(loop)), key=lambda i: ang(loop[i]))
loop = loop[k0:] + loop[:k0]
iR, iL = loop.index(cornerR), loop.index(cornerL)
print(f"MOUTH {len(loop)} spokes, corners at {iR} / {iL}")

# ---------------------------------------------------------------- the ring patch
RINGS = [0.0, 0.07, 0.16, 0.28, 0.43, 0.60, 0.79]        # 1.0 = the hole's edge
LIP_IN = 0.0012                                          # the lips curl in this much at the slit


def slit_point(th):
    # linear in the angle (not cos): spokes near a corner land evenly along the slit instead of all on the corner
    u = 1.0 - 2.0 * min(abs(th), math.pi) / math.pi        # +1 right corner (angle 0) .. -1 left corner (angle pi)
    return Vector((cx + a * u, 0, zl))


new_vert_info = {}   # vert -> (side, t)  side +1 upper, -1 lower, 0 corner


def make_vert(p, side, t):
    q, uv, g = surface(p)
    v = bm.verts.new(mwi @ p)
    for gi, gw in g.items(): v[dl][gi] = gw
    new_vert_info[v] = (side, t, uv)
    return v


n = len(loop)
# spoke angles for the slit: rising along the loop (a hole edge that doubles back a little must not cross spokes)
TH = [ang(v) for v in loop]
for i in range(1, n):
    if TH[i] <= TH[i - 1] + 1e-3: TH[i] = TH[i - 1] + 1e-3
TH[iR] = 0.0 if abs(TH[iR]) < 0.3 else TH[iR]
grid = []   # grid[k][s]
outer_xz = [mw @ v.co for v in loop]
for k, t in enumerate(RINGS):
    row = []
    for s in range(n):
        th = TH[s]
        side = 0 if s in (iR, iL) else (1 if math.sin(th) > 0 else -1)
        S = slit_point(th)
        B = outer_xz[s]
        f = t ** 1.15
        x = S.x + (B.x - S.x) * f; z = S.z + (B.z - S.z) * f
        # depth: on the old surface, the layer nearest the depth between the slit and the hole edge (a moustache tip
        # over the skin gives two layers; neighbours must take the same one)
        hs = front_hit(S.x, S.z, near=cy)
        ys = hs.y if hs is not None else cy
        base = ys + (B.y - ys) * f
        h = front_hit(x, z, near=base)
        y = h.y if h is not None else base
        y += LIP_IN * (1 - min(1.0, t / 0.16))
        row.append(make_vert(Vector((x, y, z)), side, t))
    grid.append(row)
# the corners of the slit are one vertex on both sides already (one spoke each); ring 0 upper and lower chains meet there

faces_new = []


def add_face(vs, uvs=None):
    try:
        f = bm.faces.new(vs)
    except ValueError:
        return None
    f.smooth = smooth_ref
    f.material_index = 0
    faces_new.append(f)
    return f

rows = grid + [loop]
for k in range(len(rows) - 1):
    for s in range(n):
        s1 = (s + 1) % n
        add_face([rows[k][s], rows[k][s1], rows[k + 1][s1], rows[k + 1][s]])
# the slit stays open: ring 0 has no faces across it

# UVs of the patch faces: each face from ONE island (the one under its centre), so no face blends two islands
for f in faces_new:
    k = island_at(mw @ f.calc_center_median())
    for l in f.loops:
        l[uvl].uv = uv_in_island(mw @ l.vert.co, k)

# ---------------------------------------------------------------- inside the mouth
img = bpy.data.images.load(TEX)
Wt, Ht = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(Ht, Wt, 4)[:, :, :3]
lum = px @ np.array([0.3, 0.59, 0.11], dtype=np.float32)
dark = np.unravel_index(np.argmin(((px - np.array([0.22, 0.05, 0.05], dtype=np.float32)) ** 2).sum(axis=2)), lum.shape)   # dark red
# teeth: the whitest low-saturation pixel (eye whites, a shirt)
sat = px.max(axis=2) - px.min(axis=2)
white = np.unravel_index(np.argmax(lum - 2.0 * sat), lum.shape)
UV_DARK = Vector(((dark[1] + 0.5) / Wt, (dark[0] + 0.5) / Ht))
UV_WHITE = Vector(((white[1] + 0.5) / Wt, (white[0] + 0.5) / Ht))
print(f"MOUTH inside colour {px[dark].round(2)} teeth {px[white].round(2)}")

upper_chain = [grid[0][s] for s in range(n) if new_vert_info[grid[0][s]][0] >= 0]
lower_chain = [grid[0][s] for s in range(n) if new_vert_info[grid[0][s]][0] <= 0]
upper_chain.sort(key=lambda v: (mw @ v.co).x)
lower_chain.sort(key=lambda v: (mw @ v.co).x)
head_g = arm.data.bones.find("Head")
head_vg = body.vertex_groups.get("Head")
DEPTH = min(0.026, 0.7 * a)
inside_verts = {}   # vert -> side


def inner_vert(p, side, src=None):
    v = bm.verts.new(mwi @ p)
    if src is not None:
        for gi, gw in src[dl].items(): v[dl][gi] = gw
    elif head_vg:
        v[dl][head_vg.index] = 1.0
    inside_verts[v] = side
    return v


def behind(q, gap=0.003):
    """push a point of the mouth's inside back until it is behind the face (a recessed lip under a moustache)"""
    h = front_hit(q.x, q.z)
    if h is not None and q.y < h.y + gap and h.y - cy < 0.03:
        q = Vector((q.x, h.y + gap, q.z))
    return q


def pocket(chain, side):
    # from the lip edge straight back first (a lip that slopes back under a moustache must stay in front of it),
    # then down / up, then to a back wall at the line
    out = []
    for v in chain:
        p = mw @ v.co
        xr = (p.x - cx) / a
        entry = behind(Vector((p.x, p.y + 0.007, zl + side * 0.0012 * (1 - xr * xr))), 0.0015)
        mid = behind(Vector((p.x, max(p.y + DEPTH * 0.45, entry.y + 0.004), zl + side * 0.012 * (1 - xr * xr))))
        back = behind(Vector((cx + (p.x - cx) * 0.8, max(p.y + DEPTH, mid.y + 0.004), zl + side * 0.002)))
        out.append((v, inner_vert(entry, side, v), inner_vert(mid, side, v), inner_vert(back, side, v)))
    return out

pu, pl = pocket(upper_chain, 1), pocket(lower_chain, -1)
inner_faces = []
for P in (pu, pl):
    for i in range(len(P) - 1):
        for j in range(3):
            vs = [P[i][j], P[i + 1][j], P[i + 1][j + 1], P[i][j + 1]]
            f = add_face(vs)
            if f: inner_faces.append(f)
# back wall: zip the two back chains (both run left to right, same corners region)
bu = [b[-1] for b in pu]; bl = [b[-1] for b in pl]
i = j = 0
while i < len(bu) - 1 or j < len(bl) - 1:
    if j >= len(bl) - 1 or (i < len(bu) - 1 and (mw @ bu[i + 1].co).x < (mw @ bl[j + 1].co).x):
        f = add_face([bu[i], bu[i + 1], bl[j]]); i += 1
    else:
        f = add_face([bu[i], bl[j + 1], bl[j]]); j += 1
    if f: inner_faces.append(f)
# side walls at the corners
for (U, L) in ((pu[0], pl[0]), (pu[-1], pl[-1])):
    fs = [add_face([U[0], U[1], L[1]]) if U[0] is L[0] else None]
    for j in (1, 2):
        fs.append(add_face([U[j], U[j + 1], L[j + 1], L[j]]))
    for f in fs:
        if f: inner_faces.append(f)


TOOTH_W = [0.95, 0.78, 0.85, 0.72]          # central, lateral, canine, premolar (one side, from the middle)
GAP = 0.00035


def arch_y(x):
    """the teeth's front at x: behind the lips (deepest old surface near the line) + an arch curving back"""
    ys = [h.y for zz in (zl - 0.010, zl - 0.006, zl - 0.003, zl, zl + 0.003, zl + 0.006, zl + 0.010) for h in [front_hit(x, zz, near=cy)] if h is not None]
    base = (max(ys) if ys else cy) + 0.0032
    r = (x - cx) / (0.62 * a)
    return base + 0.0075 * r * r


def tooth(x0, x1, z_gum, z_edge, yoff, side, mid_extra):
    """one crown: front (5 corners, the biting edge a little rounded), back 2 mm behind, bottom and sides"""
    xm = (x0 + x1) / 2
    def P(x, z, back):
        return Vector((x, arch_y(x) + yoff + (0.002 if back else 0) - (0.0004 if (not back and abs(x - xm) < 1e-9) else 0), z))
    sgn = 1 if side > 0 else -1              # upper teeth: edge below the gum; lower: above
    round_ = 0.0006 * sgn
    zc = z_edge - mid_extra * sgn
    corners = [(x0, z_gum), (x1, z_gum), (x1, z_edge + round_), (xm, zc), (x0, z_edge + round_)]
    F = [inner_vert(P(x, z, False), side) for x, z in corners]
    B = [inner_vert(P(x, z, True), side) for x, z in corners]
    fs = [add_face(F), add_face(list(reversed(B)))]
    for i in range(5):
        j = (i + 1) % 5
        if i == 0: continue                  # the gum side stays open (hidden in the gum)
        fs.append(add_face([F[i], F[j], B[j], B[i]]))
    return [f for f in fs if f]


def teeth_row(side):
    tag = 3 if side > 0 else -3
    ws = list(reversed(TOOTH_W)) + TOOTH_W
    span = 1.25 * a
    scale = span / sum(ws)
    x = cx - span / 2
    fs = []
    if side > 0:
        z_gum, z_edge, yoff = zl + 0.0100, zl - 0.0007, 0.0
    else:
        z_gum, z_edge, yoff = zl - 0.0095, zl + 0.0002, 0.0018     # lower row behind the upper (overbite)
    for k, w in enumerate(ws):
        x1 = x + w * scale
        centre = abs((x + x1) / 2 - cx) / (span / 2)
        # side teeth are shorter and sit higher / lower: the arch rises towards the back
        lift = 0.0016 * centre * centre * (1 if side > 0 else -1)
        fs += tooth(x + GAP / 2, x1 - GAP / 2, z_gum, z_edge + lift, yoff, tag, 0.0003 if k in (3, 4) else 0.0)
        x = x1
    # the gum: a strip along the row's root, lip-coloured
    gum = []
    cols = 12; top = []; bot = []
    for c in range(cols + 1):
        xx = cx - span / 2 - 0.001 + (span + 0.002) * c / cols
        yy = arch_y(xx) + yoff + 0.0002
        z_in = z_gum - 0.0018 * (1 if side > 0 else -1)
        z_out = z_gum + 0.0030 * (1 if side > 0 else -1)
        top.append(inner_vert(Vector((xx, yy + 0.0012, z_out)), tag))
        bot.append(inner_vert(Vector((xx, yy - 0.0003, z_in)), tag))
    for c in range(cols):
        f = add_face([top[c], top[c + 1], bot[c + 1], bot[c]])
        if f: gum.append(f)
    return fs, gum

tu, gu = teeth_row(1)
tl, gl = teeth_row(-1)
teeth_faces = tu + tl
gum_faces = gu + gl
q_lip = surface(Vector((cx, cy, zl - 0.0035)))[1]

for f in inner_faces:
    for l in f.loops: l[uvl].uv = UV_DARK
for f in teeth_faces:
    for l in f.loops: l[uvl].uv = UV_WHITE
for f in gum_faces:
    for l in f.loops: l[uvl].uv = q_lip

# normals: the patch faces forward (-y), the inside faces the mouth's opening
eye = C + Vector((0, -0.25, 0))
for f in faces_new:
    f.normal_update()                        # a new face's normal is zero until computed
    c = mw @ f.calc_center_median()
    nrm = (mw.to_3x3() @ f.normal)
    if f in inner_faces or f in teeth_faces or f in gum_faces:
        if nrm.dot(eye - c) < 0: f.normal_flip()
        f.smooth = False                     # flat: its normals do not bend the lips' shading at the slit
patch = [f for f in faces_new if f not in inner_faces and f not in teeth_faces and f not in gum_faces]
# the patch winds like the old face next to it: a shared edge must run the other way in the two faces
votes = 0
pset = set(patch)
for f in patch:
    for l in f.loops:
        for g in l.edge.link_faces:
            if g is f or g in faces_new: continue
            lg = next(x for x in g.loops if x.edge is l.edge)
            votes += 1 if lg.vert is l.vert else -1     # same start vertex = same direction = wrong
if votes > 0:
    for f in patch: f.normal_flip()
print(f"MOUTH patch winding {'flipped' if votes > 0 else 'kept'} (votes {votes})")
# every face of the edited skin (knife pieces, patch, filled holes) must face the way the old surface did there:
# Unity culls back faces, so one flipped sliver shows the dark inside of the head as a crack (5 Dec 2026, G.O.A.N.)
inner_set = set(inner_faces) | set(teeth_faces) | set(gum_faces)
nflip = 0
for f in bm.faces:
    if f in inner_set: continue
    f.normal_update()
    c = mw @ f.calc_center_median()
    if ell(c)[0] > 2.2: continue
    q, n0, ti, d = bvh0.find_nearest(c)
    if n0 is None or d > 0.004: continue
    if (mw.to_3x3() @ f.normal).normalized().dot(n0) < -0.2:
        f.normal_flip(); nflip += 1
print(f"MOUTH faces turned to match the old surface: {nflip}")
bm.normal_update()
bm.verts.index_update()
side_of = {}     # vertex index -> +1 upper / -1 lower / 0 corner; +-2 teeth and pocket
t_of = {}        # ring position (0 slit .. 1 hole edge), -1 inside the mouth
for v, (side, t, _) in new_vert_info.items(): side_of[v.index] = side; t_of[v.index] = t
for v, side in inside_verts.items(): side_of[v.index] = side if abs(side) == 3 else (2 if side > 0 else -2); t_of[v.index] = -1.0
bm.to_mesh(me); me.update()
# the old custom normals do not survive the edit (blotches): drop them, the welded mesh shades smooth on its own
if me.has_custom_normals:
    me.normals_split_custom_set([(0.0, 0.0, 0.0)] * len(me.loops))
    with bpy.context.temp_override(object=body, active_object=body):
        pass
for attr in ("custom_normal", "sharp_edge"):
    if attr in me.attributes: me.attributes.remove(me.attributes[attr])

bm.free(); bm0.free()
print(f"MOUTH patch {len(faces_new)} faces ({len(inner_faces)} inside, {len(teeth_faces)} teeth); Body now {len(me.vertices)} verts")

# ---------------------------------------------------------------- shape keys
body.shape_key_add(name="Basis", from_mix=False)
basis = [mw @ v.co for v in me.vertices]


def smoothstep(e0, e1, x):
    t = min(1.0, max(0.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


PIVOT = Vector((cx, cy + 0.085, zl + 0.012))
AJ = a * 1.7


def lower_w(i, p):
    s = side_of.get(i)
    if s is not None and s in (-1, -2, -3): wv = 1.0
    elif s == 0: wv = 0.5
    elif s is not None: wv = 0.0                       # upper lip, upper teeth
    else: wv = smoothstep(0.0, 0.0025, zl - p.z)       # the old face below the line
    u = abs(p.x - cx) / AJ
    ws = 1.0 - smoothstep(0.35, 1.0, u)
    wn = 1.0 - smoothstep(0.075, 0.11, zl - p.z)       # fade into the neck
    wb = 1.0 - smoothstep(0.05, 0.09, p.y - cy)        # nothing at the back of the head
    hw = 1.0
    return wv * ws * wn * wb * hw


def lip_w(i, p):
    """how much of the lips a vertex is: 1 at the slit, 0 at the patch's outer rings and outside it"""
    t = t_of.get(i)
    if t is None: return 0.0
    if t < 0: return 1.0                                # inside of the mouth follows the lips
    return 1.0 - smoothstep(0.2, 0.62, t)


def key(name, fn):
    k = body.shape_key_add(name=name, from_mix=False)
    for i, p in enumerate(basis):
        d = fn(i, p)
        if d is not None:
            k.data[i].co = mwi @ (p + d)
    return k


def jaw(i, p):
    w = lower_w(i, p)
    d = Vector()
    if w > 0:
        r = Matrix.Rotation(math.radians(PARAMS.get("jaw", 13.0)) * w, 3, "X")   # "jaw": degrees (G.O.A.N. small faces: 9)
        d += (r @ (p - PIVOT) + PIVOT) - p
    s = side_of.get(i)
    if s in (1, 2):   # upper lip and upper teeth lift a hair
        k = 1.0 - smoothstep(0.5, 1.0, abs(p.x - cx) / a)
        d += Vector((0, 0, 0.0015 * k * (1.0 if s == 1 else 0.4)))
    return d


def round_o(i, p):
    s = side_of.get(i)
    if s == 3: return None
    if s == -3: return Vector((0, 0, -0.0028))      # teeth stay rigid: the lower row only drops
    w = lip_w(i, p)
    if w <= 0 and s is None:
        return None
    xr = (p.x - cx) / a
    d = Vector((-(p.x - cx) * 0.30 * w, -0.0035 * w * (1 - min(1, xr * xr)), 0))
    k = math.cos(min(1.0, abs(xr)) * math.pi / 2)
    if s in (-1, -2): d.z -= 0.0035 * k * (1 if s == -1 else 0.8)
    if s in (1, 2): d.z += 0.0015 * k
    if s == 0: d.z += 0.0
    return d


def wide(i, p):
    s = side_of.get(i)
    if s == 3: return None
    if s == -3: return Vector((0, 0, -0.0018))
    w = lip_w(i, p)
    if w <= 0 and s is None:
        return None
    xr = (p.x - cx) / a
    k = math.cos(min(1.0, abs(xr)) * math.pi / 2)
    d = Vector(((p.x - cx) * 0.13 * w, 0.0012 * w, 0.0012 * w * min(1, xr * xr)))
    if s in (-1, -2): d.z -= 0.0022 * k
    if s in (1, 2): d.z += 0.0008 * k
    return d


def press(i, p):
    if abs(side_of.get(i, 0)) == 3: return None
    t = t_of.get(i)
    if t is None or t < 0: return None
    w = 1.0 - smoothstep(0.1, 0.35, t)
    s = side_of.get(i)
    d = Vector((0, 0.0016 * w, 0))
    if s == 1: d.z -= 0.0004 * w
    if s == -1: d.z += 0.0004 * w
    return d

key("Jaw_Open", jaw); key("Mouth_O", round_o); key("Mouth_Wide", wide); key("Mouth_Press", press)
print("MOUTH shape keys", [k.name for k in me.shape_keys.key_blocks])

# ---------------------------------------------------------------- export (the rig script's settings)
bpy.ops.object.select_all(action="DESELECT")
for o in (arm, body, low):
    if o: o.select_set(True)
bpy.context.view_layer.objects.active = arm
bpy.ops.export_scene.fbx(
    filepath=OUT, use_selection=True, object_types={"ARMATURE", "MESH"}, use_mesh_modifiers=True,
    mesh_smooth_type="FACE", add_leaf_bones=False, primary_bone_axis="Y", secondary_bone_axis="X",
    armature_nodetype="NULL", bake_anim=False, path_mode="STRIP", embed_textures=False,
    apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y", use_armature_deform_only=True)
print("MOUTH wrote", OUT)

# ---------------------------------------------------------------- preview: front + three-quarter, each shape
if PREVIEW:
    if low: low.hide_render = True
    mat = bpy.data.materials.new("prev"); mat.use_nodes = True
    nt = mat.node_tree; ti = nt.nodes.new("ShaderNodeTexImage"); ti.image = img
    ti.interpolation = "Closest"
    nt.links.new(ti.outputs[0], nt.nodes["Principled BSDF"].inputs[0])
    body.data.materials.clear(); body.data.materials.append(mat)
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"; sc.display.shading.color_type = "TEXTURE"; sc.display.shading.light = "STUDIO"
    sc.display.shading.show_backface_culling = True      # as Unity draws it
    sc.render.resolution_x = sc.render.resolution_y = 420
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.lens = 120
    look = C + Vector((0, 0, 0.0))
    kb = me.shape_keys.key_blocks
    shots = [("rest", {}), ("aa", {"Jaw_Open": 1}), ("oo", {"Mouth_O": 1, "Jaw_Open": 0.25}), ("ee", {"Mouth_Wide": 1, "Jaw_Open": 0.2}), ("mm", {"Mouth_Press": 1})]
    for view, yaw in (("f", 0), ("q", 38)):
        for nm, vals in shots:
            for k in kb[1:]: k.value = vals.get(k.name, 0.0)
            d = Vector((math.sin(math.radians(yaw)), -math.cos(math.radians(yaw)), 0.12)).normalized() * 0.42
            cam.location = look + d
            cam.rotation_euler = (look - cam.location).to_track_quat("-Z", "Y").to_euler()
            sc.render.filepath = f"{PREVIEW}_{view}_{nm}.png"
            bpy.ops.render.render(write_still=True)
    print("MOUTH previews", PREVIEW)
