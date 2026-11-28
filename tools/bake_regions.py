"""python -I tools/bake_regions.py [--preview DIR]

Bakes src/SuitTailor/Resources/regions.bin from the game's own player model (read straight from the
Lethal Company install with UnityPy; nothing from the game is copied into the repo).

For every texel of the suit texture (at SIZE x SIZE) it stores:
  * a region: 0 = leave alone, 1 = shirt, 2 = pants, 3 = straps, 4 = helmet, 5 = backpack, 6 = visor,
    7 = the bands round the oxygen tanks, 8 = the mask's air filters, 9 = gloves and boots
  * two pattern coordinates, measured on the body in bind pose:
      up   - height along the body
      side - distance across whichever face the texel is on (front, back, left or right), so that
             "vertical" stripes stay vertical all the way round instead of smearing on the sides

Regions come from two things together: which bone the triangle follows (legs/hips = pants, head = helmet,
everything else = shirt) and the colour of the vanilla texture there (orange cloth, dark red straps).

File layout (little endian, then gzip):
  "STR1"  u16 size  f32 upMin f32 upMax f32 sideMin f32 sideMax
  u8[size*size] region
  for each texel with region != 0, in index order: u16 up, u16 side  (scaled to the min..max above)
"""
import gzip, os, struct, sys
import numpy as np
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
from PIL import Image

SIZE = 1024
GAME = r"C:\Program Files (x86)\Steam\steamapps\common\Lethal Company\Lethal Company_Data"
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "src", "SuitTailor", "Resources", "regions.bin")
TEX_NAME = "ScavengerPlayerModel"

env = UnityPy.load(os.path.join(GAME, "sharedassets1.assets"))
objs = {o.path_id: o for o in env.objects}

# the player body: the LOD1 mesh drawn with the DefaultPlayerSuit material, and a renderer to get bone names
suit_mat = next(o for o in env.objects if o.type.name == "Material" and o.read().m_Name == "DefaultPlayerSuit")
tex = None
for k, v in suit_mat.read_typetree()["m_SavedProperties"]["m_TexEnvs"]:
    if k == "_BaseColorMap": tex = objs[v["m_Texture"]["m_PathID"]].read()
assert tex is not None and tex.m_Name == TEX_NAME, "suit texture not found"
rig = None
for o in env.objects:
    if o.type.name != "SkinnedMeshRenderer": continue
    t = o.read_typetree()
    if [m["m_PathID"] for m in t["m_Materials"]] == [suit_mat.path_id] and len(t["m_Bones"]) == 43:
        rig = t; break
assert rig, "player renderer not found"
bones = []
for b in rig["m_Bones"]:
    tr = objs[b["m_PathID"]].read_typetree()
    bones.append(objs[tr["m_GameObject"]["m_PathID"]].read().m_Name)
# LOD1 shares the rig; find the mesh by name and vertex count (largest "LOD1" drawn with this material)
rig_mesh_name = objs[rig["m_Mesh"]["m_PathID"]].read().m_Name
cands = [o.read() for o in env.objects if o.type.name == "Mesh" and o.read().m_Name == rig_mesh_name]
mesh, best = None, 0
for m in cands:
    h = MeshHandler(m); h.process()
    if h.m_BoneIndices and len(h.m_Vertices) > best: mesh, H, best = m, h, len(h.m_Vertices)
assert mesh is not None, "player mesh not found"

V = np.array(H.m_Vertices, dtype=np.float64)
N = np.array(H.m_Normals, dtype=np.float64)
UV = np.array(H.m_UV0, dtype=np.float64)
BI = np.array(H.m_BoneIndices); BW = np.array(H.m_BoneWeights)
TRI = np.array(H.get_triangles()[0], dtype=np.int64).reshape(-1, 3)
dom = BI[np.arange(len(BI)), BW.argmax(1)]

def group(b):
    n = bones[b]
    if n.startswith(("thigh", "shin", "foot", "toe", "heel")) or n == "spine": return 2  # legs and hips
    if n == "spine.004": return 4                                                         # head
    if n.startswith(("arm", "hand", "finger", "shoulder")): return 3                      # arms
    return 1                                                                              # torso
G = np.array([group(b) for b in dom])

# body axes from the bones themselves: up = feet -> head, right = left hand -> right hand
def centroid(names):
    idx = [i for i, b in enumerate(dom) if bones[b] in names]
    return V[idx].mean(0)
