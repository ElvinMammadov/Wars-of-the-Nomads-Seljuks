"""Builds a mounted Seljuk commander in Blender and exports it for Unity.

    blender -b -P Tools/blender/commander.py -- [--who Tughril] [--out FILE.fbx] [--preview DIR]

One rig and one body; LOOKS says what each named commander wears and carries. The rig shares its bone names with the horse
archer (Root, Bob, Body, Neck, Head, Tail, Rider_*, Arm_*, Forearm_*, Leg_*) so the same Idle and Gallop timing applies, and adds
a held standard (Standard, Tuft) in place of the bow. Colours, costume and the horsetail standard are artistic choices, not
documented 1035 dress; see docs/khorasan-art.md for what is and is not sourced.
"""
import bpy, math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import kit
from kit import tilt

argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
def option(name, default=None):
    return argv[argv.index(name) + 1] if name in argv else default

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
WHO = option('--who', 'Tughril')
OUT = option('--out', os.path.join(ROOT, 'Assets/WarsOfTheNomads/Art/Commanders/%s.fbx' % WHO))
PREVIEW = option('--preview')

BASE = dict(skin=0xb78563, leather=0x624332, boot=0x4a3426, metal=0xb4aaa0, gold=0xd2b25f, sock=0x4a362b, hoof=0x2e2823,
            eye=0x1f1b19, saddle=0x6b4a33, muzzle=0x5d4333, shaft=0x6b4a33)

# Per-commander costume. coat/under are the kaftan and the trousers; wrap is the turban cloth; horse is the coat of the mount.
LOOKS = {
    'Tughril': dict(coat=0x7e2f2a, under=0x3f4c5a, trim=0xd9bb74, wrap=0xe3dccb, wrap2=0x8e3a32, beard=0x3a2d26, hair=0x2f2520,
                    horse=0x9a9890, mane=0x4d463f, cloth=0x2f5a57, tuft=0xe8e2d4, tuft2=0x2c2622, beard_size=1.0),
}
LOOK = {**BASE, **LOOKS[WHO]}
P = LOOK

# (name, head, tail, parent) in Unity space.
BONES = [
    ('Root', (0, 0, 0), (0, .3, 0), None),
    ('Bob', (0, .9, -.05), (0, 1.1, -.05), 'Root'),
    ('Body', (0, .95, -.45), (0, .95, .45), 'Bob'),
    ('Neck', (0, 1.12, .55), (0, 1.52, .80), 'Body'),
    ('Head', (0, 1.52, .80), (0, 1.30, 1.16), 'Neck'),
    ('Tail', (0, 1.06, -.80), (0, .60, -.98), 'Body'),
    ('Rider_Hips', (0, 1.20, -.04), (0, 1.28, -.04), 'Bob'),
    ('Rider_Torso', (0, 1.28, -.04), (0, 1.62, -.04), 'Rider_Hips'),
    ('Rider_Head', (0, 1.62, -.04), (0, 2.00, -.02), 'Rider_Torso'),
    ('Arm_L', (-.21, 1.60, -.03), (-.31, 1.36, .08), 'Rider_Torso'),
    ('Forearm_L', (-.31, 1.36, .08), (-.24, 1.30, .31), 'Arm_L'),
    ('Arm_R', (.21, 1.60, -.03), (.33, 1.40, .12), 'Rider_Torso'),
    ('Forearm_R', (.33, 1.40, .12), (.33, 1.32, .34), 'Arm_R'),
    ('Standard', (.33, 1.30, .34), (.33, 1.95, .34), 'Forearm_R'),
    ('Tuft', (.33, 2.80, .34), (.33, 2.30, .34), 'Standard'),
]
for side, sx in (('L', -1), ('R', 1)):
    for end, z in (('F', .40), ('B', -.42)):
        n = 'Leg_%s%s' % (end, side)
        BONES += [(n + '_Upper', (sx * .19, .75, z), (sx * .19, .42, z), 'Root'),
                  (n + '_Lower', (sx * .19, .42, z), (sx * .19, .0, z), n + '_Upper')]


