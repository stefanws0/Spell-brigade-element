"""
Renders the Earth Aftershock flipbooks with Blender (Cycles, CPU, transparent background).

    blender -b -P tools/vfx/earth_vfx.py -- <out_dir> [crack|burst|all] [frame_px]

Writes <out_dir>/crack/0001.png.. and <out_dir>/burst/0001.png.. ; tools/vfx/pack_sheets.py turns them into
the sprite sheets the mod embeds.

crack: 16 frames, seen straight from above (orthographic). Frames 1-6 the ground splits open from the
       centre, frames 7-16 the cracks fill with a building amber glow (the mod loops 13-16 while it waits).
burst: 16 frames, perspective from above so rising rock has height. Rock spikes punch up in a ring,
       shards fly out, a sand shockwave rolls outward, then everything sinks and fades.
The ground plane itself is never rendered: only what sits on it, so the sprites lay over any floor.
"""

import bpy, bmesh, math, random, sys, os
from mathutils import Vector, noise

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "/tmp/earth_vfx"
WHICH = argv[1] if len(argv) > 1 else "all"
PX = int(argv[2]) if len(argv) > 2 else 256
SEED = int(argv[3]) if len(argv) > 3 else 7  # crack pattern variant
FRAMES = 16

# Earth palette (matches the mod's ochre UI colour B07A3D)
SOIL_DARK = (0.035, 0.020, 0.010, 1)
SOIL = (0.28, 0.16, 0.07, 1)
OCHRE = (0.69, 0.48, 0.24, 1)
SAND = (0.86, 0.72, 0.50, 1)
GLOW = (1.0, 0.42, 0.08, 1)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = 24
    sc.cycles.use_denoising = False
    sc.render.film_transparent = True
    sc.render.resolution_x = PX
    sc.render.resolution_y = PX
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.view_settings.view_transform = "Standard"
    sc.frame_start = 1
    sc.frame_end = FRAMES
    w = bpy.data.worlds.new("w")
    w.use_nodes = True
    w.node_tree.nodes["Background"].inputs[0].default_value = (0.5, 0.45, 0.4, 1)
    w.node_tree.nodes["Background"].inputs[1].default_value = 0.35
    sc.world = w
    return sc


def sun(angle=(math.radians(35), math.radians(-20), math.radians(30)), power=3.5):
    d = bpy.data.lights.new("sun", "SUN")
    d.energy = power
    d.angle = math.radians(8)
    o = bpy.data.objects.new("sun", d)
    o.rotation_euler = angle
    bpy.context.scene.collection.objects.link(o)


def holdout_ground():
    """Invisible floor: renders as transparent but hides whatever is below ground level."""
    bpy.ops.mesh.primitive_plane_add(size=8, location=(0, 0, 0))
    g = bpy.context.active_object
    m = bpy.data.materials.new("holdout")
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    o = nt.nodes.new("ShaderNodeOutputMaterial")
    h = nt.nodes.new("ShaderNodeHoldout")
    nt.links.new(h.outputs[0], o.inputs["Surface"])
    g.data.materials.append(m)
    return g


def camera(ortho, height=6.0, scale=2.0, lens=50):
    c = bpy.data.cameras.new("cam")
    if ortho:
        c.type = "ORTHO"
        c.ortho_scale = scale
    else:
        c.lens = lens
    o = bpy.data.objects.new("cam", c)
    o.location = (0, 0, height)
    bpy.context.scene.collection.objects.link(o)
    bpy.context.scene.camera = o
    return o


