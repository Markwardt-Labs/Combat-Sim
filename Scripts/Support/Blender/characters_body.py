"""Supports characters.py and is not run directly. The body that a class is dressed on: a MakeHuman body made
with MPFB on the game_engine rig, with what it takes to fit things to it (the outlines around its trunk and
limbs, weights taken over from the skin), to cut garments out of the helper geometry it carries, and to join,
write and picture the result at rest and in hard poses.

Everything is built in the space of the fresh body: meters, +Z up, the front toward -Y, the left side toward +X
and the pelvis near the origin. Angles around the trunk run from the front (0) over the left side (90) to the
back (180). Around a leg they run from the front (0) over the outer side (90), around an arm from its outer
(upper) side (0) over the front (90), so that the same numbers make both sides.
"""
import math
import os

import bmesh
import bpy
import numpy
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree

import kit

SOURCES = os.path.join(kit.DATA, 'Sources', 'MakeHuman')
TEXTURES = os.path.join(kit.ASSETS, 'Characters', 'Textures')
SPINE = ('spine_01', 'spine_02', 'spine_03')
TORSO = ('pelvis', 'spine_01', 'spine_02', 'spine_03', 'clavicle_l', 'clavicle_r', 'neck_01')
CHEST = ('spine_01', 'spine_02', 'spine_03', 'clavicle_l', 'clavicle_r')
UPPER_ARMS = ('upperarm_l', 'upperarm_r')
LOWER_ARMS = ('lowerarm_l', 'lowerarm_r')
ARMS = UPPER_ARMS + LOWER_ARMS
THIGHS = ('thigh_l', 'thigh_r')
CALVES = ('calf_l', 'calf_r')
LEGS = THIGHS + CALVES
FEET = ('foot_l', 'foot_r', 'ball_l', 'ball_r')
HEAD = ('head', 'neck_01')
FINGERS = ('index_', 'middle_', 'ring_', 'pinky_', 'thumb_')
FRONT = Vector((0.0, -1.0, 0.0))
UP = Vector((0.0, 0.0, 1.0))
POSES = {
    'Reach': {'spine_02': ('x', -8.0), 'spine_03': ('x', -10.0), 'clavicle_l': ('y', -18.0), 'clavicle_r': ('y', 18.0),
              'upperarm_l': ('yx', -112.0, -25.0), 'upperarm_r': ('yx', 112.0, -25.0), 'lowerarm_l': ('x', -40.0),
              'lowerarm_r': ('x', -40.0), 'thigh_l': ('x', -18.0), 'calf_l': ('x', 22.0), 'thigh_r': ('x', 12.0)},
    'Lunge': {'spine_01': ('x', 10.0), 'spine_02': ('xz', 12.0, 18.0), 'spine_03': ('z', 16.0), 'thigh_l': ('xy', -78.0, -8.0),
              'calf_l': ('x', 88.0), 'thigh_r': ('xy', 38.0, 14.0), 'calf_r': ('x', 28.0), 'foot_r': ('x', -30.0),
              'upperarm_r': ('xy', -75.0, 20.0), 'lowerarm_r': ('x', -15.0), 'upperarm_l': ('xy', 35.0, -15.0),
              'lowerarm_l': ('x', -60.0), 'neck_01': ('z', -20.0)},
    'Crouch': {'pelvis': ('x', 12.0), 'spine_01': ('x', 14.0), 'spine_02': ('x', 14.0), 'spine_03': ('x', 10.0),
               'neck_01': ('x', -25.0), 'thigh_l': ('xy', -100.0, -24.0), 'thigh_r': ('xy', -100.0, 24.0),
               'calf_l': ('x', 118.0), 'calf_r': ('x', 118.0), 'foot_l': ('x', -22.0), 'foot_r': ('x', -22.0),
               'upperarm_l': ('xy', -55.0, -10.0), 'upperarm_r': ('xy', -55.0, 10.0), 'lowerarm_l': ('x', -70.0),
               'lowerarm_r': ('x', -70.0)},
}


def share(weights, bones):
    """How much of a vertex follows any of some bones."""
    return sum(weights.get(bone, 0.0) for bone in bones)


def hands(weights):
    """How much of a vertex follows a hand or a finger."""
    return sum(value for bone, value in weights.items() if bone.startswith(('hand_',) + FINGERS))


def fingers(weights):
    """How much of a vertex follows a finger."""
    return sum(value for bone, value in weights.items() if bone.startswith(FINGERS))


def clamp(value, low=0.0, high=1.0):
    """Keeps a value between two bounds."""
    return max(low, min(high, value))


def mix(a, b, part):
    """Goes from a to b by a part between 0 and 1."""
    return a + (b - a) * part


def ease(low, high, value):
    """Rises smoothly from 0 at low to 1 at high."""
    if low == high:
        return 0.0 if value < low else 1.0
    part = clamp((value - low) / (high - low))
    return part * part * (3.0 - 2.0 * part)


def bump(value, middle, width):
    """A smooth hill of height 1 at the middle that is gone at a distance of width."""
    return ease(0.0, 1.0, 1.0 - abs(value - middle) / width)


def sided(bone, side):
    """Names the bone of a side, given the name of the left one."""
    return bone[:-2] + '_' + side if bone.endswith('_l') else bone


def picture(name, path, alpha=False):
    """Makes a preview material that shows a picture. The game gives the material of that name its real look."""
    found = bpy.data.materials.get(name)
    if found is not None:
        return found
    result = bpy.data.materials.new(name)
    result.use_fake_user = True
    result.use_nodes = True
    nodes, links = result.node_tree.nodes, result.node_tree.links
    shader = nodes['Principled BSDF']
    image = nodes.new('ShaderNodeTexImage')
    image.image = bpy.data.images.load(path, check_existing=True)
    links.new(image.outputs['Color'], shader.inputs['Base Color'])
    shader.inputs['Roughness'].default_value = 0.55
    if alpha:
        links.new(image.outputs['Alpha'], shader.inputs['Alpha'])
        result.blend_method = 'HASHED'
        result.shadow_method = 'HASHED'
    return result


