using System;
using System.Collections.Generic;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>
    /// Allègement des véhicules du trafic (lot 13). Deux fusions, sans changement visible de près :
    /// 1) les décors d'un véhicule (plaques, baguettes, pastilles) deviennent un seul maillage à un matériau (palette), à toute distance ;
    /// 2) au loin (au-delà de <see cref="FarMeters"/>), carrosserie + roues + décors sont remplacés par un seul rendu : la peinture,
    ///    le bandeau et les vitres gardent leur matériau (couleur du véhicule, saleté, reflets), tout le reste passe par la palette.
    ///    Les roues lointaines ne tournent plus (indiscernable à cette distance).
    /// Les maillages fusionnés sont construits une fois par type de véhicule et partagés.
    /// </summary>
    public sealed class VehicleLod
    {
        /// <summary>Distance (m) au-delà de laquelle le véhicule passe au rendu unique ; il revient aux pièces sous <see cref="NearMeters"/>.</summary>
        public const float FarMeters = 45f, NearMeters = 40f;
        /// <summary>Au-delà (m), le rendu unique passe à un maillage simplifié (cases de <see cref="DistantCell"/> m) ; retour sous <see cref="DistantBackMeters"/>.</summary>
        public const float DistantMeters = 95f, DistantBackMeters = 88f, DistantCell = 0.09f;

        private sealed class FarMesh
        {
            public Mesh Mesh;
            /// <summary>Version simplifiée (sommets regroupés) pour les véhicules très lointains.</summary>
            public Mesh Distant;
            /// <summary>Pour chaque sous-maillage gardé : rang du matériau d'origine dans la carrosserie ; le dernier sous-maillage est la palette.</summary>
            public int[] BodySlots;
        }

        private static readonly Dictionary<string, FarMesh> FarMeshes = new Dictionary<string, FarMesh>();
        private static readonly Dictionary<string, Mesh> Decors = new Dictionary<string, Mesh>();
        private static readonly string[] KeptMaterials = { "Paint", "Stripe", "Glass" };

        private readonly List<Renderer> _near = new List<Renderer>();
        private MeshRenderer _far, _body;
        private MeshFilter _farFilter;
        /// <summary>Vrai quand le rendu unique montre le maillage simplifié (très loin).</summary>
        public bool Distant { get; private set; }
        private FarMesh _mesh;

        public bool Far { get; private set; }
        /// <summary>Nombre de rendus quand le véhicule est loin (tests).</summary>
        public int FarRendererCount => 1;

        /// <summary>
        /// Fusionne les pièces de décor posées sous <paramref name="holder"/> (primitives teintées) en un seul maillage porté par
        /// <paramref name="holder"/>, et les supprime. Sans effet (pièces laissées telles quelles) si un maillage n'est pas lisible.
        /// </summary>
        public static MeshRenderer MergeDecor(Transform holder, string key, Func<Color, Material> material)
        {
            var parts = new List<(MeshFilter f, MeshRenderer r, int[] slots)>();
            foreach (Transform child in holder)
            {
                var f = child.GetComponent<MeshFilter>(); var r = child.GetComponent<MeshRenderer>();
                if (f != null && r != null) parts.Add((f, r, null));
            }
            var palette = PaletteAtlas.Material(material);
            if (parts.Count == 0 || palette == null) return null;
            if (!Decors.TryGetValue(key, out var mesh) || mesh == null)
            {
                mesh = Merge("Décor " + key, holder.worldToLocalMatrix, parts, 0);
                if (mesh == null) return null;
                Decors[key] = mesh;
            }
            foreach (var (f, _, _) in parts) { f.gameObject.SetActive(false); UnityEngine.Object.Destroy(f.gameObject); }
            holder.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = holder.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = palette;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // comme les pièces d'origine
            return renderer;
        }

        /// <summary>
        /// Prépare le rendu lointain d'un véhicule : <paramref name="body"/> (carrosserie, matériaux nommés par <paramref name="bodyMaterialNames"/>),
        /// ses roues et son décor. Rend null (véhicule laissé en pièces) si un maillage n'est pas lisible.
        /// </summary>
        public static VehicleLod Attach(Transform root, string key, MeshRenderer body, string[] bodyMaterialNames, IReadOnlyList<Transform> wheelHubs,
            MeshRenderer decor, Func<Color, Material> material)
        {
            var palette = PaletteAtlas.Material(material);
            if (body == null || palette == null) return null;
            var lod = new VehicleLod { _body = body };
            var parts = new List<(MeshFilter f, MeshRenderer r, int[] slots)>();
            var kept = new List<int>();
            var bodySlots = new int[body.sharedMaterials.Length];
            for (var i = 0; i < bodySlots.Length; i++)
            {
                var name = i < bodyMaterialNames.Length ? bodyMaterialNames[i] : "";
                if (Array.IndexOf(KeptMaterials, name) >= 0) { bodySlots[i] = kept.Count; kept.Add(i); }
                else bodySlots[i] = -1;
            }
            parts.Add((body.GetComponent<MeshFilter>(), body, bodySlots));
            lod._near.Add(body);
            if (wheelHubs != null)
                foreach (var hub in wheelHubs)
                    foreach (var r in hub.GetComponentsInChildren<MeshRenderer>())
                    {
                        parts.Add((r.GetComponent<MeshFilter>(), r, null));
                        lod._near.Add(r);
                    }
            if (decor != null) { parts.Add((decor.GetComponent<MeshFilter>(), decor, null)); lod._near.Add(decor); }

            if (!FarMeshes.TryGetValue(key, out var far) || far.Mesh == null)
            {
                var mesh = Merge("Véhicule lointain " + key, root.worldToLocalMatrix, parts, kept.Count);
                if (mesh == null) return null;
                // Très loin : sommets regroupés. La palette (dernier sous-maillage) ne fond qu'à couleur égale ; peinture et vitres moyennent leurs coordonnées.
                FarMeshes[key] = far = new FarMesh { Mesh = mesh, Distant = MeshSimplify.Cluster(mesh, DistantCell, sub => sub == kept.Count), BodySlots = kept.ToArray() };
            }
            lod._mesh = far;
            var go = new GameObject("Véhicule lointain");
            go.transform.SetParent(root, false);
            lod._farFilter = go.AddComponent<MeshFilter>();
            lod._farFilter.sharedMesh = far.Mesh;
            lod._far = go.AddComponent<MeshRenderer>();
            var mats = new Material[far.BodySlots.Length + 1];
            mats[mats.Length - 1] = palette;
            lod._far.sharedMaterials = mats;
            lod._far.enabled = false;
            lod.SyncMaterials();
            return lod;
        }

        /// <summary>Reprend la peinture, le bandeau et les vitres de la carrosserie (à appeler quand la peinture du véhicule change).</summary>
        public void SyncMaterials()
        {
            var source = _body.sharedMaterials;
            var mats = _far.sharedMaterials;
            for (var i = 0; i < _mesh.BodySlots.Length; i++) mats[i] = source[Mathf.Min(_mesh.BodySlots[i], source.Length - 1)];
            _far.sharedMaterials = mats;
        }

        /// <summary>Passe au rendu unique (loin) ou revient aux pièces ; rend vrai si l'état a changé.</summary>
        public bool SetFar(bool far)
        {
            if (Far == far) return false;
            Far = far;
            foreach (var r in _near) if (r != null) r.enabled = !far;
            _far.enabled = far;
            if (!far && Distant) SetDistant(false); // de près, on repart du maillage complet : pas de version simplifiée gardée pour le prochain éloignement
            return true;
        }

        /// <summary>Maillage simplifié (très loin) ou complet pour le rendu unique.</summary>
        public void SetDistant(bool distant)
        {
            Distant = distant;
            _farFilter.sharedMesh = distant && _mesh.Distant != null ? _mesh.Distant : _mesh.Mesh;
        }

        /// <summary>Choisit l'état d'après la distance au carré à la caméra, avec une marge pour ne pas osciller à la limite.</summary>
        public void SetDistance(float sqrMeters)
        {
            if (Far) { if (sqrMeters < NearMeters * NearMeters) SetFar(false); }
            else if (sqrMeters > FarMeters * FarMeters) SetFar(true);
            if (!Far) return;
            var distant = Distant ? sqrMeters > DistantBackMeters * DistantBackMeters : sqrMeters > DistantMeters * DistantMeters;
            if (distant != Distant) SetDistant(distant);
        }

        /// <summary>
        /// Fusionne des pièces en un maillage exprimé dans le repère <paramref name="toLocal"/>. Les sous-maillages dont le rang visé
        /// (<c>slots</c>) est ≥ 0 gardent leurs coordonnées de texture et vont dans le sous-maillage de ce rang ; les autres vont dans le
        /// dernier sous-maillage, avec la case de palette de leur couleur. Rend null si une pièce n'est pas lisible.
        /// </summary>
        private static Mesh Merge(string name, Matrix4x4 toLocal, List<(MeshFilter f, MeshRenderer r, int[] slots)> parts, int keptCount)
        {
            var verts = new List<Vector3>(); var norms = new List<Vector3>(); var uvs = new List<Vector2>();
            var tris = new List<int>[keptCount + 1];
            for (var i = 0; i < tris.Length; i++) tris[i] = new List<int>();
            var map = new Dictionary<int, int>();
            foreach (var (f, r, slots) in parts)
            {
                if (f == null || f.sharedMesh == null) continue;
                var src = f.sharedMesh;
                if (!src.isReadable) return null;
                var m = toLocal * r.transform.localToWorldMatrix;
                var mn = m.inverse.transpose;
                var sv = src.vertices; var sn = src.normals; var su = src.uv;
                var mats = r.sharedMaterials;
                for (var sub = 0; sub < src.subMeshCount; sub++)
                {
                    var slot = slots != null && sub < slots.Length ? slots[sub] : -1;
                    var mat = mats.Length > 0 ? mats[Mathf.Min(sub, mats.Length - 1)] : null;
                    // Pièce déjà fusionnée sur la palette (décor) : ses coordonnées désignent déjà les bonnes cases, on les garde.
                    var alreadyPalette = slot < 0 && mat != null && PaletteAtlas.IsPalette(mat);
                    var paletteUv = slot < 0 && mat != null && mat.HasProperty("_BaseColor") ? PaletteAtlas.Uv(mat.GetColor("_BaseColor")) : PaletteAtlas.Uv(Color.grey);
                    var target = tris[slot < 0 ? keptCount : slot];
                    map.Clear();
                    foreach (var idx in src.GetTriangles(sub))
                    {
                        if (!map.TryGetValue(idx, out var n))
                        {
                            n = verts.Count; map[idx] = n;
                            verts.Add(m.MultiplyPoint3x4(sv[idx]));
                            norms.Add(sn.Length > idx ? mn.MultiplyVector(sn[idx]).normalized : Vector3.up);
                            uvs.Add(slot < 0 && !alreadyPalette ? paletteUv : su.Length > idx ? su[idx] : Vector2.zero);
                        }
                        target.Add(n);
                    }
                }
            }
            if (verts.Count == 0) return null;
            var mesh = new Mesh { name = name, indexFormat = verts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, subMeshCount = tris.Length };
            mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetUVs(0, uvs);
            for (var i = 0; i < tris.Length; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
