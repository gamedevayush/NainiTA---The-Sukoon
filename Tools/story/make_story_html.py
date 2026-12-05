# Builds docs/story_missions.html: every story mission with its place, what the player does, hours, characters and the
# full dialogue (Hindi / Hinglish / English, mood, the draft voice to play), plus a characters page (role, voice, lines).
# Pick a mission, write notes / a status (kept in the browser), copy a ready brief for Claude.
# usage: python Tools/story/make_story_html.py   (re-run after any change to the scenes, cast or Chapter*.cs)
import json, os, re, glob, html
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
SC = os.path.join(ROOT, "Tools", "story", "scenes")
CS = os.path.join(ROOT, "Assets", "Nainital", "Scripts", "Runtime", "Story")
OUT = os.path.join(ROOT, "docs", "story_missions.html")

def jload(p): return json.load(open(p, encoding="utf-8"))
cast = jload(os.path.join(ROOT, "Tools", "story", "cast.json"))
scenes = {os.path.basename(p)[:-5]: jload(p) for p in glob.glob(os.path.join(SC, "*.json"))}

# ---- lines of every scene file, in voice order (compact rows first, then steps) - same numbering as build_story.py
actors = {}
def tags(act):
    return ", ".join(re.findall(r"\[([^\]]+)\]", act or ""))
lines = {}
for sid, s in scenes.items():
    for a in s.get("actors", []):
        a2 = actors.setdefault(a["name"], {"name": a["name"], "en": a.get("nameEn", a.get("nameKey")), "hi": a.get("nameHi", ""),
                                            "color": a.get("color", "#aaa"), "look": a.get("look", "")})
        if a.get("nameHi") and not a2["hi"]: a2["hi"] = a["nameHi"]
    rows = []
    for r in s.get("lines", []) or []:
        name, who, mood, hi, key, en = r
        rows.append({"id": name, "who": who, "mood": mood, "hi": hi, "key": key, "en": en})
    for st in s.get("steps", []):
        if st.get("op") == "say":
            rows.append({"id": "", "who": st.get("who", ""), "mood": tags(st.get("act")), "hi": st.get("hi", ""), "key": st.get("key", ""),
                         "en": st.get("en", ""), "none": st.get("voice") == "none"})
        elif st.get("op") in ("choice", "ask") and st.get("opts"):
            rows.append({"id": "", "who": "CHOICE", "mood": "", "hi": " / ".join(o.get("hi", "") for o in st["opts"]),
                         "key": " / ".join(o.get("key", "") for o in st["opts"]), "en": " / ".join(o.get("en", "") for o in st["opts"]), "none": True})
    n = 0
    for r in rows:
        w = "nikhil" if r["who"] == "player" else r["who"]
        if w and w != "CHOICE" and not r.get("none") and r["hi"] and w in cast:
            n += 1
            rel = f"Voices/Story/{sid}/{n:02d}.mp3"
            if os.path.exists(os.path.join(ROOT, "Assets", "Resources", rel.replace("/", os.sep))):
                r["audio"] = "../Assets/Resources/" + rel
        r["scene"] = sid
    lines[sid] = rows

# ---- missions
def mid(s):  # s4_1 -> 4.1, s2_G -> 2.G, s0_0b -> 0.0b
    return s[1:].replace("_", ".")
