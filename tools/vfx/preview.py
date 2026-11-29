"""Contact sheet of rendered frames over a floor-like background, for checking the look.
    python3 tools/vfx/preview.py <frames_dir> <out.png>"""
import sys, glob
from PIL import Image

files = sorted(glob.glob(sys.argv[1] + "/*.png"))
ims = [Image.open(f).convert("RGBA") for f in files]
w, h = ims[0].size
cols = 8
rows = (len(ims) + cols - 1) // cols
sheet = Image.new("RGBA", (cols * w, rows * h), (92, 96, 84, 255))  # mossy stone floor tone
for i, im in enumerate(ims):
    sheet.alpha_composite(im, ((i % cols) * w, (i // cols) * h))
sheet.convert("RGB").save(sys.argv[2])
