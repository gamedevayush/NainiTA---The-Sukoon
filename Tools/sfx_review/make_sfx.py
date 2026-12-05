"""Generate game SFX takes with the ElevenLabs Sound Effects API, process them, build index.html.

Run:  D:\\NainiTA---The-Sukoon\\Tools\\.venv\\Scripts\\python.exe -I make_sfx.py [--process-only]

- Two takes per item: <name>_a.mp3 / <name>_b.mp3 (raw API output), <name>_a.ogg / <name>_b.ogg (processed).
- Existing mp3 files are reused, so a rerun does not spend credits again.
- Stops before a generation if fewer than MIN_LEFT credits would remain.
Output stays in this folder only (nothing goes into Assets/).
"""
import json
import os
import subprocess
import sys
import time
from pathlib import Path

import numpy as np
import requests

HERE = Path(__file__).resolve().parent
FFMPEG = r"C:\Users\Lenovo\AppData\Local\Microsoft\WinGet\Packages\Gyan.FFmpeg_Microsoft.Winget.Source_8wekyb3d8bbwe\ffmpeg-9.0.2-full_build\bin\ffmpeg.exe"
FFPROBE = str(Path(FFMPEG).with_name("ffprobe.exe"))
API = "https://api.elevenlabs.io/v1"
SR = 44100
MIN_LEFT = 12000
SILENCE_DB = -50.0
PROMPT_INFLUENCE = 0.6

# name, target seconds, where it plays, prompt
ITEMS = [
    ("ui_hover", 0.15, "Menu buttons on hover / focus", "very soft short wooden tick with a tiny brass shimmer, subtle UI hover sound"),
    ("ui_select", 0.3, "Menu button press / confirm", "crisp small brass temple bell tap with a soft wooden knock, clean UI confirm click"),
    ("ui_back", 0.3, "Back / cancel / close a menu", "soft low wooden knock with a short downward brass shimmer, UI back sound"),
    ("ui_tab", 0.2, "Switching tabs (pause menu, phone apps)", "light bamboo click, airy, short UI tab switch"),
    ("ui_slider", 0.08, "Settings slider, each step while dragging", "tiny dry wooden tick, very short"),
    ("ui_toggle", 0.25, "Settings toggle on/off", "small manjira cymbal tap, bright and short"),
    ("ui_popup", 0.5, "Dialog / popup appears", "soft whoosh rising into a gentle brass bell ping, dialog appears"),
    ("ui_error", 0.4, "Action not allowed / not enough money", "two muted low wooden knocks, gentle denied sound, not harsh"),
    ("menu_logo", 3.0, "Main menu: EyeCity logo reveal", "Himalayan dawn: a big temple bell strike with a long shimmer, a soft bansuri flute phrase rising, warm reverb, cinematic logo reveal"),
    ("mission_start", 2.5, "Mission title card appears", "cinematic sting: a deep dhol hit and damau roll building into one bright ransingha horn note, Uttarakhand folk, short and bold"),
    ("mission_passed", 3.0, "\"Mission Passed\" screen", "triumphant Kumaoni folk sting: dhol-damau festive rhythm, a bright bansuri flourish, kansa thali bell hit at the end, celebratory"),
    ("mission_failed", 2.0, "\"Mission Failed\" screen", "sad short sting: a low dhol thud, a falling bansuri note, a muted bell fading, disappointment"),
    ("wasted", 3.0, "Player death screen (Wasted)", "slow-motion impact: heavy heartbeat thump, ringing ears, a deep reversed temple bell swelling, then silence"),
    ("busted", 2.0, "Arrested by police screen (Busted)", "police whistle short blast followed by a heavy metal handcuff clink and a low dhol hit"),
    ("money_gain", 0.8, "Cash received / reward", "coins and a small brass bell jingle, bright and happy, cash reward"),
    ("money_spend", 0.6, "Buying something in a shop", "soft coin drop and a short paper rustle, low-key"),
    ("objective", 0.7, "New objective text on the HUD", "soft hudka drum double tap with a light chime, new objective notification"),
    ("checkpoint", 0.6, "Reaching a checkpoint / marker", "warm marimba-like wooden chime, two rising notes, arrival ding"),
    ("notify", 0.5, "Phone message / HUD notification", "short pleasant two-note phone message chime, modern, warm"),
    ("phone_open", 0.4, "Opening the phone", "quick smartphone unlock swoosh with a soft tap"),
    ("phone_close", 0.3, "Closing the phone", "quick reverse swoosh with a soft click"),
    ("timer_tick", 0.15, "Countdown, last seconds (each tick)", "sharp clock tick, dry"),
    ("timer_end", 1.0, "Timer runs out", "tense low brass buzzer with a dhol hit, time up"),
    ("save_done", 0.8, "Game saved", "soft wind chime and a tiny bell, gentle saved confirmation"),
    ("pickup", 0.35, "Picking up an item", "quick soft cloth grab with a small metallic ping"),
    ("unlock", 1.5, "New area / item unlocked, discovery", "magical shimmer, rising bansuri trill and a temple bell ping, discovery"),
    ("ringtone", 8.0, "Incoming phone call (loops)", "a cheerful mobile ringtone melody in Kumaoni folk style: bansuri lead over a light hudka beat, catchy and loopable, clean phone speaker sound"),
]

