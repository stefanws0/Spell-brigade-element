"""blender -b -P scene.py -- <crack style> <spike style> <outdir>
Three Earth casts side by side (different seeds) on the game's own dirt ground."""
import bpy, math, sys, random, os
from mathutils import Vector, Euler

G = "/tmp/claude-0/ga/"
V = "/tmp/claude-0/vfx/"
crack, spike, outdir = sys.argv[-3], sys.argv[-2], sys.argv[-1]
SEEDS = [3, 7, 11]
XS = [-4.6, 0, 4.6]
STAGGER = [0, 5, 10]
FORM = 26
N = 70

bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene
sc.render.engine = 'CYCLES'
sc.cycles.samples = 12
sc.cycles.use_denoising = False
sc.cycles.max_bounces = 3
sc.render.resolution_x, sc.render.resolution_y = 900, 400
sc.frame_start, sc.frame_end = 1, N
sc.render.fps = 24
sc.view_settings.view_transform = 'Standard'


def img(path):
    return bpy.data.images.load(path, check_existing=True)


def tex_mat(name, tex, tint=(1, 1, 1), rough=0.9):
    m = bpy.data.materials.new(name); m.use_nodes = True
    nt = m.node_tree; b = nt.nodes['Principled BSDF']
    t = nt.nodes.new('ShaderNodeTexImage'); t.image = img(G + "tex_" + tex + ".png")
    mix = nt.nodes.new('ShaderNodeMixRGB'); mix.blend_type = 'MULTIPLY'; mix.inputs[0].default_value = 1
    mix.inputs[2].default_value = (*tint, 1)
    nt.links.new(t.outputs[0], mix.inputs[1]); nt.links.new(mix.outputs[0], b.inputs['Base Color'])
    b.inputs['Roughness'].default_value = rough
    try: b.inputs['Specular IOR Level'].default_value = 0.1
    except KeyError: pass
    return m


# ground: the game's world1 dirt, tiled
bpy.ops.mesh.primitive_plane_add(size=1)
gr = bpy.context.object; gr.scale = (16, 10, 1)
gm = tex_mat("ground", "world1_dirt_b")
tc = gm.node_tree.nodes.new('ShaderNodeTexCoord'); mp = gm.node_tree.nodes.new('ShaderNodeMapping')
mp.inputs["Scale"].default_value = (16 / 4.5, 10 / 4.5, 1)
gm.node_tree.links.new(tc.outputs['UV'], mp.inputs[0]); gm.node_tree.links.new(mp.outputs[0], gm.node_tree.nodes['Image Texture'].inputs[0])
gr.data.materials.append(gm)


def decal(x, frames_dir, start):
    bpy.ops.mesh.primitive_plane_add(size=4, location=(x, 0, 0.004))
    o = bpy.context.object
    m = bpy.data.materials.new("decal" + str(x)); m.use_nodes = True; m.blend_method = 'BLEND'
    nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = 1
    t = nt.nodes.new('ShaderNodeTexImage')
    im = img(frames_dir + "/0001.png"); im.source = 'SEQUENCE'; t.image = im
    t.image_user.frame_duration = 60; t.image_user.frame_start = start; t.image_user.frame_offset = 0
    t.image_user.use_auto_refresh = True
    t.extension = 'CLIP'
    nt.links.new(t.outputs[0], b.inputs['Base Color']); nt.links.new(t.outputs[1], b.inputs['Alpha'])
    if crack == "glow":
        nt.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 0.35
    o.data.materials.append(m)


meshes = {}


def mesh(name):
    if name not in meshes:
        bpy.ops.wm.obj_import(filepath=G + "mesh/" + name + ".obj", up_axis='Y', forward_axis='NEGATIVE_Z')
        o = bpy.context.selected_objects[0]
        bpy.context.view_layer.objects.active = o
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        meshes[name] = o.data
        bpy.data.objects.remove(o)
    return meshes[name]


ROCK = tex_mat("rock", "HydraRocks_b", (1.18, 0.92, 0.64))
ROCK_DARK = tex_mat("rockd", "HydraRocks_b", (1.0, 0.76, 0.52))
HYDRA = tex_mat("hydra", "HydraSpike_b")
AMBER = tex_mat("amber", "HydraRocks_b", (1.25, 0.85, 0.42), 0.4)


def obj(meshname, mat, loc, rot, scale):
    o = bpy.data.objects.new(meshname, mesh(meshname)); sc.collection.objects.link(o)
    o.data = o.data.copy(); o.data.materials.clear(); o.data.materials.append(mat)
    o.location = loc; o.rotation_euler = rot; o.scale = (scale,) * 3
    return o


def key(o, f, loc=None, sc_=None, rot=None):
    if loc is not None: o.location = loc; o.keyframe_insert("location", frame=f)
    if sc_ is not None: o.scale = (sc_,) * 3; o.keyframe_insert("scale", frame=f)
    if rot is not None: o.rotation_euler = rot; o.keyframe_insert("rotation_euler", frame=f)


