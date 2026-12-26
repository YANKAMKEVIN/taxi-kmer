"""Minibus (type Toyota HiAce, « clando » de Yaoundé) et mototaxi (125 cm³ chinoise), modélisés pour le jeu.
Œuvre du projet, aucun droit tiers. Blender 5 :  blender -b -P minibus_moto.py -- minibus.fbx moto.fbx [dossier_aperçus]
Avant = -Y (Blender) -> +z dans Unity (export axis_forward=-Z, axis_up=Y). Matériaux repérés par leur nom (Paint, Glass,
Trim, Headlight, Taillight, Interior, Rim, Rubber, Stripe) ; le jeu les remplace (peinture, bandeau de couleur)."""
import bpy, bmesh, math, sys, os
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT_BUS = argv[0] if argv else "/tmp/minibus.fbx"
OUT_MOTO = argv[1] if len(argv) > 1 else "/tmp/moto.fbx"
PREVIEW = argv[2] if len(argv) > 2 else None

def mat(name, color, rough=0.5, metal=0.0, emit=None):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    b.inputs["Metallic"].default_value = metal
    if emit:
        b.inputs["Emission Color"].default_value = (*emit, 1)
        b.inputs["Emission Strength"].default_value = 1.0
    m.diffuse_color = (*color, 1)
    return m

def fresh():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    global MATS, MI
    MATS = [mat("Paint", (0.9, 0.9, 0.88), 0.35, 0.1), mat("Glass", (0.05, 0.08, 0.1), 0.05),
            mat("Trim", (0.06, 0.06, 0.065), 0.7), mat("Headlight", (0.95, 0.93, 0.85), 0.1, 0, emit=(0.5, 0.48, 0.4)),
            mat("Taillight", (0.7, 0.05, 0.04), 0.2, 0, emit=(0.35, 0.02, 0.01)), mat("Interior", (0.22, 0.2, 0.18), 0.9),
            mat("Rubber", (0.03, 0.03, 0.03), 0.95), mat("Rim", (0.62, 0.63, 0.65), 0.3, 0.8), mat("Stripe", (0.1, 0.45, 0.2), 0.4)]
    MI = {m.name: i for i, m in enumerate(MATS)}

def finish(o, mat_name):
    o.data.materials.append(MATS[MI[mat_name]])
    return o

def box(size, loc, mat_name, bevel=0.0, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.active_object
    o.scale = size; o.location = loc; o.rotation_euler = rot
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        md = o.modifiers.new("b", "BEVEL"); md.width = bevel; md.segments = 2; md.limit_method = "ANGLE"
    return finish(o, mat_name)

def cyl(r, depth, loc, rot, mat_name, verts=20):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, vertices=verts, location=loc, rotation=rot)
    return finish(bpy.context.active_object, mat_name)

def prism(profile, width, mat_name, bevel=0.05):
    """Silhouette latérale (y, z) extrudée sur la largeur (x)."""
    bm = bmesh.new()
    pts = [bm.verts.new((-width / 2, y, z)) for y, z in profile]
    f = bm.faces.new(pts)
    r = bmesh.ops.extrude_face_region(bm, geom=[f])
    bmesh.ops.translate(bm, vec=(width, 0, 0), verts=[v for v in r["geom"] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    me = bpy.data.meshes.new("p"); bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new("p", me); bpy.context.scene.collection.objects.link(o)
    bpy.context.view_layer.objects.active = o
    if bevel:
        md = o.modifiers.new("b", "BEVEL"); md.width = bevel; md.segments = 2; md.limit_method = "ANGLE"
    return finish(o, mat_name)

def join(objs, name):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        for md in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=md.name)
        olds = [(p.material_index, o.material_slots[p.material_index].material.name) for p in o.data.polygons]
        o.data.materials.clear()
        for m in MATS: o.data.materials.append(m)
        for p, (_, n) in zip(o.data.polygons, olds): p.material_index = MI[n]
        for p in o.data.polygons: p.use_smooth = True
    bpy.context.view_layer.objects.active = objs[0]
    for o in objs: o.select_set(True)
    bpy.ops.object.join()
    b = bpy.context.active_object
    b.name = name
    bpy.ops.object.transform_apply(location=True, rotation=False, scale=False)  # origine au monde : le maillage garde ses coordonnées
    b.select_set(False)
    return b

def make_wheel(name, r, w, x, y, z=None):
    parts = []
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=w, vertices=36, rotation=(0, math.pi / 2, 0))
    tyre = bpy.context.active_object
    md = tyre.modifiers.new("bev", "BEVEL"); md.width = r * 0.14; md.segments = 3
    finish(tyre, "Rubber"); parts.append(tyre)
    sgn = 1 if x > 0 else -1
    parts.append(cyl(r * 0.66, w * 0.9, (sgn * 0.02, 0, 0), (0, math.pi / 2, 0), "Rim", 28))
    parts.append(cyl(r * 0.2, w * 1.05, (sgn * 0.02, 0, 0), (0, math.pi / 2, 0), "Trim", 12))
    wheel = join(parts, name)
    wheel.location = (x, y, r if z is None else z)
    return wheel

