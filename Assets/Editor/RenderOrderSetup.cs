using TaxiKmer.World;
using UnityEditor;
using UnityEngine;

namespace TaxiKmer.EditorTools
{
    /// <summary>
    /// Range chaque matériau enregistré du projet dans la file de rendu de sa variante de shader (voir World.RenderOrder).
    /// À relancer après l'ajout d'un matériau : -executeMethod TaxiKmer.EditorTools.RenderOrderSetup.Run
    /// </summary>
    public static class RenderOrderSetup
    {
        [MenuItem("TaxiKmer/Ranger les files de rendu des matériaux")]
        public static void Run()
        {
            var changed = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null || !RenderOrder.Stamp(m)) continue;
                EditorUtility.SetDirty(m);
                changed++;
                Debug.Log($"[TaxiKmer] File de rendu : {m.name} -> {m.renderQueue}");
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[TaxiKmer] Files de rendu : {changed} matériau(x) rangé(s).");
        }
    }
}
