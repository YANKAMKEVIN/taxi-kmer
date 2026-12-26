"""Modèle 3D du taxi de Yaoundé : berline type Toyota Corolla (années 90), modélisée à la main par script (aucun asset externe,
donc aucun droit à vérifier : œuvre du projet). Sortie : FBX pour Unity (carrosserie + 4 roues séparées) et aperçus.

Usage : blender -b -P tools/art/blender/taxi_corolla.py -- <fbx de sortie> [dossier d'aperçus]

Repère Blender : X = droite, Y = AVANT du véhicule vers -Y (convention Blender), Z = haut ; unités = mètres.
Origine au sol, entre les roues. Matériaux (noms repris par Unity) : Paint, Glass, Trim, Headlight, Taillight, Interior,
Rubber, Rim. Objets : Body, Wheel_FL, Wheel_FR, Wheel_RL, Wheel_RR (origine au centre de la roue).
"""
import bpy, bmesh, math, sys, os
from mathutils import Vector, Matrix

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
OUT = argv[0] if argv else "/tmp/taxi_corolla.fbx"
PREVIEW = argv[1] if len(argv) > 1 else None

L, W = 4.4, 1.72
WB, TRACK, WR, WW = 2.6, 1.48, 0.31, 0.19   # empattement, voie, rayon et largeur de roue
ZF, ZR = WB / 2 + 0.05, -WB / 2 + 0.05       # axes avant et arrière (comme TaxiFactory)

bpy.ops.wm.read_factory_settings(use_empty=True)

# ---------------------------------------------------------------- matériaux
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

MATS = [
    mat("Paint", (0.95, 0.62, 0.05), 0.35, 0.1),     # jaune taxi de Yaoundé
    mat("Glass", (0.05, 0.08, 0.1), 0.05, 0.0),
    mat("Trim", (0.06, 0.06, 0.065), 0.7),           # plastiques, pare-chocs, joints
    mat("Headlight", (0.95, 0.93, 0.85), 0.1, 0, emit=(0.5, 0.48, 0.4)),
    mat("Taillight", (0.7, 0.05, 0.04), 0.2, 0, emit=(0.35, 0.02, 0.01)),
    mat("Interior", (0.22, 0.2, 0.18), 0.9),
    mat("Rubber", (0.03, 0.03, 0.03), 0.95),
    mat("Rim", (0.62, 0.63, 0.65), 0.3, 0.8),
]
MI = {m.name: i for i, m in enumerate(MATS)}

# ---------------------------------------------------------------- outils de maillage
def loft(stations, ring_fn, close_ends=True):
    """stations : liste de y (avant -> arrière) ; ring_fn(y) -> liste de (x, z) du demi-profil droit, du dessous vers le dessus
    (de l'axe bas à l'axe haut). Miroir automatique. Retourne le bmesh et le nombre de points par anneau."""
    bm = bmesh.new()
    rings = []
    for y in stations:
        half = ring_fn(y)
        pts = [(x, z) for x, z in half]
        full = pts + [(-x, z) for x, z in reversed(pts) if abs(x) > 1e-6]
        # supprime les doublons d'axe
        ring = [bm.verts.new((x, y, z)) for x, z in full]
        rings.append(ring)
    n = len(rings[0])
    for a, b in zip(rings, rings[1:]):
        for i in range(n):
            j = (i + 1) % n
            try:
                bm.faces.new((a[i], a[j], b[j], b[i]))
            except ValueError:
                pass
    if close_ends:
        for r in (rings[0], rings[-1]):
            try:
                bm.faces.new(r)
            except ValueError:
                pass
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    return bm, n

def to_obj(name, bm, mats=None, smooth=True):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(o)
    if mats:
        for m in mats:
            o.data.materials.append(m)
    if smooth:
        for p in me.polygons:
            p.use_smooth = True
    return o