up = centroid({"spine.004"}) - centroid({"foot.L", "foot.R"}); up /= np.linalg.norm(up)
right = centroid({"hand.R", "arm.R_lower"}) - centroid({"hand.L", "arm.L_lower"})
right -= up * right.dot(up); right /= np.linalg.norm(right)
fwd = np.cross(up, right)
pu, pr, pf = V @ up, V @ right, V @ fwd
nr, nf = N @ right, N @ fwd

# UV islands: triangles joined by shared vertices
parent = list(range(len(V)))
def find(x):
    while parent[x] != x:
        parent[x] = parent[parent[x]]; x = parent[x]
    return x
for a, b, c in TRI:
    ra, rb, rc = find(a), find(b), find(c)
    parent[rb] = ra; parent[find(rc)] = ra
tri_island = np.array([find(a) for a, b, c in TRI])
island = np.full((SIZE, SIZE), -1, np.int64)

# rasterise every triangle into texel space
region_group = np.zeros((SIZE, SIZE), np.uint8)
coord_up = np.zeros((SIZE, SIZE), np.float64)
coord_side = np.zeros((SIZE, SIZE), np.float64)
covered = np.zeros((SIZE, SIZE), bool)
P = np.stack([UV[:, 0] * SIZE - 0.5, (1 - UV[:, 1]) * SIZE - 0.5], 1)
for ti, (a, b, c) in enumerate(TRI):
    # which face of the body this triangle is on decides what "across" means
    n_r, n_f = nr[[a, b, c]].mean(), nf[[a, b, c]].mean()
    if abs(n_f) >= abs(n_r): side = pr * (1 if n_f >= 0 else -1)
    else: side = pf * (-1 if n_r >= 0 else 1)
    pa, pb, pc = P[a], P[b], P[c]
    x0, y0 = np.floor(np.minimum(np.minimum(pa, pb), pc)).astype(int)
    x1, y1 = np.ceil(np.maximum(np.maximum(pa, pb), pc)).astype(int)
    x0, y0 = max(x0, 0), max(y0, 0); x1, y1 = min(x1, SIZE - 1), min(y1, SIZE - 1)
    if x1 < x0 or y1 < y0: continue
    xs, ys = np.meshgrid(np.arange(x0, x1 + 1), np.arange(y0, y1 + 1))
    d = (pb[1] - pc[1]) * (pa[0] - pc[0]) + (pc[0] - pb[0]) * (pa[1] - pc[1])
    if abs(d) < 1e-12: continue
    w0 = ((pb[1] - pc[1]) * (xs - pc[0]) + (pc[0] - pb[0]) * (ys - pc[1])) / d
    w1 = ((pc[1] - pa[1]) * (xs - pc[0]) + (pa[0] - pc[0]) * (ys - pc[1])) / d
    w2 = 1 - w0 - w1
    inside = (w0 >= -0.02) & (w1 >= -0.02) & (w2 >= -0.02)
    if not inside.any(): continue
    yy, xx = ys[inside], xs[inside]
    region_group[yy, xx] = G[[a, b, c]][np.argmax([w0[inside].mean(), w1[inside].mean(), w2[inside].mean()])]
    coord_up[yy, xx] = w0[inside] * pu[a] + w1[inside] * pu[b] + w2[inside] * pu[c]
    coord_side[yy, xx] = w0[inside] * side[a] + w1[inside] * side[b] + w2[inside] * side[c]
    covered[yy, xx] = True
    island[yy, xx] = tri_island[ti]

# grow coverage a few texels so island edges (and mip-mapping) don't show the old colour
for _ in range(4):
    grow = ~covered
    for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
        src = np.roll(np.roll(covered, dy, 0), dx, 1) & grow
        if not src.any(): continue
        sy, sx = np.nonzero(src)
        oy, ox = (sy - dy) % SIZE, (sx - dx) % SIZE
        region_group[sy, sx] = region_group[oy, ox]
        coord_up[sy, sx] = coord_up[oy, ox]; coord_side[sy, sx] = coord_side[oy, ox]
        island[sy, sx] = island[oy, ox]
        covered[sy, sx] = True; grow[sy, sx] = False

# colour classes from the vanilla texture
img = np.asarray(tex.image.convert("RGB").resize((SIZE, SIZE), Image.LANCZOS)).astype(np.float64) / 255
r, g, b = img[..., 0], img[..., 1], img[..., 2]
mx, mn = img.max(-1), img.min(-1)
sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-9), 0)
hue = np.zeros_like(mx)
d = np.maximum(mx - mn, 1e-9)
hue = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
cloth = (hue > 12) & (hue < 42) & (sat > 0.55) & (mx > 0.35)
strap = ((hue < 12) | (hue > 330)) & (sat > 0.35) & (mx < 0.6) & (mx > 0.08)
light = (hue > 45) & (hue < 70) & (sat > 0.3)

