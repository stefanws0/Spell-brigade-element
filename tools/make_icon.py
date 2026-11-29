"""Draw the Thunderstore icon (thunderstore/icon.png, 256x256) in the badge style of the other mods: white ring,
black disc, an ochre cracked-ground burst in the middle. Transparent outside the badge.

Usage: python -I tools/make_icon.py thunderstore/icon.png
"""
import math
import sys

from PIL import Image, ImageDraw

S = 1024
OUT = 256


def main(dst):
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    c = S / 2
    d.ellipse([8, 8, S - 8, S - 8], fill=(20, 20, 20, 255))
    d.ellipse([28, 28, S - 28, S - 28], fill=(245, 245, 245, 255))
    d.ellipse([60, 60, S - 60, S - 60], fill=(8, 8, 8, 255))
    # Burst ring
    d.ellipse([c - 330, c - 330, c + 330, c + 330], outline=(217, 168, 91, 255), width=34)
    # Cracks: jagged lines out of the centre
    for i in range(7):
        a = i * 2 * math.pi / 7 + 0.3 * math.sin(i * 2.1)
        pts = [(c, c)]
        r = 0
        while r < 300:
            r += 55
            w = 0.25 * math.sin(r / 40 + i)
            pts.append((c + r * math.cos(a + w), c + r * math.sin(a + w)))
        d.line(pts, fill=(176, 122, 58, 255), width=26, joint="curve")
    d.ellipse([c - 70, c - 70, c + 70, c + 70], fill=(120, 78, 36, 255))
    img.resize((OUT, OUT), Image.LANCZOS).save(dst)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "thunderstore/icon.png")