def dirt_uv(o):
    """UV planaires par face (u le long du flanc, v = hauteur/2,2 m) : la texture de saleté monte du bas de caisse."""
    me = o.data
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    uv = me.uv_layers.new(name="UVMap")
    for poly in me.polygons:
        n = poly.normal
        for li in poly.loop_indices:
            c = me.vertices[me.loops[li].vertex_index].co
            if abs(n.z) > 0.75:
                u, v = c.x * 0.35, 0.96
            elif abs(n.x) > abs(n.y):
                u, v = c.y * 0.35 + 0.5, c.z / 2.2
            else:
                u, v = c.x * 0.35 + 0.25, c.z / 2.2
            uv.data[li].uv = (u, max(0.0, min(1.0, v)))

def export(objs, path):
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True, object_types={"MESH"}, mesh_smooth_type="FACE", add_leaf_bones=False,
                             path_mode="COPY", embed_textures=False, axis_forward="-Z", axis_up="Y")
    print("FBX :", path)

def preview(tag, shots):
    if not PREVIEW: return
    os.makedirs(PREVIEW, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = 1200, 700
    world = bpy.data.worlds.new("w"); world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.65, 0.8, 1)
    sc.world = world
    bpy.ops.mesh.primitive_plane_add(size=30)
    bpy.context.active_object.data.materials.append(mat("Sol", (0.22, 0.22, 0.23), 0.9))
    bpy.ops.object.light_add(type="SUN", rotation=(math.radians(50), 0, math.radians(35)))
    bpy.context.active_object.data.energy = 4.0
    cd = bpy.data.cameras.new("c"); cam = bpy.data.objects.new("c", cd)
    sc.collection.objects.link(cam); sc.camera = cam; cd.lens = 45
    for name, loc, target in shots:
        cam.location = loc
        cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(PREVIEW, f"{tag}_{name}.png")
        bpy.ops.render.render(write_still=True)

# =========================================================== minibus
fresh()
WRb, WWb = 0.34, 0.22
side = [(-2.65, 0.30), (-2.65, 1.00), (-2.50, 1.18), (-1.98, 1.32), (-1.52, 2.08), (2.55, 2.14), (2.66, 1.95), (2.66, 0.45), (2.52, 0.30)]
parts = [prism(side, 1.88, "Paint", 0.07)]
for y0 in (-1.25, -0.2, 0.85, 1.9):                      # vitres latérales (pavé qui traverse : les deux flancs)
    parts.append(box((1.9, 0.9, 0.5), (0, y0 + 0.2, 1.72), "Glass", 0.03))
parts.append(box((1.64, 0.04, 0.72), (0, -1.745, 1.70), "Glass", 0.02, rot=(math.radians(-33), 0, 0)))   # pare-brise
parts.append(box((1.5, 0.04, 0.45), (0, 2.66, 1.7), "Glass", 0.02))                                   # lunette
parts.append(box((1.9, 5.2, 0.13), (0, 0, 1.0), "Stripe", 0.02))                                      # bandeau de couleur
parts.append(box((1.96, 0.22, 0.26), (0, -2.66, 0.44), "Trim", 0.05))                                  # pare-chocs
parts.append(box((1.96, 0.22, 0.26), (0, 2.66, 0.44), "Trim", 0.05))
parts.append(box((0.95, 0.05, 0.22), (0, -2.66, 0.78), "Trim", 0.02))                                  # calandre
for sx in (-0.72, 0.72):
    parts.append(box((0.34, 0.06, 0.2), (sx, -2.66, 0.86), "Headlight", 0.03))
    parts.append(box((0.12, 0.06, 0.5), (sx * 1.14, 2.66, 1.0), "Taillight", 0.02))
for yy in (-1.55, 1.7):                                                                                  # passages de roue
    parts.append(cyl(0.42, 1.95, (0, yy, WRb), (0, math.pi / 2, 0), "Trim", 24))
for yy in (-1.0, 0.1, 1.2):                                                                              # joints de portes
    parts.append(box((1.9, 0.02, 0.8), (0, yy, 0.76), "Trim"))