glass = (hue > 190) & (hue < 260) & (mx > 0.18) & (sat > 0.12)   # not the white helmet lamps
# shirt / pants: a clean cut at the belt instead of following bone weights (those zig-zag at the hips)
belt_up = np.median(coord_up[covered & strap & (region_group == 2)])
legs = coord_up < belt_up
region = np.zeros((SIZE, SIZE), np.uint8)
region[covered & cloth & ~legs] = 1
region[covered & cloth & legs] = 2
region[covered & strap] = 3
region[covered & ~cloth & ~strap & ~light & ~glass & (region_group == 4) & (mx > 0.06)] = 4   # helmet shell
region[covered & ~cloth & ~strap & ((region_group == 1) | (light & (region_group != 4)))] = 5  # backpack and tanks
region[covered & glass & (region_group == 4)] = 6                                             # visor glass
# one tank band is weighted to the shoulder bone: light grey gear on the arms is backpack too (gloves are near black)
region[covered & ~cloth & ~strap & (region == 0) & (region_group == 3) & (mx > 0.25) & (sat < 0.25)] = 5
# whole islands that are mostly backpack are all backpack (the tank bands follow other bones and were left out)
ids, counts = np.unique(island[covered], return_counts=True)
bp_ids, bp_counts = np.unique(island[region == 5], return_counts=True)
bp_share = dict(zip(bp_ids, bp_counts))
for i, n in zip(ids, counts):
    if i >= 0 and bp_share.get(i, 0) > 0.5 * n:
        m = (island == i) & covered & (region == 0) & ~cloth & ~strap
        region[m] = 5
# the grey bands round the tanks, apart from the tanks themselves (yellow) and their dark bottoms
region[(region == 5) & (sat < 0.2) & (mx > 0.25) & (mx < 0.8)] = 7
# what's left: the mask's air filters (black, on the head), gloves (arms) and boots (legs)
rest = covered & (region == 0) & ~cloth & ~strap & ~light
region[rest & (region_group == 4)] = 8
region[rest & ((region_group == 3) | (region_group == 2))] = 9

um, uM = coord_up[region > 0].min(), coord_up[region > 0].max()
sm, sM = coord_side[region > 0].min(), coord_side[region > 0].max()
os.makedirs(os.path.dirname(OUT), exist_ok=True)
idx = np.nonzero(region.ravel())[0]
qu = np.round((coord_up.ravel()[idx] - um) / (uM - um) * 65535).astype("<u2")
qs = np.round((coord_side.ravel()[idx] - sm) / (sM - sm) * 65535).astype("<u2")
inter = np.empty(len(idx) * 2, "<u2"); inter[0::2] = qu; inter[1::2] = qs
raw = b"STR1" + struct.pack("<Hffff", SIZE, um, uM, sm, sM) + region.tobytes() + inter.tobytes()
with gzip.open(OUT, "wb", 9) as f: f.write(raw)
print("regions", {k: int((region == k).sum()) for k in range(10)}, "height", round(uM - um, 2), "->", OUT, os.path.getsize(OUT), "bytes")

if "--preview" in sys.argv:
    pdir = sys.argv[sys.argv.index("--preview") + 1]
    pal = np.array([[0, 0, 0], [230, 160, 40], [40, 90, 220], [200, 30, 30], [180, 60, 220], [40, 200, 120], [120, 230, 255], [255, 255, 255], [255, 120, 0], [90, 60, 20]], np.uint8)
    prev = (img * 255).astype(np.uint8) // 3 + pal[region] // 3 * 2
    Image.fromarray(prev).save(os.path.join(pdir, "regions_preview.png"))
    # stripes test: vertical stripes on the "side" coordinate, horizontal on "up"
    w = (uM - um) / 28
    st = ((np.floor(coord_side / w) + np.floor(coord_up / w)) % 2).astype(np.uint8)
    chk = np.where((region > 0)[..., None], np.where(st[..., None] == 1, [240, 240, 240], [30, 30, 140]), (img * 255)).astype(np.uint8)
    Image.fromarray(chk).save(os.path.join(pdir, "checker_preview.png"))
