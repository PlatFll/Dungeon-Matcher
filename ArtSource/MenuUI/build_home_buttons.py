"""Rebuild the Home nine-slice faces from the approved Options pixels. Run with Pillow."""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
MENU = ROOT / "Assets/_Game/Resources/UI/GlobalMenu"
DEST = MENU / "HomeActions"
STATES = ("", "Hover", "Pressed", "Disabled")

# The neutral Options row ships only a resting face. Change its three large
# stone planes for each state, keeping the original outline and silver caps.
SLATE = ((20, 24, 39), (28, 34, 53), (40, 45, 67))
PLANES = {
    "Hover": ((29, 32, 50), (45, 47, 68), (65, 65, 88)),
    "Pressed": ((15, 18, 29), (22, 26, 41), (32, 36, 53)),
    "Disabled": ((24, 25, 34), (37, 38, 48), (44, 45, 56)),
}


def compact_face(source, cap):
    """Keep corners at 1:1 and put one flat texel between opposite borders."""
    width, height = source.size
    rim = 14
    face = Image.new("RGBA", (2 * cap + 1, 2 * rim + 1))
    columns = list(range(cap)) + [width // 2] + list(range(width - cap, width))
    rows = list(range(rim)) + [height // 2] + list(range(height - rim, height))
    face.putdata([source.getpixel((x, y)) for y in rows for x in columns])
    return face


def main():
    DEST.mkdir(exist_ok=True)
    for name, original in (("Slate", "Row"), ("Play", "ButtonGreen"), ("End", "ButtonRed")):
        for state in STATES:
            suffix = "" if name == "Slate" else state
            with Image.open(MENU / "SettingsV2" / (original + suffix + ".png")) as image:
                face = compact_face(image.convert("RGBA"), 16 if name == "Slate" else 26)
            if name == "Slate" and state:
                replacements = dict(zip(SLATE, PLANES[state]))
                pixels = [face.getpixel((x, y)) for y in range(face.height) for x in range(face.width)]
                face.putdata([(*replacements.get(pixel[:3], pixel[:3]), pixel[3]) for pixel in pixels])
            face.save(DEST / (name + state + ".png"), optimize=True)
    with Image.open(ROOT / "Assets/_Game/Art/UI/SilverRoyalRelic/Stage02/SettingsGear.png") as cog:
        cog.convert("RGBA").resize((24, 24), Image.Resampling.NEAREST).save(DEST / "Cog.png", optimize=True)


if __name__ == "__main__":
    main()
