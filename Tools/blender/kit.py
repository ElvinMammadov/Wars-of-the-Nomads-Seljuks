"""Helpers shared by the Blender character scripts (commander.py and any that follow).

Everything is authored in Unity space (x right, y up, z forward) and converted on creation. Colours are per-face vertex colours
for the ValleyPaint shader. horse_archer.py predates this module and carries its own copy of the Builder.
"""
import bpy, bmesh, math, os
from mathutils import Vector, Quaternion


def B(v):
    """Unity (x, y, z) -> Blender. x is mirrored because the FBX exporter mirrors it again for Unity's handedness."""
    return Vector((-v[0], -v[2], v[1]))


def linear(hex_):
    def c(v):
        v /= 255
        return v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4
    return (c(hex_ >> 16 & 255), c(hex_ >> 8 & 255), c(hex_ & 255), 1.0)


class Builder:
    """Closed solids with per-face colour; every vertex is weighted fully to the bone named when it was made."""
    def __init__(self, bones):
        self.index = {b[0]: i for i, b in enumerate(bones)}
        self.bm = bmesh.new()
        self.col = self.bm.loops.layers.float_color.new('Color')
        self.dv = self.bm.verts.layers.deform.verify()
        self.bone = 'Root'

    def vert(self, p):
        v = self.bm.verts.new(B(p))
        v[self.dv][self.index[self.bone]] = 1.0
        return v

    def face(self, vs, color):
        f = self.bm.faces.new(vs)
        f.smooth = False
        for l in f.loops:
            l[self.col] = linear(color)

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


def clean_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.fps = 30
    sc.unit_settings.system = 'METRIC'


def build_rig(name, bones):
    arm = bpy.data.armatures.new(name + 'Rig')
    obj = bpy.data.objects.new(name + 'Rig', arm)
    bpy.context.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    bpy.ops.object.mode_set(mode='EDIT')
    made = {}
    for bone, head, tail, parent in bones:
        eb = arm.edit_bones.new(bone)
        eb.head, eb.tail = B(head), B(tail)
        eb.parent = made.get(parent)
        made[bone] = eb
    bpy.ops.object.mode_set(mode='OBJECT')
    return obj


def build_mesh(name, rig, bones, builders):
    b = Builder(bones)
    for fn in builders:
        fn(b)
    bmesh.ops.recalc_face_normals(b.bm, faces=b.bm.faces[:])
    mesh = bpy.data.meshes.new(name)
    b.bm.to_mesh(mesh)
    b.bm.free()
    mesh.color_attributes.active_color = mesh.color_attributes[0]
    mesh.color_attributes.render_color_index = 0
    mesh.materials.append(bpy.data.materials.new('ValleyPaint'))  # remapped to the project's ValleyPaint shader on import
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    for bone, *_ in bones:
        obj.vertex_groups.new(name=bone)
    if rig is not None:  # static props pass no rig
        obj.parent = rig
        obj.modifiers.new('Armature', 'ARMATURE').object = rig
    return obj


# ---------------------------------------------------------------- animation
def tilt(pb, deg, axis=(1, 0, 0)):
    """Rotate about a Unity-space axis expressed in the bone's rest frame; +x tips forward parts down."""
    m = pb.bone.matrix_local.to_3x3()
    pb.rotation_mode = 'QUATERNION'
    pb.rotation_quaternion = Quaternion((m.inverted() @ B(axis)).normalized(), -math.radians(deg))


def clear(rig):
    for pb in rig.pose.bones:
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)


def key(rig, frame):
    for pb in rig.pose.bones:
        pb.keyframe_insert('rotation_quaternion', frame=frame)
        pb.keyframe_insert('location', frame=frame)


def animate(rig, actions, first):
    """actions: {name: (frames, pose(rig, t), step)}; `first` is the action left assigned."""
    rig.animation_data_create()
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='POSE')
    for name, (frames, pose, step) in actions.items():
        act = bpy.data.actions.new(name)
        act.use_fake_user = True
        rig.animation_data.action = act
        for f in range(0, frames + 1, step):
            clear(rig)
            pose(rig, f / frames)
            key(rig, f)
        act.use_frame_range = True
        act.frame_start, act.frame_end = 0, frames
    bpy.ops.object.mode_set(mode='OBJECT')
    rig.animation_data.action = bpy.data.actions[first]


# ---------------------------------------------------------------- preview and export
def preview(rig, folder, shots, scale=3.6, target=(0, 0, 1.3), size=(900, 800)):
    """shots: [(action, frame, view)] with view one of side, three_quarter, front, rear. `target` is in Blender space (z up)."""
    os.makedirs(folder, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_WORKBENCH'
    sc.render.resolution_x, sc.render.resolution_y = size
    sh = sc.display.shading
    sh.color_type, sh.light, sh.show_cavity, sh.show_shadows = 'VERTEX', 'STUDIO', False, False
    sc.world = bpy.data.worlds.new('w')
    sc.world.color = (.78, .76, .70)
    sh.background_type = 'WORLD'
    sc.view_settings.view_transform = 'Standard'
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    bpy.context.collection.objects.link(cam)
    sc.camera = cam
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = scale
    views = {'side': (1, 0, .3), 'three_quarter': (.8, .85, .45), 'front': (-.9, .35, .3), 'rear': (-.2, -1, .3)}  # unity-space direction
    for act, frame, view in shots:
        rig.animation_data.action = bpy.data.actions[act]
        sc.frame_set(frame)
        dx, dz, dy = views[view]
        d = B((dx, dy, dz)).normalized()
        cam.location = Vector(target) + d * 9
        cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(folder, '%s_%d_%s.png' % (act.lower(), frame, view))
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
