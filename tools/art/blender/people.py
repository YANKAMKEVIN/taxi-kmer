"""Silhouettes humaines de Taxi Kmer (piétons, clients, mototaxis), modélisées par script Blender : œuvre du projet, aucun
modèle ni texture tiers. 3 corpulences x 2 tenues (pantalon / robe-pagne) ; corps entier (buste, bras, cou, tête avec nez,
oreilles, yeux, cheveux) et jambes à part (pivot à la hanche, elles se balancent dans le jeu).

Usage : blender -b -P tools/art/blender/people.py -- <fbx de sortie> [dossier d'aperçus]
Objets : Body_<c>_<d>, Leg_<c>_<d> (c = 0 mince, 1 normale, 2 costaud ; d = 0 pantalon, 1 robe). Matériaux : Skin, Top, Bottom, Dark, Accent (casquette, foulard).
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
MATS = [mat("Skin", (0.35, 0.22, 0.14), 0.6), mat("Top", (0.2, 0.4, 0.8)), mat("Bottom", (0.15, 0.15, 0.2)), mat("Dark", (0.05, 0.04, 0.04), 0.5), mat("Accent", (0.8, 0.2, 0.3)), mat("Eye", (0.95, 0.95, 0.9), 0.4)]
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

def crop(o, drop):
    """Retire de l'objet les faces dont le centre (x, y, z) satisfait drop(x, y, z)."""
    bm = bmesh.new(); bm.from_mesh(o.data)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if drop(*f.calc_center_median())], context="FACES")
    bm.to_mesh(o.data); bm.free()
    return o

# Tenues : 0 = pantalon + chemise, 1 = pagne / robe, 2 = boubou (tunique longue sur pantalon).
# Coiffures : 0 cheveux courts, 1 afro, 2 casquette, 3 cheveux ras, 4 foulard noué.
OUTFITS, HAIRS = 3, 5

def build_hair(hz, hair):
    parts = []
    if hair in (0, 2):
        h = sphere("cheveux", (0, 0.012, hz + 0.018), (0.099, 0.106, 0.11), "Dark", 20)
        parts.append(crop(h, lambda x, y, z: z < hz + 0.012 or (y < -0.02 and z < hz + 0.09)))
    if hair == 1:   # afro : gros volume rond sur le dessus et l'arrière
        h = sphere("afro", (0, 0.018, hz + 0.04), (0.128, 0.132, 0.125), "Dark", 20)
        parts.append(crop(h, lambda x, y, z: z < hz - 0.02 or (y < -0.03 and z < hz + 0.11)))
    if hair == 3:   # ras : calotte fine, haut du crâne seulement
        h = sphere("ras", (0, 0.01, hz + 0.014), (0.096, 0.103, 0.108), "Dark", 20)
        parts.append(crop(h, lambda x, y, z: z < hz + 0.05 or (y < -0.03 and z < hz + 0.1)))
    if hair == 2:   # casquette : dôme + visière
        d = sphere("casquette", (0, 0.008, hz + 0.03), (0.112, 0.118, 0.1), "Accent", 20)
        parts.append(crop(d, lambda x, y, z: z < hz + 0.045))
        v = sphere("visière", (0, -0.125, hz + 0.052), (0.08, 0.066, 0.013), "Accent", 12)
        v.rotation_euler = (math.radians(-12), 0, 0)
        parts.append(v)
    if hair == 4:   # foulard : bandeau sur le crâne, nœud à l'arrière, deux pans
        f = sphere("foulard", (0, 0.01, hz + 0.02), (0.113, 0.12, 0.112), "Accent", 20)
        parts.append(crop(f, lambda x, y, z: z < hz + 0.0 or (y < -0.04 and z < hz + 0.075)))
        parts.append(sphere("nœud", (0, 0.125, hz + 0.05), (0.06, 0.05, 0.06), "Accent", 10))
        for sx in (-1, 1):
            parts.append(sphere("pan", (sx * 0.04, 0.145, hz + 0.01), (0.026, 0.018, 0.065), "Accent", 8))
    # La tête est plus grosse que celle pour laquelle les coiffures sont dessinées : on les agrandit autour du centre du crâne.
    k = Vector((1.17, 1.17, 1.12)); c0 = Vector((0, 0, hz))
    for o in parts:
        o.location = c0 + Vector(((o.location.x - c0.x) * k.x, (o.location.y - c0.y) * k.y, (o.location.z - c0.z) * k.z))
        for v in o.data.vertices: v.co = Vector((v.co.x * k.x, v.co.y * k.y, v.co.z * k.z))
    return parts

