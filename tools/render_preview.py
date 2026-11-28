"""python -I tools/render_preview.py OUT.png [design.json]
Flat-shaded front / side / back renders of the player model, coloured by the baked region map (or by a design),
for checking the bake without starting the game. Reads the model from the game install like bake_regions.py."""
import gzip, json, os, struct, sys
import numpy as np
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
from PIL import Image, ImageDraw

GAME = r"C:\Program Files (x86)\Steam\steamapps\common\Lethal Company\Lethal Company_Data"
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
out = sys.argv[1]
env = UnityPy.load(os.path.join(GAME, "sharedassets1.assets"))
objs = {o.path_id: o for o in env.objects}
suit_mat = next(o for o in env.objects if o.type.name == "Material" and o.read().m_Name == "DefaultPlayerSuit")
for k, v in suit_mat.read_typetree()["m_SavedProperties"]["m_TexEnvs"]:
    if k == "_BaseColorMap": tex = objs[v["m_Texture"]["m_PathID"]].read()
rig = next(o.read_typetree() for o in env.objects if o.type.name == "SkinnedMeshRenderer"
           and [m["m_PathID"] for m in o.read_typetree()["m_Materials"]] == [suit_mat.path_id] and len(o.read_typetree()["m_Bones"]) == 43)
name = objs[rig["m_Mesh"]["m_PathID"]].read().m_Name
best = None
for o in env.objects:
    if o.type.name == "Mesh" and o.read().m_Name == name:
        h = MeshHandler(o.read()); h.process()
        if h.m_BoneIndices and (best is None or len(h.m_Vertices) > len(best.m_Vertices)): best = h
H = best
V = np.array(H.m_Vertices); UV = np.array(H.m_UV0); TRI = np.array(H.get_triangles()[0]).reshape(-1, 3)

raw = gzip.open(os.path.join(ROOT, "src", "SuitTailor", "Resources", "regions.bin")).read()
size = struct.unpack_from("<H", raw, 4)[0]
region = np.frombuffer(raw, np.uint8, size * size, 22).reshape(size, size)
img = np.asarray(tex.image.convert("RGB").resize((size, size))).astype(np.float64)
pal = {1: (240, 150, 30), 2: (60, 90, 220), 3: (200, 30, 30), 4: (190, 60, 220), 5: (40, 200, 120), 6: (120, 230, 255), 7: (255, 255, 255), 8: (255, 120, 0), 9: (120, 80, 30)}
if len(sys.argv) > 2:  # a rendered suit texture instead
    img = np.asarray(Image.open(sys.argv[2]).convert("RGB").resize((size, size))).astype(np.float64); pal = {}

# body axes as in the bake: up = z, right = x, forward = -y or y; just show four views around z
def view(angle):
    c, s = np.cos(angle), np.sin(angle)
    x = V[:, 0] * c - V[:, 1] * s; y = V[:, 0] * s + V[:, 1] * c; z = V[:, 2]
    return x, y, z
W = 360; Hh = 640
tex_rgb = img.copy()
if pal:
    for r, c in pal.items(): tex_rgb[region == r] = c
canvas = np.full((Hh, W * 4, 3), (25, 25, 30), np.float64)
for vi, ang in enumerate((0, np.pi / 2, np.pi, -np.pi / 2)):
    x, y, z = view(ang)
    sc = (Hh - 40) / (z.max() - z.min()); ox = W * vi + W / 2
    X = ox + x * sc; Y = Hh - 20 - (z - z.min()) * sc
    zbuf = np.full((Hh, W * 4), np.inf)
    for a, b, c in TRI:
        xs, ys = X[[a, b, c]], Y[[a, b, c]]
        x0, x1 = int(max(np.floor(xs.min()), 0)), int(min(np.ceil(xs.max()), W * 4 - 1))
        y0, y1 = int(max(np.floor(ys.min()), 0)), int(min(np.ceil(ys.max()), Hh - 1))
        if x1 < x0 or y1 < y0: continue
        gx, gy = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
        d = (ys[1] - ys[2]) * (xs[0] - xs[2]) + (xs[2] - xs[1]) * (ys[0] - ys[2])
        if abs(d) < 1e-9: continue
        w0 = ((ys[1] - ys[2]) * (gx - xs[2]) + (xs[2] - xs[1]) * (gy - ys[2])) / d
        w1 = ((ys[2] - ys[0]) * (gx - xs[2]) + (xs[0] - xs[2]) * (gy - ys[2])) / d
        w2 = 1 - w0 - w1
        m = (w0 >= 0) & (w1 >= 0) & (w2 >= 0)
        if not m.any(): continue
        dep = w0 * y[a] + w1 * y[b] + w2 * y[c]
        py, px = np.nonzero(m); py += y0; px += x0
        dd = dep[m]
        closer = dd < zbuf[py, px]
        if not closer.any(): continue
        py, px, dd = py[closer], px[closer], dd[closer]
        uu = (w0[m] * UV[a, 0] + w1[m] * UV[b, 0] + w2[m] * UV[c, 0])[closer]
        vv = (w0[m] * UV[a, 1] + w1[m] * UV[b, 1] + w2[m] * UV[c, 1])[closer]
        tx = np.clip((uu * size).astype(int), 0, size - 1); ty = np.clip(((1 - vv) * size).astype(int), 0, size - 1)
        p0, p1, p2 = [np.array([x[i], y[i], z[i]]) for i in (a, b, c)]
        n = np.cross(p1 - p0, p2 - p0); n /= (np.linalg.norm(n) + 1e-9)
        k = 0.45 + 0.55 * abs(n[1])
        zbuf[py, px] = dd
        canvas[py, px] = tex_rgb[ty, tx] * k
Image.fromarray(canvas.astype(np.uint8)).save(out)
print("saved", out)
