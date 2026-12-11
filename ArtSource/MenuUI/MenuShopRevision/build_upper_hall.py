"""Generate the native masonry immediately above the home hall (Pillow)."""
from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[3]
ART = ROOT / "Assets/_Game/Resources/UI/GlobalMenu"
hall = Image.open(ART / "HallTall.png").convert("RGB")
assert hall.width == 360
height = 108
stone = Image.new("RGB", (hall.width, height))
draw = ImageDraw.Draw(stone)

# Sample the masonry and its mortar from the arch itself.
joint = hall.getpixel((66, 0))
wall = hall.getpixel((50, 0))
shadow = hall.getpixel((160, 0))
edge = hall.getpixel((21, 5))

# The back wall's lowest course is already visible on either side of the arch.
# Its upright joints cross the join at these exact source columns.
lower_joints = [x for x in range(49, 311) if hall.getpixel((x, 0)) == joint]
lower_joints += [144, 169, 195, 217]
upper_joints = [55, 80, 102, 128, 153, 179, 202, 229, 252, 275, 299]
draw.rectangle((0, 0, 359, height - 1), fill=wall)
for course in range(-1, 7):
    top = height - 11 - 18 * course
    draw.line((49, top, 310, top), fill=joint)
    joints = lower_joints if course % 2 == 0 else upper_joints
    for x in joints:
        draw.line((x, top + 1, x, top + 17), fill=joint)
    # Keep the light narrow, as on the rear stones visible beside the rim.
    ordered = [48] + sorted(joints) + [311]
    for left, right in zip(ordered, ordered[1:]):
        if right - left > 5:
            draw.line((left + 2, top + 1, right - 3, top + 1), fill=edge)

# Finish the cut-off crown with a shallow outer stone course. Its ends descend
# behind the existing rim. The crown meets the dark lip already in the old art.
for x in range(130, 230):
    distance = abs(x - 179.5) / 50
    crest = height - 4 + round(4 * distance ** 2)
    draw.line((x, crest, x, height - 1), fill=shadow)

# Continue the piers on their original 18-pixel course, including both mortar
# columns, bevels and the different widths of the outer and inner stones.
for start, end in ((0, 49), (311, 360)):
    course = hall.crop((start, 0, end, 18))
    for y in range(0, height, course.height):
        stone.paste(course, (start, y))

stone.save(ART / "HallUpperCourses.png")
