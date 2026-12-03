"""Builds src/SuitTailor/Resources/skeleton.bin, the bone mask for the Skeleton pattern.

Source: More Suits' Skeleton.png (x753, MIT licence, github.com/x753/Lethal-Company-More-Suits,
x753-More_Suits-X.X.X/BepInEx/plugins/moresuits/Skeleton.png). It is painted on the game's own suit layout, so
its texels line up with regions.bin. Only the bone shapes are used: a texel is "bone" when it's near-white in
Skeleton.png and lies on a part the bones are drawn on (shirt, pants, gloves and boots). Nothing else from the
picture is kept (its tank labels are another company's logos).

Format: gzip of b"STK1" + u16 size + size*size bytes (top-down, like regions.bin), each 0..255 = how much bone.
Usage: python -I tools/make_skeleton.py <Skeleton.png> [preview.png]
"""
import gzip, os, struct, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
RES = os.path.join(HERE, "..", "src", "SuitTailor", "Resources")
BONE_PARTS = (1, 2, 9)   # shirt, pants, gloves and boots (regions.bin numbers)

def regions():
    b = gzip.open(os.path.join(RES, "regions.bin")).read()
    assert b[:4] == b"STR1"
    size = struct.unpack_from("<H", b, 4)[0]
    return size, np.frombuffer(b, np.uint8, size * size, 22).reshape(size, size)

def main():
    size, reg = regions()
    img = Image.open(sys.argv[1]).convert("RGB").resize((size, size), Image.LANCZOS)
    a = np.asarray(img).astype(np.float32) / 255
    mx, mn = a.max(2), a.min(2)
    # white = bright and colourless; soft edge between 0.55 and 0.8 brightness
    bone = np.clip((mn - 0.55) / 0.25, 0, 1) * (mx - mn < 0.15)
    keep = np.isin(reg, BONE_PARTS)
    mask = (bone * keep * 255).round().astype(np.uint8)
    for r in range(1, 10):
        m = reg == r
        if m.any(): print(f"region {r}: {m.sum():7d} texels, bone {(bone[m] > 0.5).mean() * 100:5.1f}%")
    out = os.path.join(RES, "skeleton.bin")
    with gzip.open(out, "wb", 9) as f:
        f.write(b"STK1" + struct.pack("<H", size) + mask.tobytes())
    print("wrote", out, os.path.getsize(out), "bytes")
    if len(sys.argv) > 2:
        prev = np.zeros((size, size, 3), np.uint8)
        prev[reg > 0] = (60, 60, 70)
        prev[mask > 127] = (255, 255, 255)
        Image.fromarray(prev).save(sys.argv[2])

main()
