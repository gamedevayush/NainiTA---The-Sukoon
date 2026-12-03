"""Lanes and steps up the hillsides to the houses that no road reaches (owner, 3 Dec 2026: "mall road ke upper road ke
upar jo terrain hai till peak..usme bhi roads realistics krdo...same thandi sadak ke upr"; earlier: "houses joined to
roads", "exstiing ko disturb na krna").

OpenStreetMap maps only ~157 roads in the map box (Mall Road, Snowview Road, Thandi Sadak, a few residential ones); the
houses come from satellite footprints (Overture / Google Open Buildings). So on the hill above Upper Mall half of the
1035 houses stood 60 m or more from any road, above Thandi Sadak 286 of 372 more than 30 m: the lanes and stairs that
reach them in the town are under the trees and in no map. This draws them the way they grow on a hill town: from every
such house's door the cheapest way down to a road, over the real slope (heightmap.bytes): a cement lane where the climb
is gentle, a stone stair where it is steep (a stair costs more per metre, a lane far more as it steepens), never through
a house. One shortest-path tree from all the roads at once, so the ways of neighbouring houses run together into one lane
that branches, as they do. Width by how many houses a lane serves.

Writes Assets/Nainital/Data/extra_roads.json ({"roads": [{name, kind, width, pts}]}, kinds "footway" (a lane) and
"steps"), which WorldBuilder adds to the map's roads (nothing of world.json changes), and a preview image.

usage: Tools/.venv/Scripts/python.exe -I Tools/roads/hill_lanes.py [preview.png]
"""
import heapq, json, math, os, sys
import numpy as np

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
W = json.load(open(os.path.join(ROOT, "Assets", "Nainital", "Data", "world.json"), encoding="utf-8"))
OUT = os.path.join(ROOT, "Assets", "Nainital", "Data", "extra_roads.json")
META = W["meta"]
NH = META["res"]
HM = np.fromfile(os.path.join(ROOT, "Assets", "Nainital", "Data", "heightmap.bytes"), dtype="<u2").reshape(NH, NH).astype(np.float32) / 65535.0 * (META["hMax"] - META["hMin"])
HX0, HZ0, HS = META["mapCx"] - META["sizeM"] / 2, META["mapCz"] - META["sizeM"] / 2, META["sizeM"] / (NH - 1)

# the two hillsides (local metres, x east, z north): above Upper Mall up to Snow View, above Thandi Sadak (Ayarpatta)
REGIONS = {
    "above Upper Mall": [(87, 115), (866, -1047), (1320, -1047), (1320, 960), (-40, 960), (-40, 300)],
    "above Thandi Sadak": [(-97, -173), (501, -989), (520, -1380), (-780, -1380), (-780, -150)],
}
CELL = 2.0            # grid, metres
FAR = 14.0            # a house this far (or more) from any road gets a way
CLEAR = 1.4           # lanes keep this far from a house wall
LANE_MAX = 0.30       # grade at which a lane gives way to steps


def in_poly(poly, x, z):
    c = False
    for (ax, az), (bx, bz) in zip(poly, poly[1:] + poly[:1]):
        if (az > z) != (bz > z) and x < ax + (z - az) * (bx - ax) / (bz - az):
            c = not c
    return c


def height(x, z):
    fx, fz = (x - HX0) / HS, (z - HZ0) / HS
    j, i = np.clip(np.floor(fx).astype(int), 0, NH - 2), np.clip(np.floor(fz).astype(int), 0, NH - 2)
    tx, tz = fx - j, fz - i
    a = HM[i, j] * (1 - tx) + HM[i, j + 1] * tx
    b = HM[i + 1, j] * (1 - tx) + HM[i + 1, j + 1] * tx
    return a * (1 - tz) + b * tz


def rect(h):
    x, z, w, d, yaw = h[:5]
    a = math.radians(yaw)
    r = np.array([math.cos(a), -math.sin(a)])
    f = np.array([math.sin(a), math.cos(a)])
    return np.array([x, z]), r, f, w / 2, d / 2


