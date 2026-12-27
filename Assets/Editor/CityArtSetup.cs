using System.IO;
using UnityEditor;
using UnityEngine;

namespace TaxiKmer.EditorTools
{
    /// <summary>
    /// Matériaux du monde habillé (planche d'ambiance v1) : réglages d'import des textures d'Assets/Art/Textures (normales,
    /// cartes métal/lissé en linéaire, 1024 px au plus) et matériaux URP Lit dans Resources/Art/Materials, un par
    /// emplacement de <see cref="Core.World.CitySlot"/> (noms lus par World/CityMaterials) plus le sol.
    /// Unity -batchmode -nographics -projectPath . -executeMethod TaxiKmer.EditorTools.CityArtSetup.Run -quit
    /// </summary>
    public static class CityArtSetup
    {
        private const string Textures = "Assets/Art/Textures";
        private const string Materials = "Assets/Resources/Art/Materials";

        // Nom du matériau, dossier de matière (ou atlas), teinte, lissé max.
        private static readonly (string name, string texture, Color tint, float smoothness)[] Specs =
        {
            ("RoadPaved", "asphalt_02", new Color(0.92f, 0.92f, 0.92f), 0.35f),
            ("RoadDirt", "dry_ground_01", new Color(1f, 0.78f, 0.66f), 0.15f),
            ("Median", "dirty_concrete", new Color(0.95f, 0.93f, 0.9f), 0.2f),
            ("Lamp", "grey_plaster_02", new Color(0.62f, 0.63f, 0.65f), 0.3f),
            ("Wall0", "painted_plaster_wall", new Color(0.98f, 0.8f, 0.52f), 0.2f),   // ocre
            ("Wall1", "beige_wall_002", new Color(1f, 0.96f, 0.88f), 0.2f),          // crème
            ("Wall2", "blue_plaster_weathered", new Color(1f, 1f, 1f), 0.2f),        // bleu passé
            ("Wall3", "clay_plaster", new Color(1f, 0.82f, 0.74f), 0.15f),           // rose terre
            ("Wall4", "grey_plaster_02", new Color(1f, 0.92f, 0.58f), 0.2f),         // jaune
            ("Wall5", "damaged_plaster", new Color(1f, 1f, 1f), 0.15f),              // usé
            ("Wall6", "painted_plaster_wall", new Color(0.72f, 0.9f, 0.76f), 0.2f),  // vert d'eau
            ("Wall7", "grey_plaster_02", new Color(0.92f, 0.92f, 0.92f), 0.2f),      // béton brut (chantier)
            ("RoofTin", "corrugated_iron", new Color(0.95f, 0.95f, 0.95f), 0.6f),
            ("RoofRust", "green_metal_rust", new Color(0.78f, 0.48f, 0.32f), 0.35f),
            ("RoofConcrete", "dirty_concrete", new Color(1f, 1f, 0.98f), 0.15f),
            ("Windows", "fenetres_atlas", Color.white, 0.55f),
            ("Signs", "enseignes_atlas", Color.white, 0.3f),
            ("Ground", "cracked_red_ground", new Color(1f, 0.92f, 0.86f), 0.1f),
            ("Pole", "bark_brown_02", new Color(0.7f, 0.6f, 0.5f), 0.1f),
            ("Wire", "dirty_concrete", new Color(0.08f, 0.08f, 0.08f), 0.3f),
            ("Trunk", "palm_tree_bark", new Color(0.9f, 0.85f, 0.8f), 0.1f),
            ("Foliage", "forest_leaves_03", new Color(0.45f, 0.75f, 0.35f), 0.15f),
            ("Stall", "weathered_planks", new Color(0.95f, 0.88f, 0.8f), 0.15f),
            ("Umbrella0", "grey_plaster_02", new Color(0.15f, 0.35f, 0.85f), 0.3f),
            ("Umbrella1", "grey_plaster_02", new Color(0.9f, 0.2f, 0.15f), 0.3f),
            ("Umbrella2", "grey_plaster_02", new Color(1f, 0.8f, 0.15f), 0.3f),
            ("Goods", "enseignes_atlas", Color.white, 0.3f),
            ("Facades", "facades_atlas", Color.white, 0.1f), // façades photo (tools/art/facade_atlas.py)
            ("Sidewalk", "concrete_pavement", new Color(0.95f, 0.88f, 0.8f), 0.2f), // trottoir, poussière rouge
            ("Patch", "asphalt_03", new Color(0.32f, 0.31f, 0.3f), 0.1f),   // caniveaux, pièces de réfection
            ("Pothole", "asphalt_03", new Color(0.12f, 0.11f, 0.1f), 0.05f), // nids-de-poule
            ("GoodsRed", "grey_plaster_02", new Color(0.86f, 0.14f, 0.1f), 0.4f),      // tomates, piments
            ("GoodsGreen", "grey_plaster_02", new Color(0.36f, 0.62f, 0.2f), 0.3f),    // plantains verts
            ("GoodsYellow", "grey_plaster_02", new Color(0.95f, 0.78f, 0.18f), 0.3f),  // plantains mûrs, oignons, citrons
            ("GoodsOrange", "grey_plaster_02", new Color(0.95f, 0.42f, 0.08f), 0.5f),  // bassines en plastique
            ("GoodsBeige", "grey_plaster_02", new Color(0.82f, 0.72f, 0.52f), 0.1f),   // sacs de toile (riz)
        };