def mat(name, color, rough=0.9, emit=None, emit_strength=0.0, alpha=1.0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    m.blend_method = "BLEND"
    nt = m.node_tree
    b = nt.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = color
    b.inputs["Roughness"].default_value = rough
    if emit:
        b.inputs["Emission Color"].default_value = emit
        b.inputs["Emission Strength"].default_value = emit_strength
    b.inputs["Alpha"].default_value = alpha
    return m


def key(sock, frame, value):
    sock.default_value = value
    sock.keyframe_insert("default_value", frame=frame)


def link(o):
    bpy.context.scene.collection.objects.link(o)
    return o


def rock_mesh(name, radius, seed, squash=1.0, detail=2):
    rnd = random.Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=radius)
    off = Vector((rnd.random() * 10, rnd.random() * 10, rnd.random() * 10))
    for v in bm.verts:
        n = noise.noise(v.co * (2.2 / radius) + off)
        v.co *= 1.0 + 0.35 * n
        v.co.z *= squash
    # flat facets = chiselled rock
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for p in me.polygons:
        p.use_smooth = False
    return me


# ---------------------------------------------------------------- crack
def crack_paths(seed=7):
    """Branching random walks from the centre. Returns list of (points, start_t, end_t, width)."""
    rnd = random.Random(seed)
    paths = []

    def walk(origin, ang, length, width, t0, depth):
        pts = [origin.copy()]
        p = origin.copy()
        steps = max(3, int(length / 0.07))
        seg = length / steps
        for i in range(steps):
            ang += rnd.uniform(-0.38, 0.38)
            p = p + Vector((math.cos(ang), math.sin(ang), 0)) * seg
            pts.append(p.copy())
            if depth < 2 and i > 1 and rnd.random() < 0.28:
                side = rnd.choice((-1, 1))
                frac = i / steps
                walk(p, ang + side * rnd.uniform(0.5, 1.0), length * (1 - frac) * rnd.uniform(0.45, 0.75),
                     width * 0.6, t0 + (1 - t0) * frac * 0.8, depth + 1)
        t1 = min(1.0, t0 + 0.55 + 0.3 * rnd.random())
        paths.append((pts, t0, t1, width))

    arms = rnd.randint(5, 8)
    for i in range(arms):
        a = i * 2 * math.pi / arms + rnd.uniform(-0.3, 0.3)
        walk(Vector((math.cos(a), math.sin(a), 0)) * 0.08, a, rnd.uniform(0.55, 0.85), 0.032, 0.0, 0)
    return paths


def make_curve(name, pts, width, material, z):
    cu = bpy.data.curves.new(name, "CURVE")
    cu.dimensions = "3D"
    cu.bevel_depth = width
    cu.bevel_resolution = 1
    cu.use_fill_caps = True
    cu.bevel_factor_mapping_end = "SPLINE"
    sp = cu.splines.new("POLY")
    sp.points.add(len(pts) - 1)
    for i, p in enumerate(pts):
        sp.points[i].co = (p.x, p.y, z, 1)
        # taper: thick at the root, hairline at the tip
        sp.points[i].radius = max(0.08, 1.0 - i / max(1, len(pts) - 1))
    o = bpy.data.objects.new(name, cu)
    o.data.materials.append(material)
    return link(o)


