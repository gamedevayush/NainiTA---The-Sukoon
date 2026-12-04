"""The missing draft voices (edge-tts, free) of every scene with "draft": true, eight at a time - build_story.py makes them
one after another (4 Dec 2026). Same files and manifest signatures as build_story.py, so it finds nothing left to do after.

Run: python Tools/story/draft_voices.py     then: python Tools/story/build_story.py --no-voice
"""
import asyncio, glob, hashlib, json, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import build_story as bs   # noqa: E402


async def main():
    import edge_tts
    cast = json.load(open(os.path.join(HERE, "cast.json"), encoding="utf-8"))
    manifest = json.load(open(bs.MANIFEST, encoding="utf-8")) if os.path.exists(bs.MANIFEST) else {}
    todo = []
    for path in sorted(glob.glob(os.path.join(bs.SCENES, "*.json"))):
        sc = json.load(open(path, encoding="utf-8"))
        if not sc.get("draft"):
            continue
        bs.expand(sc, os.path.basename(path))
        n = 0
        for st in sc.get("steps", []):
            who = st.get("who", "")
            who = "nikhil" if who == "player" else who
            if st.get("op") != "say" or not who or st.get("voice") == "none" or not st.get("hi"):
                continue
            if who not in cast:
                sys.exit(f"{path}: no voice for '{who}' in cast.json")
            n += 1
            rel = f"Voices/Story/{sc['id']}/{n:02d}"
            mp3 = os.path.join(bs.ROOT, "Assets", "Resources", rel.replace("/", os.sep) + ".mp3")
            sig = hashlib.sha1(json.dumps([st["hi"], cast[who]], ensure_ascii=False).encode("utf-8")).hexdigest()
            if manifest.get(rel) != sig or not os.path.exists(mp3):
                todo.append((rel, mp3, sig, who, st["hi"]))
    print(len(todo), "voices to make", flush=True)
    gate = asyncio.Semaphore(8)
    failed = []

    async def one(rel, mp3, sig, who, text):
        c = cast[who].get("edge", cast[who])
        os.makedirs(os.path.dirname(mp3), exist_ok=True)
        async with gate:
            for attempt in range(4):
                try:
                    await edge_tts.Communicate(text, c["voice"], rate=c.get("rate", "+0%"), pitch=c.get("pitch", "+0Hz")).save(mp3)
                    if os.path.getsize(mp3) > 1000:
                        manifest[rel] = sig
                        return
                except Exception as e:   # the service drops a connection now and then
                    err = e
                await asyncio.sleep(1.5 * (attempt + 1))
            failed.append(rel)
            print("  failed:", rel, err, flush=True)

    await asyncio.gather(*(one(*t) for t in todo))
    with open(bs.MANIFEST, "w", encoding="utf-8", newline="\n") as f:
        json.dump(manifest, f, ensure_ascii=False, indent=1, sort_keys=True)
    print(f"made {len(todo) - len(failed)}, failed {len(failed)}")


if __name__ == "__main__":
    asyncio.run(main())