def horse(m):
    m.bone = 'Body'
    m.solid((0, .64, -.05), (.64, .60, 1.22), P['horse'])
    m.solid((0, .68, .50), (.54, .68, .44), P['horse'], .06)
    m.solid((0, .66, -.56), (.58, .64, .42), P['horse'])
    m.ring((0, .60, -.05), .26, .56, .9, .08, P['horse'], 8)
    # Caparison: a long saddle cloth with a gold border, over the saddle and girth.
    m.ring((0, 1.14, -.08), .37, .50, .90, .09, P['cloth'], 10)
    m.ring((0, 1.14, -.08), .375, .505, .93, .022, P['trim'], 10)
    m.ring((0, 1.00, -.08), .39, .52, .98, .02, P['trim'], 10)
    m.box((0, 1.22, -.08), (.40, .12, .48), P['saddle'])
    m.box((0, 1.32, -.25), (.36, .10, .12), P['saddle'])
    m.ring((0, .70, .12), .33, .06, 1, .40, P['cloth'], 8)
    for s in (-1, 1):  # stirrup leathers
        m.stroke((s * .33, 1.18, -.04), (s * .36, .86, -.03), .012, P['leather'])
    m.bone = 'Neck'
    m.solid((0, .98, .58), (.31, .64, .42), P['horse'], .22)
    m.stroke((0, 1.55, .62), (0, 1.20, .36), .058, P['mane'])
    m.stroke((0, 1.20, .36), (0, 1.02, .28), .048, P['mane'])
    m.stroke((0, 1.12, .48), (0, 1.12, .62), .05, P['cloth'])  # breast strap
    m.bone = 'Head'
    m.stroke((0, 1.60, .82), (0, 1.42, 1.00), .118, P['horse'])
    m.stroke((0, 1.42, 1.00), (0, 1.30, 1.17), .088, P['horse'])
    m.stroke((0, 1.31, 1.16), (0, 1.27, 1.22), .078, P['muzzle'])
    m.box((0, 1.50, .98), (.22, .05, .14), P['horse'])
    for s in (-1, 1):
        m.ring((s * .08, 1.69, .79), .05, .04, 0, .18, P['horse'], 4, -.03)
        m.box((s * .120, 1.54, .96), (.02, .035, .045), P['eye'])
        m.stroke((s * .108, 1.50, .98), (s * .078, 1.33, 1.17), .012, P['trim'])  # cheek strap
    m.stroke((0, 1.43, 1.01), (0, 1.43, 1.10), .092, P['trim'])  # noseband
    m.stroke((0, 1.68, .86), (0, 1.60, .96), .03, P['mane'])
    m.bone = 'Tail'
    m.stroke((0, 1.06, -.78), (0, .78, -.94), .078, P['mane'])
    m.stroke((0, .78, -.94), (0, .46, -.97), .058, P['mane'])
    for end, z in (('F', .40), ('B', -.42)):
        for side, sx in (('L', -1), ('R', 1)):
            n, x = 'Leg_%s%s' % (end, side), sx * .19
            m.bone = n + '_Upper'
            m.ring((x, .42, z), .064, .070, 1.55, .34, P['horse'])
            m.bone = n + '_Lower'
            m.box((x, .385, z), (.09, .07, .10), P['horse'])
            m.ring((x, .09, z), .043, .047, 1.4, .30, P['sock'])
            m.ring((x, 0, z), .056, .064, .78, .10, P['hoof'])