def box(name, size, loc, mat_name, bevel=0.0, seg=2, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1)
    o = bpy.context.active_object
    o.name = name
    o.scale = size
    o.location = loc
    o.rotation_euler = rot
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0:
        md = o.modifiers.new("b", "BEVEL")
        md.width = bevel
        md.segments = seg
        md.limit_method = "ANGLE"
    o.data.materials.append(MATS[MI[mat_name]])
    return o

def cyl(name, r, depth, loc, rot, mat_name, verts=24):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=depth, vertices=verts, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.name = name
    o.data.materials.append(MATS[MI[mat_name]])
    return o

def apply_mods(o):
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    for md in list(o.modifiers):
        bpy.ops.object.modifier_apply(modifier=md.name)
    o.select_set(False)

# ---------------------------------------------------------------- carrosserie basse
# Front = -Y. Hauteur du dessus de caisse selon y (capot -> pare-brise -> coffre).
def lerp_table(tab, y):
    for (y0, v0), (y1, v1) in zip(tab, tab[1:]):
        if y0 <= y <= y1:
            t = (y - y0) / (y1 - y0) if y1 != y0 else 0
            return v0 + (v1 - v0) * t
    return tab[0][1] if y < tab[0][0] else tab[-1][1]

TOP = [(-2.2, 0.66), (-2.17, 0.78), (-2.0, 0.84), (-1.5, 0.89), (-1.0, 0.94), (-0.95, 0.97), (0.0, 0.99), (1.3, 0.99),
       (1.65, 0.97), (2.0, 0.95), (2.15, 0.9), (2.2, 0.72)]
HALFW = [(-2.2, 0.72), (-2.1, 0.80), (-1.6, 0.85), (-0.8, 0.86), (0.8, 0.86), (1.6, 0.855), (2.1, 0.79), (2.2, 0.70)]
BOT = [(-2.2, 0.44), (-2.0, 0.40), (-1.4, 0.33), (1.4, 0.33), (2.0, 0.40), (2.2, 0.46)]

def lower_ring(y):
    top, w, bot = lerp_table(TOP, y), lerp_table(HALFW, y), lerp_table(BOT, y)
    shoulder = top - 0.06
    return [
        (0.0, bot), (w - 0.14, bot), (w - 0.03, bot + 0.05), (w, bot + 0.16), (w + 0.005, (bot + shoulder) / 2),
        (w - 0.005, shoulder - 0.12), (w - 0.04, shoulder), (w - 0.16, top - 0.005), (0.0, top + 0.018),
    ]

stations = [-2.2, -2.17, -2.1, -1.95, -1.7, -1.4, -1.0, -0.6, 0.0, 0.6, 1.0, 1.3, 1.6, 1.9, 2.05, 2.15, 2.2]
bm, nring = loft(stations, lower_ring)
# Dessus de caisse dans l'habitacle : plancher « intérieur » visible par les vitres.
for f in bm.faces:
    c = f.calc_center_median()
    f.material_index = MI["Paint"]
    if -0.95 < c.y < 1.5 and f.normal.z > 0.9 and abs(c.x) < 0.7:
        f.material_index = MI["Interior"]
body = to_obj("BodyLow", bm, MATS, smooth=False)
md = body.modifiers.new("sub", "SUBSURF")
md.levels = 2
md.render_levels = 2
apply_mods(body)

# Passages de roues : découpe cylindrique.
for zc in (ZF, ZR):
    cutter = cyl("cut", WR + 0.1, 0.5, (0, 0, 0), (0, math.pi / 2, 0), "Trim", 32)
    for side in (-1, 1):
        c = cutter.copy()
        c.data = cutter.data.copy()
        bpy.context.scene.collection.objects.link(c)
        c.location = (side * (TRACK / 2 + 0.05), -zc * 1.0, WR + 0.01)  # y = -z car l'avant est -Y
        bm_ = body.modifiers.new("cut", "BOOLEAN")
        bm_.operation = "DIFFERENCE"
        bm_.object = c
        bm_.solver = "EXACT"
        apply_mods(body)
        bpy.data.objects.remove(c)
    bpy.data.objects.remove(cutter)
