"""Naina Horizons teaser, 9:16 1080x1920 30 fps (owner, 1 Dec 2026).
2.4 s main menu with the mouse hovering, then cinematic and player shots cut to docs/promo/naina_vo_hindi_v2.mp3.
Player clips: Cinematics/teaser/*.mp4 (Teaser.Rec in Unity). Cinematics: Cinematics/*_4k60.mp4 (16:9, centre-cropped).
Run: python Tools/promo/make_teaser.py  ->  Cinematics/teaser/NainaHorizons_teaser_9x16.mp4
"""
import os, subprocess

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
C = os.path.join(ROOT, "Cinematics")
T = os.path.join(C, "teaser")
VO = os.path.join(ROOT, "docs", "promo", "naina_vo_hindi_v2.mp3")
OUT = os.path.join(T, "NainaHorizons_teaser_9x16.mp4")
VO_DELAY = 0.3   # the voice starts over the menu
FONT = "C\\:/Windows/Fonts/segoeuib.ttf"

def cine(n): return os.path.join(C, f"CinematicAnimation_{n}_4k60.mp4")
def tz(n): return os.path.join(T, n + ".mp4")

# (file, start in the clip, length) - in order; comments: the line spoken over it
SHOTS = [
    (tz("menu"), 0.0, 2.4),                                  # Hum aapke liye lekar aa rahe hain...
    (os.path.join(C, "MorningShot_morning_shot01_4k60.mp4"), 2.0, 4.0),  # ...open-world game, Naina Horizons!
    (tz("p1_mall_day"), 0.0, 3.0),                           # Mall Road pe nikloge... bheed, traffic
    (cine("day_shot02"), 2.0, 2.0),                          # wahi Nainital wali vibe
    (cine("day_shot10"), 0.0, 4.1),                          # jheel ke paani mein reflection? waah ji waah
    (cine("day_shot05"), 1.0, 2.1),                          # Naina Devi Mandir
    (cine("day_shot06"), 1.0, 1.4),                          # Jama Masjid
    (cine("day_shot07"), 2.0, 1.4),                          # Gurudwara, Church
    (cine("day_shot08"), 3.0, 2.2),                          # Lovers' Point, Khurpatal View
    (cine("day_shot09"), 2.0, 2.7),                          # Himalaya Darshan, Naina Peak
    (tz("p4_drive"), 0.3, 4.7),                              # poora Nainital apni marzi se ghoom paoge
    (tz("p5_naina_devi"), 0.0, 3.0),                         # ghoomte-ghoomte karoge kya? 70 missions
    (cine("night_shot05"), 1.0, 3.4),                        # ek kahaani bhi hai, hasoge, roge
    (cine("day_shot01"), 0.5, 3.8),                          # yahan ke logon aur culture ko
    (tz("p3_capitol_lake"), 2.4, 3.4),                       # sachche pyaar ke chakkar mein...
    (tz("p2_mall_night"), 0.0, 4.0),                         # Ek minute... sab aaj hi jaanna hai kya?
    (cine("night_shot02"), 1.0, 4.7),                        # Baaki... follow kar lo. Mall Road pe milte hain!
    (os.path.join(C, "MorningShot_morning_shot01_4k60.mp4"), 9.0, 2.2),  # end card
]

def main():
    args, parts = ["ffmpeg", "-y", "-v", "error"], []
    for i, (f, ss, d) in enumerate(SHOTS):
        args += ["-ss", f"{ss}", "-t", f"{d}", "-i", f]
        parts.append(f"[{i}:v]scale=-2:1920,crop=1080:1920,fps=30,setsar=1,trim=duration={d},setpts=PTS-STARTPTS[v{i}]")
    vi = len(SHOTS)
    args += ["-i", VO]
    starts, t = [], 0.0
    for _, _, d in SHOTS: starts.append(t); t += d
    total = t
    title_at = starts[1] + 1.8          # "Naina Horizons" is said ~4.6 s in
    end_at = starts[-1]
    txt = lambda s, size, y, a, b, color="white": (f"drawtext=fontfile='{FONT}':text='{s}':fontsize={size}:fontcolor={color}:"
                                                   f"x=(w-text_w)/2:y={y}:shadowcolor=black@0.6:shadowx=3:shadowy=3:"
                                                   f"enable='between(t,{a:.2f},{b:.2f})':alpha='min(1,(t-{a:.2f})*3)'")
    graph = ";".join(parts) + ";" + "".join(f"[v{i}]" for i in range(vi)) + f"concat=n={vi}:v=1:a=0[cat];"
    graph += ("[cat]" + ",".join([
        txt("N A I N A", 150, "h*0.40", title_at, starts[2]),
        txt("H O R I Z O N S", 62, "h*0.40+175", title_at, starts[2], "0xFFA91F"),
        f"fade=t=out:st={end_at:.2f}:d=0.6:color=black" if False else "null",
        txt("N A I N A", 150, "h*0.38", end_at, total),
        txt("H O R I Z O N S", 62, "h*0.38+175", end_at, total, "0xFFA91F"),
        txt("FOLLOW KARO", 54, "h*0.38+330", end_at + 0.3, total),
        f"fade=t=out:st={total - 0.4:.2f}:d=0.4",
    ]) + "[v];")
    graph += f"[{vi}:a]adelay={int(VO_DELAY * 1000)}:all=1,apad,atrim=duration={total:.2f},afade=t=out:st={total - 0.5:.2f}:d=0.5[a]"
    args += ["-filter_complex", graph, "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-preset", "slow", "-crf", "17",
             "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", OUT]
    subprocess.run(args, check=True)
    print(f"{OUT}  {total:.1f} s")

if __name__ == "__main__":
    main()