def rider(m):
    m.bone = 'Rider_Hips'
    for s in (-1, 1):
        m.stroke((s * .13, 1.22, -.04), (s * .28, 1.02, 0), .088, P['under'])
        m.stroke((s * .28, 1.02, 0), (s * .30, .84, -.02), .070, P['under'])
        m.box((s * .30, .70, -.03), (.12, .22, .17), P['boot'])
        m.box((s * .30, .70, .03), (.13, .09, .25), P['boot'])
    # Kaftan skirt, split at the saddle, with a trimmed hem.
    m.ring((0, .90, -.04), .40, .34, .72, .34, P['coat'], 10)
    m.ring((0, .90, -.04), .405, .345, 1, .035, P['trim'], 10)
    m.bone = 'Rider_Torso'
    m.ring((0, 1.14, -.03), .28, .26, .76, .38, P['coat'])
    m.solid((0, 1.42, -.04), (.47, .37, .35), P['coat'])
    m.ring((0, 1.20, -.03), .285, .265, 1, .06, P['trim'], 10)  # sash
    m.stroke((-.20, 1.62, .02), (.20, 1.62, .02), .035, P['trim'])  # collar band
    m.stroke((0, 1.58, .13), (0, 1.22, .15), .012, P['trim'])  # coat fastening
    # Sword on the left hip.
    m.stroke((-.30, 1.16, -.05), (-.44, .72, .26), .030, P['leather'])
    m.stroke((-.44, .72, .26), (-.46, .62, .31), .036, P['metal'])
    m.stroke((-.27, 1.20, -.07), (-.26, 1.33, -.09), .024, P['metal'])  # hilt
    m.stroke((-.31, 1.22, -.07), (-.21, 1.22, -.07), .014, P['metal'])  # crossguard
    # Bow case and quiver on the right hip; the bow tip shows over the mouth.
    q = (.30, 1.04, -.38)
    m.stroke(q, (.38, 1.62, -.50), .062, P['leather'])
    m.stroke((.38, 1.62, -.50), (.36, 1.80, -.46), .020, P['saddle'])
    m.stroke((.36, 1.60, -.50), (.36, 1.72, -.44), .040, P['trim'])
    m.bone = 'Rider_Head'
    m.stroke((0, 1.62, -.04), (0, 1.72, -.03), .078, P['skin'])
    m.solid((0, 1.73, -.015), (.25, .28, .26), P['skin'])
    k = P['beard_size']
    m.ring((0, 1.67, -.075), .15 * k, .14 * k, .78, .14 * k, P['beard'], 8)
    m.box((0, 1.805, .12), (.12, .028, .03), P['beard'])  # moustache
    for s in (-1, 1):
        m.box((s * .064, 1.82, .118), (.026, .024, .03), P['eye'])
        m.box((s * .064, 1.845, .118), (.040, .012, .03), P['beard'])  # brow
    # Turban: a cloth wrap in two bands, a darker twist and a tail hanging behind.
    m.ring((0, 1.90, 0), .190, .195, .92, .10, P['wrap'], 10)
    m.ring((0, 1.98, 0), .180, .185, .78, .09, P['wrap'], 10)
    m.ring((0, 2.05, 0), .140, .145, .55, .06, P['wrap'], 10)
    m.ring((0, 1.955, 0), .196, .200, 1, .032, P['wrap2'], 10)
    m.stroke((.10, 1.96, -.16), (.17, 1.60, -.27), .040, P['wrap'])
    m.stroke((.17, 1.60, -.27), (.18, 1.46, -.29), .036, P['wrap2'])
    m.bone = 'Arm_L'
    m.stroke((-.21, 1.60, -.03), (-.31, 1.36, .08), .080, P['coat'])
    m.bone = 'Forearm_L'
    m.stroke((-.31, 1.36, .08), (-.24, 1.30, .28), .070, P['coat'])
    m.stroke((-.25, 1.30, .22), (-.24, 1.29, .29), .078, P['trim'])  # cuff
    m.box((-.24, 1.23, .31), (.09, .09, .09), P['skin'])
    m.bone = 'Arm_R'
    m.stroke((.21, 1.60, -.03), (.33, 1.40, .12), .080, P['coat'])
    m.bone = 'Forearm_R'
    m.stroke((.33, 1.40, .12), (.33, 1.31, .31), .070, P['coat'])
    m.stroke((.33, 1.31, .25), (.33, 1.30, .32), .078, P['trim'])
    m.box((.33, 1.24, .34), (.10, .10, .10), P['skin'])