for p in body.data.polygons:
    p.use_smooth = True
wells = []
for zc in (ZF, ZR):
    for side in (-1, 1):
        wells.append(cyl("Puits", WR + 0.09, 0.3, (side * 0.66, -zc, WR + 0.01), (0, math.pi / 2, 0), "Trim", 32))
# Arc de passage de roue sombre : bandeau noir (ombre) dans l'arche, via un cylindre intérieur (Trim) à chaque roue.
parts = [body] + wells

# ---------------------------------------------------------------- habitacle (verrière)
YB = 0.975
CAB = [(-1.1, 0.0), (-0.9, 0.09), (-0.6, 0.22), (-0.3, 0.34), (-0.2, 0.37), (0.0, 0.41), (0.3, 0.435), (0.8, 0.43),
       (1.0, 0.41), (1.2, 0.34), (1.4, 0.2), (1.55, 0.0)]  # (y, hauteur au-dessus de YB) ; avant = -Y
def cab_ring(y):
    h = max(lerp_table(CAB, y), 0.004)
    # la verrière est plus étroite à ses deux bouts (base du pare-brise et de la lunette), elle s'élargit vers les portes
    wb = min(0.775, 0.6 + (y + 1.1) * 0.35, 0.6 + (1.55 - y) * 0.5)
    wt = min(0.595, wb - 0.02) if h > 0.05 else wb - 0.02
    yb = YB - 0.03  # le pied de la verrière s'enfonce dans la caisse (pas de feuille posée dessus)
    return [(0.0, yb), (wb, yb), (wb - 0.01, YB + 0.05), (wb - 0.035, YB + 0.5 * h), (wt + 0.05, YB + 0.88 * h),
            (wt, YB + h - 0.02), (wt - 0.2, YB + h), (0.0, YB + h + 0.012)]
cstations = [-1.1, -0.9, -0.6, -0.3, -0.2, -0.05, 0.1, 0.4, 0.75, 1.0, 1.2, 1.4, 1.55]
bm, n = loft(cstations, cab_ring, close_ends=False)
# loft ouvert : normales vers l'extérieur d'après la position de la face
bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])  # cohérentes entre elles ; reste à les tourner vers l'extérieur
top_face = max(bm.faces, key=lambda f: f.calc_center_median().z)
if top_face.normal.z < 0:
    for f in bm.faces:
        f.normal_flip()
GLASS_SIDE = [(-0.6, -0.05), (0.1, 0.75)]  # vitres latérales : porte avant, porte arrière (le montant B est entre les deux)
nglass = 0
for f in bm.faces:
    c = f.calc_center_median()
    nrm = f.normal
    paint = True
    side = abs(nrm.x) > 0.55 and c.z > YB + 0.06
    if side and any(a <= c.y <= b for a, b in GLASS_SIDE) and c.z < YB + lerp_table(CAB, c.y) * 0.8:
        paint = False
    if abs(nrm.x) < 0.6 and nrm.z > 0.1 and abs(c.x) < 0.5 and (c.y < -0.2 or c.y > 1.0):
        paint = False  # pare-brise (avant) et lunette arrière
    if not paint: nglass += 1
    f.material_index = MI["Paint"] if paint else MI["Glass"]
print("faces de vitre :", nglass, "sur", len(bm.faces))
cab = to_obj("Cabin", bm, MATS, smooth=True)
md = cab.modifiers.new("sub", "SUBSURF"); md.levels = 1; md.render_levels = 1
apply_mods(cab)
# Doublure intérieure (le toit vu de l'intérieur) : copie retournée, légèrement rétrécie.
liner = cab.copy(); liner.data = cab.data.copy(); bpy.context.scene.collection.objects.link(liner)
liner.name = "Liner"
for i in range(len(liner.data.materials)):
    liner.data.materials[i] = MATS[MI["Interior"]]
