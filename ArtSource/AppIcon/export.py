"""Export the app icon and Android layers from the editable LibreSprite drawing.

Run with Python, Pillow, and LibreSprite. Pass --libresprite PATH if it is not on PATH.
"""
import argparse
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
OUTPUT = HERE.parents[1] / "Assets/_Game/Art/Branding/Launcher"
SOURCE = HERE / "DungeonMatcher.aseprite"
NEAREST = Image.Resampling.NEAREST


def render(editor, path, layer=None):
    args = ["--layer", layer] if layer else []
    subprocess.run([editor, "-b", *args, str(SOURCE), "--save-as", str(path)], check=True)
    with Image.open(path) as png:
        return png.convert("RGBA")


def extend_edge(pos, repeat):
    if pos < 0:
        return (-pos - 1) % repeat
    if pos > 127:
        return 127 - (pos - 128) % repeat
    return pos


def export(editor):
    OUTPUT.mkdir(exist_ok=True)
    with TemporaryDirectory() as scratch:
        temp = Path(scratch)
        native = render(editor, temp / "native.png")
        room = render(editor, temp / "room.png", "Masonry, torches and board jewels")
        relic = render(editor, temp / "relic.png", "Relic, gold and plinth")
    if native.size != (128, 128) or native.getchannel("A").getextrema() != (255, 255):
        raise ValueError("The launcher drawing must be opaque and 128 x 128.")
    if Image.alpha_composite(room, relic).tobytes() != native.tobytes():
        raise ValueError("The adaptive layers must reconstruct the native drawing.")

    native.convert("RGB").resize((1024, 1024), NEAREST).save(OUTPUT / "DungeonMatcher.png", optimize=True)
    # The central 144 of these 216 units are the launcher's visible viewport.
    # Leave eight extra units of stone on each side of the 128-unit drawing.
    background = Image.new("RGB", (216, 216))
    for y in range(216):
        sy = extend_edge(y - 44, 5 if y < 44 else 7)
        for x in range(216):
            sx = extend_edge(x - 44, 7)
            background.putpixel((x, y), room.getpixel((sx, sy))[:3])
    foreground = Image.new("RGBA", background.size)
    foreground.paste(relic, (44, 44))
    background.resize((432, 432), NEAREST).save(OUTPUT / "Alcove.png", optimize=True)
    foreground.resize((432, 432), NEAREST).save(OUTPUT / "Relic.png", optimize=True)

    layers = Image.alpha_composite(background.convert("RGBA"), foreground)
    circle = layers.crop((36, 36, 180, 180)).resize((576, 576), NEAREST)
    mask = Image.new("L", circle.size)
    ImageDraw.Draw(mask).ellipse((0, 0, 575, 575), fill=255)
    circle.putalpha(mask)
    circle.resize((192, 192), NEAREST).save(OUTPUT / "Round.png", optimize=True)

    # Unity's launcher generator filters even Point textures when the slot size
    # differs from the input size. Give each Android slot its exact pixel grid.
    android = OUTPUT / "Android"
    android.mkdir(exist_ok=True)
    for size in (36, 48, 72, 96, 144, 192):
        native.convert("RGB").resize((size, size), NEAREST).save(android / f"Legacy-{size}.png", optimize=True)
        if size < 192:
            circle.resize((size, size), NEAREST).save(android / f"Round-{size}.png", optimize=True)
    for size in (81, 108, 162, 216, 324):
        for name, layer in (("Alcove", background), ("Relic", foreground)):
            layer.resize((size, size), NEAREST).save(android / f"{name}-{size}.png", optimize=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--libresprite", default="libresprite")
    export(parser.parse_args().libresprite)
