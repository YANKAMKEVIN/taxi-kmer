using System.Collections.Generic;
using UnityEngine;

namespace TaxiKmer.World
{
    /// <summary>
    /// Range chaque variante de shader dans sa propre file de rendu. URP trie les objets opaques d'une même file par distance :
    /// des variantes mêlées (crépi texturé, couleurs à plat, objets scannés, tissu) s'y entrecroisent et forcent un changement
    /// de passe presque à chaque objet (lot 13 : 60 changements par image contre 10 avant les lots visuels). Une file par
    /// variante les dessine à la suite : un changement par variante. L'ordre entre variantes ne change rien à l'image (opaque,
    /// test de profondeur) ; pour les décalques, chaque réglage de décalage de profondeur a sa file.
    /// </summary>
    public static class RenderOrder
    {
        public const int Textured = 2000, Flat = 2001, Scanned = 2002, Cloth = 2003, OtherLit = 2004;
        public const int DecalFlush = 2998, DecalLifted = 2999, Birds = 2995;

        private static readonly HashSet<int> Done = new HashSet<int>();
        private static readonly List<Material> Buffer = new List<Material>();

        /// <summary>File de la variante de ce matériau ; -1 : on n'y touche pas (ciel, particules, transparents hors décalques).</summary>
        public static int QueueFor(Material m)
        {
            if (m == null || m.shader == null) return -1;
            switch (m.shader.name)
            {
                case "Universal Render Pipeline/Lit":
                    if (m.renderQueue < 2000 || m.renderQueue > OtherLit) return -1; // découpé ou transparent : file d'origine
                    var normal = m.IsKeywordEnabled("_NORMALMAP");
                    var mask = m.IsKeywordEnabled("_METALLICSPECGLOSSMAP");
                    var other = m.IsKeywordEnabled("_EMISSION") || m.IsKeywordEnabled("_ALPHATEST_ON") || m.IsKeywordEnabled("_OCCLUSIONMAP");
                    if (other) return OtherLit;
                    return normal && mask ? Textured : normal ? Scanned : mask ? OtherLit : Flat;
                case "TaxiKmer/Cloth":
                    return Cloth;
                case "TaxiKmer/Decal":
                    return Mathf.Approximately(m.GetFloat("_OffF"), 0f) && Mathf.Approximately(m.GetFloat("_OffU"), 0f) ? DecalFlush : DecalLifted;
                default:
                    return -1;
            }
        }

        public static Material Apply(Material m)
        {
            if (m == null || !Done.Add(m.GetInstanceID())) return m;
            Stamp(m);
            return m;
        }

        /// <summary>
        /// Écrit la file si elle diffère ; vrai si le matériau a changé. Les matériaux enregistrés du projet sont déjà rangés
        /// (outil d'éditeur RenderOrderSetup) : en jeu, seuls ceux créés par le code changent. Pour URP/Lit, la file passe aussi
        /// par _QueueOffset, que l'éditeur relit pour recalculer la file quand il valide le matériau.
        /// </summary>
        public static bool Stamp(Material m)
        {
            var q = QueueFor(m);
            if (q < 0 || m.renderQueue == q) return false;
            if (m.shader.name == "Universal Render Pipeline/Lit" && m.HasProperty("_QueueOffset")) m.SetFloat("_QueueOffset", q - 2000);
            m.renderQueue = q;
            return true;
        }

        /// <summary>Tous les matériaux portés sous cette racine (monde construit, véhicule ou personnage créé).</summary>
        public static void ApplyUnder(GameObject root)
        {
            if (root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                r.GetSharedMaterials(Buffer);
                foreach (var m in Buffer) Apply(m);
            }
            Buffer.Clear();
        }

        /// <summary>Toute la scène : à appeler une fois le monde et le trafic créés.</summary>
        public static void ApplyToScene()
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                r.GetSharedMaterials(Buffer);
                foreach (var m in Buffer) Apply(m);
            }
            Buffer.Clear();
        }
    }
}