def run(name, poly):
    xs = [p[0] for p in poly]; zs = [p[1] for p in poly]
    x0, x1, z0, z1 = min(xs) - 80, max(xs) + 80, min(zs) - 80, max(zs) + 80
    nx, nz = int((x1 - x0) / CELL) + 1, int((z1 - z0) / CELL) + 1
    gx = x0 + np.arange(nx) * CELL
    gz = z0 + np.arange(nz) * CELL
    GX, GZ = np.meshgrid(gx, gz)
    Hc = height(GX, GZ)
    blocked = np.zeros((nz, nx), bool)
    from PIL import Image, ImageDraw

    def mask(polys):
        """Cells inside any of the polygons (rasterised: row i = z0 + i * CELL)."""
        im = Image.new("L", (nx, nz), 0)
        dr = ImageDraw.Draw(im)
        for pl in polys:
            dr.polygon([((x - x0) / CELL, (z - z0) / CELL) for x, z in pl], fill=255)
        return np.asarray(im) > 0
    lp = W["lake"]["pts"]
    lake_mask = mask([[(lp[i], lp[i + 1]) for i in range(0, len(lp) - 1, 2)]])
    # buildings: rectangles and polygons, grown by CLEAR
    houses = [W["houses"][i:i + 9] for i in range(0, len(W["houses"]) - 8, 9)]
    near = [h for h in houses if x0 - 30 < h[0] < x1 + 30 and z0 - 30 < h[1] < z1 + 30]
    for h in near:
        c, r, f, hw, hd = rect(h)
        ext = math.hypot(hw, hd) + CLEAR + CELL
        j0, j1 = max(0, int((c[0] - ext - x0) / CELL)), min(nx - 1, int((c[0] + ext - x0) / CELL) + 1)
        i0, i1 = max(0, int((c[1] - ext - z0) / CELL)), min(nz - 1, int((c[1] + ext - z0) / CELL) + 1)
        sx, sz = GX[i0:i1 + 1, j0:j1 + 1] - c[0], GZ[i0:i1 + 1, j0:j1 + 1] - c[1]
        lx, lz = sx * r[0] + sz * r[1], sx * f[0] + sz * f[1]
        blocked[i0:i1 + 1, j0:j1 + 1] |= (np.abs(lx) < hw + CLEAR) & (np.abs(lz) < hd + CLEAR)
    osm = []
    for b in W["osmBuildings"]:
        p = b["pts"]
        pts = [(p[i], p[i + 1]) for i in range(0, len(p) - 1, 2)]
        if pts and x0 - 50 < pts[0][0] < x1 + 50 and z0 - 50 < pts[0][1] < z1 + 50:
            osm.append(pts)
    om = mask(osm)
    g = om.copy()
    g[1:, :] |= om[:-1, :]; g[:-1, :] |= om[1:, :]; g[:, 1:] |= om[:, :-1]; g[:, :-1] |= om[:, 1:]   # grown a cell
    blocked |= g
    # roads: the sources (all of them: a lane may join any road or path), and the lake out
    src = np.zeros((nz, nx), bool)
    road_pts = []
    for rd in W["roads"]:
        p = rd["pts"]
        for k in range(0, len(p) - 2, 2):
            ax, az, bx, bz = p[k], p[k + 1], p[k + 2], p[k + 3]
            n = max(1, int(math.hypot(bx - ax, bz - az) / 1.0))
            for t in range(n + 1):
                x, z = ax + (bx - ax) * t / n, az + (bz - az) * t / n
                road_pts.append((x, z))
                j, i = int(round((x - x0) / CELL)), int(round((z - z0) / CELL))
                if 0 <= i < nz and 0 <= j < nx:
                    src[i, j] = True
    road_pts = np.array(road_pts)
    # inside the hillside only (with a margin to reach its roads)
    inside = mask([poly])
    from_edge = inside.copy()
    for _ in range(int(25 / CELL)):   # grow by 25 m
        g = from_edge.copy()
        g[1:, :] |= from_edge[:-1, :]; g[:-1, :] |= from_edge[1:, :]; g[:, 1:] |= from_edge[:, :-1]; g[:, :-1] |= from_edge[:, 1:]
        from_edge = g
    ok = from_edge & ~blocked
    ok |= src
    ok &= ~lake_mask
    # The network grows a house at a time, nearest the roads first: from each door the cheapest way to the network as it
    # stands (the roads, and the lanes already laid), so later houses join the lanes of earlier ones and the ways merge
    # into lanes that branch; going beside a lane is cheaper still, so two never run side by side.
    INF = 1e18
    Hf = Hc.ravel(); okf = ok.ravel()
    net = src.ravel().copy()
    near_net = np.zeros(nz * nx, bool)
    down = np.full(nz * nx, -1, np.int64)        # the next cell towards the road, for a lane cell
    load = np.zeros(nz * nx, np.int32)
    nbr = [(-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1)]

    def step_cost(u, v, d):
        g = abs(Hf[v] - Hf[u]) / d
        if g > 1.0:
            return INF
        lane = d * (1.0 + (g / 0.17) ** 2) if g <= LANE_MAX else INF
        c = min(lane, d * (2.4 + 2.0 * g))
        return c * (0.6 if near_net[v] else 1.0)

    def mark_near(cells):
        for u in cells:
            ui, uj = divmod(u, nx)
            for di in range(-2, 3):
                for dj in range(-2, 3):
                    vi, vj = ui + di, uj + dj
                    if 0 <= vi < nz and 0 <= vj < nx:
                        near_net[vi * nx + vj] = True

    def route(start):
        dist = {start: 0.0}
        prev = {}
        heap = [(0.0, start)]
        seen = 0
        while heap:
            dcur, u = heapq.heappop(heap)
            if dcur > dist.get(u, INF):
                continue
            if net[u]:
                path = [u]
                while path[-1] != start:
                    path.append(prev[path[-1]])
                return path[::-1]          # door ... network
            seen += 1
            if seen > 150000:
                return None
            ui, uj = divmod(u, nx)
            for di, dj in nbr:
                vi, vj = ui + di, uj + dj
                if vi < 0 or vj < 0 or vi >= nz or vj >= nx:
                    continue
                v = vi * nx + vj
                if not okf[v] and not net[v]:
                    continue
                nd = dcur + step_cost(u, v, CELL * (1.4142 if di and dj else 1.0))
                if nd < dist.get(v, INF):
                    dist[v] = nd
                    prev[v] = u
                    heapq.heappush(heap, (nd, v))
        return None

    todo = []
    for h in houses:
        if not in_poly(poly, h[0], h[1]):
            continue
        c, r, f, hw, hd = rect(h)
        dmin = np.min(np.hypot(road_pts[:, 0] - c[0], road_pts[:, 1] - c[1])) if len(road_pts) else 1e9
        if dmin >= FAR:
            todo.append((dmin, h))
    todo.sort(key=lambda t: t[0])
    paths = []
    served = 0
    for _, h in todo:
        c, r, f, hw, hd = rect(h)
        doors = []
        for side in (f * (hd + CLEAR + 0.6), -f * (hd + CLEAR + 0.6), r * (hw + CLEAR + 0.6), -r * (hw + CLEAR + 0.6)):
            q = c + side
            j, i = int(round((q[0] - x0) / CELL)), int(round((q[1] - z0) / CELL))
            if 0 <= i < nz and 0 <= j < nx and okf[i * nx + j]:
                doors.append(i * nx + j)
        best = None
        for dcell in doors[:2]:            # the front, else the back
            p = route(dcell)
            if p is not None and (best is None or len(p) < len(best)):
                best = p
            if best is not None:
                break
        if best is None:
            continue
        served += 1
        for a, b in zip(best, best[1:]):
            if not net[a]:
                net[a] = True
                down[a] = b
        mark_near(best)
        # the load (houses served) down this way and on down the lanes to the road
        u = best[0]
        guard = 0
        while u >= 0 and not (src.ravel()[u]) and guard < 100000:
            load[u] += 1
            u = int(down[u])
            guard += 1
        paths.append(best)

    def xyz(u):
        i, j = divmod(u, nx)
        return (float(gx[j]), float(gz[i]), float(Hf[u]))
    lines = [(p, int(max(load[u] for u in p[:-1]) if len(p) > 1 else 1)) for p in paths]
    return lines, xyz, served, len([h for h in houses if in_poly(poly, h[0], h[1])])


