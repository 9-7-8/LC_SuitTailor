"""python -I tools/make_button.py
The picture on Suit Tailor's own menu button (used when MoreCompany isn't installed): the mod icon (release/icon.png)
with its plain background made transparent, like MoreCompany's party hat. Writes src/SuitTailor/Resources/button.png."""
import os
from collections import deque
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
img = Image.open(os.path.join(ROOT, "release", "icon.png")).convert("RGBA")
w, h = img.size
px = img.load()
bg = px[0, 0]


def near(c, tol=26):
    return all(abs(int(c[i]) - int(bg[i])) <= tol for i in range(3))


# flood fill from every edge pixel that matches the background, so dark parts inside the suit stay
seen = [[False] * h for _ in range(w)]
q = deque((x, y) for x in range(w) for y in (0, h - 1)) + deque((x, y) for y in range(h) for x in (0, w - 1))
while q:
    x, y = q.popleft()
    if x < 0 or y < 0 or x >= w or y >= h or seen[x][y] or not near(px[x, y]):
        continue
    seen[x][y] = True
    q.extend(((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))
out = img.copy()
op = out.load()
for x in range(w):
    for y in range(h):
        if seen[x][y]:
            op[x, y] = (0, 0, 0, 0)
out = out.crop(out.getbbox())
dst = os.path.join(ROOT, "src", "SuitTailor", "Resources", "button.png")
out.save(dst)
print("wrote", dst, out.size)
