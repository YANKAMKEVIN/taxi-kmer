using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Modèle 3D de la berline des taxis de Yaoundé (Resources/Models/Vehicles/taxi_corolla.fbx, modélisé par
    /// <c>tools/art/blender/taxi_corolla.py</c>, œuvre du projet : aucun droit tiers). Carrosserie + 4 roues séparées.
    /// Les matériaux sont repérés par leur nom (Paint, Glass, Trim, Headlight, Taillight, Interior, Rim, Rubber) et
    /// fournis par l'appelant : la peinture change d'un véhicule à l'autre. Avant = +z, origine au sol entre les roues.
    /// </summary>
    public static class VehicleModels
    {
        public const string Path = "Models/Vehicles/taxi_corolla";
        public const float WheelRadius = 0.31f;
        public static readonly string[] MaterialNames = { "Paint", "Glass", "Trim", "Headlight", "Taillight", "Interior", "Rim", "Rubber" };

        private static bool s_loaded;
        private static Mesh s_body, s_wheelLeft, s_wheelRight;
        private static string[] s_bodyMaterials, s_wheelMaterials;
        private static readonly Dictionary<string, Material> Extra = new Dictionary<string, Material>();

        /// <summary>Faux si le modèle manque (le code retombe alors sur les blocs d'avant).</summary>
        public static bool Available { get { Load(); return s_body != null; } }
        public static Mesh Body { get { Load(); return s_body; } }
        public static string[] BodyMaterialNames { get { Load(); return s_bodyMaterials; } }
        public static string[] WheelMaterialNames { get { Load(); return s_wheelMaterials; } }

        /// <summary>Roue dont le flanc décoré regarde vers l'extérieur du côté demandé (gauche = x négatif).</summary>
        public static Mesh Wheel(bool left) { Load(); return left ? s_wheelRight : s_wheelLeft; }

        private static void Load()
        {
            if (s_loaded) return;
            s_loaded = true;
            var prefab = Resources.Load<GameObject>(Path);
            if (prefab == null) return;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                var names = NamesOf(mf.GetComponent<MeshRenderer>());
                switch (mf.name)
                {
                    case "Body": s_body = mf.sharedMesh; s_bodyMaterials = names; break;
                    // Le fichier nomme les roues d'après le repère de Blender : le côté x positif de Unity est « FL ».
                    case "Wheel_FL": s_wheelLeft = mf.sharedMesh; s_wheelMaterials = names; break;
                    case "Wheel_FR": s_wheelRight = mf.sharedMesh; break;
                }
            }
        }

        private static string[] NamesOf(Renderer r)
        {
            var mats = r.sharedMaterials;
            var names = new string[mats.Length];
            for (var i = 0; i < mats.Length; i++) names[i] = mats[i] != null ? mats[i].name : "";
            return names;
        }

        /// <summary>Matériaux dans l'ordre des sous-maillages, choisis par nom via <paramref name="pick"/>.</summary>
        public static Material[] Resolve(string[] names, Func<string, Material> pick)
        {
            var result = new Material[names.Length];
            for (var i = 0; i < names.Length; i++) result[i] = pick(names[i]);
            return result;
        }

        /// <summary>Matériau de la même famille que <paramref name="template"/> (même shader), d'une autre couleur, mis en cache.</summary>
        public static Material Derived(Material template, string name, Color color, float smoothness = 0.2f, float metallic = 0f)
        {
            if (template == null) return null;
            if (Extra.TryGetValue(name, out var m) && m != null) return m;
            m = new Material(template) { name = "Modèle " + name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            if (m.HasProperty("_Color")) m.SetColor("_Color", color);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            Extra[name] = m;
            return TaxiKmer.World.RenderOrder.Apply(m);
        }

        /// <summary>Rend un matériau brillant (peinture vernie, vitres qui reflètent le ciel) ; sans effet s'il n'a pas ces propriétés.</summary>
        public static Material Glossy(Material m, float smoothness, float metallic)
        {
            if (m == null) return null;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            return m;
        }

        private static Texture2D s_dirtLight, s_dirtHeavy;
        private static readonly Dictionary<string, Material> Dirtied = new Dictionary<string, Material>();

        /// <summary>
        /// Copie de la peinture <paramref name="paint"/> avec la saleté (boue du bas de caisse, coulures, rouille) : la
        /// texture multiplie la couleur. <paramref name="variant"/> change la texture (propre/sale) et son décalage, pour que
        /// deux véhicules de même couleur ne se ressemblent pas. Sans texture (ressource absente) : la peinture telle quelle.
        /// </summary>
        public static Material Dirty(Material paint, int variant)
        {
            if (paint == null || !paint.HasProperty("_BaseMap")) return paint;
            if (s_dirtLight == null) s_dirtLight = LoadDirt("vehicle_dirt_light");
            if (s_dirtHeavy == null) s_dirtHeavy = LoadDirt("vehicle_dirt_heavy");
            var heavy = (variant & 1) == 1;
            var tex = heavy ? s_dirtHeavy : s_dirtLight;
            if (tex == null) return paint;
            var offset = (variant / 2 % 5) * 0.21f;
            var key = $"{paint.GetInstanceID()}|{(heavy ? 'h' : 'l')}|{offset:F2}";
            if (Dirtied.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(paint) { name = paint.name + (heavy ? " sale" : " poussière") };
            m.SetTexture("_BaseMap", tex);
            m.SetTextureOffset("_BaseMap", new Vector2(offset, 0f));
            Dirtied[key] = TaxiKmer.World.RenderOrder.Apply(m);
            return m;
        }

        private static Texture2D LoadDirt(string name)
        {
            var t = Resources.Load<Texture2D>("Textures/" + name);
            if (t == null) return null;
            t.wrapModeU = TextureWrapMode.Repeat;
            t.wrapModeV = TextureWrapMode.Clamp;
            return t;
        }

        public const float PaintSmoothness = 0.82f, PaintMetallic = 0.3f, GlassSmoothness = 0.96f, GlassMetallic = 0.85f;

        public static Color InteriorColor => new Color(0.16f, 0.14f, 0.12f);
        public static Color RimColor => new Color(0.62f, 0.63f, 0.65f);
    }
}
