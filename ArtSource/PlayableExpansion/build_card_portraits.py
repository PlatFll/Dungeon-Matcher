"""Export the approved PixelLab card icons using their registered Unity sprite paths."""

import hashlib
import json
from pathlib import Path

from PIL import Image


SOURCE = Path(__file__).resolve().parent / "CardPortraits"
DESTINATION = SOURCE.parents[2] / "Assets/_Game/Resources/UI/UpgradePick/Portraits"


def main():
    manifest = json.loads((SOURCE / "generation.json").read_text(encoding="utf-8"))
    for entry in manifest["selected"]:
        card_id = entry["id"]
        source = SOURCE / f"{card_id}.png"
        if hashlib.sha256(source.read_bytes()).hexdigest() != entry["sourceSHA256"]:
            raise ValueError(f"{source.name} differs from the approved artwork")

        with Image.open(source) as image:
            artwork = image.convert("RGBA")
        bounds = artwork.getchannel("A").getbbox()
        if artwork.size != tuple(manifest["size"]) or bounds is None:
            raise ValueError(f"Unexpected canvas or empty artwork in {source.name}")

        drawing = artwork.crop(bounds)
        canvas = Image.new("RGBA", artwork.size)
        position = ((canvas.width - drawing.width) // 2, (canvas.height - drawing.height) // 2)
        canvas.paste(drawing, position)
        canvas.save(DESTINATION / f"CardArt_{card_id}.png")


if __name__ == "__main__":
    main()
