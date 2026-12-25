using System.Text;
using UnityEditor;
using UnityEngine;

namespace TaxiKmer.EditorTools
{
    /// <summary>Mise au point des modèles 3D importés : orientation, dimensions, matériaux (lancé à la main).</summary>
    public static class ModelReport
    {
        public static void Run()
        {
            AssetDatabase.Refresh();
            var sb = new StringBuilder();
            var path = System.Environment.GetEnvironmentVariable("MODEL_PATH") ?? "Models/Vehicles/taxi_corolla";
            var prefab = Resources.Load<GameObject>(path);
            sb.AppendLine("prefab : " + (prefab != null));
            if (prefab != null)
                foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
                {
                    var r = mf.GetComponent<MeshRenderer>();
                    var names = new System.Collections.Generic.List<string>();
                    foreach (var m in r.sharedMaterials) names.Add(m != null ? m.name : "null");
                    var b = mf.sharedMesh.bounds;
                    sb.AppendLine($"{mf.name} pos {mf.transform.localPosition} rot {mf.transform.localEulerAngles} scale {mf.transform.localScale} " +
                                  $"bounds centre {b.center} taille {b.size} sous-maillages {mf.sharedMesh.subMeshCount} [{string.Join(",", names)}]");
                }
            System.IO.File.WriteAllText("Logs/model-report.txt", sb.ToString());
        }
    }
}