EARLY = [  # chapters 0-2: mission, title, scene files, where, what
    ("s0_0", "The Last Trip", ["c0_0_trip"], "Mall Road, family trip", "Last evening with Mummy and Papa before the accident (prologue)"),
    ("s0_0b", "Sirens", ["c0_0b_sirens"], "In the ambulance", "Cutscene: Nikhil calls for his parents"),
    ("s0_0c", "Waking Up", ["c0_0c_hospital"], "BD Pandey Hospital", "Wakes up; the nurse and the doctor"),
    ("s0_1", "A New Start", ["c0_1_newstart"], "Nainital", "Alone in the town, the new start begins"),
    ("s0_2", "A Roof Over My Head", ["c0_2_uncle", "c0_2_ride", "c0_2_house"], "The lake, Uncle's bike, the house", "Meets Uncle by the lake, rides behind him, gets the room (landlord)"),
    ("s1_1", "Rooms for Tourists", ["c1_sharma", "c1_tourists"], "Sharma ji's hotel (Jheel)", "Brings tourists to hotels for commission (Rs 500); repeat tourist job"),
    ("s1_2", "Wheels for Hire", ["c1_bunty"], "Bunty's rental, near the station", "Rents scooties to customers for Bunty (Rs 300); repeat rental job"),
    ("s1_3", "Paperwork", ["c1_rto"], "ARTO office", "Token queue, Babu ji, licence fees (Rs 600)"),
    ("s1_4", "Car Test", ["c1_test"], "Driving test track", "Car driving test with the examiner"),
    ("s1_5", "Scooty Test", ["c1_test"], "Driving test track", "Scooty driving test with the examiner"),
    ("s2_1", "Sightseeing Rounds", ["c2_tour"], "Hotel to the sights", "Petrol pump, picks tourists from the road, tour stops, payment"),
    ("s2_2", "Fun at Tower 360", ["c2_park"], "Tower 360 park", "Go-kart race and bumping cars"),
]
missions = []
for i, (s, t, files, where, what) in enumerate(EARLY):
    ls = [dict(r) for f in files if f in lines for r in lines[f]]
    missions.append({"id": s, "num": mid(s), "title": t, "where": where, "what": what, "lines": ls, "files": files, "ch": int(s[1])})

# STORY.md table for 2.G - 10.4 (where / what)
table = {}
story_md = open(os.path.join(ROOT, "docs", "STORY.md"), encoding="utf-8").read()
for m in re.finditer(r"^\| (\d+\.\w+) ([^|]+?) \| ([^|]+?) \| ([^|]+?) \|$", story_md, re.M):
    table[m.group(1)] = (m.group(3).strip(), m.group(4).strip())

CH = [("Chapter3.cs", ["c3"]), ("Chapter4.cs", ["c4"]), ("Chapter5.cs", ["c5"]), ("Chapter6.cs", ["c6"]), ("Chapter6b.cs", ["c6b"]),
      ("Chapter7.cs", ["c7"]), ("Chapter8.cs", ["c8"]), ("Chapter9.cs", ["c9"]), ("Chapter10.cs", ["c10", "c10b"])]
for csf, files in CH:
    src = open(os.path.join(CS, csf), encoding="utf-8").read()
    byid = {}
    for f in files:
        for r in lines.get(f, []):
            if r["id"]: byid.setdefault(r["id"], r)
    cur = None; got = {}; order = []; meta = {}
    for ln in src.splitlines():
        m = re.search(r'StoryKit\.New\("(\w+)",\s*"([^"]+)",[^"]*"([^"]*)",\s*"([^"]*)"', ln)
        if m:
            cur = m.group(1); order.append(cur); got.setdefault(cur, [])
            meta[cur] = {"title": m.group(2), "intro": m.group(3), "outro": m.group(4)}
        h = re.search(r'StoryKit\.Hours\("(\w+)",\s*([\d.]+)f?,\s*([\d.]+)f?', ln)
        if h: meta.setdefault(h.group(1), {})["hours"] = (float(h.group(2)), float(h.group(3)))
        ho = re.search(r'StoryKit\.Host\("(\w+)",\s*\w+,\s*"(\w+)"', ln)
        if ho: meta.setdefault(ho.group(1), {})["host"] = ho.group(2)
        target = cur
        c = re.search(r'StoryKit\.Call\("(\w+)"', ln)
        if c: target = c.group(1)   # the call after a mission belongs to that mission
        for q in re.findall(r'"([A-Za-z_]+\d*\w*)"', ln):
            if q in byid and target:
                if q not in {x["id"] for v in got.values() for x in v}:
                    got.setdefault(target, []).append(byid[q])
    used = {x["id"] for v in got.values() for x in v}
    for f in files:   # lines the scan did not place (helpers): keep them, on the chapter's first mission
        rest = [r for r in lines.get(f, []) if r["id"] and r["id"] not in used]
        if rest and order: got[order[0]].extend(dict(r, unplaced=True) for r in rest)
    for s in order:
        num = mid(s); md = meta.get(s, {})
        where, what = table.get(num, ("", ""))
        missions.append({"id": s, "num": num, "title": md.get("title", s), "where": where, "what": what, "intro": md.get("intro", ""),
                         "outro": md.get("outro", ""), "hours": md.get("hours"), "host": md.get("host"), "lines": got.get(s, []),
                         "files": files, "ch": int(re.match(r"s(\d+)", s).group(1))})
