# Earth VFX (Blender)

The crack and burst animations are rendered in Blender and embedded in the mod as sprite sheets.

```
blender -b -P tools/vfx/earth_vfx.py -- /tmp/earth_vfx all 256     # renders 16 + 16 frames (Cycles, CPU)
python3 tools/vfx/pack_sheets.py /tmp/earth_vfx src/SpellBrigadeElements/Assets
python3 tools/vfx/preview.py /tmp/earth_vfx/burst /tmp/burst.png   # contact sheet over a floor colour
```

`*.sheet` = gzip of `SBEF` + 5 x u16 (frame w, frame h, cols, rows, frames) + raw RGBA, bottom row first.
`preview/` holds PNG copies of the current sheets for looking at.
Tested with Blender 4.0.
