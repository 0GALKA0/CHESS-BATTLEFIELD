# Blender 3.6+ / 4.x — generate reusable stylized chess-piece placeholder meshes.
import bpy, math
from mathutils import Vector

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

def make_mat(name, color, metallic, roughness):
    m = bpy.data.materials.new(name)
    m.diffuse_color = (*color, 1)
    m.use_nodes = True
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = (*color, 1)
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = roughness
    return m

ivory = make_mat("Ivory | brushed silver", (.72, .70, .62), .65, .26)
obsidian = make_mat("Obsidian | black steel", (.055, .075, .11), .8, .22)
gold = make_mat("Antique gold", (.55, .34, .09), .78, .24)

profiles = {
    "Pawn": [(0,.34),(.08,.38),(.16,.29),(.34,.22),(.48,.16),(.60,.21),(.72,.15),(.86,.12)],
    "Rook": [(0,.38),(.1,.42),(.18,.30),(.55,.24),(.72,.31),(.82,.31),(.84,.38),(1.0,.38),(1.0,.25),(1.12,.25)],
    "Knight": [(0,.38),(.1,.42),(.18,.29),(.48,.23),(.62,.28),(.78,.20),(.95,.12)],
    "Bishop": [(0,.38),(.1,.42),(.18,.29),(.55,.21),(.72,.25),(.92,.13),(1.05,.08),(1.22,.02)],
    "Queen": [(0,.4),(.1,.44),(.18,.30),(.62,.23),(.78,.29),(.92,.18),(1.05,.25),(1.18,.13)],
    "King": [(0,.4),(.1,.44),(.18,.30),(.65,.23),(.82,.30),(.98,.18),(1.12,.22),(1.28,.13)]
}

def lathe(name, profile, material, x):
    verts, faces = [], []
    sides = 48
    for z, radius in profile:
        for i in range(sides):
            a = 2 * math.pi * i / sides
            verts.append((radius * math.cos(a), radius * math.sin(a), z))
    for j in range(len(profile) - 1):
        for i in range(sides):
            a = j * sides + i
            b = j * sides + (i + 1) % sides
            c = (j + 1) * sides + (i + 1) % sides
            d = (j + 1) * sides + i
            faces.append((a, b, c, d))
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(material)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location.x = x
    bevel = obj.modifiers.new("Soft forged edges", "BEVEL")
    bevel.width, bevel.segments = .035, 3
    obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    bpy.ops.mesh.primitive_torus_add(major_radius=.32, minor_radius=.025, major_segments=48, minor_segments=12, location=(x, 0, .12))
    trim = bpy.context.object
    trim.name = name + "_GoldTrim"
    trim.data.materials.append(gold)
    return obj

for faction, material, offset in [("Ivory", ivory, 0), ("Obsidian", obsidian, 8)]:
    for index, (kind, profile) in enumerate(profiles.items()):
        lathe(f"{faction}_{kind}", profile, material, offset + index * 1.1)

bpy.ops.object.light_add(type="AREA", location=(7, -7, 9))
bpy.context.object.data.energy = 1600
bpy.context.object.data.shape = "DISK"
bpy.context.object.data.size = 7
bpy.ops.object.camera_add(location=(7, -12, 7))
camera = bpy.context.object
camera.rotation_euler = (Vector((7, 0, .5)) - camera.location).to_track_quat("-Z", "Y").to_euler()
camera.data.lens = 55
scene = bpy.context.scene
scene.camera = camera
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.render.resolution_x, scene.render.resolution_y = 1400, 900
scene.render.resolution_percentage = 100
