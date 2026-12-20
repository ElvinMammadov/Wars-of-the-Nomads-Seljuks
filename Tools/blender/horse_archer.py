"""Builds the Seljuk horse archer in Blender and exports it for Unity.

    blender -b -P Tools/blender/horse_archer.py -- [--out FILE.fbx] [--preview DIR]

Everything is authored in Unity space (x right, y up, z forward) and converted on creation, so the numbers
read like ValleyArt.cs and RiderDress.cs. Colours are per-face vertex colours for the ValleyPaint shader.
All geometry is original and stylized; see docs/khorasan-art.md for the references and their limits.
"""
import bpy, bmesh, math, os, sys
from mathutils import Vector, Quaternion

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
def option(name, default=None):
    return argv[argv.index(name) + 1] if name in argv else default

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = option('--out', os.path.join(ROOT, 'Assets/WarsOfTheNomads/Art/Units/HorseArcher.fbx'))
PREVIEW = option('--preview')

def B(v):  # Unity (x, y, z) -> Blender. x is mirrored because the FBX exporter mirrors it again for Unity's handedness.
    return Vector((-v[0], -v[2], v[1]))

def linear(hex_):
    def c(v):
        v /= 255
        return v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4
    return (c(hex_ >> 16 & 255), c(hex_ >> 8 & 255), c(hex_ & 255), 1.0)

# (name, head, tail, parent) in Unity space. Legs hang from Root so the body can bob without lifting hooves.
BONES = [
    ('Root', (0, 0, 0), (0, .3, 0), None),
    ('Bob', (0, .9, -.05), (0, 1.1, -.05), 'Root'),
    ('Body', (0, .95, -.45), (0, .95, .45), 'Bob'),
    ('Neck', (0, 1.12, .55), (0, 1.52, .80), 'Body'),
    ('Head', (0, 1.52, .80), (0, 1.30, 1.16), 'Neck'),
    ('Tail', (0, 1.06, -.80), (0, .60, -.98), 'Body'),
    ('Rider_Hips', (0, 1.20, -.04), (0, 1.28, -.04), 'Bob'),
    ('Rider_Torso', (0, 1.28, -.04), (0, 1.62, -.04), 'Rider_Hips'),
    ('Rider_Head', (0, 1.62, -.04), (0, 1.98, -.02), 'Rider_Torso'),
    ('Arm_L', (-.20, 1.60, -.03), (-.30, 1.36, .08), 'Rider_Torso'),
    ('Forearm_L', (-.30, 1.36, .08), (-.24, 1.30, .34), 'Arm_L'),
    ('Bow', (-.24, 1.30, .36), (-.24, 1.55, .36), 'Forearm_L'),
    ('Arm_R', (.20, 1.60, -.03), (.30, 1.36, .08), 'Rider_Torso'),
    ('Forearm_R', (.30, 1.36, .08), (.24, 1.30, .34), 'Arm_R'),
]
for side, sx in (('L', -1), ('R', 1)):
    for end, z in (('F', .40), ('B', -.42)):
        n = 'Leg_%s%s' % (end, side)
        BONES += [(n + '_Upper', (sx * .19, .75, z), (sx * .19, .42, z), 'Root'),
                  (n + '_Lower', (sx * .19, .42, z), (sx * .19, .0, z), n + '_Upper')]
BONE_INDEX = {b[0]: i for i, b in enumerate(BONES)}

PAL = dict(coat=0x885638, mane=0x3c2e26, sock=0x4a362b, hoof=0x2e2823, muzzle=0x5d4333, eye=0x1f1b19,
           cloth=0x984e3a, trim=0xdbbd7f, saddle=0x6b4a33, leather=0x624332, coatR=0x536879, wool=0x536879,
           skin=0xb78563, beard=0xc9b89a, cap=0x674e3c, boot=0x584438, bow=0x694128, string=0xdcc7a2,
           shaft=0xb89a75, feather=0xe5d1af, metal=0xb4aaa0)

