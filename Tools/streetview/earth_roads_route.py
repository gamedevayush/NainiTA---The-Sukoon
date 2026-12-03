"""Sample points along the game's earth roads (path / track / bridleway of world.json) for sv.js: every ~250 m, with
the road's heading so a pano's "R" view looks along the road (forward) and "L" back. Reference only (owner, 3 Dec
2026: "kuch highways ko kaccha road krdiya..street view me dekho ki weidth or material kya hai").

usage: python -I Tools/streetview/earth_roads_route.py out_route.json
"""
import json, math, os, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
sys.path.insert(0, os.path.join(ROOT, "Tools"))
W = json.load(open(os.path.join(ROOT, "Assets", "Nainital", "Data", "world.json"), encoding="utf-8"))
LAT0, LON0 = 29.3905, 79.4550
MLAT = 110860.0
MLON = 111320.0 * math.cos(math.radians(LAT0))
ROADS = {7: "naini_peak_trail", 88: "bridleway", 17: "track", 117: "south_path"}
STEP = 250.0

samples = []
for idx, name in ROADS.items():
    r = W["roads"][idx]
    p = r["pts"]
    pts = [(p[i], p[i + 1]) for i in range(0, len(p) - 1, 2)]
    run, nxt = 0.0, 0.0
    for (ax, az), (bx, bz) in zip(pts, pts[1:]):
        seg = math.hypot(bx - ax, bz - az)
        while nxt <= run + seg and seg > 0:
            t = (nxt - run) / seg
            x, z = ax + (bx - ax) * t, az + (bz - az) * t
            heading = math.degrees(math.atan2(bx - ax, bz - az)) % 360   # compass, 0 = north
            samples.append({"lat": LAT0 + z / MLAT, "lng": LON0 + x / MLON, "yaw": (heading - 90) % 360,
                            "road": name, "idx": idx, "at": round(nxt), "x": round(x, 1), "z": round(z, 1),
                            "kind": r["kind"], "width": r["width"]})
            nxt += STEP
        run += seg
json.dump({"samples": samples}, open(sys.argv[1], "w"), indent=1)
print(len(samples), "samples ->", sys.argv[1])
