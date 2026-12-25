"""Silhouettes humaines de Taxi Kmer (piétons, clients, mototaxis), modélisées par script Blender : œuvre du projet, aucun
modèle ni texture tiers. 3 corpulences x 2 tenues (pantalon / robe-pagne) ; corps entier (buste, bras, cou, tête avec nez,
oreilles, yeux, cheveux) et jambes à part (pivot à la hanche, elles se balancent dans le jeu).

Usage : blender -b -P tools/art/blender/people.py -- <fbx de sortie> [dossier d'aperçus]
Objets : Body_<c>_<d>, Leg_<c>_<d> (c = 0 mince, 1 normale, 2 costaud ; d = 0 pantalon, 1 robe). Matériaux : Skin, Top, Bottom, Dark.
Repère Blender : Y = avant vers -Y comme pour le taxi ; origine aux pieds (corps) ou à la hanche (jambes) ; hauteur 1,76 m.
"""
import bpy, bmesh, math, sys, os
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "/tmp/people.fbx"
PREVIEW = argv[1] if len(argv) > 1 else None
HIP = 0.9
bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name, color, rough=0.8):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    b = m.node_tree.nodes["Principled BSDF"]
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Roughness"].default_value = rough
    m.diffuse_color = (*color, 1)
    return m
MATS = [mat("Skin", (0.35, 0.22, 0.14), 0.6), mat("Top", (0.2, 0.4, 0.8)), mat("Bottom", (0.15, 0.15, 0.2)), mat("Dark", (0.05, 0.04, 0.04), 0.5)]
MI = {m.name: i for i, m in enumerate(MATS)}