# Quieter peak for interface / HUD sounds, full level for stings and rewards.
UI_NAMES = {"timer_tick", "phone_open", "phone_close", "pickup", "notify"}


def target_peak_db(name):
    return -6.0 if name.startswith("ui_") or name in UI_NAMES else -1.0


def request_seconds(name, target):
    if name == "ringtone":
        return 9.0  # cut a clean 8 s loop out of it
    return max(0.5, round(target, 2))


def db(x):
    return 20 * np.log10(max(float(x), 1e-10))


# ---------------------------------------------------------------- API
def api_key():
    key = None
    try:
        import winreg
        with winreg.OpenKey(winreg.HKEY_CURRENT_USER, "Environment") as k:
            key = winreg.QueryValueEx(k, "ELEVENLABS_API_KEY")[0]
    except OSError:
        pass
    key = key or os.environ.get("ELEVENLABS_API_KEY")
    if not key:
        sys.exit("ELEVENLABS_API_KEY not set")
    return key


def credits_left(key):
    for wait in (10, 20, 40, 60, 0):
        r = requests.get(f"{API}/user/subscription", headers={"xi-api-key": key}, timeout=30)
        if r.status_code != 429 or not wait:
            break
        time.sleep(wait)
    r.raise_for_status()
    j = r.json()
    return j["character_limit"] - j["character_count"], j["character_count"], j["character_limit"]


def generate(key, prompt, seconds, out_path):
    body = {"text": prompt, "duration_seconds": seconds, "prompt_influence": PROMPT_INFLUENCE}
    for attempt in range(3):
        r = requests.post(f"{API}/sound-generation", headers={"xi-api-key": key, "Content-Type": "application/json"},
                          json=body, timeout=180)
        if r.status_code == 200 and len(r.content) > 1000:
            out_path.write_bytes(r.content)
            return
        if r.status_code in (429, 500, 502, 503, 504):
            time.sleep(5 * (attempt + 1))
            continue
        raise RuntimeError(f"sound-generation failed: HTTP {r.status_code} {r.text[:300]}")
    raise RuntimeError("sound-generation failed after retries")


# ---------------------------------------------------------------- audio
def decode(path):
    """Decode at the file's own channel count (ffmpeg's mono->stereo upmix would lower it 3 dB),
    then return stereo (mono is duplicated)."""
    ch = int(subprocess.run([FFPROBE, "-v", "error", "-select_streams", "a:0", "-show_entries", "stream=channels",
                             "-of", "csv=p=0", str(path)], capture_output=True, text=True, check=True).stdout.strip())
    p = subprocess.run([FFMPEG, "-v", "error", "-i", str(path), "-f", "f32le", "-acodec", "pcm_f32le",
                        "-ar", str(SR), "pipe:1"], capture_output=True, check=True)
    x = np.frombuffer(p.stdout, dtype=np.float32).reshape(-1, ch).astype(np.float64)
    if ch == 1:
        x = np.repeat(x, 2, axis=1)
    return x[:, :2]


