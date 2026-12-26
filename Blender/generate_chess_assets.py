# Blender 3.6+ / 4.x — generate and export stylized CHESS: BATTLEFIELD faction pieces.
import bpy, math, os
from mathutils import Vector

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)

try:
    SCRIPT_PATH = __file__
except NameError:
    SCRIPT_PATH = next((item.filepath for item in bpy.data.texts if item.name == "generate_chess_assets.py" and item.filepath), "")
if not SCRIPT_PATH:
    raise RuntimeError("Open and run this script from its saved repository file so the asset output path can be located.")
ROOT = os.path.abspath(os.path.join(os.path.dirname(SCRIPT_PATH), ".."))
OUT = os.path.join(ROOT, "Assets", "Art", "Generated")
os.makedirs(OUT, exist_ok=True)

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

def assign(obj, material):
    if obj.type == "MESH":
        obj.data.materials.append(material)
        for poly in obj.data.polygons:
            poly.use_smooth = True
    return obj

def add_primitive(kind, name, location, scale, material, rotation=None):
    if kind == "SPHERE":
        bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=16, location=location)
    elif kind == "CUBE":
        bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    elif kind == "CONE":
        bpy.ops.mesh.primitive_cone_add(vertices=32, radius1=scale[0], radius2=0, depth=scale[2], location=location)
        obj = bpy.context.object
        obj.name = name
        assign(obj, material)
        return obj
    else:
        bpy.ops.mesh.primitive_cylinder_add(vertices=32, radius=scale[0], depth=scale[2], location=location)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = scale
    if rotation:
        obj.rotation_euler = rotation
    assign(obj, material)
    return obj

def lathe(name, profile, material, x):
    verts, faces = [], []
    sides = 64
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
    bottom_center = len(verts)
    verts.append((0, 0, profile[0][0]))
    top_center = len(verts)
    verts.append((0, 0, profile[-1][0]))
    for i in range(sides):
        faces.append((bottom_center, (i + 1) % sides, i))
        top = (len(profile) - 1) * sides
        faces.append((top_center, top + i, top + (i + 1) % sides))
    mesh = bpy.data.meshes.new(name + "Mesh")
    mesh.from_pydata(verts, [], faces)
    mesh.materials.append(material)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    obj.location.x = x
    for poly in mesh.polygons:
        poly.use_smooth = len(poly.vertices) == 4
    bevel = obj.modifiers.new("Soft forged edges", "BEVEL")
    bevel.width, bevel.segments = .018, 3
    obj.modifiers.new("Weighted normals", "WEIGHTED_NORMAL")
    bpy.ops.mesh.primitive_torus_add(major_radius=.32, minor_radius=.025, major_segments=64, minor_segments=12, location=(x, 0, .12))
    trim = bpy.context.object
    trim.name = name + "_GoldTrim"
    assign(trim, gold)
    bpy.ops.mesh.primitive_torus_add(major_radius=.265, minor_radius=.012, major_segments=64, minor_segments=8, location=(x, 0, .22))
    assign(bpy.context.object, gold)
    bpy.context.object.name = name + "_UpperBaseFillet"
    return obj