for sx in (-0.62, 0.62):                                                                                 # barres de toit
    parts.append(box((0.04, 3.4, 0.05), (sx, 0.5, 2.2), "Trim"))
for yy in (-0.9, 0.4, 1.7):
    parts.append(box((1.5, 0.04, 0.05), (0, yy, 2.2), "Trim"))
body = join(parts, "Body")
dirt_uv(body)
wheels = [make_wheel("Wheel_FL", WRb, WWb, -0.81, 1.55 * -1), make_wheel("Wheel_FR", WRb, WWb, 0.81, -1.55),
          make_wheel("Wheel_RL", WRb, WWb, -0.81, 1.7), make_wheel("Wheel_RR", WRb, WWb, 0.81, 1.7)]
export([body] + wheels, OUT_BUS)
print("minibus : sommets", len(body.data.vertices))
preview("minibus", [("avant", (-6.5, -6.5, 2.4), (0, 0, 1.0)), ("arriere", (6.5, 6.8, 2.6), (0, 0, 1.0)), ("profil", (9, 0, 1.4), (0, 0, 1.0))])

# =========================================================== mototaxi
fresh()
WRm, WWm = 0.30, 0.1
YF, YR = -0.64, 0.64                       # axes avant et arrière
parts = []
parts.append(box((0.2, 1.0, 0.1), (0, 0.0, 0.58), "Trim", 0.03))                      # cadre bas
parts.append(cyl(0.03, 0.62, (0, -0.42, 0.82), (math.radians(35), 0, 0), "Trim", 10))   # tube de direction -> réservoir
parts.append(box((0.34, 0.46, 0.34), (0, 0.02, 0.4), "Rim", 0.06))                    # bloc moteur
parts.append(box((0.3, 0.2, 0.2), (0, 0.3, 0.34), "Trim", 0.04))                      # carter
parts.append(box((0.36, 0.55, 0.26), (0, -0.22, 0.93), "Paint", 0.09))                # réservoir
parts.append(box((0.32, 0.9, 0.12), (0, 0.38, 0.86), "Trim", 0.05))                   # selle
parts.append(box((0.28, 0.5, 0.05), (0, 0.78, 0.74), "Paint", 0.02, rot=(math.radians(10), 0, 0)))  # garde-boue arrière
parts.append(cyl(0.022, 0.86, (0, -0.46, 1.17), (0, math.pi / 2, 0), "Trim", 10))     # guidon
for sx in (-0.4, 0.4):
    parts.append(cyl(0.03, 0.12, (sx, -0.46, 1.17), (0, math.pi / 2, 0), "Trim", 8))  # poignées
for sx in (-0.07, 0.07):                                                              # fourche télescopique (2 bras)
    parts.append(cyl(0.025, 0.95, (sx, (-0.46 + YF) / 2, 0.72), (math.radians(-17), 0, 0), "Rim", 10))
parts.append(box((0.2, 0.7, 0.04), (0, YF - 0.02, 0.66), "Paint", 0.02))              # garde-boue avant
for sx in (-0.1, 0.1):                                                                # bras oscillant arrière
    parts.append(cyl(0.025, 0.85, (sx, 0.32, 0.36), (math.radians(90), 0, 0), "Trim", 8))
for sx in (-0.1, 0.1):                                                                # amortisseurs arrière
    parts.append(cyl(0.022, 0.46, (sx, 0.55, 0.58), (math.radians(-20), 0, 0), "Rim", 8))
parts.append(box((0.24, 0.1, 0.2), (0, -0.56, 1.02), "Headlight", 0.04))              # phare
parts.append(box((0.16, 0.06, 0.08), (0, 1.1, 0.8), "Taillight", 0.02))               # feu arrière
parts.append(cyl(0.05, 0.95, (0.21, 0.52, 0.36), (math.radians(90), 0, 0), "Rim", 10))  # pot
parts.append(box((0.22, 0.04, 0.14), (0, 1.08, 0.7), "Trim", 0.01))                   # plaque
body = join(parts, "Body")
dirt_uv(body)
wheelF = make_wheel("Wheel_F", WRm, WWm, 0, YF)
wheelR = make_wheel("Wheel_R", WRm, WWm, 0, YR)
export([body, wheelF, wheelR], OUT_MOTO)
print("moto : sommets", len(body.data.vertices))
preview("moto", [("avant", (-2.6, -3.0, 1.4), (0, 0, 0.6)), ("profil", (4.2, 0, 1.0), (0, 0, 0.6))])