def encode_ogg(x, path):
    mono = np.max(np.abs(x[:, 0] - x[:, 1])) < 1e-4
    data = (x[:, :1] if mono else x).astype(np.float32)
    subprocess.run([FFMPEG, "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "1" if mono else "2",
                    "-i", "pipe:0", "-c:a", "libvorbis", "-q:a", "5", str(path)],
                   input=data.tobytes(), check=True)
    return "mono" if mono else "stereo"


def stats(x):
    if len(x) == 0:
        return {"len": 0.0, "peak": -200.0, "rms": -200.0}
    return {"len": round(len(x) / SR, 3), "peak": round(db(np.max(np.abs(x))), 1),
            "rms": round(db(np.sqrt(np.mean(x ** 2))), 1)}


def window_rms_db(x):
    return db(np.sqrt(np.mean(x ** 2))) if len(x) else -200.0


def fade(n, kind):
    t = np.linspace(0.0, 1.0, n) if n > 1 else np.ones(1)
    curve = np.sin(t * np.pi / 2) ** 2  # smooth (raised-cosine) fade
    return curve if kind == "in" else curve[::-1]


def process(name, target, mp3, ogg):
    raw = decode(mp3)
    info = {"raw": stats(raw), "flags": []}
    env = np.max(np.abs(raw), axis=1)
    thr = 10 ** (SILENCE_DB / 20)
    loud = np.nonzero(env > thr)[0]
    if len(loud) == 0:
        info["flags"].append("all silent")
        info["bad"] = True
        return info
    start = max(0, loud[0] - int(0.003 * SR))  # keep 3 ms before the onset
    end_nat = min(len(raw), loud[-1] + int(0.02 * SR))
    x = raw[start:end_nat].copy()
    info["lead_trim"] = round(start / SR, 3)
    info["natural_len"] = round(len(x) / SR, 3)
    active = stats(x)
    info["active_rms"] = active["rms"]
    n_target = int(round(target * SR))

    if name == "ringtone":
        if len(x) < n_target:
            info["flags"].append(f"only {len(x)/SR:.2f}s of sound for an 8 s loop")
        # choose the 8 s window (within the spare second) whose first and last 0.25 s are closest in level,
        # so the loop seam does not jump in loudness
        w = int(0.25 * SR)
        best = (1e9, 0)
        for off in range(0, max(1, len(x) - n_target + 1), int(0.01 * SR)):
            seg = x[off:off + n_target]
            d = abs(window_rms_db(seg[:w]) - window_rms_db(seg[-w:]))
            best = min(best, (d, off))
        off = best[1]
        x = x[off:off + n_target].copy()
        info["loop_offset"] = round(off / SR, 2)
        nin, nout = int(0.01 * SR), int(0.03 * SR)
        x[:nin] *= fade(nin, "in")[:, None]
        x[-nout:] *= fade(nout, "out")[:, None]
        info["fade_out_ms"] = 30
        head = window_rms_db(x[nin:w])
        tail = window_rms_db(x[-w:-nout])
        mid = window_rms_db(x)
        info["loop_head_tail_rms"] = [round(head, 1), round(tail, 1)]
        if abs(head - tail) > 4 or tail < mid - 10 or head < mid - 10:
            info["flags"].append(f"loop seam level jump (head {head:.1f}, tail {tail:.1f}, whole {mid:.1f} dB)")
    elif len(x) > int(n_target * 1.1):
        # cut at the target, fade the tail; if it is still ringing loud at the cut, fade it longer
        pk = int(np.argmax(np.max(np.abs(x), axis=1)))
        if pk > n_target * 0.9 and db(np.max(np.abs(x[:n_target]))) < db(np.max(np.abs(x))) - 6:
            # the main hit comes after the target length (e.g. a swoosh into a click):
            # move the window so it ends a little after the hit instead of cutting the hit off
            end = min(len(x), pk + int(0.3 * n_target))
            s0 = max(0, end - n_target)
            x = x[s0:end].copy()
            nin = min(len(x), int(0.015 * SR))
            x[:nin] *= fade(nin, "in")[:, None]
            info["window_start"] = round(s0 / SR, 3)
            info["flags"].append(f"main hit was after {target}s; kept {s0/SR:.2f}-{end/SR:.2f}s of the sound")
        else:
            x = x[:n_target]
            nin = min(len(x), int(0.003 * SR))
            x[:nin] *= fade(nin, "in")[:, None]
        nout = int(np.clip(0.2 * target, 0.02, 0.08) * SR)
        ring = window_rms_db(x[-int(min(0.1, target / 3) * SR):]) - window_rms_db(x)
        if ring > -12:  # still loud near the cut: a ringing bell / tail
            nout = max(nout, int(np.clip(0.25 * target, 0.02, 0.6) * SR))
        nout = min(nout, len(x))
        x[-nout:] *= fade(nout, "out")[:, None]
        info["fade_out_ms"] = round(nout / SR * 1000)
        info["cut"] = True
    else:
        nin = min(len(x), int(0.003 * SR))  # a few ms so the trimmed start never clicks
        x[:nin] *= fade(nin, "in")[:, None]
        nout = min(len(x), int(0.02 * SR))
        x[-nout:] *= fade(nout, "out")[:, None]
        info["fade_out_ms"] = round(nout / SR * 1000)
        info["cut"] = False

    peak = np.max(np.abs(x))
    gain_db = target_peak_db(name) - db(peak)
    info["gain_db"] = round(gain_db, 1)
    x *= 10 ** (gain_db / 20)
    info["channels"] = encode_ogg(x, ogg)
    info["out"] = stats(decode(ogg))  # measure what was actually written

    # checks
    bad = False
    if active["rms"] < -45 or active["peak"] < -30:
        info["flags"].append(f"near-silent (raw active RMS {active['rms']} dB, peak {active['peak']} dB)")
        bad = True
    if target >= 0.5 and info["natural_len"] < 0.5 * target:
        info["flags"].append(f"too short: {info['natural_len']}s of sound for {target}s target")
        bad = True
    if gain_db > 20:
        info["flags"].append(f"boosted {gain_db:.1f} dB (quiet source, noise may be audible)")
    if info["out"]["peak"] > -0.3:
        info["flags"].append(f"output peak {info['out']['peak']} dBFS (near clipping)")
    if abs(info["out"]["len"] - target) > max(0.1, 0.25 * target) and not bad:
        info["flags"].append(f"length {info['out']['len']}s vs target {target}s")
    info["bad"] = bad
    return info


