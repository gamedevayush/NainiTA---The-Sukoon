"""The nurse's texture (28 Nov 2026): f_young_denim's atlas with her blue denim (jacket and jeans) turned into white
uniform cloth, its folds kept. Skin (orange hue), black hair and the white shoes are left alone.

Run: python Tools/characters/make_nurse_texture.py
Out: Assets/Nainital/Characters/Textures/f_nurse.jpg (CharacterLibraryBuilder's story cast uses it on f_young_denim.fbx)
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
TEX = os.path.join(ROOT, "Assets", "Nainital", "Characters", "Textures")

im = np.asarray(Image.open(os.path.join(TEX, "f_young_denim.jpg")).convert("RGB")).astype(np.float32) / 255.0
r, g, b = im[..., 0], im[..., 1], im[..., 2]
mx, mn = im.max(-1), im.min(-1)
sat = np.where(mx > 1e-4, (mx - mn) / np.maximum(mx, 1e-4), 0)
# hue in degrees
d = np.maximum(mx - mn, 1e-4)
hue = np.where(mx == r, (g - b) / d % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60.0
blue = (hue > 185) & (hue < 245) & (sat > 0.12) & (mx > 0.04)
# the dark navy seams and shadows inside the denim: close the mask's small holes (dilate, then erode) - the hair is
# one big dark area and stays out
from PIL import ImageFilter
m = Image.fromarray((blue * 255).astype(np.uint8))
m = m.filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(9))
# the hair: big dark areas (an opening keeps the blobs, drops the thin navy seams); its blue-tinted strands stay hair
navy = (hue > 190) & (hue < 245) & (sat > 0.3)   # dark denim is clearly blue; black hair is nearly grey
dark = Image.fromarray((((mx < 0.2) & ~navy) * 255).astype(np.uint8))
hair = dark.filter(ImageFilter.MinFilter(15)).filter(ImageFilter.MaxFilter(21))
m = Image.fromarray(np.where(np.asarray(hair) > 127, 0, np.asarray(m)).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2))
w = np.asarray(m).astype(np.float32) / 255.0
blue = w > 0.5
lum = 0.3 * r + 0.59 * g + 0.11 * b
# the cloth's shading, spread to a white fabric's range (folds 0.62 .. 0.97)
lo, hi = np.percentile(lum[blue], 3), np.percentile(lum[blue], 97)
shade = np.clip((lum - lo) / max(1e-3, hi - lo), 0, 1)
v = 0.62 + 0.35 * shade
white = np.stack([v * 0.97, v * 0.985, v * 1.0], -1)    # a cool white
out = im * (1 - w[..., None]) + white * w[..., None]
Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).save(os.path.join(TEX, "f_nurse.jpg"), quality=92)
print("f_nurse.jpg:", int(blue.sum()), "denim pixels whitened")