def keep_picture(source, name, size, alpha=False):
    """Copies a picture of the sources into the game's textures, scaled, and returns where it is."""
    os.makedirs(TEXTURES, exist_ok=True)
    target = os.path.join(TEXTURES, name + ('.png' if alpha else '.jpg'))
    if not os.path.exists(target):
        image = bpy.data.images.load(source)
        image.scale(size, size)
        image.file_format = 'PNG' if alpha else 'JPEG'
        image.filepath_raw = target
        scene = bpy.context.scene
        scene.render.image_settings.file_format = image.file_format
        scene.render.image_settings.quality = 90
        scene.render.image_settings.color_mode = 'RGBA' if alpha else 'RGB'
        image.save_render(target, scene=scene)
        bpy.data.images.remove(image)
    return target


def worn(name, path):
    """The preview material of something with holes that is worn on the head: tinted as the game tints it, if the game knows it."""
    return look(name) if name in kit.library() else picture(name, path, True)


def look(name):
    """The preview material of a name: one of the library, or a picture of the game's own textures with holes."""
    found = bpy.data.materials.get(name)
    if found is not None:
        return found
    entry = kit.library().get(name)
    if entry is not None and entry.get('kind') == 'hair':
        result = picture(name, os.path.join(kit.ASSETS, entry['color']), True)
        result.use_backface_culling = False
        if 'tint' in entry:
            nodes, links = result.node_tree.nodes, result.node_tree.links
            shader = nodes['Principled BSDF']
            source = shader.inputs['Base Color'].links[0].from_socket
            tint = nodes.new('ShaderNodeMix')
            tint.data_type = 'RGBA'
            tint.blend_type = 'MULTIPLY'
            tint.inputs['Factor'].default_value = 1.0
            links.new(source, tint.inputs['A'])
            tint.inputs['B'].default_value = kit.hex_color(entry['tint'])
            links.new(tint.outputs['Result'], shader.inputs['Base Color'])
        return result
    return kit.material(name)


def hull(points):
    """The convex outline of points in a plane, counterclockwise."""
    points = sorted(set(points))
    if len(points) < 3:
        return points

    def turn(o, a, b):
        """Whether the way from o over a to b turns left."""
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])

    lower, upper = [], []
    for point in points:
        while len(lower) >= 2 and turn(lower[-2], lower[-1], point) <= 0.0:
            lower.pop()
        lower.append(point)
    for point in reversed(points):
        while len(upper) >= 2 and turn(upper[-2], upper[-1], point) <= 0.0:
            upper.pop()
        upper.append(point)
    return lower[:-1] + upper[:-1]


def centroid(outline):
    """The middle of the area inside an outline."""
    area, x, y = 0.0, 0.0, 0.0
    for index, a in enumerate(outline):
        b = outline[(index + 1) % len(outline)]
        cross = a[0] * b[1] - b[0] * a[1]
        area += cross
        x += (a[0] + b[0]) * cross
        y += (a[1] + b[1]) * cross
    if abs(area) < 1e-12:
        return (sum(point[0] for point in outline) / len(outline), sum(point[1] for point in outline) / len(outline))
    return (x / (3.0 * area), y / (3.0 * area))


def within(outline, point):
    """Whether a point is inside a convex outline that runs counterclockwise."""
    for index, a in enumerate(outline):
        b = outline[(index + 1) % len(outline)]
        if (b[0] - a[0]) * (point[1] - a[1]) - (b[1] - a[1]) * (point[0] - a[0]) < 1e-5:
            return False
    return True


def reach(outline, middle, count):
    """How far an outline reaches from a point inside it, in count directions around."""
    points = numpy.array(outline) - numpy.array(middle)
    edges = numpy.roll(points, -1, axis=0) - points
    angles = numpy.arange(count) * (2.0 * math.pi / count)
    directions = numpy.stack((numpy.cos(angles), numpy.sin(angles)), axis=1)
    below = directions[:, None, 0] * edges[None, :, 1] - directions[:, None, 1] * edges[None, :, 0]
    below = numpy.where(numpy.abs(below) < 1e-12, 1e-12, below)
    crossed = points[:, 0] * edges[:, 1] - points[:, 1] * edges[:, 0]
    far = crossed[None, :] / below
    part = (points[None, :, 0] * directions[:, None, 1] - points[None, :, 1] * directions[:, None, 0]) / below
    valid = (part >= -1e-6) & (part <= 1.0 + 1e-6) & (far > 0.0)
    return numpy.where(valid, far, 0.0).max(axis=1)


def pierce(mesh, holes):
    """Cuts holes with clean edges into a mesh. A hole is a list of planes (a point and a direction each) and
    takes away what is beyond all of them."""
    for planes in holes:
        planes = [(Vector(point), Vector(direction).normalized()) for point, direction in planes]
        for index, (point, direction) in enumerate(planes):
            others = planes[:index] + planes[index + 1:]
            faces = [face for face in mesh.faces
                     if all((face.calc_center_median() - other).dot(facing) > -0.03 for other, facing in others)]
            touched = set(faces) | {edge for face in faces for edge in face.edges} | {vertex for face in faces for vertex in face.verts}
            bmesh.ops.bisect_plane(mesh, geom=list(touched), dist=1e-5, plane_co=point, plane_no=direction)
        beyond = [face for face in mesh.faces
                  if all((face.calc_center_median() - point).dot(direction) > 0.0 for point, direction in planes)]
        bmesh.ops.delete(mesh, geom=beyond, context='FACES')
    loose = [vertex for vertex in mesh.verts if not vertex.link_faces]
    bmesh.ops.delete(mesh, geom=loose, context='VERTS')