bpy.context.view_layer.objects.active = liner
liner.select_set(True)
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.flip_normals()
bpy.ops.object.mode_set(mode="OBJECT")
liner.select_set(False)
liner.scale = (0.965, 0.985, 0.94)
liner.location.z = YB * (1 - 0.94)
bpy.context.view_layer.objects.active = liner
liner.select_set(True)
bpy.ops.object.transform_apply(location=True, rotation=False, scale=True)
liner.select_set(False)
parts += [cab, liner]

# ---------------------------------------------------------------- montants et joints de portes (traits sombres)
for side in (-1, 1):
    for y in (-0.85, 0.05, 0.8):  # joints de portes (le passage de roue arrière commence vers 0.84)
        parts.append(box("Joint", (0.006, 0.014, 0.56), (side * 0.862, y, 0.68), "Trim"))
    for y in (-0.12, 0.7):  # poignées
        parts.append(box("Poignée", (0.025, 0.14, 0.03), (side * 0.872, y, 0.86), "Trim", bevel=0.008))
    parts.append(box("Rétro", (0.17, 0.08, 0.1), (side * 0.93, -0.74, 1.05), "Trim", bevel=0.03, seg=3))
    parts.append(box("Rétro-bras", (0.12, 0.03, 0.03), (side * 0.85, -0.78, 1.02), "Trim"))

# ---------------------------------------------------------------- pare-chocs, calandre, éclairages, plaques
for sgn, y_end in ((-1, -2.2), (1, 2.2)):
    # pare-chocs
    b = box("Pare-chocs", (1.74, 0.22, 0.22), (0, y_end - sgn * 0.06, 0.50), "Trim", bevel=0.06, seg=3)
    parts.append(b)
    for side in (-1, 1):
        parts.append(box("Pare-chocs-coin", (0.26, 0.26, 0.22), (side * 0.79, y_end - sgn * 0.08, 0.5), "Trim", bevel=0.07, seg=3, rot=(0, 0, side * sgn * 0.45)))
# calandre
parts.append(box("Calandre", (0.62, 0.03, 0.1), (0, -2.205, 0.72), "Trim", bevel=0.01))
for i in range(4):
    parts.append(box("Calandre-fente", (0.58, 0.015, 0.012), (0, -2.218, 0.685 + i * 0.026), "Rim"))
for side in (-1, 1):
    # phares avant (-Y) et feux arrière (+Y), inclinés dans le flanc
    parts.append(box("Phare", (0.44, 0.07, 0.15), (side * 0.58, -2.16, 0.74), "Headlight", bevel=0.03, seg=3, rot=(0, 0, side * 0.1)))
    parts.append(box("Clignotant", (0.12, 0.06, 0.07), (side * 0.83, -2.1, 0.72), "Taillight", bevel=0.02))
    parts.append(box("Feu", (0.46, 0.06, 0.15), (side * 0.6, 2.17, 0.84), "Taillight", bevel=0.03, seg=3, rot=(0, 0, -side * 0.1)))
    parts.append(box("Antibrouillard", (0.12, 0.05, 0.06), (side * 0.55, -2.22, 0.52), "Headlight", bevel=0.015))

# ---------------------------------------------------------------- intérieur visible : sièges, tableau de bord, volant
def interior():
    out = []
    for side in (-1, 1):
        out.append(box("Siège-assise", (0.45, 0.5, 0.12), (side * 0.38, 0.15, 0.55), "Interior", bevel=0.03))
        out.append(box("Siège-dossier", (0.45, 0.1, 0.55), (side * 0.38, 0.45, 0.86), "Interior", bevel=0.04, rot=(-0.15, 0, 0)))
    out.append(box("Banquette", (1.38, 0.5, 0.12), (0, 0.8, 0.55), "Interior", bevel=0.03))
    out.append(box("Banquette-dossier", (1.38, 0.1, 0.48), (0, 1.08, 0.86), "Interior", bevel=0.04, rot=(-0.2, 0, 0)))
    out.append(box("Tableau-de-bord", (1.25, 0.4, 0.16), (0, -0.5, 0.98), "Trim", bevel=0.05, seg=3))
    out.append(box("Console", (0.2, 0.9, 0.3), (0, 0.1, 0.65), "Trim", bevel=0.03))
    bpy.ops.mesh.primitive_torus_add(major_radius=0.18, minor_radius=0.018, location=(-0.38, -0.38, 1.0), rotation=(math.radians(-62), 0, 0))
    sw = bpy.context.active_object
    sw.name = "Volant"
    sw.data.materials.append(MATS[MI["Trim"]])
    out.append(sw)
    return out