def new_obj(name, bm, mat_name=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    for m in MATS: o.data.materials.append(m)
    if mat_name:
        for p in me.polygons: p.material_index = MI[mat_name]
    return o

def smooth(o, levels=1):
    if levels:
        md = o.modifiers.new("s", "SUBSURF"); md.levels = levels; md.render_levels = levels
        bpy.context.view_layer.objects.active = o; o.select_set(True)
        bpy.ops.object.modifier_apply(modifier="s"); o.select_set(False)
    for p in o.data.polygons: p.use_smooth = True
    return o

def ring_pts(cx, cy, z, rx, ry, n=12):
    return [(cx + math.cos(2 * math.pi * i / n) * rx, cy + math.sin(2 * math.pi * i / n) * ry, z) for i in range(n)]

def loft_rings(rings, cap=True):
    bm = bmesh.new()
    vr = [[bm.verts.new(p) for p in r] for r in rings]
    n = len(vr[0])
    for a, b in zip(vr, vr[1:]):
        for i in range(n):
            bm.faces.new((a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]))
    if cap:
        bm.faces.new(vr[0][::-1]); bm.faces.new(vr[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm

def tube(name, pts, radii, mat_name, n=10, squash=1.0, levels=1):
    """Tube le long d'une ligne brisée (x, y, z), rayon variable ; sections horizontales (limbes presque verticaux)."""
    pts = list(pts); radii = list(radii)
    # bouts arrondis : une section plus petite au-delà de chaque extrémité (la subdivision fait une calotte)
    d0 = Vector(pts[0]) - Vector(pts[1]); d0.normalize()
    d1 = Vector(pts[-1]) - Vector(pts[-2]); d1.normalize()
    pts = [tuple(Vector(pts[0]) + d0 * radii[0] * 0.55)] + pts + [tuple(Vector(pts[-1]) + d1 * radii[-1] * 0.55)]
    radii = [radii[0] * 0.55] + radii + [radii[-1] * 0.55]
    rings = [ring_pts(x, y, z, r, r * squash, n) for (x, y, z), r in zip(pts, radii)]
    o = new_obj(name, loft_rings(rings), mat_name)
    return smooth(o, levels)

def sphere(name, loc, scale, mat_name, seg=14):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=max(8, seg // 2), location=loc)
    o = bpy.context.active_object; o.name = name; o.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    o.data.materials.clear()
    for m in MATS: o.data.materials.append(m)
    for p in o.data.polygons: p.material_index = MI[mat_name]; p.use_smooth = True
    return o

def build_body(c, dress):
    wk = (0.82, 1.0, 1.32)[c]      # largeur
    dk = (0.85, 1.0, 1.4)[c]       # profondeur (ventre)
    parts = []
    # Buste : sections de la hanche aux épaules (X = largeur, Y = profondeur).
    sections = [  # z, rx, ry, décalage y
        (HIP - 0.05, 0.165, 0.10, 0), (HIP + 0.1, 0.16, 0.10, 0), (HIP + 0.25, 0.145, 0.095, -0.005), (HIP + 0.38, 0.165, 0.105, 0.0),
        (HIP + 0.5, 0.19, 0.105, 0.0), (HIP + 0.6, 0.2, 0.095, 0.0), (HIP + 0.65, 0.12, 0.075, 0.0)]
    # (le buste s'arrête sous la ligne des épaules ; le cou prend le relais)
    rings = [ring_pts(0, off, z, rx * wk, ry * dk, 14) for z, rx, ry, off in sections]
    torso = new_obj("torso", loft_rings(rings), "Top")
    # bassin (pantalon / pagne) : partie basse du buste
    for p in torso.data.polygons:
        if p.center.z < HIP + 0.12: p.material_index = MI["Bottom"]
    parts.append(smooth(torso, 1))
    parts.append(tube("cou", [(0, 0, HIP + 0.63), (0, -0.01, HIP + 0.76)], [0.052, 0.045], "Skin", 10))
    # Tête
    hz = HIP + 0.9
    parts.append(sphere("tête", (0, -0.005, hz), (0.092, 0.105, 0.115), "Skin", 20))
    parts.append(sphere("menton", (0, -0.035, hz - 0.075), (0.06, 0.06, 0.05), "Skin", 12))
    parts.append(sphere("nez", (0, -0.1, hz - 0.015), (0.018, 0.026, 0.032), "Skin", 8))
    for s in (-1, 1):
        parts.append(sphere("oreille", (s * 0.092, 0.0, hz - 0.01), (0.014, 0.028, 0.04), "Skin", 8))
        parts.append(sphere("œil", (s * 0.036, -0.088, hz + 0.02), (0.014, 0.01, 0.01), "Dark", 6))
        parts.append(sphere("sourcil", (s * 0.038, -0.092, hz + 0.045), (0.024, 0.008, 0.006), "Dark", 6))
    # Cheveux : calotte sur le dessus et l'arrière du crâne
    hair = sphere("cheveux", (0, 0.012, hz + 0.018), (0.099, 0.106, 0.11), "Dark", 20)
    bm = bmesh.new(); bm.from_mesh(hair.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.calc_center_median().z < hz + 0.012 or f.calc_center_median().y < -0.02 and f.calc_center_median().z < hz + 0.09], context="FACES")
    bm.to_mesh(hair.data); bm.free()
    parts.append(hair)
    # Bras : manche (Top) puis avant-bras (Skin) et main
    for s in (-1, 1):
        sh = (s * 0.205 * wk, 0.0, HIP + 0.58)
        el = (s * 0.235 * wk, -0.02, HIP + 0.3)
        wr = (s * 0.225 * wk, -0.06, HIP + 0.05)
        arm = tube("bras", [sh, (sh[0] * 0.5 + el[0] * 0.5, -0.008, sh[2] * 0.5 + el[2] * 0.5 + 0.02), el,
                            ((el[0] + wr[0]) / 2, -0.04, (el[2] + wr[2]) / 2), wr],
                   [0.052 * wk, 0.047 * wk, 0.040 * wk, 0.034 * wk, 0.027], "Skin", 10)
        for p_ in arm.data.polygons:
            if p_.center.z > HIP + 0.36: p_.material_index = MI["Top"]  # manche courte
        parts.append(arm)
        parts.append(sphere("main", (wr[0], wr[1] - 0.005, wr[2] - 0.05), (0.034, 0.024, 0.06), "Skin", 10))
    if dress:
        # Pagne / robe : de la taille (HIP+0.1) jusqu'aux mollets (0.35), qui s'évase
        rings = [ring_pts(0, 0, HIP + 0.12, 0.17 * wk, 0.105 * dk, 16), ring_pts(0, 0, HIP - 0.2, 0.2 * wk, 0.13 * dk, 16),
                 ring_pts(0, 0, 0.62, 0.225 * wk, 0.16 * dk, 16), ring_pts(0, 0, 0.36, 0.235 * wk, 0.17 * dk, 16)]
        skirt = new_obj("jupe", loft_rings(rings, cap=False), "Bottom")
        parts.append(smooth(skirt, 1))
    return parts

def build_leg(c, dress):
    t = (0.82, 1.0, 1.25)[c]
    m = "Skin" if dress else "Bottom"
    parts = [tube("jambe", [(0, 0, 0.0), (0, -0.012, -0.22), (0, 0.0, -0.45), (0, 0.012, -0.64), (0, 0.0, -0.82)],
                  [0.095 * t, 0.086 * t, 0.064 * t, 0.053 * t, 0.038 * t], "Skin" if dress else "Bottom", 10)]
    shoe = sphere("chaussure", (0, -0.045, -0.855), (0.05 * t, 0.12, 0.05), "Dark", 12)
    parts.append(shoe)
    return parts

def join_to(name, parts, origin=(0, 0, 0)):
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts:
        for md in list(o.modifiers):
            bpy.context.view_layer.objects.active = o; o.select_set(True)
            bpy.ops.object.modifier_apply(modifier=md.name); o.select_set(False)
        cur = [s.material.name if s.material else None for s in o.material_slots]
        olds = [p.material_index for p in o.data.polygons]
        o.data.materials.clear()
        for m in MATS: o.data.materials.append(m)
        for p, old in zip(o.data.polygons, olds): p.material_index = MI.get(cur[old] if old < len(cur) else None, 0); p.use_smooth = True
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    obj = bpy.context.active_object
    obj.name = name
    obj.select_set(False)
    return obj

objs = []
for c in range(3):
    for d in range(2):
        b = join_to(f"Body_{c}_{d}", build_body(c, bool(d)))
        l = join_to(f"Leg_{c}_{d}", build_leg(c, bool(d)))
        # corps et jambes d'un même jeu : jambes posées à la hanche pour l'aperçu, mais origine à la hanche pour l'export
        objs += [b, l]
# Disposition de l'aperçu : on décale chaque personne en x ; les jambes sont à l'origine (hanche).
for i, o in enumerate(objs):
    idx = i // 2
    o.location.x = idx * 0.9
    if o.name.startswith("Leg"):
        o.location.z = HIP
        o.location.y += 0
os.makedirs(os.path.dirname(os.path.abspath(OUT)), exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
for o in objs: o.select_set(True)
# Export : tout remis à l'origine du monde (les décalages d'aperçu ne partent pas dans le fichier).
saved = {o.name: o.location.copy() for o in objs}
for o in objs:
    o.location = (0, 0, HIP if o.name.startswith("Leg") else 0)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         bake_space_transform=True, object_types={"MESH"}, mesh_smooth_type="FACE", add_leaf_bones=False,
                         axis_forward="-Z", axis_up="Y")
for o in objs: o.location = saved[o.name]
print("FBX :", OUT)

if PREVIEW:
    os.makedirs(PREVIEW, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = 1500, 700
    world = bpy.data.worlds.new("w"); world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.6, 0.7, 0.85, 1)
    sc.world = world
    bpy.ops.mesh.primitive_plane_add(size=30); g = bpy.context.active_object
    g.data.materials.append(mat("Sol", (0.3, 0.25, 0.2)))
    bpy.ops.object.light_add(type="SUN", rotation=(math.radians(50), 0, math.radians(30))); bpy.context.active_object.data.energy = 4
    # couleurs de test : haut orange, bas bleu
    MATS[1].node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.9, 0.45, 0.1, 1)
    MATS[2].node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.1, 0.15, 0.4, 1)
    # remet les jambes sous les corps : place « Leg_i » à la hanche de leur corps
    cam_d = bpy.data.cameras.new("c"); cam = bpy.data.objects.new("c", cam_d); sc.collection.objects.link(cam); sc.camera = cam
    cam_d.lens = 50
    def shot(name, loc, target):
        cam.location = loc
        cam.rotation_euler = (Vector(target) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(PREVIEW, name + ".png"); bpy.ops.render.render(write_still=True)
    shot("face", (2.25, -10.5, 1.0), (2.25, 0, 0.88))
    shot("trois_quarts", (7.5, -7.5, 2.0), (2.25, 0, 0.88))
