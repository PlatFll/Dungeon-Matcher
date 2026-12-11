"""Draw the home hall's arch and spandrel at three native rises (Pillow)."""
from math import asin, atan2, cos, hypot, sin
from pathlib import Path

from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[3]
ART = ROOT / "Assets/_Game/Resources/UI/GlobalMenu"
hall = Image.open(ART / "HallTall.png").convert("RGB")
assert hall.width == 360
seam = 108
overlap = 32
height = seam + overlap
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
for course in range(-2, 7):
    top = seam - 11 - 18 * course
    draw.line((49, top, 310, top), fill=joint)
    joints = lower_joints if course % 2 == 0 else upper_joints
    for x in joints:
        draw.line((x, top + 1, x, top + 17), fill=joint)
    # Keep the light narrow, as on the rear stones visible beside the rim.
    ordered = [48] + sorted(joints) + [311]
    for left, right in zip(ordered, ordered[1:]):
        if right - left > 5:
            draw.line((left + 2, top + 1, right - 3, top + 1), fill=edge)

# Continue the piers on their original 18-pixel course, including both mortar
# columns, bevels and the different widths of the outer and inner stones.
for start, end in ((0, 49), (311, 360)):
    course = hall.crop((start, 0, end, 18))
    for y in range(0, seam, course.height):
        stone.paste(course, (start, y))
    stone.paste(hall.crop((start, 0, end, overlap)), (start, seam))


def lay_slabs(image, radius, center_y, thickness):
    """Lay broad, flat-topped blocks on the curved bed of the inner ring."""
    painter = ImageDraw.Draw(image)
    bed = radius + 10
    # Joints in the two courses are staggered. Each end stone projects over
    # its pier by the width of its bevel, following the radial end cut.
    cuts = [asin(x / bed) for x in (-131, -111, -89, -63, -38, -14, 14, 38, 63, 89, 111, 131)]
    face = hall.getpixel((160, 6))
    bevel = hall.getpixel((160, 4))
    foot = hall.getpixel((10, 5))

    def point(distance, angle):
        return round(179.5 + distance * sin(angle)), round(center_y - distance * cos(angle))

    for index, (left, right) in enumerate(zip(cuts, cuts[1:])):
        top = bed + thickness + (index in (2, 5, 8))
        # One dark mortar pixel separates the upright faces. Short chamfers
        # turn the top edge onto the recessed side of each slab.
        joint_gap = .7 / bed
        left += joint_gap
        right -= joint_gap
        corners = [point(bed - 1, left), point(top - 2, left),
                   point(top, left + 2 / top), point(top, right - 2 / top),
                   point(top - 2, right), point(bed - 1, right)]
        painter.polygon(corners, fill=face, outline=joint)
        painter.line([point(top - 2, left + 1 / top), point(top - 1, left + 2 / top),
                      point(top - 1, right - 3 / top)], fill=bevel)
        painter.line([point(bed + 1, left + 1 / bed), point(top - 3, left + 1 / top)], fill=bevel)
        painter.line([point(top - 2, right - 1 / top), point(bed + 1, right - 1 / bed),
                      point(bed + 1, left + 2 / bed)], fill=foot)


def draw_arch(name, rise, slab_thickness):
    """Draw the staggered slab course behind the narrow arch and its keystone."""
    image = stone.copy()
    pixels = image.load()
    left, right = 49, 310
    half_span = (right - left) / 2
    radius = (half_span ** 2 + rise ** 2) / (2 * rise)
    center_y = seam + 31 - rise + radius
    lay_slabs(image, radius, center_y, slab_thickness)
    mid_radius = radius + 5
    joints = [asin(x / mid_radius) for x in (-117, -96, -74, -52, -31, -11, 11, 31, 52, 74, 96, 117)]
    bevel, face, shade = (hall.getpixel(p) for p in ((160, 4), (160, 6), (10, 5)))
    for x in range(left, right + 1):
        dx = x - (left + right) / 2
        for y in range(seam - 36, height):
            dy = center_y - y
            depth = hypot(dx, dy) - radius
            angle = atan2(dx, dy)
            keystone = joints[5] < angle < joints[6]
            outer = 12 if keystone else 10
            inner = -1 if keystone else 0
            if depth > outer:
                continue
            if depth < inner:
                pixels[x, y] = shadow
                continue
            mortar = mid_radius * min(abs(angle - cut) for cut in joints)
            if depth < inner + 1 or depth > outer - 1:
                color = joint
            elif mortar < .6:
                color = wall
            elif depth < inner + 2.5 or mortar < 1.4:
                color = shade
            elif depth > outer - 2.3:
                color = bevel
            else:
                color = face
            pixels[x, y] = color
    image.save(ART / f"{name}.png")


draw_arch("HallUpperLow", 10, 9)
draw_arch("HallUpperMid", 26, 12)
draw_arch("HallUpperCourses", 43, 15)
