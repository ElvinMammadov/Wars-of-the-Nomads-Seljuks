"""Builds the regional map's settlements in Blender and exports them for Unity: a walled City, a Town and the Seljuk Camp.

    blender -b -P Tools/blender/settlement.py -- [--out DIR] [--preview DIR]

Static, vertex-coloured, authored in Unity space (see kit.py). Each model stands on a plinth that reaches below y=0 so it sits
on sloping relief without gaps. The shapes are general medieval Khorasan types, not any one site: mud-brick walls with
crenellations and round towers, a citadel, a domed mosque with a minaret and flat-roofed houses; the camp is felt yurts with
their doors to the south, a tether line, horses and a flock. All geometry is original and stylized; see docs/khorasan-art.md.
"""
import bpy, math, os, random, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
from mathutils import Vector

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
def option(name, default=None):
    return argv[argv.index(name) + 1] if name in argv else default

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = option('--out', os.path.join(ROOT, 'Assets/WarsOfTheNomads/Art/Resources/Settlements'))
PREVIEW = option('--preview')

C = dict(wall=0xdcc398, wallTop=0xf0ddb4, tower=0xd0b184, earth=0x6e5a40, dust=0x8f7753, gate=0x3f2c20, gateTop=0xe6cf9f,
         house=(0xe8d2a8, 0xdec398, 0xd3b488, 0xefdab4, 0xe0c79d), roof=0xf4e7c9, dome=0x2f9e94, domeTrim=0xe0bf6c, brick=0xc79c6a,
         door=0x4e3425, felt=0xf5eedc, cloth=0xa8452f, wood=0x6b4a33, rope=0x7a6650, grass=0x7d8a52, tree=0x35582f, trunk=0x5a4332,
         horseA=0x7a4f33, horseB=0x4d3a2c, horseC=0xb4ad9f, sheep=0xf3eee0, fire=0xe9822f, stone=0x8f877a)
BONES = [('Root', (0, 0, 0), (0, .1, 0), None)]


def dome(m, p, r, color, n=12):
    x, y, z = p
    m.ring((x, y, z), r, r, .86, r * .35, color, n)
    m.ring((x, y + r * .35, z), r * .86, r * .86, .55, r * .30, color, n)
    m.ring((x, y + r * .65, z), r * .47, r * .47, 0, r * .36, color, n)


def tower(m, x, z, r, h, color=None):
    """A round tower: shaft, a wider crenellated head and a low cap."""
    color = color or C['tower']
    m.ring((x, 0, z), r * 1.1, r * 1.1, .92, h, color, 10)
    m.ring((x, h, z), r * 1.22, r * 1.22, 1.0, h * .09, C['wallTop'], 10)
    for k in range(8):
        a = k * math.pi / 4
        m.box((x + math.cos(a) * r * 1.0, h + h * .09, z + math.sin(a) * r * 1.0), (r * .34, h * .1, r * .34), C['wallTop'])


def wall_x(m, x0, x1, z, h, t, merlons=True):
    cx = (x0 + x1) / 2
    m.box((cx, 0, z), (abs(x1 - x0), h, t), C['wall'])
    m.box((cx, h, z), (abs(x1 - x0), h * .1, t * 1.3), C['wallTop'])
    if merlons:
        n = max(1, int(abs(x1 - x0) / .13))
        for k in range(n):
            m.box((x0 + (k + .5) * (x1 - x0) / n, h * 1.1, z), ((x1 - x0) / n * .5, h * .16, t * 1.1), C['wallTop'])


def wall_z(m, z0, z1, x, h, t, merlons=True):
    cz = (z0 + z1) / 2
    m.box((x, 0, cz), (t, h, abs(z1 - z0)), C['wall'])
    m.box((x, h, cz), (t * 1.3, h * .1, abs(z1 - z0)), C['wallTop'])
    if merlons:
        n = max(1, int(abs(z1 - z0) / .13))
        for k in range(n):
            m.box((x, h * 1.1, z0 + (k + .5) * (z1 - z0) / n), (t * 1.1, h * .16, (z1 - z0) / n * .5), C['wallTop'])


def house(m, x, z, w, d, h, rng):
    col = rng.choice(C['house'])
    m.box((x, 0, z), (w, h, d), col)
    m.box((x, h, z), (w * 1.06, .012, d * 1.06), C['roof'])
    if rng.random() < .3:  # a small domed room on the roof
        m.ring((x + w * .15, h + .012, z), w * .24, w * .24, .6, w * .22, C['roof'], 8)


