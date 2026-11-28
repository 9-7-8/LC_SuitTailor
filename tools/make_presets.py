"""python -I tools/make_presets.py
Turns Company R&D's 164 robot colour palettes into Suit Tailor presets (src/SuitTailor/Resources/presets.json).

Mapping (the user, 2026-11-27): panels -> shirt and pants, metal -> helmet, trim -> straps,
visor -> trim colour but translucent, backpack -> a mix of metal and trim (tanks metal, bands trim),
gloves and boots -> trim (2026-11-27, later the same day). The mask's air filters follow the straps (trim).

Palette values are hex strings; a blank one means "the factory robot's colour" (the medians of the factory
texture under each paint mask: panels #0f1626, trim #824b0d, metal #444248). "DARK:k" is the factory colour
greyed and darkened by k; "RAINBOW" becomes the rainbow pattern."""
import json, os

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(os.path.dirname(ROOT), "lethal-company", "unity-assets", "Robot", "Textures", "palettes.json")
OUT = os.path.join(ROOT, "src", "SuitTailor", "Resources", "presets.json")
FACTORY = {"body": "#0f1626", "accent": "#824b0d", "metal": "#444248"}

def colour(v, key):
    if v is None or v == "RAINBOW": return FACTORY[key]
    if v.startswith("DARK:"):
        k = float(v[5:]); h = FACTORY[key].lstrip("#")
        r, g, b = (int(h[i:i + 2], 16) for i in (0, 2, 4))
        L = 0.2126 * r + 0.7152 * g + 0.0722 * b
        mix = lambda c: max(0, min(255, round((L * 0.85 + c * 0.15) * k * 2.2)))
        return "#%02x%02x%02x" % (mix(r), mix(g), mix(b))
    return v.lower()

def title(name):
    return " ".join(w.capitalize() for w in name.replace("_", "-").split("-"))

presets = []
for p in json.load(open(SRC, encoding="utf-8")):
    panels, trim, metal = colour(p["body"], "body"), colour(p["accent"], "accent"), colour(p["metal"], "metal")
    straps_pattern = 7 if p["accent"] == "RAINBOW" else 0      # 7 = rainbow
    presets.append({
        "name": title(p["name"]),
        "shirt": {"pattern": 0, "a": panels, "b": trim},
        "pants": {"pattern": 0, "a": panels, "b": trim},
        "straps": {"pattern": straps_pattern, "a": trim, "b": metal},
        "helmet": {"pattern": 0, "a": metal, "b": trim},
        "backpack": {"pattern": 6, "a": metal, "b": trim},    # 6 = two-tone: tanks metal, the bands round them trim
        "gear": {"pattern": 0, "a": trim, "b": metal},        # gloves and boots
        "visor": trim, "visorAlpha": 0.45, "pantsMatch": True,
    })
os.makedirs(os.path.dirname(OUT), exist_ok=True)
json.dump(presets, open(OUT, "w", encoding="utf-8", newline="\n"), indent=1)
print(len(presets), "presets ->", OUT)