class Field:
    """The outline of a part of the body around an axis: how far its surface reaches from its middle at every
    place along the axis and in every direction around it. Places along the axis are in meters from the start,
    angles in degrees from the first direction toward the second."""

    def __init__(self, start, axis, first, second, low, step, middles, radii):
        """Keeps the measures: the rows start at a place along the axis and are a step apart."""
        self.start, self.axis, self.first, self.second = start, axis, first, second
        self.low, self.step, self.middles, self.radii = low, step, middles, radii

    def row(self, along):
        """The rows around a place along the axis and how far it is between them."""
        at = clamp((along - self.low) / self.step, 0.0, len(self.radii) - 1.0)
        index = min(int(at), len(self.radii) - 2)
        return index, at - index

    def radius(self, along, angle):
        """How far the surface is from the middle."""
        index, part = self.row(along)
        count = self.radii.shape[1]
        turn = (angle % 360.0) / 360.0 * count
        column = int(turn) % count
        following = (column + 1) % count
        rest = turn - int(turn)
        upper = self.radii[index][column] * (1.0 - rest) + self.radii[index][following] * rest
        lower = self.radii[index + 1][column] * (1.0 - rest) + self.radii[index + 1][following] * rest
        return float(upper * (1.0 - part) + lower * part)

    def middle(self, along):
        """The middle of the outline at a place along the axis."""
        index, part = self.row(along)
        offset = self.middles[index] * (1.0 - part) + self.middles[index + 1] * part
        return self.start + self.axis * along + self.first * float(offset[0]) + self.second * float(offset[1])

    def toward(self, angle):
        """The direction of an angle."""
        turn = math.radians(angle)
        return self.first * math.cos(turn) + self.second * math.sin(turn)

    def out(self, along, angle):
        """The direction that leaves the outline squarely at an angle."""
        before = self.toward(angle - 4.0) * self.radius(along, angle - 4.0)
        after = self.toward(angle + 4.0) * self.radius(along, angle + 4.0)
        tangent = after - before
        if tangent.length < 1e-7:
            return self.toward(angle)
        result = tangent.cross(self.axis)
        if result.dot(self.toward(angle)) < 0.0:
            result = -result
        return result.normalized()

    def at(self, along, angle, pad=0.0):
        """The point on the surface at a place and an angle, pushed out squarely by pad."""
        point = self.middle(along) + self.toward(angle) * self.radius(along, angle)
        return point + self.out(along, angle) * pad if pad != 0.0 else point

    def normal(self, along, angle):
        """The direction that leaves the surface squarely, with its slope along the axis."""
        tangent = self.at(along, angle + 4.0) - self.at(along, angle - 4.0)
        slope = self.at(along + self.step, angle) - self.at(along - self.step, angle)
        result = tangent.cross(slope)
        if result.length < 1e-9:
            return self.out(along, angle)
        if result.dot(self.toward(angle)) < 0.0:
            result = -result
        return result.normalized()

    def girth(self, along, pad=0.0):
        """The length of the way around at a place along the axis."""
        points = [self.at(along, 360.0 * index / 48.0, pad) for index in range(48)]
        return sum((points[index] - points[index - 1]).length for index in range(48))

    def hung(self, top, toward=-1):
        """The outline of something that hangs from a place: never narrower than it is higher up. Toward is the
        way down along the axis: -1 where places are heights, 1 along a leg."""
        radii = self.radii.copy()
        first = clamp(int(round((top - self.low) / self.step)), 0, len(radii) - 1)
        last = -1 if toward < 0 else len(radii)
        for index in range(first + toward, last, toward):
            radii[index] = numpy.maximum(radii[index], radii[index - toward])
        middles = self.middles.copy()
        if toward < 0:
            middles[:first] = middles[first]
        return Field(self.start, self.axis, self.first, self.second, self.low, self.step, middles, radii)

    def taut(self, low, high):
        """The outline of cloth that is pulled tight between two places along the axis: it spans the hollows
        of the body between them instead of following them."""
        radii = self.radii.copy()
        first = clamp(int(round((low - self.low) / self.step)), 0, len(radii) - 1)
        last = clamp(int(round((high - self.low) / self.step)), 0, len(radii) - 1)
        places = numpy.arange(last - first + 1)
        for column in range(radii.shape[1]):
            kept = []
            for index in places:
                value = radii[first + index, column]
                while len(kept) >= 2 and ((kept[-1][0] - kept[-2][0]) * (value - kept[-2][1])
                                          - (kept[-1][1] - kept[-2][1]) * (index - kept[-2][0])) >= 0.0:
                    kept.pop()
                kept.append((index, value))
            radii[first:last + 1, column] = numpy.interp(places, [item[0] for item in kept], [item[1] for item in kept])
        return Field(self.start, self.axis, self.first, self.second, self.low, self.step, self.middles, radii)

    def place(self, point):
        """The place along the axis and the angle of a point."""
        point = Vector(point)
        along = (point - self.start).dot(self.axis)
        flat = point - self.middle(along)
        return along, math.degrees(math.atan2(flat.dot(self.second), flat.dot(self.first)))

    def across(self, along, offset, pad=0.0):
        """The angle on the first side of the outline where its surface is a distance to the side of the axis
        (toward the second direction), which is how a line drawn on the front of the body finds its place."""
        low, high = -89.0, 89.0
        for _ in range(18):
            middle = (low + high) / 2.0
            if (self.at(along, middle, pad) - self.start).dot(self.second) < offset:
                low = middle
            else:
                high = middle
        return (low + high) / 2.0