        [MenuItem("Taxi Kmer/Matériaux du monde")]
        public static void Run()
        {
            ConfigureTextures();
            Directory.CreateDirectory(Materials);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var (name, texture, tint, smoothness) in Specs)
            {
                var path = $"{Materials}/{name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                // Bâches, auvents et linge : shader de tissu qui ondule au vent (TaxiKmer/Cloth), même texture et teinte.
                mat.shader = name.StartsWith("Umbrella") ? Shader.Find("TaxiKmer/Cloth") ?? shader : shader;
                var atlas = texture.EndsWith("_atlas");
                var albedo = Load(atlas ? AtlasPath(texture) : $"{Textures}/{texture}/{texture}_albedo.jpg");
                mat.SetTexture("_BaseMap", albedo);
                mat.SetColor("_BaseColor", tint);
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_Metallic", 0f);
                if (!atlas)
                {
                    mat.SetTexture("_BumpMap", Load($"{Textures}/{texture}/{texture}_normal.jpg"));
                    mat.SetFloat("_BumpScale", 1f);
                    mat.EnableKeyword("_NORMALMAP");
                    mat.SetTexture("_MetallicGlossMap", Load($"{Textures}/{texture}/{texture}_ms.png"));
                    mat.SetFloat("_SmoothnessTextureChannel", 0f);
                    mat.SetFloat("_Smoothness", 1f); // multiplie le lissé de la carte
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
                mat.enableInstancing = false; // SRP Batcher
                EditorUtility.SetDirty(mat);
            }
            CardMaterials();
            RenderOrderSetup.Run(); // une file de rendu par variante de shader
            AssetDatabase.SaveAssets();
            Debug.Log($"[TaxiKmer] Matériaux du monde : {Specs.Length} dans {Materials}.");
        }

        private const string V3b = "Assets/Art/Textures/v3b";