class Builder:
    """Closed solids with per-face colour; every vertex is weighted fully to the bone named when it was made."""
    def __init__(self):
        self.bm = bmesh.new()
        self.col = self.bm.loops.layers.float_color.new('Color')
        self.dv = self.bm.verts.layers.deform.verify()
        self.bone = 'Root'

    def vert(self, p):
        v = self.bm.verts.new(B(p))
        v[self.dv][BONE_INDEX[self.bone]] = 1.0
        return v

    def face(self, vs, color):
        f = self.bm.faces.new(vs)
        f.smooth = False
        for l in f.loops:
            l[self.col] = linear(color)

    def tri(self, a, b, c, color):
        self.face([self.vert(a), self.vert(b), self.vert(c)], color)

    def quad(self, a, b, c, d, color):
        self.face([self.vert(a), self.vert(b), self.vert(c), self.vert(d)], color)

    def _closed(self, bottom, top, color):
        n = len(bottom)
        for i in range(n):
            j = (i + 1) % n
            if len(top) == 1:
                self.face([bottom[i], bottom[j], top[0]], color)
            else:
                self.face([bottom[i], bottom[j], top[j], top[i]], color)
        self.face(list(reversed(bottom)), color)
        if len(top) > 2:
            self.face(top, color)

    def ring(self, p, rx, rz, top, h, color, n=8, lean=0):
        """A tapered polygon; `top` scales the cap, and 0 closes it to a point."""
        p, cap = Vector(p), Vector(p) + Vector((0, h, lean))
        ang = [i * 2 * math.pi / n for i in range(n)]
        bottom = [self.vert(p + Vector((rx * math.cos(t), 0, rz * math.sin(t)))) for t in ang]
        if top > .01:
            tp = [self.vert(cap + Vector((rx * top * math.cos(t), 0, rz * top * math.sin(t)))) for t in ang]
        else:
            tp = [self.vert(cap)]
        self._closed(bottom, tp, color)

    def solid(self, p, s, color, lean=0):
        p = Vector(p)
        self.ring(p, s[0] * .48, s[2] * .48, 1.05, s[1] * .55, color, 8, lean * .5)
        self.ring(p + Vector((0, s[1] * .55, lean * .5)), s[0] * .504, s[2] * .504, .52, s[1] * .45, color, 8, lean * .5)

    def box(self, p, s, color):
        p = Vector(p)
        c = [Vector((sx * s[0] / 2, y * s[1], sz * s[2] / 2)) for y in (0, 1) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        v = [self.vert(p + o) for o in c]
        self._closed(v[:4], v[4:], color)

    def stroke(self, a, b, r, color):
        a, b = Vector(a), Vector(b)
        d = (b - a).normalized()
        side = d.cross(Vector((0, 0, 1)) if abs(d.y) > .9 else Vector((0, 1, 0))).normalized() * r
        front = d.cross(side)
        offs = [side, front, -side, -front]
        self._closed([self.vert(a + o) for o in offs], [self.vert(b + o) for o in offs], color)

def horse(m):
    P = PAL
    m.bone = 'Body'
    m.solid((0, .64, -.05), (.62, .58, 1.20), P['coat'])
    m.solid((0, .68, .50), (.52, .66, .42), P['coat'], .06)
    m.solid((0, .66, -.56), (.56, .62, .40), P['coat'])
    m.ring((0, .60, -.05), .25, .55, .9, .08, P['coat'], 8)
    # Saddle cloth, saddle and girth.
    m.ring((0, 1.18, -.08), .34, .43, .93, .06, P['cloth'])
    m.ring((0, 1.20, -.08), .343, .435, 1, .018, P['trim'])
    m.box((0, 1.21, -.08), (.40, .12, .46), P['saddle'])
    m.box((0, 1.31, -.24), (.36, .09, .12), P['saddle'])
    m.ring((0, .70, .12), .315, .06, 1, .40, P['leather'], 8)
    for s in (-1, 1):  # stirrup leathers
        m.stroke((s * .31, 1.18, -.04), (s * .34, .86, -.03), .012, P['leather'])
    m.bone = 'Neck'
    m.solid((0, .98, .58), (.30, .62, .40), P['coat'], .22)
    m.stroke((0, 1.55, .62), (0, 1.20, .36), .055, P['mane'])
    m.stroke((0, 1.20, .36), (0, 1.02, .28), .045, P['mane'])
    m.bone = 'Head'
    m.stroke((0, 1.60, .82), (0, 1.42, 1.00), .115, P['coat'])
    m.stroke((0, 1.42, 1.00), (0, 1.30, 1.17), .085, P['coat'])
    m.stroke((0, 1.31, 1.16), (0, 1.27, 1.22), .075, P['muzzle'])
    m.box((0, 1.50, .98), (.22, .05, .14), P['coat'])  # cheek
    for s in (-1, 1):
        m.ring((s * .08, 1.69, .79), .05, .04, 0, .18, P['coat'], 4, -.03)
        m.box((s * .118, 1.54, .96), (.02, .035, .045), P['eye'])
        m.stroke((s * .105, 1.50, .98), (s * .075, 1.33, 1.17), .012, P['leather'])  # cheek strap
    m.stroke((0, 1.43, 1.01), (0, 1.43, 1.10), .09, P['leather'])  # noseband
    m.stroke((0, 1.68, .86), (0, 1.60, .96), .03, P['mane'])  # forelock
    m.bone = 'Tail'
    m.stroke((0, 1.06, -.78), (0, .78, -.94), .075, P['mane'])
    m.stroke((0, .78, -.94), (0, .46, -.97), .055, P['mane'])
    for end, z in (('F', .40), ('B', -.42)):
        for side, sx in (('L', -1), ('R', 1)):
            n, x = 'Leg_%s%s' % (end, side), sx * .19
            m.bone = n + '_Upper'
            m.ring((x, .42, z), .062, .068, 1.55, .34, P['coat'])
            m.bone = n + '_Lower'
            m.box((x, .385, z), (.09, .07, .10), P['coat'])
            m.ring((x, .09, z), .042, .046, 1.4, .30, P['sock'])
            m.ring((x, 0, z), .055, .062, .78, .10, P['hoof'])

def rider(m):
    P = PAL
    m.bone = 'Rider_Hips'
    for s in (-1, 1):
        m.stroke((s * .13, 1.22, -.04), (s * .27, 1.02, 0), .085, P['wool'])
        m.stroke((s * .27, 1.02, 0), (s * .29, .84, -.02), .068, P['wool'])
        m.box((s * .29, .70, -.03), (.12, .22, .17), P['boot'])
        m.box((s * .29, .70, .03), (.13, .09, .25), P['boot'])
    m.bone = 'Rider_Torso'
    m.ring((0, 1.14, -.03), .265, .25, .75, .37, P['wool'])
    m.solid((0, 1.42, -.04), (.44, .35, .33), P['wool'])
    m.ring((0, 1.42, -.03), .235, .20, .98, .075, P['leather'])
    m.ring((0, 1.20, -.03), .27, .255, 1, .055, P['trim'])  # coat hem trim
    # Quiver on the right hip with three arrows; reads separately from the bow at game zoom.
    q = Vector((.30, 1.04, -.38)); mouth = q + Vector((.08, .59, -.12))
    m.stroke(q, mouth, .075, P['leather'])
    for j in range(3):
        tip = mouth + Vector(((j - 1) * .064, .25 + j * .035, -.065))
        m.stroke(mouth, tip, .014, P['shaft'])
        m.stroke(tip, tip + Vector((.01, .10, -.018)), .031, P['feather'])
    m.stroke((-.14, 1.68, -.14), (.09, 1.46, -.20), .024, 0xc9ad78)  # sash
    m.bone = 'Rider_Head'
    m.stroke((0, 1.62, -.04), (0, 1.70, -.03), .075, P['skin'])
    m.solid((0, 1.72, -.015), (.245, .27, .255), P['skin'])
    m.ring((0, 1.67, -.08), .14, .13, .83, .12, P['beard'])
    m.ring((0, 1.92, 0), .155, .16, .30, .16, P['cap'])
    m.ring((0, 1.90, 0), .165, .17, 1, .035, P['leather'])
    for s in (-1, 1):
        m.box((s * .062, 1.80, .115), (.025, .025, .03), P['eye'])
    for s, side in ((-1, 'L'), (1, 'R')):
        m.bone = 'Arm_' + side
        m.stroke((s * .20, 1.60, -.03), (s * .30, 1.36, .08), .075, P['wool'])
        m.bone = 'Forearm_' + side
        m.stroke((s * .30, 1.36, .08), (s * .24, 1.30, .31), .065, P['wool'])
        m.box((s * .24, 1.23, .31), (.09, .09, .09), P['skin'])

def bow(m):
    """Held in the rider's left hand (-x). The Bow bone counter-rotates against the arm so the stave can stay upright."""
    P = PAL
    m.bone = 'Bow'
    arc = [(-.24, .93, .14), (-.24, 1.10, .28), (-.24, 1.31, .36), (-.24, 1.57, .31), (-.24, 1.81, .14)]
    for a, b in zip(arc, arc[1:]):
        m.stroke(a, b, .030, P['bow'])
    m.stroke(arc[0], arc[-1], .011, P['string'])
    m.stroke((-.24, 1.23, .36), (-.24, 1.39, .36), .042, P['leather'])  # grip wrap

BUILDERS = (horse, rider, bow)

def clean_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.fps = 30
    sc.unit_settings.system = 'METRIC'

def build_rig():
    arm = bpy.data.armatures.new('HorseArcherRig')
    obj = bpy.data.objects.new('HorseArcherRig', arm)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    made = {}
    for name, head, tail, parent in BONES:
        eb = arm.edit_bones.new(name)
        eb.head, eb.tail = B(head), B(tail)
        eb.parent = made.get(parent)
        made[name] = eb
    bpy.ops.object.mode_set(mode='OBJECT')
    return obj

def build_mesh(rig):
    b = Builder()
    for fn in BUILDERS:
        fn(b)
    bmesh.ops.recalc_face_normals(b.bm, faces=b.bm.faces[:])
    mesh = bpy.data.meshes.new('HorseArcher')
    b.bm.to_mesh(mesh)
    b.bm.free()
    mesh.color_attributes.active_color = mesh.color_attributes[0]
    mesh.color_attributes.render_color_index = 0
    mat = bpy.data.materials.new('ValleyPaint')  # remapped to the project's ValleyPaint shader on import
    mesh.materials.append(mat)
    obj = bpy.data.objects.new('HorseArcher', mesh)
    bpy.context.collection.objects.link(obj)
    for name, *_ in BONES:
        obj.vertex_groups.new(name=name)
    obj.parent = rig
    mod = obj.modifiers.new('Armature', 'ARMATURE')
    mod.object = rig
    return obj

# ---------------------------------------------------------------- animation
def tilt(pb, deg, axis=(1, 0, 0)):
    """Rotate about a Unity-space axis expressed in the bone's rest frame; +x tips forward parts down.
    B mirrors x, so angles flip sign to keep the Unity-space meaning."""
    m = pb.bone.matrix_local.to_3x3()
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = Quaternion((m.inverted() @ B(axis)).normalized(), -math.radians(deg))

def twist(pb, *steps):
    """Compose rotations given as (degrees, unity-axis), applied in order, in the bone's rest frame."""
    q = Quaternion((1, 0, 0, 0))
    m = pb.bone.matrix_local.to_3x3().inverted()
    for deg, axis in steps:
        q = Quaternion((m @ B(axis)).normalized(), -math.radians(deg)) @ q
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = q

def clear(rig):
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)

