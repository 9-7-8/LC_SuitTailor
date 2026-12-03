"""python -I tools/paint_preview.py OUTDIR [preset names...]
Paints designs the same way Painting/Painter.Paint.cs does (same maths, in numpy) and renders them with render_preview.py,
so pattern and colour changes can be checked without starting the game. With no names: a few presets plus a
stripes / checks test suit."""
import gzip, json, os, struct, subprocess, sys
import numpy as np
import UnityPy
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GAME = r"C:\Program Files (x86)\Steam\steamapps\common\Lethal Company\Lethal Company_Data"
out = sys.argv[1]; os.makedirs(out, exist_ok=True)

raw = gzip.open(os.path.join(ROOT, "src", "SuitTailor", "Resources", "regions.bin")).read()
size = struct.unpack_from("<H", raw, 4)[0]
um, uM, sm, sM = struct.unpack_from("<ffff", raw, 6)
region = np.frombuffer(raw, np.uint8, size * size, 22).copy()
idx = np.nonzero(region)[0]
q = np.frombuffer(raw, "<u2", len(idx) * 2, 22 + size * size).reshape(-1, 2)
U = np.zeros(size * size); S = np.zeros(size * size)
U[idx] = um + q[:, 0] / 65535 * (uM - um); S[idx] = sm + q[:, 1] / 65535 * (sM - sm)

env = UnityPy.load(os.path.join(GAME, "sharedassets1.assets"))
tex = next(o.read() for o in env.objects if o.type.name == "Texture2D" and o.read().m_Name == "ScavengerPlayerModel")
base = np.asarray(tex.image.convert("RGB").resize((size, size), Image.BILINEAR)).reshape(-1, 3).astype(np.float64)
L = (0.2126 * base[:, 0] + 0.7152 * base[:, 1] + 0.0722 * base[:, 2]) / 255
ref = [0.5] + [max(np.median(L[region == r]), 0.02) if (region == r).any() else 0.5 for r in range(1, 10)]

def hexc(h): h = h.lstrip("#"); return np.array([int(h[i:i + 2], 16) for i in (0, 2, 4)], np.float64)

def paint(d):
    outp = base.copy()
    H = uM - um
    bp = d["backpack"]
    # region -> part, as Painter.Paint.cs: 5 tanks, 7 tank bands, 8 air filters (straps), 9 gloves and boots
    parts = [None, d["shirt"], d["shirt"] if d.get("pantsMatch", True) else d["pants"], d["straps"], d["helmet"], bp, None, bp, d["straps"], d.get("gear", d["straps"])]
    for r in (1, 2, 3, 4, 5, 7, 8, 9):
        m = region == r
        p = parts[r]; A, B = hexc(p["a"]), hexc(p["b"])
        w = H / max(2, p.get("count", d.get("stripes", 28)))
        u, s = U[m], S[m]
        pat = p["pattern"]
        if pat == 1: use_b = np.floor(s / w) % 2 == 1
        elif pat == 2: use_b = np.floor(u / w) % 2 == 1
        elif pat == 3: use_b = np.floor((u + s) * 0.7071 / w) % 2 == 1
        elif pat == 4: use_b = np.floor((u - s) * 0.7071 / w) % 2 == 1
        elif pat == 5: use_b = (np.floor(u / w) + np.floor(s / w)) % 2 == 1
        elif pat == 6: use_b = np.full(m.sum(), r == 7)
        else: use_b = np.zeros(m.sum(), bool)
        col = np.where(use_b[:, None], B, A)
        if pat == 8:   # texture: white = A, black = B (rows bottom-up, like Unity)
            t = np.asarray(Image.open(os.path.join(ROOT, "src", "SuitTailor", "Resources", "textures", p["tex"] + ".png")).convert("L")).astype(np.float64) / 255
            th, tw = t.shape
            tx = ((s / w) % 1 * tw).astype(int) % tw
            ty = (th - 1 - ((u / w) % 1 * th).astype(int)) % th
            g = t[ty, tx][:, None]
            col = B * (1 - g) + A * g
        if pat == 7:
            import colorsys
            hh = ((u - um + s - sm) / H * 2) % 1
            col = np.array([colorsys.hsv_to_rgb(x, 0.85, 1) for x in hh]) * 255
        shade = np.clip(np.sqrt(L[m] / ref[r]), 0.6, 1.35)[:, None]
        outp[m] = np.clip(col * shade, 0, 255)
    m = region == 6; a = d.get("visorAlpha", 0)
    if a > 0:
        shade = np.clip(np.sqrt(L[m] / ref[6]), 0.5, 1.6)[:, None]
        outp[m] = np.clip(base[m] * (1 - a) + hexc(d["visor"]) * shade * a, 0, 255)
    return Image.fromarray(outp.reshape(size, size, 3).astype(np.uint8))

presets = {p["name"]: p for p in json.load(open(os.path.join(ROOT, "src", "SuitTailor", "Resources", "presets.json")))}
names = sys.argv[2:] or ["Factory", "Company Yellow", "Rainbow", "Azure Crimson Apricot"]
designs = {}
for n in names:
    if n.endswith(".json"): designs[os.path.splitext(os.path.basename(n))[0]] = json.load(open(n, encoding="utf-8"))
    else: designs[n] = presets[n]
if not sys.argv[2:]:
    designs["Test Patterns"] = {"shirt": {"pattern": 3, "a": "#1f4fd1", "b": "#f2f2f2"}, "pants": {"pattern": 5, "a": "#202020", "b": "#e0e0e0"},
                                "straps": {"pattern": 2, "a": "#ffd400", "b": "#202020"}, "helmet": {"pattern": 1, "a": "#d13a1f", "b": "#f2f2f2"},
                                "backpack": {"pattern": 6, "a": "#9aa0a6", "b": "#ff7a00"}, "visor": "#00e0ff", "visorAlpha": 0.5, "pantsMatch": False}
for n, d in designs.items():
    png = os.path.join(out, f"tex_{n.replace(' ', '_')}.png")
    paint(d).save(png)
    subprocess.run([sys.executable, "-I", os.path.join(ROOT, "tools", "render_preview.py"), os.path.join(out, f"suit_{n.replace(' ', '_')}.png"), png], check=True)