def rdp(pts, eps):
    if len(pts) < 3:
        return pts
    a, b = np.array(pts[0][:2]), np.array(pts[-1][:2])
    ab = b - a
    L = np.hypot(*ab) or 1e-9
    dmax, k = 0.0, 0
    for i in range(1, len(pts) - 1):
        p = np.array(pts[i][:2])
        d = abs(ab[0] * (a[1] - p[1]) - ab[1] * (a[0] - p[0])) / L
        if d > dmax:
            dmax, k = d, i
    if dmax > eps:
        return rdp(pts[:k + 1], eps)[:-1] + rdp(pts[k:], eps)
    return [pts[0], pts[-1]]


def smooth(pts, n=2):
    p = np.array(pts, float)
    for _ in range(n):
        q = p.copy()
        q[1:-1] = (p[:-2] + 2 * p[1:-1] + p[2:]) / 4
        p = q
    return [tuple(v) for v in p]


def main():
    out = []
    stats = []
    for name, poly in REGIONS.items():
        lines, xyz, served, total = run(name, poly)
        n_lane = n_steps = 0
        L_lane = L_steps = 0.0
        for chain, load in lines:
            pts = smooth([xyz(u) for u in chain], 2)
            pts = rdp(pts, 0.8)
            # dense again (every ~2 m) to split by grade
            dense = []
            for a, b in zip(pts, pts[1:]):
                seg = math.hypot(b[0] - a[0], b[1] - a[1])
                k = max(1, int(seg / 2.0))
                for t in range(k):
                    dense.append(tuple(a[m] + (b[m] - a[m]) * t / k for m in range(3)))
            dense.append(pts[-1])
            if len(dense) < 2:
                continue
            # grade per point (over +-3 m), runs of lane / steps; a run shorter than 6 m joins its neighbour
            g = []
            for i in range(len(dense)):
                a, b = dense[max(0, i - 2)], dense[min(len(dense) - 1, i + 2)]
                g.append(abs(b[2] - a[2]) / max(0.5, math.hypot(b[0] - a[0], b[1] - a[1])))
            kind = ["steps" if v > LANE_MAX else "footway" for v in g]
            runs = []
            for i, k in enumerate(kind):
                if runs and runs[-1][0] == k:
                    runs[-1][1].append(i)
                else:
                    runs.append([k, [i]])
            changed = True
            while changed and len(runs) > 1:
                changed = False
                for ri, (k, idx) in enumerate(runs):
                    seglen = sum(math.hypot(dense[idx[m + 1]][0] - dense[idx[m]][0], dense[idx[m + 1]][1] - dense[idx[m]][1]) for m in range(len(idx) - 1))
                    if seglen < 6.0:
                        o = ri - 1 if ri > 0 else ri + 1
                        runs[o][1] = sorted(runs[o][1] + idx)
                        del runs[ri]
                        changed = True
                        break
            for k, idx in runs:
                i0, i1 = max(0, idx[0] - 1) if idx[0] > 0 else 0, idx[-1]
                seg = dense[i0:i1 + 1]
                if len(seg) < 2:
                    continue
                seg = rdp(seg, 0.4)
                width = (2.6 if load >= 30 else 2.0 if load >= 8 else 1.5) if k == "footway" else (2.0 if load >= 20 else 1.6)
                flat = []
                for p in seg:
                    flat += [round(p[0], 2), round(p[1], 2)]
                Lseg = sum(math.hypot(b[0] - a[0], b[1] - a[1]) for a, b in zip(seg, seg[1:]))
                if Lseg < 1.0:
                    continue
                out.append({"name": "", "kind": k, "width": width, "pts": flat, "area": name, "serves": load})
                if k == "steps":
                    n_steps += 1; L_steps += Lseg
                else:
                    n_lane += 1; L_lane += Lseg
        stats.append(f"{name}: {served} of {total} houses given a way; {n_lane} lanes {L_lane:.0f} m, {n_steps} stairs {L_steps:.0f} m")
    json.dump({"source": "Tools/roads/hill_lanes.py (generated: lanes and steps to the houses no mapped road reaches)", "roads": out},
              open(OUT, "w", encoding="utf-8"))
    print("\n".join(stats))
    print("->", OUT, len(out), "ways")
    if len(sys.argv) > 1:
        preview(out, sys.argv[1])