def key(rig, frame):
    for pb in rig.pose.bones:
        pb.keyframe_insert('rotation_quaternion', frame=frame)
        pb.keyframe_insert('location', frame=frame)

def hold_bow(bones, arm, forearm, lean):
    """Raise the left arm and keep the stave `lean` degrees off vertical regardless of the arm's pitch."""
    tilt(bones['Arm_L'], arm)
    tilt(bones['Forearm_L'], forearm)
    tilt(bones['Bow'], lean - arm - forearm)

def pose_gallop(rig, t):
    bones, tau = rig.pose.bones, 2 * math.pi
    phase = {'F_L': .00, 'F_R': .12, 'B_L': .50, 'B_R': .62}
    for k, p in phase.items():
        a = tau * (t - p)
        front = k[0] == 'F'
        tilt(bones['Leg_%s%s_Upper' % (k[0], k[2])], -(38 if front else 32) * math.sin(a))
        tilt(bones['Leg_%s%s_Lower' % (k[0], k[2])], (62 if front else 48) * max(0, math.cos(a)))
    bones['Bob'].location = (0, .05 * max(0, math.sin(tau * (t - .1))) - .01, 0)
    tilt(bones['Body'], 3.5 * math.sin(tau * (t + .15)))
    tilt(bones['Neck'], -6 + 7 * math.sin(tau * (t - .05)))
    tilt(bones['Head'], 6 - 4 * math.sin(tau * (t - .05)))
    tilt(bones['Tail'], -32 + 12 * math.sin(tau * (t * 2 + .2)))
    tilt(bones['Rider_Torso'], 12 + 3 * math.sin(tau * (t - .1)))
    tilt(bones['Rider_Head'], -8)
    hold_bow(bones, -46, -8, 28)
    tilt(bones['Arm_R'], -32); tilt(bones['Forearm_R'], -46)