def minaret(m, x, z, h, r=.04):
    m.ring((x, 0, z), r * 1.35, r * 1.35, .74, h * .62, C['brick'], 10)
    m.ring((x, h * .62, z), r, r, .9, h * .3, C['brick'], 10)
    m.ring((x, h * .6, z), r * 2.0, r * 2.0, .7, h * .045, C['wallTop'], 10)  # balcony
    m.ring((x, h * .92, z), r * .85, r * .85, 0, h * .12, C['dome'], 8)


def mosque(m, x, z, scale=1.0):
    s = scale
    m.box((x, 0, z), (.32 * s, .12 * s, .26 * s), C['wall'])
    m.ring((x, .12 * s, z), .105 * s, .105 * s, 1.0, .05 * s, C['wallTop'], 12)  # drum
    dome(m, (x, .17 * s, z), .11 * s, C['dome'])
    m.ring((x, .17 * s + .22 * s, z), .012 * s, .012 * s, 0, .07 * s, C['domeTrim'], 6)  # finial
    m.box((x, 0, z - .14 * s), (.12 * s, .17 * s, .03 * s), C['wallTop'])  # portal block
    m.box((x, 0, z - .156 * s), (.06 * s, .12 * s, .01 * s), C['gate'])


def cypress(m, x, z, h=.2):
    m.stroke((x, 0, z), (x, h * .25, z), .012, C['trunk'])
    m.ring((x, h * .2, z), h * .16, h * .16, 0, h * .85, C['tree'], 6)


def city(m, seed=1):
    rng = random.Random(seed)
    W, D, H, T = 1.12, .86, .24, .075
    m.box((0, -.3, 0), (2.5, .29, 2.1), C['earth'])
    m.box((0, -.012, 0), (2.46, .012, 2.06), C['dust'])
    # Walls with a gate in the south, two gate towers and four corner towers.
    wall_x(m, -W, -.17, -D, H, T); wall_x(m, .17, W, -D, H, T); wall_x(m, -W, W, D, H, T)
    wall_z(m, -D, D, -W, H, T); wall_z(m, -D, D, W, H, T)
    for sx in (-1, 1):
        for sz in (-1, 1):
            tower(m, sx * W, sz * D, .11, .38)
        tower(m, sx * .2, -D, .07, .32)
    m.box((0, .02, -D), (.2, .17, T * 1.2), C['gate'])
    m.box((0, .19, -D), (.26, .05, T * 1.5), C['gateTop'])
    # The citadel at the back, with corner turrets.
    cx, cz = .38, .42
    m.box((cx, 0, cz), (.56, .36, .42), C['tower'])
    m.box((cx, .36, cz), (.62, .04, .48), C['wallTop'])
    for k in range(7):
        m.box((cx - .27 + k * .09, .4, cz - .22), (.05, .05, .04), C['wallTop'])
        m.box((cx - .27 + k * .09, .4, cz + .22), (.05, .05, .04), C['wallTop'])
    for sx in (-1, 1):
        for sz in (-1, 1):
            tower(m, cx + sx * .31, cz + sz * .22, .045, .46)
    m.box((cx, 0, cz - .22), (.14, .2, .03), C['gate'])
    # Mosque with dome and minaret, then the houses in rows.
    mosque(m, -.48, .22)
    minaret(m, -.28, -.02, .66)
    for gx in range(-8, 9):
        for gz in range(-5, 5):
            x, z = gx * .125 + rng.uniform(-.015, .015), gz * .135 + rng.uniform(-.015, .015) - .08
            if abs(x) > W - .16 or z < -D + .14 or z > D - .12: continue
            if abs(x) < .15 and z < .05: continue  # the street from the gate
            if cx - .4 < x < cx + .4 and cz - .3 < z < cz + .3: continue
            if -.7 < x < -.2 and .02 < z < .45: continue
            if -.36 < x < -.2 and -.1 < z < .06: continue
            if rng.random() < .13: continue
            house(m, x, z, rng.uniform(.085, .11), rng.uniform(.09, .115), rng.uniform(.07, .15), rng)
    for x, z in ((-.9, -.55), (.9, -.6), (.74, -.05), (-.8, .6)):
        cypress(m, x, z, .22)


def town(m, seed=2):
    rng = random.Random(seed)
    m.box((0, -.3, 0), (1.6, .29, 1.35), C['earth'])
    m.box((0, -.012, 0), (1.56, .012, 1.31), C['dust'])
    spots = [(-.5, -.35), (-.18, -.42), (.22, -.38), (.55, -.28), (-.55, .02), (.52, .08), (-.38, .38), (-.02, .4), (.34, .38), (.62, .42), (-.7, .46), (.0, -.05)]
    for x, z in spots:
        if abs(x) < .2 and abs(z + .05) < .2: continue
        house(m, x, z, rng.uniform(.13, .19), rng.uniform(.12, .17), rng.uniform(.08, .15), rng)
    mosque(m, -.18, .02, .78)
    minaret(m, .03, .12, .5, .035)
    for x, z in ((.8, -.2), (-.8, .3), (.4, .6)):
        cypress(m, x, z, .18)
    wall_x(m, -.85, .85, -.62, .08, .04, False)  # a low garden wall along the road side