def standard(m):
    """A horsetail standard (tug): a pole with a gold ball, a crossbar and a tuft. Held upright in the right hand."""
    m.bone = 'Standard'
    m.stroke((.33, .98, .34), (.33, 3.00, .34), .022, P['shaft'])
    m.ring((.33, 2.98, .34), .055, .055, .6, .07, P['gold'], 8)
    m.ring((.33, 3.04, .34), .042, .042, 0, .09, P['gold'], 8)
    m.stroke((.20, 2.80, .34), (.46, 2.80, .34), .016, P['gold'])
    m.ring((.33, 2.60, .34), .040, .040, 1, .035, P['coat'], 8)  # red cord
    m.bone = 'Tuft'
    for dx, dz, c, r in ((0, 0, 'tuft', .075), (-.10, .02, 'tuft2', .050), (.10, -.02, 'tuft2', .050), (0, -.06, 'tuft', .060)):
        m.stroke((.33 + dx * .4, 2.78, .34 + dz * .4), (.33 + dx, 2.22, .34 + dz - .08), r, P[c])


BUILDERS = (horse, rider, standard)


# ---------------------------------------------------------------- animation
def pose_idle(rig, t):
    bones, tau = rig.pose.bones, 2 * math.pi
    bones['Bob'].location = (0, .008 * math.sin(tau * t), 0)
    tilt(bones['Neck'], 2.5 * math.sin(tau * (t + .1)))
    tilt(bones['Head'], 3 * math.sin(tau * (t + .3)) + 4)
    tilt(bones['Tail'], 5 * math.sin(tau * (t + .5)), (0, 1, 0))
    tilt(bones['Rider_Torso'], 1.2 * math.sin(tau * t))
    tilt(bones['Arm_L'], -22); tilt(bones['Forearm_L'], -24)
    tilt(bones['Arm_R'], -14); tilt(bones['Forearm_R'], -10)
    tilt(bones['Standard'], 24 + 1.5 * math.sin(tau * (t + .2)), (1, 0, 0))
    tilt(bones['Tuft'], 7 * math.sin(tau * (t + .45)))
    tilt(bones['Leg_FR_Upper'], 6 * max(0, math.sin(tau * t * 2)))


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
    tilt(bones['Rider_Torso'], 9 + 3 * math.sin(tau * (t - .1)))
    tilt(bones['Rider_Head'], -6)
    tilt(bones['Arm_L'], -30); tilt(bones['Forearm_L'], -30)
    tilt(bones['Arm_R'], -18); tilt(bones['Forearm_R'], -14)
    tilt(bones['Standard'], 17 + 3 * math.sin(tau * (t - .1)), (1, 0, 0))
    tilt(bones['Tuft'], -34 + 12 * math.sin(tau * (t * 2 + .3)))


ACTIONS = {'Idle': (60, pose_idle, 6), 'Gallop': (24, pose_gallop, 2)}

kit.clean_scene()
rig = kit.build_rig(WHO, BONES)
mesh_obj = kit.build_mesh(WHO, rig, BONES, BUILDERS)
kit.animate(rig, ACTIONS, 'Idle')
if PREVIEW:
    kit.preview(rig, PREVIEW, [('Idle', 0, v) for v in ('side', 'three_quarter', 'front', 'rear')] + [('Gallop', 6, v) for v in ('side', 'three_quarter')],
                scale=4.6, target=(0, 0, 1.55))
else:
    kit.export(OUT)
    print('EXPORTED', OUT, 'tris', sum(len(p.vertices) - 2 for p in mesh_obj.data.polygons))