class Body:
    """A body being dressed. Everything is built around the pelvis and set on the ground at the end."""

    quick = False
    boxes = []

    def __init__(self, name, macro, race, skin, ground, eyes='brown', brows='eyebrow001', lashes='eyelashes01', hair=None,
                 hair_name=None, beard=None):
        """Makes the body with its rig, eyes, brows, lashes, hair and beard, and measures it."""
        from mpfb.services.humanservice import HumanService
        from mpfb.services.targetservice import TargetService

        kit.reset()
        self.name = name
        self.ground = ground
        self.service = HumanService
        settings = TargetService.get_default_macro_info_dict()
        settings.update(macro)
        settings['race'] = race
        self.base = HumanService.create_human(mask_helpers=False, detailed_helpers=True, extra_vertex_groups=True,
                                              feet_on_ground=False, scale=0.1, macro_detail_dict=settings)
        self.rig = HumanService.add_builtin_rig(self.base, 'game_engine', import_weights=True)
        self.parts = []
        self.extras = []
        self.hidden = []
        self.cleared = []
        self.covered = set()
        self.fields = {}
        self.trees = {}
        self.fresh = {}
        skin_file = [file for file in os.listdir(os.path.join(SOURCES, 'system', 'skins', skin)) if 'diffuse' in file][0]
        skin_path = self.bring(os.path.join(SOURCES, 'system', 'skins', skin, skin_file), 'Skin_' + skin, 2048)
        self.skin = picture('Skin_' + skin, skin_path)
        eye_path = self.bring(os.path.join(SOURCES, 'system', 'eyes', 'materials', eyes + '_eye.png'), 'Eye_' + eyes, 512)
        self.wear(os.path.join('system', 'eyes', 'low-poly', 'low-poly.mhclo'), picture('Eye_' + eyes, eye_path), kind='Eyes')
        brow_path = self.bring(os.path.join(SOURCES, 'system', 'eyebrows', brows, brows + '.png'), 'Brow_' + brows, 512, True)
        self.wear(os.path.join('system', 'eyebrows', brows, brows + '.mhclo'), worn('Brow_' + brows, brow_path), kind='Eyebrows')
        lash_path = self.bring(os.path.join(SOURCES, 'system', 'eyelashes', lashes, lashes + '.png'), 'Lash_' + lashes, 512, True)
        self.wear(os.path.join('system', 'eyelashes', lashes, lashes + '.mhclo'), worn('Lash_' + lashes, lash_path), kind='Eyelashes')
        if hair is not None:
            hair_path = self.bring(os.path.join(SOURCES, 'system', 'hair', hair, hair + '_diffuse.png'), 'Hair_' + hair, 1024, True)
            self.wear(os.path.join('system', 'hair', hair, hair + '.mhclo'), worn(hair_name or 'Hair_' + hair, hair_path), kind='Hair')
        if beard is not None:
            folder, file, texture = beard
            beard_path = self.bring(os.path.join(SOURCES, folder, texture), 'Beard_' + file, 1024, True)
            self.wear(os.path.join(folder, file + '.mhclo'), worn('Beard_' + file, beard_path), kind='Clothes')

        # The shape of the body is a mix of shape keys, which has to become the mesh itself before it can be cut up.
        bpy.context.view_layer.objects.active = self.base
        if self.base.data.shape_keys is not None:
            bpy.ops.object.select_all(action='DESELECT')
            self.base.select_set(True)
            bpy.ops.object.shape_key_remove(all=True, apply_mix=True)
        mesh = self.base.data
        self.names = [group.name for group in self.base.vertex_groups]
        self.info = [{self.names[item.group]: item.weight for item in vertex.groups if item.weight > 0.0005}
                     for vertex in mesh.vertices]
        self.joints = {bone.name: (bone.head_local.copy(), bone.tail_local.copy()) for bone in self.rig.data.bones}
        self.floor = self.joints['Root'][0].z - ground
        self.points = numpy.empty(len(mesh.vertices) * 3)
        mesh.vertices.foreach_get('co', self.points)
        self.points = self.points.reshape(-1, 3)
        self.edges = numpy.empty(len(mesh.edges) * 2, dtype=numpy.int32)
        mesh.edges.foreach_get('vertices', self.edges)
        self.edges = self.edges.reshape(-1, 2)
        self.normals = [vertex.normal.copy() for vertex in mesh.vertices]

    def joint(self, bone):
        """Where a bone starts."""
        return self.joints[bone][0]

    def wear(self, path, material, kind='Clothes', keep=None, pick=None):
        """Puts on an asset made for MakeHuman bodies, which fits itself to this one."""
        made = self.service.add_mhclo_asset(os.path.join(SOURCES, path), self.base, asset_type=kind, subdiv_levels=0,
                                            material_type='MAKESKIN', set_up_rigging=True, interpolate_weights=True)
        made.data.materials.clear()
        made.data.materials.append(look(material) if isinstance(material, str) else material)
        self.extras.append(made)
        return self.prune(made, keep, pick)

    def prune(self, obj, keep=None, pick=None):
        """Takes parts of an object away: of its points only those that pass keep(place) stay, and of its
        separate pieces only those that pass pick(low corner, high corner)."""
        if keep is None and pick is None:
            return obj
        mesh = bmesh.new()
        mesh.from_mesh(obj.data)
        drop = [vertex for vertex in mesh.verts if keep is not None and not keep(vertex.co)]
        seen = set()
        for vertex in mesh.verts if pick is not None else ():
            if vertex in seen:
                continue
            piece, waiting = [], [vertex]
            seen.add(vertex)
            while waiting:
                item = waiting.pop()
                piece.append(item)
                for edge in item.link_edges:
                    other = edge.other_vert(item)
                    if other not in seen:
                        seen.add(other)
                        waiting.append(other)
            low = Vector([min(item.co[axis] for item in piece) for axis in range(3)])
            high = Vector([max(item.co[axis] for item in piece) for axis in range(3)])
            if not pick(low, high):
                drop.extend(piece)
        bmesh.ops.delete(mesh, geom=list(set(drop)), context='VERTS')
        mesh.to_mesh(obj.data)
        mesh.free()
        return obj

    def strip(self):
        """Takes off what was put on the head, which a closed helm hides anyway."""
        for obj in self.extras:
            bpy.data.objects.remove(obj)
        self.extras = []

    def hide(self, test):
        """Marks skin that a garment covers, to be left out of the body so that it cannot show through."""
        self.hidden.append(test)

    def clear(self, planes):
        """Takes the skin beyond all of some planes (a point and a direction each) out of the body, with a clean
        edge, for what covers it up to a straight edge of its own."""
        self.cleared.append(planes)

    def head_box(self):
        """The corners of the box around the skin of the head."""
        points = [vertex.co for vertex, info in zip(self.base.data.vertices, self.info)
                  if 'body' in info and info.get('head', 0.0) > 0.9]
        return (Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points))),
                Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points))))

    def eye_height(self):
        """How high the eyes are."""
        eyes = self.extras[0]
        return sum(vertex.co.z for vertex in eyes.data.vertices) / len(eyes.data.vertices)

    def outline(self, start, end, first, side, keep=None, source='helper-tights', low=0.0, high=None, step=0.01,
                middle=None, objects=None):
        """Measures the outline of the body, or of parts made so far, around the line from start to end: of the
        vertices of a group that pass a test of what they follow, or of objects."""
        start, end = Vector(start), Vector(end)
        axis = (end - start).normalized()
        high = (end - start).length if high is None else high
        first = Vector(first)
        first = (first - axis * first.dot(axis)).normalized()
        second = axis.cross(first)
        if second.dot(Vector(side)) < 0.0:
            second = -second
        if objects is None:
            mask = numpy.array([source in info and (keep is None or keep(info)) for info in self.info])
            pairs = self.edges[mask[self.edges[:, 0]] & mask[self.edges[:, 1]]]
            a, b = self.points[pairs[:, 0]], self.points[pairs[:, 1]]
        else:
            ends = ([], [])
            graph = bpy.context.evaluated_depsgraph_get()
            for obj in objects:
                mesh = obj.evaluated_get(graph).to_mesh()
                points = numpy.empty(len(mesh.vertices) * 3)
                mesh.vertices.foreach_get('co', points)
                points = points.reshape(-1, 3)
                pairs = numpy.empty(len(mesh.edges) * 2, dtype=numpy.int32)
                mesh.edges.foreach_get('vertices', pairs)
                pairs = pairs.reshape(-1, 2)
                ends[0].append(points[pairs[:, 0]])
                ends[1].append(points[pairs[:, 1]])
                obj.evaluated_get(graph).to_mesh_clear()
            a, b = numpy.concatenate(ends[0]), numpy.concatenate(ends[1])
        origin, along = numpy.array(start), numpy.array(axis)
        frame = numpy.stack((numpy.array(first), numpy.array(second)), axis=1)
        deep_a, deep_b = (a - origin) @ along, (b - origin) @ along
        count = int(round((high - low) / step)) + 1
        outlines = []
        for index in range(count):
            at = low + index * step
            crossing = ((deep_a - at) * (deep_b - at) <= 0.0) & (deep_a != deep_b)
            part = ((at - deep_a[crossing]) / (deep_b[crossing] - deep_a[crossing]))[:, None]
            cut = (a[crossing] * (1.0 - part) + b[crossing] * part - origin - along * at) @ frame
            found = hull([(float(x), float(y)) for x, y in cut])
            outlines.append(found if len(found) >= 3 else None)
        valid = [index for index, found in enumerate(outlines) if found is not None]
        if not valid:
            raise ValueError('Nothing of the body is around that line.')
        outlines = [outlines[min(valid, key=lambda other: abs(other - index))] for index in range(count)]
        middles = numpy.array([centroid(found) if middle is None or not within(found, middle) else middle for found in outlines])
        if middle is None:
            for _ in range(2):
                padded = numpy.concatenate((middles[:1], middles, middles[-1:]))
                middles = (padded[:-2] + 2.0 * padded[1:-1] + padded[2:]) / 4.0
        radii = numpy.array([reach(found, at, 72) for found, at in zip(outlines, middles)])
        for _ in range(2):
            padded = numpy.concatenate((radii[:1], radii, radii[-1:]))
            radii = (padded[:-2] + 2.0 * padded[1:-1] + padded[2:]) / 4.0
        radii = (numpy.roll(radii, 1, axis=1) + 2.0 * radii + numpy.roll(radii, -1, axis=1)) / 4.0
        return Field(start, axis, first, second, low, step, middles, radii)

    def trunk(self):
        """The outline of the trunk from the crotch to the neck. Places along it are heights."""
        if 'trunk' not in self.fields:
            low = self.joint('thigh_l').z - 0.1
            high = max(point[2] for point, info in zip(self.points, self.info) if 'helper-tights' in info)
            self.fields['trunk'] = self.outline((0.0, 0.0, 0.0), (0.0, 0.0, 1.0), FRONT, (1.0, 0.0, 0.0),
                                                lambda w: share(w, TORSO) > 0.5, low=low, high=high)
        return self.fields['trunk']

    def lower(self):
        """The outline of the hips and both legs together, for what hangs around them. Places along it are heights."""
        if 'lower' not in self.fields:
            hips = self.trunk()
            height = self.joint('thigh_l').z
            offset = hips.middle(height) - Vector((0.0, 0.0, height))
            self.fields['lower'] = self.outline((0.0, 0.0, 0.0), (0.0, 0.0, 1.0), FRONT, (1.0, 0.0, 0.0),
                                                lambda w: share(w, TORSO + LEGS) > 0.5, low=self.joint('foot_l').z,
                                                high=self.joint('spine_02').z, middle=(-offset.y, offset.x))
        return self.fields['lower']

    def limb(self, bone, low=-0.04, extra=0.04):
        """The outline of a thigh, a calf, an upper arm or a lower arm, from its joint to the next one."""
        if bone not in self.fields:
            side = bone[-1]
            sign = 1.0 if side == 'l' else -1.0
            chain = {'thigh': ('calf', ('thigh', 'calf', 'foot', 'ball')), 'calf': ('foot', ('thigh', 'calf', 'foot', 'ball')),
                     'upperarm': ('lowerarm', ('upperarm', 'lowerarm')), 'lowerarm': ('hand', ('upperarm', 'lowerarm'))}
            following, kept = chain[bone[:-2]]
            kept = tuple(item + '_' + side for item in kept)
            start, end = self.joint(bone), self.joint(following + '_' + side)
            if bone.startswith(('upperarm', 'lowerarm')):
                first, hint = self.arm_out(side), FRONT

                def keep(w, kept=kept, side=side):
                    """Whether a vertex belongs to this arm."""
                    return share(w, kept) + sum(value for name, value in w.items() if name.endswith('_' + side) and name.startswith(('hand_',) + FINGERS)) > 0.5
            else:
                first, hint = FRONT, Vector((sign, 0.0, 0.0))

                def keep(w, kept=kept):
                    """Whether a vertex belongs to this leg."""
                    return share(w, kept) > 0.5
            self.fields[bone] = self.outline(start, end, first, hint, keep, low=low, high=(end - start).length + extra, step=0.008)
        return self.fields[bone]

    def arm_out(self, side):
        """The direction the back of a hand faces, which is the outer side of the whole arm."""
        hand = self.joint('hand_' + side)
        result = (self.joint('index_01_' + side) - hand).cross(self.joint('pinky_01_' + side) - hand)
        if result.z < 0.0:
            result = -result
        return result.normalized()

    def span(self, name, start, end, first, side, bones, source='helper-tights', low=0.0, high=None, step=0.008, least=0.5,
             middle=None):
        """The outline around any line through the body, of what follows some bones. Kept under a name."""
        if name not in self.fields:
            self.fields[name] = self.outline(start, end, first, side, lambda w: share(w, bones) > least, source, low, high, step, middle)
        return self.fields[name]

    def around(self, objects, low, high, name=None, step=0.01):
        """The outline of parts made so far around the upright axis of the body, for what lies on top of them."""
        if name is None or name not in self.fields:
            hips = self.trunk()
            height = self.joint('thigh_l').z
            offset = hips.middle(height) - Vector((0.0, 0.0, height))
            made = self.outline((0.0, 0.0, 0.0), (0.0, 0.0, 1.0), FRONT, (1.0, 0.0, 0.0), low=low, high=high, step=step,
                                middle=(-offset.y, offset.x), objects=objects)
            if name is None:
                return made
            self.fields[name] = made
        return self.fields[name]

    def tree(self, source):
        """The faces of a group of the body, to find what is nearest to a point, and the vertices of each face."""
        if source not in self.trees:
            mesh = self.base.data
            faces = [tuple(polygon.vertices) for polygon in mesh.polygons
                     if all(source in self.info[index] for index in polygon.vertices)]
            self.trees[source] = (BVHTree.FromPolygons([tuple(point) for point in self.points], faces), faces)
        return self.trees[source]

    def near(self, point, source='helper-tights'):
        """What the skin next to a point follows: bones and their shares."""
        tree, faces = self.tree(source)
        place, _, index, _ = tree.find_nearest(point)
        result = {}
        if index is None:
            return result
        total = 0.0
        for corner in faces[index]:
            close = 1.0 / ((Vector(self.points[corner]) - place).length + 1e-4)
            total += close
            for bone, value in self.info[corner].items():
                if bone in self.joints:
                    result[bone] = result.get(bone, 0.0) + value * close
        return {bone: value / total for bone, value in result.items()}

    def cover(self, objects):
        """The surface of parts made so far, to lay things onto them."""
        points, faces = [], []
        graph = bpy.context.evaluated_depsgraph_get()
        for obj in objects:
            shown = obj.evaluated_get(graph)
            mesh = shown.to_mesh()
            start = len(points)
            points.extend(tuple(vertex.co) for vertex in mesh.vertices)
            faces.extend(tuple(start + index for index in polygon.vertices) for polygon in mesh.polygons)
            shown.to_mesh_clear()
        return BVHTree.FromPolygons(points, faces)

    def lay(self, points, pad=0.0, source='helper-tights'):
        """Lays points onto the body, or onto a surface made with cover: for each the place on it next to the
        point, pushed out, and the direction that leaves it there."""
        tree = self.tree(source)[0] if isinstance(source, str) else source
        made = []
        for point in points:
            place, normal, _, _ = tree.find_nearest(Vector(point))
            if normal.dot(Vector(point) - place) < 0.0 and not isinstance(source, str):
                normal = -normal
            made.append((place + normal * pad, normal))
        return made

    def rigid(self, obj, weights):
        """Makes a part built by hand follow bones as a whole."""
        for bone, weight in weights.items():
            group = obj.vertex_groups.new(name=bone)
            group.add(range(len(obj.data.vertices)), weight, 'REPLACE')
        self.parts.append(obj)
        return obj

    def bind(self, obj, weights):
        """Makes each point of a part follow the bones that a function of its place names."""
        groups = {}
        for vertex in obj.data.vertices:
            for bone, weight in weights(vertex.co).items():
                if weight > 0.001:
                    if bone not in groups:
                        groups[bone] = obj.vertex_groups.new(name=bone)
                    groups[bone].add([vertex.index], weight, 'REPLACE')
        self.parts.append(obj)
        return obj

    def follow(self, obj, bones=None, source='helper-tights', whole=False, also=None):
        """Makes a part follow what the skin next to it follows: each point by itself, or the part as a rigid
        whole. Only some bones count if they are named, and further shares can be mixed in."""
        found = []
        for vertex in obj.data.vertices:
            weights = self.near(vertex.co, source)
            if bones is not None:
                weights = {bone: value for bone, value in weights.items() if bone in bones}
            total = sum(weights.values())
            if total < 1e-5:
                weights, total = {(bones or ('pelvis',))[0]: 1.0}, 1.0
            found.append({bone: value / total for bone, value in weights.items()})
        if whole:
            mean = {}
            for weights in found:
                for bone, value in weights.items():
                    mean[bone] = mean.get(bone, 0.0) + value / len(found)
            found = [mean] * len(found)
        if also is not None:
            rest = 1.0 - sum(also.values())
            found = [{bone: weights.get(bone, 0.0) * rest + also.get(bone, 0.0) for bone in set(weights) | set(also)}
                     for weights in found]
        groups = {}
        for index, weights in enumerate(found):
            for bone, value in weights.items():
                if value > 0.002:
                    if bone not in groups:
                        groups[bone] = obj.vertex_groups.new(name=bone)
                    groups[bone].add([index], value, 'REPLACE')
        self.parts.append(obj)
        return obj

    def cut(self, name, source, test, material, grow=0.004, rim=0.0, shape=None, holes=(), fold=None, smooth=1,
            angle=60.0, uv=1.0, lining=None, facing=None):
        """Cuts a garment out of the body: the vertices of a group (the skin 'body' or a helper such as
        'helper-tights') that pass a test of where they are and what they follow, pushed outward. What is cut
        from the skin itself takes the skin under it out of the body, apart from the faces at its edge, so that
        none is lost that reaches out from under it. A hole is a
        list of planes (a point and a direction each) and takes away what is beyond all of them, which gives a
        clean edge where a test would leave a jagged one. A fold moves the finished surface in and out. A rim
        is the thickness shown at the edges, and a lining gives the inside faces of their own. A facing is a
        further test that is also told which way the surface looks."""
        obj = self.base.copy()
        obj.data = self.base.data.copy()
        obj.name = name
        bpy.context.scene.collection.objects.link(obj)
        mesh = bmesh.new()
        mesh.from_mesh(obj.data)
        mesh.verts.ensure_lookup_table()
        origin = mesh.verts.layers.int.new('origin')
        around = {}
        for vertex in mesh.verts:
            vertex[origin] = vertex.index + 1
            around[vertex.index] = len(vertex.link_faces)
        info = {vertex: self.info[vertex.index] for vertex in mesh.verts}
        drop = [vertex for vertex in mesh.verts if source not in info[vertex] or not test(vertex.co, info[vertex])
                or (facing is not None and not facing(vertex.co, info[vertex], self.normals[vertex.index]))]
        for vertex in mesh.verts:
            if source in info[vertex]:
                amount = grow(vertex.co, info[vertex]) if callable(grow) else grow
                moved = vertex.co + self.normals[vertex.index] * amount
                vertex.co = shape(moved, info[vertex]) if shape is not None else moved
        bmesh.ops.delete(mesh, geom=drop, context='VERTS')
        pierce(mesh, holes)
        if source == 'body':
            whole = {vertex[origin] - 1 for vertex in mesh.verts if vertex[origin] > 0 and len(vertex.link_faces) == around[vertex[origin] - 1]}
            self.covered.update(vertex[origin] - 1 for vertex in mesh.verts if vertex[origin] - 1 in whole
                                and all(other[origin] - 1 in whole for face in vertex.link_faces for other in face.verts))
        mesh.verts.layers.int.remove(origin)
        mesh.normal_update()
        kit.box_uv(mesh, uv)
        mesh.to_mesh(obj.data)
        mesh.free()
        obj.data.materials.clear()
        obj.data.materials.append(look(material) if isinstance(material, str) else material)
        if rim > 0.0:
            solid = obj.modifiers.new('Solid', 'SOLIDIFY')
            solid.thickness = rim
            solid.offset = -1.0
            solid.use_rim_only = lining is None
            if lining is not None:
                obj.data.materials.append(look(lining))
                solid.material_offset = 1
        if smooth > 0:
            fine = obj.modifiers.new('Fine', 'SUBSURF')
            fine.levels = smooth
            fine.render_levels = smooth
        if fold is not None:
            kit.apply_modifiers(obj)
            names = [group.name for group in obj.vertex_groups]
            for vertex in obj.data.vertices:
                weights = {names[item.group]: item.weight for item in vertex.groups if item.weight > 0.0005}
                vertex.co += vertex.normal * fold(vertex.co, weights)
            obj.data.update()
        kit.shade(obj, angle)
        self.parts.append(obj)
        return obj

    def crease(self, obj):
        """Marks the edges that an object shades as sharp, so that they stay sharp when everything is joined."""
        mesh = obj.data
        if mesh.has_custom_normals:
            return
        limit = mesh.auto_smooth_angle if mesh.use_auto_smooth else math.pi
        probe = bmesh.new()
        probe.from_mesh(mesh)
        sharp = [edge.index for edge in probe.edges if len(edge.link_faces) == 2 and edge.calc_face_angle(0.0) > limit]
        probe.free()
        for index in sharp:
            mesh.edges[index].use_edge_sharp = True

    def finish(self):
        """Takes the helpers and the covered skin out of the body, joins everything, sets it on the ground and writes it."""
        mesh = bmesh.new()
        mesh.from_mesh(self.base.data)
        mesh.verts.ensure_lookup_table()
        drop = []
        for vertex in mesh.verts:
            info = self.info[vertex.index]
            if 'body' not in info or vertex.index in self.covered or any(test(vertex.co, info) for test in self.hidden):
                drop.append(vertex)
        bmesh.ops.delete(mesh, geom=drop, context='VERTS')
        pierce(mesh, self.cleared)
        mesh.to_mesh(self.base.data)
        mesh.free()
        self.base.data.materials.clear()
        self.base.data.materials.append(self.skin)
        kit.shade(self.base, 80.0)
        everything = [self.base] + self.extras + self.parts
        for obj in everything:
            obj.parent = None
            for modifier in list(obj.modifiers):
                if modifier.type in ('ARMATURE', 'MASK'):
                    obj.modifiers.remove(modifier)
            kit.apply_modifiers(obj)
            self.crease(obj)
        body = kit.join(everything, 'Body')
        body.data.use_auto_smooth = True
        body.data.auto_smooth_angle = math.pi
        lift = Matrix.Translation((0.0, 0.0, -self.floor))
        self.rig.data.transform(lift)
        body.data.transform(lift)
        low = min(vertex.co.z for vertex in body.data.vertices)
        if low < -0.0005:
            print('WARNING: %s reaches %.4f m below the ground' % (self.name, -low))
        body.parent = self.rig
        modifier = body.modifiers.new('Armature', 'ARMATURE')
        modifier.object = self.rig
        self.rig.name = 'Rig'
        path = os.path.join('Assets', 'Characters', self.name + '.glb')
        kit.export([body, self.rig], path, skins=True)
        settings = os.path.join(kit.ASSETS, 'Characters', self.name + '.glb.import')
        if not os.path.exists(settings):
            with open(os.path.join(os.path.dirname(os.path.abspath(__file__)), 'character.import'), encoding='utf8') as file:
                text = file.read().replace('NAME', self.name)
            with open(settings, 'w', encoding='utf8') as file:
                file.write(text)
        high = max(vertex.co.z for vertex in body.data.vertices)
        used = {}
        for polygon in body.data.polygons:
            slot = body.data.materials[polygon.material_index].name
            used[slot] = used.get(slot, 0) + len(polygon.vertices) - 2
        print('%s: %.3f m tall, %d vertices, %d triangles in %d materials' % (self.name, high, len(body.data.vertices), sum(used.values()), len(used)))
        for slot, count in sorted(used.items(), key=lambda item: -item[1]):
            print('    %-36s %6d' % (slot, count))
        for slot, kept in self.fresh.items():
            if slot not in used:
                os.remove(kept)
        self.pictures(body, high)
        return body

    def bring(self, source, name, size, alpha=False):
        """Brings a picture of the sources into the game's textures. One that was not there before is noted, and
        finish() takes it away again if nothing of the finished body shows it, as when a helmet covers the head."""
        there = os.path.exists(os.path.join(TEXTURES, name + ('.png' if alpha else '.jpg')))
        target = keep_picture(source, name, size, alpha)
        if not there:
            self.fresh[name] = target
        return target

    def pictures(self, body, high):
        """Renders the finished body: all of it from three sides, close views, and the hard poses, in which it
        stands on its feet, so that what hangs lower than those is in the ground as it is in the game."""
        samples = 16 if self.quick else 48
        kit.render('Characters/' + self.name, [body], views=((20.0, 8.0), (200.0, 10.0), (90.0, 5.0)), size=(700, 1000), samples=samples)
        floor = kit.box((12.0, 12.0, 0.02), at=(0.0, 0.0, -0.01), mat=None, bevel=0.0, name='PreviewFloor')
        tone = bpy.data.materials.new('PreviewFloor')
        tone.diffuse_color = (0.16, 0.17, 0.16, 1.0)
        floor.data.materials.append(tone)
        close = 12 if self.quick else 32
        self.frame('Top', (-0.42, -0.3, high - 0.78), (0.42, 0.3, high + 0.02), ((25.0, 6.0), (205.0, 12.0)), (760, 760), close)
        self.frame('Legs', (-0.4, -0.3, 0.0), (0.4, 0.3, high * 0.58), ((25.0, 8.0), (205.0, 12.0)), (700, 860), close)
        for name, low, top, views in self.boxes:
            self.frame(name, low, top, views, (760, 760), close)
        names = {group.index: group.name for group in body.vertex_groups}
        soles = numpy.array([any(names[item.group].startswith(('foot_', 'ball_')) and item.weight > 0.5 for item in vertex.groups)
                             for vertex in body.data.vertices])
        for name in () if self.quick else POSES:
            self.pose(name)
            bpy.context.view_layer.update()
            graph = bpy.context.evaluated_depsgraph_get()
            shown = body.evaluated_get(graph)
            points = numpy.empty(len(shown.data.vertices) * 3)
            shown.data.vertices.foreach_get('co', points)
            points = points.reshape(-1, 3)
            feet = float(points[soles, 2].min())
            self.rig.location.z = -feet
            low, top = points.min(axis=0), points.max(axis=0)
            self.frame(name, (low[0], low[1], 0.0), (top[0], top[1], top[2] - feet), ((30.0, 10.0), (150.0, 14.0), (210.0, 18.0)), (640, 800), 24)
        self.pose(None)
        self.rig.location.z = 0.0
        bpy.data.objects.remove(floor)

    def frame(self, name, low, high, views, size, samples):
        """Renders what is inside a box."""
        mesh = bpy.data.meshes.new('PreviewFrame')
        mesh.from_pydata([tuple(low), tuple(high)], [], [])
        box = bpy.data.objects.new('PreviewFrame', mesh)
        bpy.context.scene.collection.objects.link(box)
        box.hide_render = True
        kit.render('Characters/%s_%s' % (self.name, name), [box], views=views, size=size, samples=samples, ground=False, margin=1.05)
        bpy.data.objects.remove(box)

    def pose(self, name):
        """Puts the rig into one of the hard poses, or back to rest. A turn is given around the axes of the body
        (x bends forward, y leans to the left, z turns to the left), as if the bone above were at rest."""
        for bone in self.rig.pose.bones:
            bone.rotation_mode = 'QUATERNION'
            bone.rotation_quaternion = (1.0, 0.0, 0.0, 0.0)
        for bone, (axes, *angles) in (POSES[name] if name else {}).items():
            turn = Matrix.Identity(3)
            for axis, angle in zip(axes, angles):
                turn = turn @ Matrix.Rotation(math.radians(angle), 3, axis.upper())
            rest = self.rig.data.bones[bone].matrix_local.to_3x3()
            self.rig.pose.bones[bone].rotation_quaternion = (rest.inverted() @ turn @ rest).to_quaternion()