def preview(ways, path):
    from PIL import Image, ImageDraw
    x0, x1, z0, z1 = -800, 1350, -1400, 980
    s = 1.0
    w, h = int((x1 - x0) / s), int((z1 - z0) / s)
    gx = x0 + (np.arange(w) + 0.5) * s
    gz = z1 - (np.arange(h) + 0.5) * s
    GX, GZ = np.meshgrid(gx, gz)
    Hc = height(GX, GZ)
    dx = np.gradient(Hc, axis=1); dz = np.gradient(Hc, axis=0)
    shade = np.clip(0.6 + (dx * -0.7 + dz * 0.7) * 0.8, 0.15, 1.0)
    img = Image.fromarray((np.dstack([shade * 150, shade * 165, shade * 140])).astype(np.uint8))
    d = ImageDraw.Draw(img)
    P = lambda x, z: ((x - x0) / s, (z1 - z) / s)
    for hh in [W["houses"][i:i + 9] for i in range(0, len(W["houses"]) - 8, 9)]:
        if x0 < hh[0] < x1 and z0 < hh[1] < z1:
            c, r, f, hw, hd = rect(hh)
            d.polygon([P(*(c + r * a * hw + f * b * hd)) for a, b in ((1, 1), (-1, 1), (-1, -1), (1, -1))], fill=(200, 190, 170), outline=(90, 80, 70))
    for rd in W["roads"]:
        p = rd["pts"]
        d.line([P(p[i], p[i + 1]) for i in range(0, len(p), 2)], fill=(40, 40, 40), width=max(2, int(rd["width"] / s)))
    for wy in ways:
        p = wy["pts"]
        col = (230, 120, 20) if wy["kind"] == "footway" else (220, 30, 160)
        d.line([P(p[i], p[i + 1]) for i in range(0, len(p), 2)], fill=col, width=max(1, int(wy["width"] / s)))
    img.save(path)
    print("preview ->", path)


if __name__ == "__main__":
    main()