def build_body(c, outfit, hair):
    wk = (0.82, 1.0, 1.32)[c]      # largeur
    dk = (0.85, 1.0, 1.4)[c]       # profondeur (ventre)
    parts = []
    # Buste : sections de la hanche aux épaules (X = largeur, Y = profondeur), épaules plus carrées qu'avant.
    sections = [  # z, rx, ry, décalage y
        (HIP - 0.07, 0.19, 0.115, 0), (HIP + 0.08, 0.185, 0.115, 0), (HIP + 0.25, 0.165, 0.105, -0.005), (HIP + 0.4, 0.19, 0.118, 0.0),
        (HIP + 0.52, 0.215, 0.122, 0.0), (HIP + 0.6, 0.23, 0.105, 0.0), (HIP + 0.66, 0.15, 0.08, 0.0), (HIP + 0.69, 0.075, 0.055, 0.0)]
    rings = [ring_pts(0, off, z, rx * wk, ry * dk, 14) for z, rx, ry, off in sections]
    torso = new_obj("torso", loft_rings(rings), "Top")
    for p in torso.data.polygons:
        if p.center.z < HIP + 0.12: p.material_index = MI["Bottom"]
    parts.append(smooth(torso, 1))
    # Cou : plus large à la base (trapèzes), plus fin sous la mâchoire.
    # Cou court et épais ; tête ronde d'environ 1/7 de la hauteur ; visage simple (blanc des yeux, iris, sourcils, nez, bouche).
    parts.append(tube("cou", [(0, 0, HIP + 0.64), (0, -0.005, HIP + 0.7), (0, -0.012, HIP + 0.76)], [0.082, 0.074, 0.068], "Skin", 10))
    hz = HIP + 0.9
    HX, HY, HZ = 0.118, 0.122, 0.128
    parts.append(sphere("tête", (0, -0.005, hz), (HX, HY, HZ), "Skin", 24))
    parts.append(sphere("menton", (0, -0.045, hz - 0.085), (0.072, 0.065, 0.055), "Skin", 12))
    parts.append(sphere("nez", (0, -0.12, hz - 0.015), (0.026, 0.034, 0.04), "Skin", 8))
    parts.append(sphere("bouche", (0, -0.112, hz - 0.068), (0.042, 0.012, 0.011), "Dark", 8))
    for s_ in (-1, 1):
        parts.append(sphere("oreille", (s_ * 0.116, 0.0, hz - 0.01), (0.02, 0.034, 0.05), "Skin", 8))
        parts.append(sphere("blanc", (s_ * 0.05, -0.108, hz + 0.022), (0.028, 0.016, 0.02), "Eye", 10))
        parts.append(sphere("iris", (s_ * 0.05, -0.121, hz + 0.022), (0.014, 0.008, 0.014), "Dark", 8))
        parts.append(sphere("sourcil", (s_ * 0.052, -0.112, hz + 0.058), (0.034, 0.01, 0.008), "Dark", 6))
    # Fesses et hanches : deux volumes arrière, dans la matière du bas.
    if outfit == 0:   # sous pagne et boubou ils feraient une bosse : seulement avec le pantalon
        for s_ in (-1, 1):
            parts.append(sphere("fesse", (s_ * 0.085 * wk, 0.055 * dk, HIP - 0.07), (0.098 * wk, 0.088 * dk, 0.105), "Bottom", 12))
    parts += build_hair(hz, hair)
    if outfit == 1:
        # Pagne / robe : de la taille jusqu'aux mollets, qui s'évase.
        rings = [ring_pts(0, 0, HIP + 0.14, 0.185 * wk, 0.115 * dk, 16), ring_pts(0, 0, HIP - 0.12, 0.24 * wk, 0.15 * dk, 16),
                 ring_pts(0, 0, 0.6, 0.3 * wk, 0.2 * dk, 16), ring_pts(0, 0, 0.34, 0.34 * wk, 0.23 * dk, 16)]
        parts.append(smooth(new_obj("jupe", loft_rings(rings, cap=False), "Bottom"), 1))
    if outfit == 2:
        # Boubou : tunique ample des épaules aux genoux, couleur de la chemise (matériau Top), encolure ouverte.
        rings = [ring_pts(0, 0, HIP + 0.6, 0.235 * wk, 0.115 * dk, 16), ring_pts(0, 0, HIP + 0.38, 0.27 * wk, 0.15 * dk, 16),
                 ring_pts(0, 0, HIP + 0.05, 0.31 * wk, 0.19 * dk, 16), ring_pts(0, 0, 0.5, 0.35 * wk, 0.22 * dk, 16)]
        parts.append(smooth(new_obj("boubou", loft_rings(rings, cap=False), "Top"), 1))
    if outfit == 0:
        # Chemise : tombe sur la ceinture et déborde du pantalon.
        rings = [ring_pts(0, 0, HIP + 0.3, 0.19 * wk, 0.118 * dk, 16), ring_pts(0, 0, HIP + 0.08, 0.215 * wk, 0.14 * dk, 16),
                 ring_pts(0, 0, HIP - 0.1, 0.225 * wk, 0.15 * dk, 16)]
        parts.append(smooth(new_obj("chemise", loft_rings(rings, cap=False), "Top"), 1))
    if False:
        rings = []
        parts.append(smooth(new_obj("boubou", loft_rings(rings, cap=False), "Top"), 1))
    return parts

