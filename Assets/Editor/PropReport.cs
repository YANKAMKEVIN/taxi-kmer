using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TaxiKmer.EditorTools
{
    /// <summary>
    /// Objets de rue (Poly Haven, CC0) dans Resources/Art/Props : réglages d'import (normales, carte métal), matériaux URP
    /// Lit refaits d'après leurs textures, et rapport (triangles, matériaux) pour garder un budget mobile.
    /// Unity -batchmode -nographics -projectPath . -executeMethod TaxiKmer.EditorTools.PropReport.Run -quit
    /// </summary>
    public static class PropReport
    {
        private const string Root = "Assets/Resources/Art/Props";

        [MenuItem("Taxi Kmer/Objets de rue")]
        public static void Run()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter imp)) continue;
                var normal = path.Contains("_nor_gl");
                var linear = path.Contains("_rough") || path.Contains("_metal") || path.Contains("_arm");
                imp.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                imp.sRGBTexture = !normal && !linear;
                imp.maxTextureSize = 512; // petits objets : 512 px suffisent sur téléphone
                imp.SaveAndReimport();
            }
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Root }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var dir = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var tris = go.GetComponentsInChildren<MeshFilter>().Sum(f => f.sharedMesh != null ? f.sharedMesh.triangles.Length / 3 : 0);
                // Un matériau par préfixe de texture (« Barrel_01_explosive », « modular_electricity_poles_pieces »…).
                var diffs = AssetDatabase.FindAssets("_diff", new[] { dir + "/textures" }).Select(AssetDatabase.GUIDToAssetPath).ToList();
                var mats = new System.Collections.Generic.List<Material>();
                foreach (var d in diffs)
                {
                    var prefix = d.Substring(0, d.IndexOf("_diff"));
                    var matPath = $"{dir}/{System.IO.Path.GetFileName(prefix)}.mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (mat == null) { mat = new Material(lit); AssetDatabase.CreateAsset(mat, matPath); }
                    mat.shader = lit;
                    mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(d));
                    var nor = AssetDatabase.FindAssets(System.IO.Path.GetFileName(prefix) + "_nor_gl", new[] { dir + "/textures" }).Select(AssetDatabase.GUIDToAssetPath).FirstOrDefault();
                    if (nor != null) { mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(nor)); mat.EnableKeyword("_NORMALMAP"); }
                    mat.SetFloat("_Smoothness", 0.25f);
                    if (d.EndsWith(".png") && name.Contains("leaves")) { mat.SetFloat("_AlphaClip", 1f); mat.EnableKeyword("_ALPHATEST_ON"); }
                    EditorUtility.SetDirty(mat);
                    mats.Add(mat);
                }
                // Remplace les matériaux importés (Standard, rose en URP) par ceux-ci, par nom quand c'est possible.
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                foreach (var r in go.GetComponentsInChildren<Renderer>())
                    foreach (var m in r.sharedMaterials)
                    {
                        if (m == null) continue;
                        var match = mats.FirstOrDefault(x => m.name.Contains(x.name.Replace(name + "_", "")) || x.name.Contains(m.name)) ?? mats.FirstOrDefault();
                        if (match != null) importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), m.name), match);
                    }
                importer.SaveAndReimport();
                Debug.Log($"[TaxiKmer] Objet {name} : {tris} triangles, {go.GetComponentsInChildren<Renderer>().Length} rendus, matériaux {string.Join(", ", mats.Select(m => m.name))}");
            }
            AssetDatabase.SaveAssets();
        }
    }
}