def decorate(kind, faction, x, material):
    prefix = faction + "_" + kind + "_"
    if kind == "Pawn":
        add_primitive("SPHERE", prefix+"Head", (x,0,.91), (.22,.22,.22), material)
        add_primitive("CONE", prefix+"Crown", (x,0,1.04), (.12,.12,.16), gold)
    elif kind == "Rook":
        for sx in (-1,1):
            for sy in (-1,1):
                add_primitive("CUBE", prefix+"Battlement", (x+sx*.17,sy*.17,1.22), (.13,.13,.22), gold)
    elif kind == "Knight":
        # A readable horse-head silhouette with muzzle, ears and mane.
        add_primitive("SPHERE", prefix+"HorseHead", (x,0,1.02), (.25,.19,.34), material, (0, math.radians(-18), 0))
        add_primitive("SPHERE", prefix+"Muzzle", (x,.13,.92), (.17,.14,.15), gold)
        add_primitive("CONE", prefix+"EarA", (x-.12,-.01,1.31), (.09,.09,.22), material, (0, math.radians(-12), 0))
        add_primitive("CONE", prefix+"EarB", (x+.12,-.01,1.31), (.09,.09,.22), material, (0, math.radians(12), 0))
        add_primitive("CUBE", prefix+"Mane", (x,-.15,.94), (.16,.13,.39), gold, (math.radians(-18),0,0))
    elif kind == "Bishop":
        # Sniper bishop: a long precision rifle with a telescopic sight, stock and bipod.
        # The mitre silhouette remains visible above the weapon.
        add_primitive("SPHERE", prefix+"Orb", (x,0,1.26), (.14,.14,.18), gold)
        add_primitive("CUBE", prefix+"MitreCut", (x,0,1.26), (.045,.31,.045), material, (0,0,math.radians(35)))
        add_primitive("CUBE", prefix+"RifleStock", (x,-.245,.78), (.15,.30,.13), material, (math.radians(-8),0,0))
        add_primitive("CUBE", prefix+"RifleReceiver", (x,-.43,.83), (.18,.24,.14), gold)
        add_primitive("CYLINDER", prefix+"RifleBarrel", (x,-.70,.85), (.065,.065,.58), material, (math.radians(90),0,0))
        add_primitive("CYLINDER", prefix+"MuzzleBrake", (x,-1.00,.85), (.09,.09,.09), gold, (math.radians(90),0,0))
        add_primitive("CUBE", prefix+"ScopeMount", (x,-.48,.96), (.055,.08,.12), gold)
        add_primitive("CYLINDER", prefix+"ScopeTube", (x,-.52,1.035), (.055,.055,.27), material, (math.radians(90),0,0))
        add_primitive("CYLINDER", prefix+"ScopeLensFront", (x,-.66,1.035), (.075,.075,.025), gold, (math.radians(90),0,0))
        add_primitive("CYLINDER", prefix+"ScopeLensRear", (x,-.38,1.035), (.065,.065,.025), gold, (math.radians(90),0,0))
        add_primitive("CUBE", prefix+"BipodLeft", (x-.10,-.62,.65), (.035,.035,.28), gold, (math.radians(-18),0,0))
        add_primitive("CUBE", prefix+"BipodRight", (x+.10,-.62,.65), (.035,.035,.28), gold, (math.radians(-18),0,0))
    elif kind == "Queen":
        for i in range(8):
            a = i * math.tau / 8
            add_primitive("CONE", prefix+"CrownPoint", (x+math.cos(a)*.23, math.sin(a)*.23, 1.27), (.065,.065,.22), gold)
        add_primitive("SPHERE", prefix+"CrownOrb", (x,0,1.36), (.12,.12,.12), gold)
    elif kind == "King":
        add_primitive("CUBE", prefix+"CrossStem", (x,0,1.39), (.10,.10,.34), gold)
        add_primitive("CUBE", prefix+"CrossArm", (x,0,1.43), (.29,.10,.10), gold)
    bpy.ops.mesh.primitive_torus_add(major_radius=.23, minor_radius=.018, major_segments=48, minor_segments=10, location=(x,0,.48))
    assign(bpy.context.object, gold)
    bpy.context.object.name = prefix + "NeckRing"
    # Fine metallic trim, faction heraldry and rivets make the silhouette readable at board scale.
    add_primitive("CUBE", prefix+"HeraldicPlate", (x, -.235, .62), (.19, .035, .23), gold)
    add_primitive("CUBE", prefix+"PlateInset", (x, -.258, .62), (.115, .018, .15), material)
    for side in (-1, 1):
        add_primitive("SPHERE", prefix+"Stud", (x + side*.27, 0, .31), (.035, .035, .035), gold)

for faction, material, offset in [("Ivory", ivory, 0), ("Obsidian", obsidian, 8)]:
    for index, (kind, profile) in enumerate(profiles.items()):
        x = offset + index * 1.45
        before = set(bpy.data.objects)
        lathe(f"{faction}_{kind}", profile, material, x)
        decorate(kind, faction, x, material)
        created = [obj for obj in bpy.data.objects if obj not in before]
        # Export each figure centered at its own origin; don't bake the lineup offset into FBX.
        for obj in created:
            obj.location.x -= x
        bpy.ops.object.select_all(action="DESELECT")
        for obj in created:
            obj.select_set(True)
        bpy.context.view_layer.objects.active = created[0]
        bpy.ops.export_scene.fbx(
            filepath=os.path.join(OUT, f"{faction}_{kind}.fbx"),
            use_selection=True, apply_scale_options="FBX_SCALE_ALL",
            axis_forward="-Z", axis_up="Y", object_types={"MESH"}
        )
        bpy.ops.object.select_all(action="DESELECT")

# Keep a complete editable source scene with studio lighting and a camera.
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
try:
    scene.render.engine = "BLENDER_EEVEE_NEXT"
except TypeError:
    scene.render.engine = "BLENDER_EEVEE"
scene.render.resolution_x, scene.render.resolution_y = 1400, 900
scene.render.resolution_percentage = 100
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "ChessBattlefield_Assets.blend"))
print("Exported 12 faction piece FBX files and editable Blender source to", OUT)