ELBOW = lambda s_, wk: (s_ * 0.03 * wk, -0.02, -0.28)

def build_arm(c, outfit, s):
    """Haut du bras (s = -1 gauche, +1 droit), pivot à l'épaule (origine) : deltoïde, manche, coude ; l'avant-bras est à part."""
    wk = (0.82, 1.0, 1.32)[c]
    el = ELBOW(s, wk)
    wide = 1.4 if outfit == 2 else 1.0
    arm = tube("bras", [(0, 0, 0), (el[0] * 0.5, -0.008, -0.12), el], [0.064 * wk * wide, 0.058 * wk * wide, 0.05 * wk * wide], "Skin", 10)
    sleeve_to = -0.3 if outfit == 2 else -0.2
    for p_ in arm.data.polygons:
        if p_.center.z > sleeve_to: p_.material_index = MI["Top"]
    parts = [arm]
    parts.append(sphere("épaule", (0.01 * s, 0, -0.02), (0.066 * wk, 0.07, 0.085), "Top", 12))
    parts.append(sphere("coude", el, (0.052 * wk, 0.052, 0.05), "Top" if outfit == 2 else "Skin", 8))
    return parts

def build_fore(c, outfit, s):
    """Avant-bras et main, pivot au coude (origine)."""
    wk = (0.82, 1.0, 1.32)[c]
    wr = (-s * 0.01 * wk, -0.045, -0.255)
    wide = 1.4 if outfit == 2 else 1.0
    fore = tube("avant-bras", [(0, 0, 0), (wr[0] * 0.5, -0.025, -0.13), wr], [0.047 * wk * wide, 0.041 * wk, 0.033], "Top" if outfit == 2 else "Skin", 10)
    if outfit == 2:
        for p_ in fore.data.polygons:
            if p_.center.z < -0.14: p_.material_index = MI["Skin"]
    parts = [fore]
    palm = (wr[0], wr[1] - 0.004, wr[2] - 0.055)
    parts.append(sphere("paume", palm, (0.046, 0.03, 0.07), "Skin", 10))
    parts.append(sphere("pouce", (wr[0] - s * 0.003, wr[1] - 0.04, wr[2] - 0.035), (0.016, 0.02, 0.036), "Skin", 6))
    parts.append(sphere("doigts", (palm[0], palm[1] - 0.004, palm[2] - 0.055), (0.04, 0.026, 0.05), "Skin", 8))
    return parts

def build_thigh(c, outfit):
    """Cuisse, pivot à la hanche (origine) ; le genou est à 0,45 m plus bas."""
    t = (0.82, 1.0, 1.25)[c]
    m = "Skin" if outfit == 1 else "Bottom"
    parts = [tube("cuisse", [(0, 0, 0.0), (0, -0.012, -0.22), (0, 0.0, -0.45)], [0.122 * t, 0.106 * t, 0.076 * t], m, 10)]
    parts.append(sphere("genou", (0, -0.005, -0.45), (0.08 * t, 0.08, 0.08), m, 10))
    return parts