def erupt(o, base, f0, h, s, lean, yaw, hold=12, overshoot=1.15):
    """rise out of the ground fast, overshoot, settle, hold, sink back"""
    rot = Euler((lean, 0, yaw), 'ZXY')
    rot = Euler((-lean * math.sin(yaw), lean * math.cos(yaw), yaw))
    key(o, f0 - 1, loc=base + Vector((0, 0, -h * 1.1)), sc_=s * 0.6, rot=rot)
    key(o, f0 + 3, loc=base + Vector((0, 0, h * 0.06)), sc_=s * overshoot)
    key(o, f0 + 6, loc=base, sc_=s)
    key(o, f0 + 6 + hold, loc=base, sc_=s)
    key(o, f0 + 6 + hold + 10, loc=base + Vector((0, 0, -h * 1.2)), sc_=s * 0.8)


def chunks(rnd, at, f0, n, mat=ROCK_DARK):
    for i in range(n):
        m = rnd.choice(["Mole_rock2", "Rock2_l"])
        s = rnd.uniform(0.35, 0.7)
        o = obj(m, mat, at, (0, 0, 0), s)
        a = rnd.random() * math.tau; sp = rnd.uniform(0.6, 1.4); up = rnd.uniform(1.2, 2.4)
        for k in range(0, 16, 2):
            t = k / 24
            p = at + Vector((math.cos(a) * sp * t * 2, math.sin(a) * sp * t * 2, max(0.05, up * t - 4.9 * t * t)))
            key(o, f0 + k, loc=p, rot=(t * 9 + i, t * 5, t * 7), sc_=s if k < 12 else s * 0.6)
        key(o, f0 + 20, sc_=0.0)
        key(o, f0 - 1, sc_=0.0)


def ring_points(rnd, n, r0, r1):
    pts = []
    base = rnd.random() * math.tau
    for k in range(n):
        a = base + k * math.tau / n + rnd.uniform(-0.25, 0.25)
        r = rnd.uniform(r0, r1)
        pts.append((math.cos(a) * r, math.sin(a) * r, r / 2))
    return pts