def pose_idle(rig, t):
    bones, tau = rig.pose.bones, 2 * math.pi
    bones['Bob'].location = (0, .008 * math.sin(tau * t), 0)
    tilt(bones['Neck'], 2.5 * math.sin(tau * (t + .1)))
    tilt(bones['Head'], 3 * math.sin(tau * (t + .3)) + 4)
    tilt(bones['Tail'], 5 * math.sin(tau * (t + .5)), (0, 1, 0))
    tilt(bones['Rider_Torso'], 1.2 * math.sin(tau * t))
    hold_bow(bones, -24, -26, 0)
    tilt(bones['Arm_R'], -20); tilt(bones['Forearm_R'], -34)
    tilt(bones['Leg_FR_Upper'], 6 * max(0, math.sin(tau * t * 2)))

def smooth(t, a, b):
    x = min(1, max(0, (t - a) / (b - a)))
    return x * x * (3 - 2 * x)

def pose_shoot(rig, t):
    """Standing draw and release: raise the bow, pull to the cheek, hold, let go, lower."""
    bones, tau = rig.pose.bones, 2 * math.pi
    raise_ = smooth(t, .04, .26) - smooth(t, .84, .98)
    pull = smooth(t, .26, .58) * (1 - smooth(t, .70, .73))
    kick = smooth(t, .70, .73) * (1 - smooth(t, .73, .90))
    bones['Bob'].location = (0, .008 * math.sin(tau * t * 2), 0)
    tilt(bones['Neck'], 2); tilt(bones['Head'], 4)
    tilt(bones['Tail'], 5 * math.sin(tau * (t + .5)), (0, 1, 0))
    tilt(bones['Rider_Torso'], -3 * pull, (1, 0, 0))
    hold_bow(bones, -24 - 40 * raise_, -26 + 24 * raise_, 0)
    r = raise_ * (.4 + .6 * pull) + kick * .3
    twist(bones['Arm_R'], (-20 - 20 * raise_, (1, 0, 0)), (ARM_OUT * r, (0, 0, 1)))
    twist(bones['Forearm_R'], (-34 * (1 - raise_), (1, 0, 0)), (FORE_BACK * pull + 25 * kick, (0, 1, 0)))