mh = open(glob.glob(os.path.join(ROOT, "Assets", "**", "MissionHours.cs"), recursive=True)[0], encoding="utf-8").read()
for s, a, b in re.findall(r'\["(\w+)"\]\s*=\s*new Window \{ from = ([\d.]+)f, to = ([\d.]+)f', mh):
    for m in missions:
        if m["id"] == s and not m.get("hours"): m["hours"] = (float(a), float(b))
for m in missions:
    for r in m["lines"]:
        if r["who"] == "player": r["who"] = "nikhil"
calls = {"id": "calls", "num": "-", "title": "Calls between missions (ch. 0-2)", "where": "Phone", "what": "~10 s after a mission a call says where the next one is",
         "lines": lines.get("c1_calls", []), "files": ["c1_calls"], "ch": 1}
missions.append(calls)

# ---- characters
ROLE = {
    "nikhil": "The player. Lost his parents in the accident (prologue); starts again alone in Nainital.",
    "player": "The player (Nikhil).", "uncle": "Kind old man by the lake who takes Nikhil in; his guide all through the story.",
    "papa": "Nikhil's father (prologue).", "mummy": "Nikhil's mother (prologue).", "nurse": "Hospital nurse (0.0c).", "doctor": "Hospital doctor (0.0c).",
    "landlord": "Owner of the room Nikhil rents (0.2).", "sharma": "Hotel owner; first job, tourists for commission (1.1), the tour (2.1).",
    "bunty": "Young friend with the scooty rental (1.2); comes back after the tests.", "babu": "Babu ji at the ARTO counter (1.3).",
    "examiner": "Driving test examiner (1.4, 1.5).", "jassi": "Boatman at the ghat; rival first (3.1), then best friend from 3.2 on.",
    "himanshi": "Jassi's girl (4.6, 5.x).", "shreya": "The girl Nikhil keeps seeing (7.1 on); says her name in 10.4.",
}
count = {}; inm = {}
for m in missions:
    for r in m["lines"]:
        w = r["who"] or "(narration)"
        count[w] = count.get(w, 0) + 1
        inm.setdefault(w, [])
        if m["num"] not in inm[w]: inm[w].append(m["num"])
chars = []
for k in sorted(count, key=lambda k: -count[k]):
    if k in ("CHOICE",): continue
    a = actors.get(k, {}); v = cast.get("nikhil" if k == "player" else k, {})
    sample = next((r.get("audio") for m in missions for r in m["lines"] if r["who"] == k and r.get("audio")), None)
    chars.append({"key": k, "en": a.get("en") or k.title(), "hi": a.get("hi", ""), "color": a.get("color", "#9aa"), "look": a.get("look", ""),
                  "role": ROLE.get(k, ""), "voice": (v.get("eleven") or {}).get("name", ""), "edge": (v.get("edge") or {}).get("voice", ""),
                  "lines": count[k], "missions": inm[k], "sample": sample})
colors = {c["key"]: c["color"] for c in chars}; names = {c["key"]: c["en"] for c in chars}
data = {"missions": missions, "chars": chars, "colors": colors, "names": names}
tpl = open(os.path.join(os.path.dirname(__file__), "story_missions.template.html"), encoding="utf-8").read()
open(OUT, "w", encoding="utf-8").write(tpl.replace("/*DATA*/null", json.dumps(data, ensure_ascii=False)))
print("WROTE", OUT, "missions", len(missions), "lines", sum(len(m["lines"]) for m in missions), "characters", len(chars),
      "with audio", sum(1 for m in missions for r in m["lines"] if r.get("audio")))