def render_crack():
    sc = reset()
    camera(ortho=True, scale=2.0)
    holdout_ground()
    sun(angle=(math.radians(30), 0, math.radians(40)), power=3.0)

    groove = mat("groove", SOIL_DARK, emit=GLOW, emit_strength=0.0)
    rim = mat("rim", SOIL, rough=1.0)
    rim_bsdf = rim.node_tree.nodes["Principled BSDF"]
    glow_sock = groove.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"]

    grow_end = 6  # frames over which the ground splits open
    for n, (pts, t0, t1, w) in enumerate(crack_paths(SEED)):
        rim_o = make_curve(f"rim{n}", pts, w * 1.5, rim, -0.03)
        core_o = make_curve(f"core{n}", pts, w * 0.6, groove, 0.0)
        for o in (rim_o, core_o):
            f0 = 1 + t0 * (grow_end - 1)
            f1 = 1 + t1 * (grow_end - 1)
            o.data.bevel_factor_end = 0.0
            o.data.keyframe_insert("bevel_factor_end", frame=f0)
            o.data.bevel_factor_end = 1.0
            o.data.keyframe_insert("bevel_factor_end", frame=f1)

    # centre: a sunken hole with a ring of upturned chips
    hole = bpy.data.objects.new("hole", rock_mesh("hole", 0.13, 3, squash=0.15))
    hole.data.materials.append(groove)
    link(hole)
    hole.scale = (0.01, 0.01, 0.01)
    hole.keyframe_insert("scale", frame=1)
    hole.scale = (1, 1, 1)
    hole.keyframe_insert("scale", frame=3)
    chip_m = mat("chip", SOIL, rough=0.8)
    rnd = random.Random(11)
    for i in range(14):
        a = rnd.uniform(0, 2 * math.pi)
        r = rnd.uniform(0.12, 0.42)
        c = bpy.data.objects.new(f"chip{i}", rock_mesh(f"chip{i}", rnd.uniform(0.025, 0.05), 100 + i, squash=0.5, detail=1))
        c.data.materials.append(chip_m if i % 3 else rim)
        c.location = (math.cos(a) * r, math.sin(a) * r, 0.02)
        c.rotation_euler = (rnd.uniform(0, 3), rnd.uniform(0, 3), rnd.uniform(0, 3))
        link(c)
        appear = 1 + (r / 0.42) * (grow_end - 1)
        c.scale = (0, 0, 0)
        c.keyframe_insert("scale", frame=appear)
        c.scale = (1, 1, 1)
        c.keyframe_insert("scale", frame=appear + 1)

    # glow: dark until the crack is open, then builds with a quickening pulse
    key(glow_sock, 1, 0.0)
    key(glow_sock, grow_end + 1, 0.0)
    for f in range(grow_end + 2, FRAMES + 1):
        k = (f - grow_end - 1) / (FRAMES - grow_end - 1)
        pulse = 0.75 + 0.25 * math.sin(f * 2.4)
        key(glow_sock, f, (0.06 + 1.6 * k * k) * pulse)

    out(sc, "crack")