# ---------------------------------------------------------------- main
def main():
    process_only = "--process-only" in sys.argv
    results_path = HERE / "results.json"
    results = json.loads(results_path.read_text(encoding="utf-8")) if results_path.exists() else {}
    key = None if process_only else api_key()
    log = results.setdefault("_log", {})
    if not process_only:
        left, used, limit = credits_left(key)
        log.setdefault("credits_before", {"left": left, "used": used, "limit": limit})
        print(f"credits left {left} (used {used} / {limit})")
    stopped = None
    cost_per_sec = 40.0  # conservative guess for the local estimate
    gens = 0
    if process_only:
        left = 0  # not used without generation
    for name, target, where, prompt in ITEMS:
        for take in ("a", "b"):
            tid = f"{name}_{take}"
            mp3, ogg = HERE / f"{tid}.mp3", HERE / f"{tid}.ogg"
            rec = results.get(tid, {})
            secs = request_seconds(name, target)
            for attempt in (1, 2):
                if not mp3.exists():
                    if process_only:
                        break
                    # The subscription count lags and the endpoint rate-limits, so keep a conservative
                    # local estimate and refresh it from the API every 8 generations.
                    if gens and gens % 8 == 0:
                        left = min(left, credits_left(key)[0])
                    if left - secs * cost_per_sec < MIN_LEFT:
                        stopped = f"stopped before {tid}: about {left} credits left"
                        break
                    generate(key, prompt, secs, mp3)
                    gens += 1
                    left -= secs * cost_per_sec
                    rec.setdefault("generations", []).append({"seconds": secs})
                    print(f"{tid}: generated {secs}s")
                info = process(name, target, mp3, ogg)
                rec.update(info)
                if info["bad"] and attempt == 1 and not process_only and not rec.get("regenerated"):
                    print(f"{tid}: BAD {info['flags']} -> regenerating once")
                    rec["first_try_flags"] = info["flags"]
                    rec["regenerated"] = True
                    mp3.replace(HERE / f"{tid}_rejected.mp3")
                    if ogg.exists():
                        ogg.unlink()
                    continue
                break
            if stopped:
                break
            results[tid] = rec
            o = rec.get("out", {})
            print(f"{tid}: len {o.get('len')}s peak {o.get('peak')} rms {o.get('rms')} flags {rec.get('flags')}")
            results_path.write_text(json.dumps(results, indent=1, ensure_ascii=False), encoding="utf-8")
        if stopped:
            print(stopped)
            log["stopped"] = stopped
            break
    if not process_only:
        left, used, limit = credits_left(key)
        log["credits_after"] = {"left": left, "used": used, "limit": limit}
        print(f"credits left {left} (used {used} / {limit})")
    results_path.write_text(json.dumps(results, indent=1, ensure_ascii=False), encoding="utf-8")
    write_html(results)