def yurt(m, x, z, r):
    m.ring((x, 0, z), r, r, 1.0, .11, C['felt'], 12)
    m.ring((x, .075, z), r * 1.012, r * 1.012, 1.0, .02, C['cloth'], 12)  # the belt
    m.ring((x, .11, z), r * 1.05, r * 1.05, .30, .085, C['felt'], 12)  # the roof
    m.ring((x, .195, z), r * .3, r * .3, .5, .022, C['wood'], 8)  # the crown
    m.box((x, 0, z - r * .99), (r * .38, .085, .025), C['door'])
    m.box((x, .085, z - r * .99), (r * .46, .012, .03), C['wood'])
    for k in range(4):  # roof ropes
        a = k * math.pi / 2 + .4
        m.stroke((x + math.cos(a) * r * .32, .205, z + math.sin(a) * r * .32), (x + math.cos(a) * r * 1.03, .075, z + math.sin(a) * r * 1.03), .004, C['rope'])


def horse(m, x, z, color, face=1):
    m.box((x, .055, z), (.07, .055, .17), color)  # body
    m.box((x, .075, z + face * .11), (.04, .07, .06), color)  # neck and head
    m.box((x, .1, z - face * .1), (.014, .03, .05), color)  # tail
    for sx in (-1, 1):
        for dz in (-.065, .065):
            m.box((x + sx * .022, 0, z + dz), (.014, .06, .014), C['horseB'])


def camp(m):
    m.ring((0, -.3, 0), 1.0, .8, 1.0, .29, C['earth'], 16)
    m.ring((0, -.012, 0), 1.0, .8, 1.0, .012, C['dust'], 16)
    for x, z, r in ((-.42, .08, .21), (-.02, .26, .19), (.4, .12, .2), (.03, -.2, .15)):
        yurt(m, x, z, r)
    # A tether line with horses, a fire and a flock.
    m.stroke((-.7, .0, -.5), (-.7, .1, -.5), .01, C['wood'])
    m.stroke((.2, .0, -.5), (.2, .1, -.5), .01, C['wood'])
    m.stroke((-.7, .09, -.5), (.2, .09, -.5), .004, C['rope'])
    for x, col in ((-.55, C['horseA']), (-.3, C['horseC']), (-.05, C['horseB']), (.13, C['horseA'])):
        horse(m, x, -.5, col, 1)
    m.ring((.32, 0, -.2), .05, .05, .8, .02, C['stone'], 8)
    m.ring((.32, .02, -.2), .028, .028, 0, .05, C['fire'], 5)
    rng = random.Random(3)
    for k in range(9):
        m.box((.5 + rng.uniform(-.22, .22), 0, -.42 + rng.uniform(-.14, .14)), (.035, .035, .06), C['sheep'])


MODELS = {'City': city, 'Town': town, 'Camp': camp}


def build(name, fn):
    kit.clean_scene()
    obj = kit.build_mesh(name, None, BONES, [fn])
    return obj


if PREVIEW:
    for name, fn in MODELS.items():
        build(name, fn)
        sc = bpy.context.scene
        os.makedirs(PREVIEW, exist_ok=True)
        sc.render.engine = 'BLENDER_WORKBENCH'
        sc.render.resolution_x, sc.render.resolution_y = 900, 700
        sh = sc.display.shading
        sh.color_type, sh.light, sh.show_cavity, sh.show_shadows = 'VERTEX', 'STUDIO', False, False
        sc.world = bpy.data.worlds.new('w'); sc.world.color = (.62, .66, .60)
        sh.background_type = 'WORLD'
        sc.view_settings.view_transform = 'Standard'
        cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
        bpy.context.collection.objects.link(cam); sc.camera = cam
        cam.data.type = 'ORTHO'; cam.data.ortho_scale = 3.0
        # View like the map camera: from the south, tilted down 55 degrees (Unity +z is Blender -y).
        d = kit.B((0, math.sin(math.radians(55)), -math.cos(math.radians(55)))).normalized()
        cam.location = Vector((0, 0, .3)) + d * 9
        cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(PREVIEW, name.lower() + '.png')
        bpy.ops.render.render(write_still=True)
else:
    for name, fn in MODELS.items():
        obj = build(name, fn)
        kit.export(os.path.join(OUT, name + '.fbx'))
        print('EXPORTED', name, 'tris', sum(len(p.vertices) - 2 for p in obj.data.polygons))
