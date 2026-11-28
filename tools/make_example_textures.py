"""python -I tools/make_example_textures.py
Draws the example tiling textures shipped with Suit Tailor (src/SuitTailor/Resources/textures/heart.png, star.png):
white shapes on black. White takes the part's colour 1, black colour 2, greys blend between them."""
import math, os
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "src", "SuitTailor", "Resources", "textures")
os.makedirs(OUT, exist_ok=True)
S, SS = 128, 4          # final size, supersampling for smooth edges

def finish(img, name):
    img = img.resize((S, S), Image.LANCZOS).filter(ImageFilter.SMOOTH)
    img.save(os.path.join(OUT, name))
    print("wrote", name)

# heart: two circles and a triangle, centred with room round it so the tiles don't touch
big = S * SS
img = Image.new("L", (big, big), 0); d = ImageDraw.Draw(img)
cx, cy, r = big / 2, big * 0.44, big * 0.17
d.ellipse([cx - 1.9 * r, cy - r, cx + 0.1 * r, cy + r], fill=255)   # the lobes overlap a little: no notch between them
d.ellipse([cx - 0.1 * r, cy - r, cx + 1.9 * r, cy + r], fill=255)
# the point joins each lobe where its sides touch the circle (tangent), so the outline is smooth
tip = (cx, cy + 2.35 * r)
def tangent(ccx):
    dx, dy = tip[0] - ccx, tip[1] - cy
    dist = math.hypot(dx, dy); a = math.atan2(dy, dx); off = math.acos(r / dist)
    side = 1 if ccx < cx else -1
    t = a + side * off
    return (ccx + r * math.cos(t), cy + r * math.sin(t))
d.polygon([tangent(cx - 0.9 * r), (cx - 0.9 * r, cy), (cx + 0.9 * r, cy), tangent(cx + 0.9 * r), tip], fill=255)
finish(img, "heart.png")

# star: five points
img = Image.new("L", (big, big), 0); d = ImageDraw.Draw(img)
cx, cy, ro, ri = big / 2, big * 0.52, big * 0.36, big * 0.15
pts = []
for i in range(10):
    a = math.pi / 2 + i * math.pi / 5
    rr = ro if i % 2 == 0 else ri
    pts.append((cx + rr * math.cos(a), cy - rr * math.sin(a)))
d.polygon(pts, fill=255)
finish(img, "star.png")