parts += interior()

if os.environ.get("DEBUG_PARTS") and PREVIEW:  # aperçu de pièces seules (mise au point)
    keep = os.environ["DEBUG_PARTS"].split(",")
    for o in bpy.data.objects:
        o.hide_render = not any(o.name.startswith(k) for k in keep)
    for o in parts:
        print("pièce", o.name, len(o.data.polygons), [s.material.name if s.material else None for s in o.material_slots][:8])
    os.environ["SKIP_FUSION"] = "1"

# ---------------------------------------------------------------- fusion en un seul objet « Body »
bpy.ops.object.select_all(action="DESELECT")
for o in parts:
    for md in list(o.modifiers):
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        bpy.ops.object.modifier_apply(modifier=md.name)
        o.select_set(False)
# Unifie les emplacements de matériaux (même ordre pour tous) avant de fusionner.
for o in parts:
    cur = [sl.material.name if sl.material else None for sl in o.material_slots]
    olds = [p.material_index for p in o.data.polygons]  # à lire AVANT de vider les emplacements (Blender remet les indices à 0)
    o.data.materials.clear()
    for m in MATS:
        o.data.materials.append(m)
    for p, old in zip(o.data.polygons, olds):
        p.material_index = MI.get(cur[old] if old < len(cur) else None, 0)
for o in parts:
    o.select_set(True)
bpy.context.view_layer.objects.active = body
bpy.ops.object.join()
body = bpy.context.active_object
body.name = "Body"
bpy.ops.object.shade_smooth()
body.select_set(False)

# ---------------------------------------------------------------- roues
def make_wheel(name, x, y):
    parts_w = []
    bpy.ops.mesh.primitive_cylinder_add(radius=WR, depth=WW, vertices=40, rotation=(0, math.pi / 2, 0))
    tyre = bpy.context.active_object
    md = tyre.modifiers.new("bev", "BEVEL"); md.width = 0.045; md.segments = 3
    tyre.data.materials.append(MATS[MI["Rubber"]])
    parts_w.append(tyre)
    sgn = 1 if x > 0 else -1
    bpy.ops.mesh.primitive_cylinder_add(radius=WR * 0.68, depth=WW * 0.9, vertices=32, location=(sgn * 0.02, 0, 0), rotation=(0, math.pi / 2, 0))
    rim = bpy.context.active_object
    rim.data.materials.append(MATS[MI["Rim"]])
    parts_w.append(rim)
    bpy.ops.mesh.primitive_cone_add(radius1=WR * 0.5, radius2=WR * 0.12, depth=0.05, vertices=32, location=(sgn * (WW / 2 + 0.005), 0, 0), rotation=(0, math.pi / 2 * sgn, 0))
    cap = bpy.context.active_object
    cap.data.materials.append(MATS[MI["Rim"]])
    parts_w.append(cap)
    for i in range(5):
        a = i * 2 * math.pi / 5
        bpy.ops.mesh.primitive_cylinder_add(radius=0.014, depth=0.03, vertices=8,
            location=(sgn * (WW / 2 + 0.02), math.cos(a) * WR * 0.3, math.sin(a) * WR * 0.3), rotation=(0, math.pi / 2, 0))
        bolt = bpy.context.active_object
        bolt.data.materials.append(MATS[MI["Trim"]])
        parts_w.append(bolt)
    bpy.ops.object.select_all(action="DESELECT")
    for o in parts_w:
        bpy.context.view_layer.objects.active = o
        o.select_set(True)
        for md in list(o.modifiers):
            bpy.ops.object.modifier_apply(modifier=md.name)
        for p in o.data.polygons:
            p.use_smooth = True
    for o in parts_w:
        cur = [sl.material.name for sl in o.material_slots]
        olds = [p.material_index for p in o.data.polygons]
        o.data.materials.clear()
        for m in MATS: o.data.materials.append(m)
        for p, old in zip(o.data.polygons, olds): p.material_index = MI[cur[old]]
    bpy.context.view_layer.objects.active = tyre
    bpy.ops.object.join()
    w = bpy.context.active_object
    w.name = name
    w.location = (x, y, WR)
    w.select_set(False)
    return w