ARM_OUT = 80
FORE_BACK = -105
ACTIONS = {'Idle': (60, pose_idle, 6), 'Gallop': (24, pose_gallop, 2), 'Shoot': (48, pose_shoot, 2)}

def animate(rig):
    rig.animation_data_create()
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='POSE')
    for name, (frames, pose, step) in ACTIONS.items():
        act = bpy.data.actions.new(name)
        act.use_fake_user = True
        rig.animation_data.action = act
        clear(rig)
        for f in range(0, frames + 1, step):
            clear(rig)
            pose(rig, f / frames)
            key(rig, f)
        act.use_frame_range = True
        act.frame_start, act.frame_end = 0, frames
    bpy.ops.object.mode_set(mode='OBJECT')
    rig.animation_data.action = bpy.data.actions['Idle']

# ---------------------------------------------------------------- preview and export
def preview(rig, folder):
    os.makedirs(folder, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.render.resolution_x, sc.render.resolution_y = 900, 760
    sh = sc.display.shading
    sh.color_type, sh.light, sh.show_cavity, sh.show_shadows = 'VERTEX', 'STUDIO', False, False
    sc.world = bpy.data.worlds.new('w'); sc.world.color = (.78, .76, .70)
    sh.background_type = 'WORLD'
    sc.view_settings.view_transform = 'Standard'
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    bpy.context.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.ortho_scale = 3.2
    views = {'side': (1, 0, .3, 0), 'three_quarter': (.8, .85, .45, 0), 'front': (-.9, .35, .3, 0), 'rear': (-.2, -1, .3, 0)}  # unity-space direction
    shots = [('Shoot', f) for f in (0, 12, 22, 33, 37)]
    for act, frame in ((('Idle', 0), ('Gallop', 6)) if option('--shoot-only') is None else ()) + tuple(shots):
        rig.animation_data.action = bpy.data.actions[act]
        sc.frame_set(frame)
        for vname, (dx, dz, dy, _) in views.items():
            if (act == 'Gallop' or act == 'Shoot') and vname == 'rear':
                continue
            d = B((dx, dy, dz)).normalized()
            cam.location = Vector((0, 0, .98)) + d * 9
            cam.rotation_euler = (Vector((0, 0, 0)) - d).to_track_quat('-Z', 'Y').to_euler()
            sc.render.filepath = os.path.join(folder, '%s_%d_%s.png' % (act.lower(), frame, vname))
            bpy.ops.render.render(write_still=True)

def export(path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={'ARMATURE', 'MESH'},
        apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
        add_leaf_bones=False, use_armature_deform_only=True, mesh_smooth_type='FACE', colors_type='SRGB',
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0, bake_anim_step=1.0)

clean_scene()
rig = build_rig()
mesh_obj = build_mesh(rig)
animate(rig)
if PREVIEW:
    preview(rig, PREVIEW)
else:
    export(OUT)
    print('EXPORTED', OUT, 'tris', sum(len(p.vertices) - 2 for p in mesh_obj.data.polygons))
