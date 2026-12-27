using System.Collections.Generic;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Simplification par regroupement de sommets (lot 13) : les sommets d'une même case d'une grille de <c>cell</c> mètres sont
    /// fondus en un seul, les triangles devenus plats sont retirés. Grossier mais sûr, pour les maillages vus de très loin
    /// (silhouettes et véhicules à quelques pixels) : la forme générale et les couleurs restent, le nombre de triangles chute.
    /// </summary>
    public static class MeshSimplify
    {
        /// <summary>
        /// Copie simplifiée de <paramref name="source"/> (mêmes sous-maillages, mêmes matériaux). Les sommets ne sont fondus qu'à
        /// l'intérieur d'un même sous-maillage et, là où <paramref name="keepUvOf"/> le demande (par défaut partout), d'une même
        /// coordonnée de texture (couleur de palette) ; ailleurs les coordonnées sont moyennées. Rend <paramref name="source"/> tel quel s'il n'est pas lisible ou si le gain est négligeable.
        /// </summary>
        public static Mesh Cluster(Mesh source, float cell, System.Func<int, bool> keepUvOf = null)
        {
            if (source == null || !source.isReadable || cell <= 0f) return source;
            var sv = source.vertices; var su = source.uv;
            var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var counts = new List<int>(); var averaged = new List<bool>();
            var tris = new List<int>[source.subMeshCount];
            var map = new Dictionary<(int, int, int, int, int, int), int>();
            var inv = 1f / cell;
            int before = 0, after = 0;
            for (var sub = 0; sub < source.subMeshCount; sub++)
            {
                tris[sub] = new List<int>();
                var keepUv = keepUvOf == null || keepUvOf(sub);
                var src = source.GetTriangles(sub);
                before += src.Length / 3;
                var corner = new int[3];
                for (var t = 0; t < src.Length; t += 3)
                {
                    for (var k = 0; k < 3; k++)
                    {
                        var idx = src[t + k];
                        var p = sv[idx];
                        var uv = su.Length > idx ? su[idx] : Vector2.zero;
                        var key = (sub, Mathf.FloorToInt(p.x * inv), Mathf.FloorToInt(p.y * inv), Mathf.FloorToInt(p.z * inv),
                            keepUv ? Mathf.RoundToInt(uv.x * 4096f) : 0, keepUv ? Mathf.RoundToInt(uv.y * 4096f) : 0);
                        if (!map.TryGetValue(key, out var n))
                        {
                            n = verts.Count; map[key] = n;
                            verts.Add(p); uvs.Add(uv); counts.Add(1); averaged.Add(!keepUv);
                        }
                        else { verts[n] += p; if (!keepUv) uvs[n] += uv; counts[n]++; } // position moyenne de la case
                        corner[k] = n;
                    }
                    if (corner[0] == corner[1] || corner[1] == corner[2] || corner[0] == corner[2]) continue; // triangle aplati
                    tris[sub].Add(corner[0]); tris[sub].Add(corner[1]); tris[sub].Add(corner[2]);
                    after++;
                }
            }
            if (after == 0 || after > before * 0.8f) return source;
            for (var i = 0; i < verts.Count; i++) { verts[i] /= counts[i]; if (averaged[i]) uvs[i] /= counts[i]; }
            var mesh = new Mesh { name = source.name + " (très loin)", indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, subMeshCount = tris.Length };
            mesh.SetVertices(verts); mesh.SetUVs(0, uvs);
            for (var sub = 0; sub < tris.Length; sub++) mesh.SetTriangles(tris[sub], sub);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