        /// <summary>Cartes de feuillage (shader Foliage) et décalques (shader Decal) du lot « visible 3 bis ».</summary>
        private static void CardMaterials()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { V3b }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) continue;
                imp.textureType = TextureImporterType.Default;
                imp.alphaIsTransparency = true;
                imp.sRGBTexture = true;
                imp.mipmapEnabled = true;
                imp.maxTextureSize = 512;
                imp.wrapMode = path.Contains("tyres") || path.Contains("grime") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }
            var foliage = Shader.Find("TaxiKmer/Foliage");
            var decal = Shader.Find("TaxiKmer/Decal");
            // (nom, texture, teinte, vent (m), est un décalque, part de lumière du jour)
            var cards = new (string, string, Color, float, bool, float)[]
            {
                ("LeafCard", "leaves", new Color(0.72f, 0.82f, 0.62f), 0.16f, false, 1f),
                ("FrondCard", "frond", new Color(0.95f, 1f, 0.92f), 0.35f, false, 1f),
                ("BananaCard", "banana", new Color(0.95f, 1f, 0.9f), 0.3f, false, 1f),
                ("GrassCard", "grass", new Color(1f, 1f, 0.95f), 0.1f, false, 1f),
                ("Grime", "grime", new Color(1f, 1f, 1f, 0.55f), 0f, true, 0.6f),
                ("Shadow", "shadow", new Color(0f, 0f, 0f, 0.55f), 0f, true, 0f),
                ("BlotchDark", "blotch", new Color(0.22f, 0.09f, 0.04f, 0.75f), 0f, true, 0.8f),
                ("BlotchLight", "blotch", new Color(0.95f, 0.7f, 0.5f, 0.8f), 0f, true, 0.8f),
                ("BlotchGreen", "blotch", new Color(0.3f, 0.48f, 0.16f, 0.85f), 0f, true, 0.8f),
                ("Tyres", "tyres", new Color(1f, 1f, 1f, 0.7f), 0f, true, 0.4f),
                ("Puddle", "blotch", new Color(0.55f, 0.62f, 0.7f, 0.8f), 0f, true, 0.5f),
            };
            var cloudPath = $"{Materials}/Clouds.mat";
            var clouds = AssetDatabase.LoadAssetAtPath<Material>(cloudPath);
            if (clouds == null) { clouds = new Material(Shader.Find("TaxiKmer/Clouds")); AssetDatabase.CreateAsset(clouds, cloudPath); }
            clouds.shader = Shader.Find("TaxiKmer/Clouds");
            clouds.SetFloat("_Cover", 0.42f);
            clouds.SetFloat("_Scale", 0.009f);
            clouds.SetVector("_Drift", new Vector4(7f, 3f, 0f, 0f));
            clouds.SetColor("_Haze", new Color(0.86f, 0.84f, 0.8f));
            EditorUtility.SetDirty(clouds);
            var dustPath = $"{Materials}/Dust.mat";
            var dust = AssetDatabase.LoadAssetAtPath<Material>(dustPath);
            var particle = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (dust == null) { dust = new Material(particle); AssetDatabase.CreateAsset(dust, dustPath); }
            dust.shader = particle;
            dust.SetTexture("_BaseMap", Load($"{V3b}/shadow.png"));
            dust.SetColor("_BaseColor", Color.white);
            dust.SetFloat("_Surface", 1f);
            dust.SetFloat("_Blend", 0f);
            dust.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            dust.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            dust.SetFloat("_ZWrite", 0f);
            dust.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            dust.SetOverrideTag("RenderType", "Transparent");
            dust.renderQueue = 3000;
            EditorUtility.SetDirty(dust);
            foreach (var (name, tex, tint, wind, isDecal, light) in cards)
            {
                var path = $"{Materials}/{name}.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = new Material(isDecal ? decal : foliage); AssetDatabase.CreateAsset(mat, path); }
                mat.shader = isDecal ? decal : foliage;
                mat.SetTexture("_BaseMap", Load($"{V3b}/{tex}.png"));
                mat.SetColor("_BaseColor", tint);
                if (isDecal) { mat.SetFloat("_Light", light); var flat = name.StartsWith("Blotch"); mat.SetFloat("_OffF", flat ? 0f : -2f); mat.SetFloat("_OffU", flat ? 0f : -2f); }
                else { mat.SetFloat("_WindStrength", wind); mat.SetFloat("_Cutoff", 0.5f); }
                mat.enableInstancing = false;
                EditorUtility.SetDirty(mat);
            }
        }

        /// <summary>Atlas en PNG (dessins) ou en JPG (photos).</summary>
        private static string AtlasPath(string name) =>
            File.Exists($"{Textures}/{name}.png") ? $"{Textures}/{name}.png" : $"{Textures}/{name}.jpg";

        private static Texture2D Load(string path)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (t == null) Debug.LogError($"[TaxiKmer] Texture introuvable : {path}");
            return t;
        }

        private static void ConfigureTextures()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Textures }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) continue;
                var normal = path.EndsWith("_normal.jpg");
                var mask = path.EndsWith("_ms.png");
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.textureType = type;
                imp.sRGBTexture = !mask && !normal;
                // Façades photo : vingt cases de 1024 × 512 (4096 × 2560, gardé tel quel : ASTC accepte ce format), lisibles de près.
                var facades = path.Contains("facades_atlas");
                imp.maxTextureSize = facades ? 4096 : 1024;
                if (facades) imp.npotScale = TextureImporterNPOTScale.None;
                imp.mipmapEnabled = true;
                imp.anisoLevel = path.Contains("asphalt") || path.Contains("ground") ? 4 : 1; // sols vus en biais
                imp.wrapMode = TextureWrapMode.Repeat;
                if (path.Contains("_atlas")) imp.wrapMode = TextureWrapMode.Clamp;
                if (path.Contains("facades_atlas")) imp.anisoLevel = 2; // vues en biais depuis la route
                imp.SaveAndReimport();
            }
        }
    }
}