wheels = [make_wheel("Wheel_FL", -TRACK / 2, -ZF), make_wheel("Wheel_FR", TRACK / 2, -ZF),
          make_wheel("Wheel_RL", -TRACK / 2, -ZR), make_wheel("Wheel_RR", TRACK / 2, -ZR)]
# l'origine de chaque roue est déjà son centre (objet créé à l'origine puis déplacé)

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
dirt_uv(body)

# ---------------------------------------------------------------- export
os.makedirs(os.path.dirname(os.path.abspath(OUT)), exist_ok=True)
bpy.ops.object.select_all(action="DESELECT")
for o in [body] + wheels:
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=OUT, use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
                         bake_space_transform=True, object_types={"MESH"}, mesh_smooth_type="FACE", add_leaf_bones=False,
                         path_mode="COPY", embed_textures=False, axis_forward="-Z", axis_up="Y")
print("FBX :", OUT, "sommets du corps :", len(body.data.vertices))

# ---------------------------------------------------------------- aperçus
if PREVIEW:
    os.makedirs(PREVIEW, exist_ok=True)
    sc = bpy.context.scene
    sc.render.engine = "BLENDER_EEVEE"
    sc.render.resolution_x, sc.render.resolution_y = 1400, 800
    world = bpy.data.worlds.new("w"); world.use_nodes = True
    world.node_tree.nodes["Background"].inputs[0].default_value = (0.55, 0.65, 0.8, 1)
    world.node_tree.nodes["Background"].inputs[1].default_value = 1.0
    sc.world = world
    bpy.ops.mesh.primitive_plane_add(size=30)
    gnd = bpy.context.active_object
    gm = mat("Sol", (0.22, 0.22, 0.23), 0.9); gnd.data.materials.append(gm)
    bpy.ops.object.light_add(type="SUN", rotation=(math.radians(50), 0, math.radians(35)))
    bpy.context.active_object.data.energy = 4.0
    cam_d = bpy.data.cameras.new("c"); cam = bpy.data.objects.new("c", cam_d)
    sc.collection.objects.link(cam); sc.camera = cam
    cam_d.lens = 45
    def shot(name, loc, target=(0, 0, 0.7)):
        cam.location = loc
        d = Vector(target) - Vector(loc)
        cam.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
        sc.render.filepath = os.path.join(PREVIEW, name + ".png")
        bpy.ops.render.render(write_still=True)
    shot("trois_quarts_avant", (-5.2, -5.4, 1.7))
    shot("trois_quarts_arriere", (5.2, 5.6, 1.9))
    shot("profil", (7.5, 0.0, 1.0))
    shot("face", (0, -7.5, 1.1))
    shot("arriere", (0, 7.0, 2.4), (0, 1.5, 0.9))
    shot("dessus", (3.0, 1.0, 6.5), (0, 0.4, 0.9))

# ---------------------------------------------------------------- diagnostic
from collections import Counter
cnt = Counter(MATS[p.material_index].name for p in body.data.polygons)
print("polygones par matériau :", dict(cnt))