for x, seed, st in zip(XS, SEEDS, STAGGER):
    rnd = random.Random(seed * 31 + len(spike))
    d = V + f"fr/{crack}_{seed}"
    if not os.path.exists(d + "/0060.png"):
        os.system(f"python3 {V}cracks.py {crack} {seed} {d}")
    decal(x, d, 1 + st)
    tips = []
    if os.path.exists(d + "/tips.txt"):
        tips = [tuple(map(float, l.split())) for l in open(d + "/tips.txt")]
    c = Vector((x, 0, 0))
    if spike == "tips":     # rock spikes punch up where each crack arm ends, in order
        pts = tips or ring_points(rnd, 6, 1.0, 1.7)
        pts = sorted(pts, key=lambda p: p[2])
        for px, py, df in pts[:7]:
            m = rnd.choice(["Rockslider1_l", "Rockslider2_l", "Rockslider3_l", "Rockslider4_l"])
            s = rnd.uniform(0.36, 0.52)
            yaw = math.atan2(py, px)
            o = obj(m, ROCK, c, (0, 0, 0), s)
            f0 = st + int(df * FORM) + 2
            erupt(o, c + Vector((px * 0.92, py * 0.92, 0)), f0, 2.2 * s, s, math.radians(rnd.uniform(12, 26)), yaw)
            chunks(rnd, c + Vector((px, py, 0.1)), f0, 2)
    elif spike == "tipsboulders":  # 0.3.6 plan: rocks at the crack ends + boulders heaving up inside at the burst
        half = 2.0
        for px, py, df in sorted(tips, key=lambda p: p[2])[:6]:
            m = rnd.choice(["Rockslider1_l", "Rockslider2_l", "Rockslider3_l", "Rockslider4_l"])
            s = half * rnd.uniform(0.16, 0.24)
            o = obj(m, ROCK, c, (0, 0, 0), s)
            f0 = st + int(df * FORM * 0.58 / 0.58)
            erupt(o, c + Vector((px * 0.88, py * 0.88, 0)), f0, 2.2 * s, s, math.radians(rnd.uniform(12, 26)), math.atan2(py, px), hold=FORM - int(df * FORM) + 8)
        nb = rnd.randint(2, 4)
        base = rnd.random() * math.tau
        for k in range(nb):
            a = base + k * math.tau / nb + rnd.uniform(-0.5, 0.5)
            r = half * rnd.uniform(0.2, 0.55)
            m = rnd.choice(["Rock2_l", "Mole_rock2"])
            s = half * rnd.uniform(0.5, 0.75)
            o = obj(m, ROCK_DARK, c, (0, 0, 0), s)
            erupt(o, c + Vector((math.cos(a) * r, math.sin(a) * r, 0.05 * s)), st + FORM + rnd.randint(0, 2), 0.5 * s, s,
                  math.radians(rnd.uniform(4, 14)), rnd.random() * math.tau, hold=10)
        chunks(rnd, c + Vector((0, 0, 0.1)), st + FORM, 5)
        # the real hit radius (decal half-size = 0.95 x radius)
        bpy.ops.mesh.primitive_torus_add(major_radius=half / 0.95, minor_radius=0.025, location=(x, 0, 0.02))
        ring = bpy.context.object
        rm = bpy.data.materials.new("ring"); rm.use_nodes = True
        rb = rm.node_tree.nodes['Principled BSDF']; rb.inputs['Base Color'].default_value = (0.9, 0.1, 0.1, 1)
        rb.inputs['Emission Color'].default_value = (0.9, 0.1, 0.1, 1); rb.inputs['Emission Strength'].default_value = 1.5
        ring.data.materials.append(rm)
    elif spike == "crown":  # a ring of shards bursts up all at once when the crack finishes
        f0 = st + FORM
        for px, py, _ in ring_points(rnd, rnd.randint(6, 8), 0.75, 1.05):
            m = rnd.choice(["Rockslider1_l", "Rockslider2_l", "Rockslider3_l", "Rockslider4_l"])
            s = rnd.uniform(0.32, 0.46)
            o = obj(m, ROCK, c, (0, 0, 0), s)
            erupt(o, c + Vector((px, py, 0)), f0 + rnd.randint(0, 2), 2.2 * s, s, math.radians(rnd.uniform(28, 40)), math.atan2(py, px))
        chunks(rnd, c + Vector((0, 0, 0.1)), f0, 7)
    elif spike == "pillar":  # one big jagged cluster heaves up in the middle
        f0 = st + FORM - 4
        for k in range(rnd.randint(3, 4)):
            m = rnd.choice(["Rockslider3_l", "Rockslider4_l", "Rockslider1_l"])
            s = rnd.uniform(0.42, 0.6) * (1.0 if k == 0 else 0.75)
            a = rnd.random() * math.tau; r = 0 if k == 0 else rnd.uniform(0.3, 0.5)
            o = obj(m, ROCK, c, (0, 0, 0), s)
            erupt(o, c + Vector((math.cos(a) * r, math.sin(a) * r, 0)), f0 + k * 2, 2.4 * s, s, math.radians(rnd.uniform(5, 20)), a, hold=14)
        chunks(rnd, c + Vector((0, 0, 0.1)), f0 + 2, 8)
    elif spike == "crystal":  # amber crystal shards along the arms
        pts = sorted(tips or ring_points(rnd, 6, 1.0, 1.7), key=lambda p: p[2])
        for px, py, df in pts[:7]:
            s = rnd.uniform(0.75, 1.0)
            o = obj("CritRocks", AMBER, c, (0, 0, 0), s)
            f0 = st + int(df * FORM) + 2
            erupt(o, c + Vector((px * 0.85, py * 0.85, 0)), f0, 1.0 * s, s, math.radians(rnd.uniform(5, 15)), math.atan2(py, px))
    elif spike == "hydra":  # what 0.3.1 does today (Hydra boss spike + its red texture)
        f0 = st + FORM
        for px, py, _ in ring_points(rnd, 5, 0.6, 1.1):
            s = rnd.uniform(0.35, 0.5)
            o = obj("Hydra_Spike", HYDRA, c, (0, 0, 0), s)
            erupt(o, c + Vector((px, py, 0)), f0, 2.25 * s, s, math.radians(15), math.atan2(py, px))

for fc in [a for a in bpy.data.actions]:
    for cu in fc.fcurves:
        for kp in cu.keyframe_points:
            kp.interpolation = 'BEZIER'

cam = bpy.data.cameras.new('c'); co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); sc.camera = co
cam.type = 'ORTHO'; cam.ortho_scale = 13.6
co.rotation_euler = (math.radians(50), 0, 0); co.location = (0, -11.92, 10)
l = bpy.data.lights.new('s', 'SUN'); l.energy = 4.0; l.angle = math.radians(8)
lo = bpy.data.objects.new('s', l); sc.collection.objects.link(lo); lo.rotation_euler = (math.radians(38), math.radians(-18), math.radians(25))
w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (0.75, 0.72, 0.68, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 0.9
os.makedirs(outdir, exist_ok=True)
sc.render.filepath = outdir + "/f"
sc.render.image_settings.file_format = 'PNG'
if len(sys.argv) > 4 and sys.argv[-4] == "still":
    for f in (14, 30, 40):
        sc.frame_set(f); sc.render.filepath = outdir + f"/still{f}"; bpy.ops.render.render(write_still=True)
else:
    bpy.ops.render.render(animation=True)