def build_shin(c, outfit):
    """Mollet et pied, pivot au genou (origine) : mollet galbé, chaussure sombre à semelle claire."""
    t = (0.82, 1.0, 1.25)[c]
    m = "Skin" if outfit == 1 else "Bottom"
    parts = [tube("mollet", [(0, 0, 0.0), (0, 0.014, -0.17), (0, 0.005, -0.37)], [0.076 * t, 0.082 * t, 0.047 * t], m, 10)]
    parts.append(sphere("chaussure", (0, -0.06, -0.40), (0.07 * t, 0.155, 0.056), "Dark", 12))
    parts.append(sphere("semelle", (0, -0.06, -0.445), (0.074 * t, 0.162, 0.016), "Eye", 12))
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
only = os.environ.get("PEOPLE_ONLY")   # aperçu rapide : PEOPLE_ONLY=1 ne fabrique que la corpulence normale
for c in range(3):
    if only and c != 1: continue
    for o_ in range(OUTFITS):
        objs.append(join_to(f"Thigh_{c}_{o_}", build_thigh(c, o_)))
        objs.append(join_to(f"Shin_{c}_{o_}", build_shin(c, o_)))
        for side in (0, 1):
            objs.append(join_to(f"Arm_{c}_{o_}_{side}", build_arm(c, o_, -1 if side == 0 else 1)))
            objs.append(join_to(f"Fore_{c}_{o_}_{side}", build_fore(c, o_, -1 if side == 0 else 1)))
        for h_ in range(HAIRS):
            objs.append(join_to(f"Body_{c}_{o_}_{h_}", build_body(c, o_, h_)))
# Disposition de l'aperçu : décalage en x ; jambes à la hanche, bras à l'épaule.
def home(o):
    if o.name.startswith("Thigh"): return (0, 0, HIP)
    if o.name.startswith("Shin"): return (0, 0, HIP - 0.45)
    if o.name.startswith("Fore"):
        c_ = int(o.name.split("_")[1]); side_ = int(o.name.split("_")[3])
        wk_ = (0.82, 1.0, 1.32)[c_]; s_ = -1 if side_ == 0 else 1
        e = ELBOW(s_, wk_)
        return (s_ * 0.205 * wk_ + e[0], e[1], HIP + 0.58 + e[2])
    if o.name.startswith("Arm"):
        c_ = int(o.name.split("_")[1]); side_ = int(o.name.split("_")[2 + 1])
        return ((-1 if side_ == 0 else 1) * 0.205 * (0.82, 1.0, 1.32)[c_], 0, HIP + 0.58)
    return (0, 0, 0)
os.makedirs(os.path.dirname(os.path.abspath(OUT)), exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
for o in objs: o.select_set(True)
# Export : tout remis à l'origine du monde (les décalages d'aperçu ne partent pas dans le fichier).
saved = {o.name: o.location.copy() for o in objs}
for o in objs:
    o.location = home(o)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         bake_space_transform=True, object_types={"MESH"}, mesh_smooth_type="FACE", add_leaf_bones=False,
                         axis_forward="-Z", axis_up="Y")
print("FBX :", OUT)

# Aperçu : six personnages assemblés (corpulence normale), les pièces partagées sont copiées.
FIG = [(0, 0), (1, 1), (2, 2), (0, 3), (1, 4), (2, 0)]
byname = {o.name: o for o in objs}
shown = []
for k, (o_, h_) in enumerate(FIG):
    c_ = 1
    x0 = k * 0.9
    parts_ = [byname[f"Body_{c_}_{o_}_{h_}"], byname[f"Thigh_{c_}_{o_}"], byname[f"Shin_{c_}_{o_}"]] + [byname[f"{n_}_{c_}_{o_}_{sd}"] for n_ in ("Arm", "Fore") for sd in (0, 1)]
    for q in parts_:
        cp = q.copy(); cp.data = q.data; bpy.context.scene.collection.objects.link(cp)
        hx, _, z_ = home(q)
        if q.name.startswith("Thigh") or q.name.startswith("Shin"):
            cp.location = (x0 - 0.09, 0, z_); shown.append(cp)
            cp2 = q.copy(); cp2.data = q.data; bpy.context.scene.collection.objects.link(cp2); cp2.location = (x0 + 0.09, 0, z_)
        else:
            cp.location = (x0 + hx, 0, z_); shown.append(cp)
for o in objs: o.hide_render = True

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