def write_html(results):
    rows = []
    for name, target, where, prompt in ITEMS:
        takes = {}
        for take in ("a", "b"):
            r = results.get(f"{name}_{take}", {})
            if not (HERE / f"{name}_{take}.ogg").exists():
                takes[take] = None
                continue
            takes[take] = {"file": f"{name}_{take}.ogg", "out": r.get("out", {}), "flags": r.get("flags", []),
                           "regenerated": r.get("regenerated", False), "gain": r.get("gain_db"),
                           "fade": r.get("fade_out_ms"), "natural": r.get("natural_len")}
        rows.append({"name": name, "target": target, "where": where, "prompt": prompt,
                     "peakTarget": target_peak_db(name), "takes": takes})
    html = HTML.replace("__DATA__", json.dumps(rows, ensure_ascii=False))
    (HERE / "index.html").write_text(html, encoding="utf-8")
    print("wrote", HERE / "index.html")


HTML = r"""<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8"><title>EyeCity SFX review</title>
<style>
body{background:#16181c;color:#e6e6e6;font:14px/1.45 system-ui,Segoe UI,sans-serif;margin:0;padding:20px 28px}
h1{font-size:20px;margin:0 0 4px}.sub{color:#9aa0a6;margin-bottom:16px}
.bar{position:sticky;top:0;background:#16181c;padding:10px 0;z-index:2;border-bottom:1px solid #2a2d33;margin-bottom:10px}
button{background:#2f6feb;color:#fff;border:0;border-radius:6px;padding:7px 14px;font-size:14px;cursor:pointer}
button.sec{background:#3a3d44}
.row{display:grid;grid-template-columns:230px 1fr 1fr 240px;gap:14px;padding:14px 0;border-bottom:1px solid #2a2d33}
.name{font-weight:600;font-size:15px;color:#fff}.meta{color:#9aa0a6;font-size:12.5px}
.prompt{color:#c8c8c8;font-size:12.5px;margin-top:6px;font-style:italic}
.take{background:#1e2126;border-radius:8px;padding:8px 10px}
.take b{color:#8ab4f8}audio{width:100%;height:34px;margin:4px 0}
.nums{font-size:12px;color:#b0b5bb;font-family:Consolas,monospace}
.flag{color:#f6b26b;font-size:12px}.regen{color:#93c47d;font-size:12px}
.pick label{display:inline-block;margin-right:10px;cursor:pointer}
textarea{width:100%;height:60px;background:#1e2126;color:#e6e6e6;border:1px solid #3a3d44;border-radius:6px;margin-top:6px;font:13px system-ui}
.row.done .name::after{content:"  \2713";color:#93c47d}
#msg{margin-left:10px;color:#93c47d}
</style></head><body>
<h1>EyeCity: The Story of Nainital &mdash; sound effects review</h1>
<div class="sub">ElevenLabs Sound Effects, two takes each. Pick A or B, or mark redo and say what to change. Picks are saved in this browser.
Numbers: final length / peak / RMS of the processed .ogg (UI sounds are set to about -6 dBFS peak, the rest to -1 dBFS).</div>
<div class="bar"><button id="copy">Copy picks</button> <button class="sec" id="clear">Clear picks</button><span id="msg"></span> <span class="meta" id="count"></span></div>
<div id="list"></div>
<script>
const DATA = __DATA__;
const KEY = "eyecity_sfx_review_v1";
const saved = JSON.parse(localStorage.getItem(KEY) || "{}");
function save(){ localStorage.setItem(KEY, JSON.stringify(saved)); update(); }
function esc(s){ return String(s).replace(/[&<>"]/g, c => ({"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;"}[c])); }
function takeHtml(t, label){
  if(!t) return `<div class="take"><b>${label}</b> <span class="flag">missing</span></div>`;
  const o = t.out || {};
  return `<div class="take"><b>${label}</b> <span class="meta">${esc(t.file)}</span>
    <audio controls preload="none" src="${esc(t.file)}"></audio>
    <div class="nums">${o.len}s &middot; peak ${o.peak} dBFS &middot; RMS ${o.rms} dB</div>
    ${t.regenerated ? '<div class="regen">regenerated once</div>' : ''}
    ${(t.flags||[]).map(f => `<div class="flag">&#9888; ${esc(f)}</div>`).join("")}</div>`;
}
const list = document.getElementById("list");
DATA.forEach(r => {
  const s = saved[r.name] || {};
  const div = document.createElement("div"); div.className = "row"; div.id = "row-" + r.name;
  div.innerHTML = `<div><div class="name">${esc(r.name)}</div>
      <div class="meta">${esc(r.where)}</div>
      <div class="meta">target ${r.target}s &middot; peak ${r.peakTarget} dBFS</div>
      <div class="prompt">"${esc(r.prompt)}"</div></div>
    ${takeHtml(r.takes.a, "A")}${takeHtml(r.takes.b, "B")}
    <div class="pick">${["A","B","redo"].map(v => `<label><input type="radio" name="p-${r.name}" value="${v}" ${s.pick===v?"checked":""}> ${v}</label>`).join("")}
      <textarea placeholder="notes">${esc(s.note||"")}</textarea></div>`;
  div.querySelectorAll("input[type=radio]").forEach(i => i.addEventListener("change", () => { (saved[r.name] ||= {}).pick = i.value; save(); }));
  div.querySelector("textarea").addEventListener("input", e => { (saved[r.name] ||= {}).note = e.target.value; save(); });
  list.appendChild(div);
});
// only one clip plays at a time
document.addEventListener("play", e => document.querySelectorAll("audio").forEach(a => { if(a !== e.target) a.pause(); }), true);
function update(){
  let n = 0;
  DATA.forEach(r => { const p = (saved[r.name]||{}).pick; document.getElementById("row-"+r.name).classList.toggle("done", !!p); if(p) n++; });
  document.getElementById("count").textContent = `${n} / ${DATA.length} picked`;
}
function picksText(){
  return DATA.map(r => { const s = saved[r.name] || {}; const note = (s.note||"").trim().replace(/\s+/g," ");
    return `${r.name}: ${s.pick || "-"}${note ? " + " + note : ""}`; }).join("\n");
}
document.getElementById("copy").onclick = async () => {
  const text = picksText();
  try { await navigator.clipboard.writeText(text); }
  catch(e){ const t = document.createElement("textarea"); t.value = text; document.body.appendChild(t); t.select(); document.execCommand("copy"); t.remove(); }
  const m = document.getElementById("msg"); m.textContent = "copied"; setTimeout(() => m.textContent = "", 1500);
};
document.getElementById("clear").onclick = () => { if(confirm("Clear all picks and notes?")){ for(const k in saved) delete saved[k]; localStorage.removeItem(KEY); location.reload(); } };
update();
</script></body></html>
"""

if __name__ == "__main__":
    main()