# ---------------------------------------------------------------- burst
def render_burst():
    sc = reset()
    sc.cycles.samples = 32
    camera(ortho=False, height=5.6, lens=50)  # sees about +-1.15 at ground level
    holdout_ground()
    sun(angle=(math.radians(40), math.radians(-15), math.radians(35)), power=4.0)
    rnd = random.Random(21)

    rock_m = mat("rock", SOIL, rough=0.85)
    rock2_m = mat("rock2", OCHRE, rough=0.9)
    glow_m = mat("hot", SOIL_DARK, emit=GLOW, emit_strength=6.0)

    # 1) shockwave: a flat torus of sand rolling outwards and thinning
    bpy.ops.mesh.primitive_torus_add(major_radius=1.0, minor_radius=0.05, major_segments=64, minor_segments=12)
    ring = bpy.context.active_object
    ring.scale = (0.15, 0.15, 0.35)
    ring_m = mat("ring", SAND, rough=1.0, alpha=0.9)
    ring.data.materials.append(ring_m)
    ring_a = ring_m.node_tree.nodes["Principled BSDF"].inputs["Alpha"]
    for f, s, a in ((1, 0.15, 0.95), (4, 0.6, 0.85), (9, 0.95, 0.45), (13, 1.05, 0.0)):
        ring.scale = (s, s, 0.6 * (1.1 - s * 0.6))
        ring.keyframe_insert("scale", frame=f)
        key(ring_a, f, a)

    # 2) rock spikes punching up in two rings, then sinking back
    spikes = []
    for i in range(11):
        inner = i < 5
        a = i * 2 * math.pi / (5 if inner else 6) + (0 if inner else 0.5) + rnd.uniform(-0.2, 0.2)
        r = (0.22 if inner else 0.5) + rnd.uniform(-0.05, 0.05)
        h = (0.75 if inner else 0.5) * rnd.uniform(0.8, 1.2)
        bpy.ops.mesh.primitive_cone_add(vertices=5, radius1=rnd.uniform(0.09, 0.13), radius2=0.0, depth=h)
        o = bpy.context.active_object
        o.data.materials.append(rock_m if i % 2 else rock2_m)
        bm = bmesh.new(); bm.from_mesh(o.data)
        for v in bm.verts:
            v.co += Vector((rnd.uniform(-1, 1), rnd.uniform(-1, 1), rnd.uniform(-0.5, 0.5))) * 0.025
        bm.to_mesh(o.data); bm.free()
        tilt = math.radians(rnd.uniform(18, 32))
        o.rotation_euler = (0, tilt, a)
        base = Vector((math.cos(a) * r, math.sin(a) * r, 0))
        rise0 = 1 + (0 if inner else 1)
        for f, z, s in ((rise0, -h * 0.6, 0.4), (rise0 + 2, h * 0.38, 1.0), (rise0 + 3, h * 0.33, 1.0),
                        (10, h * 0.3, 0.95), (15, -h * 0.6, 0.7)):
            o.location = base + Vector((0, 0, z))
            o.scale = (s, s, s)
            o.keyframe_insert("location", frame=f)
            o.keyframe_insert("scale", frame=f)
        spikes.append(o)

    # 3) glowing fissure disc in the middle that flashes on impact
    hot = bpy.data.objects.new("hot", rock_mesh("hot", 0.2, 5, squash=0.05))
    hot.data.materials.append(glow_m)
    link(hot)
    gs = glow_m.node_tree.nodes["Principled BSDF"].inputs["Emission Strength"]
    for f, v in ((1, 12.0), (3, 6.0), (7, 1.5), (12, 0.0)):
        key(gs, f, v)
    for f, sc_ in ((1, 1.0), (10, 0.9), (14, 0.0)):
        hot.scale = (sc_, sc_, sc_)
        hot.keyframe_insert("scale", frame=f)

    # 4) shards: ballistic, tumbling, outward; seen from above they grow as they rise
    for i in range(16):
        me = rock_mesh(f"shard{i}", rnd.uniform(0.035, 0.07), 200 + i, squash=rnd.uniform(0.5, 0.9), detail=1)
        o = bpy.data.objects.new(f"shard{i}", me)
        o.data.materials.append(rock_m if i % 3 else rock2_m)
        link(o)
        a = rnd.uniform(0, 2 * math.pi)
        speed = rnd.uniform(0.9, 1.5)
        up = rnd.uniform(1.4, 2.4)
        spin = Vector((rnd.uniform(-9, 9), rnd.uniform(-9, 9), rnd.uniform(-9, 9)))
        for f in range(1, FRAMES + 1):
            t = (f - 1) / 24.0 * 1.4  # seconds of flight
            z = max(0.0, 0.05 + up * t - 4.9 * t * t)
            d = 0.1 + speed * t
            o.location = (math.cos(a) * d, math.sin(a) * d, z)
            o.rotation_euler = tuple(spin * t)
            s = 1.0 if f < 12 else max(0.0, 1 - (f - 11) / 5)
            o.scale = (s, s, s)
            o.keyframe_insert("location", frame=f)
            o.keyframe_insert("rotation_euler", frame=f)
            o.keyframe_insert("scale", frame=f)

    # dust is added live in game (see Game/Dust.cs), soft sprites look better than rendered balls

    out(sc, "burst")


def out(sc, name):
    d = os.path.join(OUT, name)
    os.makedirs(d, exist_ok=True)
    for f in range(1, FRAMES + 1):
        sc.frame_set(f)
        sc.render.filepath = os.path.join(d, f"{f:04d}.png")
        bpy.ops.render.render(write_still=True)
    print(f"[earth_vfx] wrote {FRAMES} frames to {d}")


if WHICH in ("crack", "all"):
    render_crack()
if WHICH in ("burst", "all"):
    render_burst()
