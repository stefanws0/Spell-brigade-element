"""Packs rendered frames into the flipbook files the mod embeds.
    python3 tools/vfx/pack_sheets.py <frames_root> <out_dir>
Each <name>.sheet is gzip(header + raw RGBA): 'SBEF', u16 frameW, u16 frameH, u16 cols, u16 rows, u16 frames,
then the sheet's pixels bottom row first (Unity's texture order). Unity has no PNG decoder exposed to IL2CPP mods
here, so the mod loads raw pixels straight into a Texture2D."""
import sys, glob, gzip, struct, os
from PIL import Image

root, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
for name in ("crack", "burst"):
    files = sorted(glob.glob(os.path.join(root, name, "*.png")))
    ims = [Image.open(f).convert("RGBA") for f in files]
    w, h = ims[0].size
    cols = 4
    rows = (len(ims) + cols - 1) // cols
    sheet = Image.new("RGBA", (cols * w, rows * h), (0, 0, 0, 0))
    for i, im in enumerate(ims):
        sheet.paste(im, ((i % cols) * w, (i // cols) * h))
    # premultiply-free straight alpha; clear colour of fully transparent pixels so gzip packs them well
    px = sheet.load()
    for y in range(sheet.height):
        for x in range(sheet.width):
            if px[x, y][3] == 0:
                px[x, y] = (0, 0, 0, 0)
    sheet.save(os.path.join(out, name + "_sheet.png"))
    raw = sheet.transpose(Image.FLIP_TOP_BOTTOM).tobytes()
    data = b"SBEF" + struct.pack("<5H", w, h, cols, rows, len(ims)) + raw
    with gzip.open(os.path.join(out, name + ".sheet"), "wb", 9) as f:
        f.write(data)
    print(name, sheet.size, len(ims), "frames", os.path.getsize(os.path.join(out, name + ".sheet")), "bytes")
