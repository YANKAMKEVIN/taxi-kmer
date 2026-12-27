using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TaxiKmer.EditorTools
{
    /// <summary>
    /// Occlusion ambiante (SSAO) des niveaux Moyen et Haut : fonctionnalité de rendu URP ajoutée aux assets de rendu, aucune au
    /// niveau Bas. Idempotent. Lancer : <c>-executeMethod TaxiKmer.EditorTools.PostFxSetup.Run</c>.
    /// </summary>
    public static class PostFxSetup
    {
        private const string Dir = "Assets/Settings/Rendering";

        [MenuItem("Taxi Kmer/Occlusion ambiante")]
        public static void Run()
        {
            Configure("Bas", false, false);
            Configure("Moyen", true, true);
            Configure("Haut", true, false);
            AssetDatabase.SaveAssets();
            Debug.Log("[TaxiKmer] Occlusion ambiante configurée : Moyen (légère), Haut (complète), Bas (aucune).");
        }

        private static void Configure(string tier, bool enabled, bool light)
        {
            var path = $"{Dir}/URP-{tier}-Renderer.asset";
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(path);
            if (data == null) { Debug.LogError("[TaxiKmer] Renderer introuvable : " + path); return; }
            // On retire d'abord l'ancienne fonctionnalité (relance sans doublon).
            foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is ScreenSpaceAmbientOcclusion old) { data.rendererFeatures.Remove(old); Object.DestroyImmediate(old, true); }
            if (enabled)
            {
                var feature = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
                feature.name = "Occlusion ambiante";
                AssetDatabase.AddObjectToAsset(feature, data);
                data.rendererFeatures.Add(feature);
                var fso = new SerializedObject(feature);
                void Num(string name, float v) { var p = fso.FindProperty("m_Settings." + name); if (p == null) Debug.LogWarning("[TaxiKmer] SSAO : propriété absente " + name); else if (p.propertyType == SerializedPropertyType.Float) p.floatValue = v; else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v > 0f; else p.intValue = (int)v; }
                Num("Intensity", light ? 0.55f : 0.8f);
                Num("Radius", 0.35f);
                Num("DirectLightingStrength", 0.1f);
                Num("Downsample", light ? 1f : 0f);       // Moyen : moitié de résolution
                Num("SampleCount", light ? 2f : 1f);       // 2 = Low, 1 = Medium
                Num("Source", 0f);                         // 0 = profondeur seule (pas de normales : moins coûteux)
                Num("AOMethod", 1f);                       // 1 = bruit en gradient entrelacé
                Num("AfterOpaque", 1f);                    // après les opaques : lit la profondeur déjà dessinée, sans redessiner tout le monde dans une passe de profondeur (lot 14 : 560 appels et 0,87 M de triangles de moins à Haut)
                fso.ApplyModifiedPropertiesWithoutUndo();

            }
            var so = new SerializedObject(data);
            var map = so.FindProperty("m_RendererFeatureMap");
            map.ClearArray();
            foreach (var f in data.rendererFeatures)
            {
                if (f == null) continue;
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id);
                map.InsertArrayElementAtIndex(map.arraySize);
                map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
        }
    }
}
