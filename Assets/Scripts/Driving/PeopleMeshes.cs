using System;
using System.Collections.Generic;
using TaxiKmer.Core.World;
using UnityEngine;

namespace TaxiKmer.Driving
{
    /// <summary>Une silhouette posée dans la scène : le corps (quatre matériaux) et les deux jambes qui se balancent.</summary>
    public sealed class PersonParts
    {
        public GameObject Root;
        public MeshFilter BodyFilter;
        public MeshRenderer Body;
        public Transform LegL, LegR;
        /// <summary>Bras qui pendent et se balancent à l'inverse des jambes (modèle Blender seulement ; null avec le repli procédural).</summary>
        public Transform ArmL, ArmR;
        public MeshFilter ArmFilterL, ArmFilterR;
        public MeshRenderer ArmRendererL, ArmRendererR;
        public Transform BodyTransform;
        /// <summary>Mollets (pivot au genou) et avant-bras (pivot au coude) : articulations de la marche.</summary>
        public Transform ShinL, ShinR, ForeL, ForeR;
        public MeshFilter ShinFilterL, ShinFilterR, ForeFilterL, ForeFilterR;
        public MeshRenderer ShinRendererL, ShinRendererR, ForeRendererL, ForeRendererR;
        public MeshFilter LegFilterL, LegFilterR;
        public MeshRenderer LegRendererL, LegRendererR;
        public float Phase;
        /// <summary>Vrai quand la silhouette est loin : bras et avant-bras ne sont plus dessinés (voir <see cref="PeopleMeshes.SetFar"/>).</summary>
        public bool Far;
    }

    /// <summary>
    /// Silhouettes humaines (Core/World/PersonBuilder) : maillages construits une fois par corpulence et tenue, partagés ;
    /// habillage aux couleurs voulues ; balancement des jambes en marche. Sert aux piétons, aux clients et aux mototaxis.
    /// </summary>
    public static class PeopleMeshes
    {
        private static readonly Dictionary<int, Mesh> Bodies = new Dictionary<int, Mesh>();
        private static readonly Dictionary<int, Mesh> Legs = new Dictionary<int, Mesh>();

        public static readonly Color[] Skins =
        {
            new Color(0.33f, 0.2f, 0.13f), new Color(0.27f, 0.16f, 0.1f), new Color(0.42f, 0.27f, 0.17f), new Color(0.22f, 0.13f, 0.09f),
        };

        public static readonly Color[] Bottoms =
        {
            new Color(0.12f, 0.16f, 0.3f), new Color(0.1f, 0.1f, 0.11f), new Color(0.55f, 0.48f, 0.35f), new Color(0.35f, 0.36f, 0.38f),
        };

        /// <summary>Tissus de pagne (couleurs vives).</summary>
        public static readonly Color[] Wax =
        {
            new Color(0.9f, 0.45f, 0.1f), new Color(0.1f, 0.5f, 0.6f), new Color(0.75f, 0.15f, 0.3f), new Color(0.95f, 0.8f, 0.2f),
        };

        public static readonly Color Hair = new Color(0.06f, 0.05f, 0.05f);

        public static int Outfit(int look) => PersonLook.Outfit(look);
        public static int Hairstyle(int look, int outfit) => PersonLook.Hairstyle(look, outfit);

        private static int Key(int corpulence, bool dress) => corpulence * 2 + (dress ? 1 : 0);

        // Modèles 3D (Blender, tools/art/blender/people.py) : Body_<corpulence>_<tenue>_<coiffure>, Leg_<corpulence>_<tenue>, Arm_<corpulence>_<tenue>_<côté>.
        private static bool s_modelsLoaded;
        private static readonly Dictionary<string, Mesh> ModelMeshes = new Dictionary<string, Mesh>();
        private static readonly Dictionary<string, string[]> ModelMaterials = new Dictionary<string, string[]>();

        private static void LoadModels()
        {
            if (s_modelsLoaded) return;
            s_modelsLoaded = true;
            var prefab = Resources.Load<GameObject>("Models/People/people");
            if (prefab == null) return;
            foreach (var mf in prefab.GetComponentsInChildren<MeshFilter>())
            {
                ModelMeshes[mf.name] = mf.sharedMesh;
                var mats = mf.GetComponent<MeshRenderer>().sharedMaterials;
                var names = new string[mats.Length];
                for (var i = 0; i < mats.Length; i++) names[i] = mats[i] != null ? mats[i].name : "";
                ModelMaterials[mf.name] = names;
            }
        }

        private static string ModelName(string kind, int corpulence, bool dress) => $"{kind}_{corpulence}_{(dress ? 1 : 0)}";

        /// <summary>Matériaux d'un maillage modélisé, dans l'ordre de ses sous-maillages (repérés par leur nom).</summary>
        private static Material[] ModelMats(string meshName, Material skin, Material top, Material bottom, Material dark, Material accent = null, Material eye = null)
        {
            var names = ModelMaterials[meshName];
            var r = new Material[names.Length];
            for (var i = 0; i < r.Length; i++) r[i] = names[i] == "Skin" ? skin : names[i] == "Top" ? top : names[i] == "Bottom" ? bottom : names[i] == "Accent" ? (accent ?? bottom) : names[i] == "Eye" ? (eye ?? skin) : dark;
            return r;
        }

        private static bool HasModel(string name) { LoadModels(); return ModelMeshes.ContainsKey(name); }
        private static string BodyName(int c, int outfit, int hair) => $"Body_{c}_{outfit}_{hair}";
        private static string LegName(int c, int outfit) => $"Leg_{c}_{outfit}";
        private static string ArmName(int c, int outfit, int side) => $"Arm_{c}_{outfit}_{side}";

        public static Mesh Body(int corpulence, bool dress)
        {
            LoadModels();
            if (ModelMeshes.TryGetValue(ModelName("Body", corpulence, dress), out var model)) return model;
            var k = Key(corpulence, dress);
            if (!Bodies.TryGetValue(k, out var m)) Bodies[k] = m = VehicleMeshes.ToMesh($"Silhouette {k}", PersonBuilder.Body(corpulence, dress), 4);
            return m;
        }

        public static Mesh Leg(int corpulence, bool dress)
        {
            LoadModels();
            if (ModelMeshes.TryGetValue(ModelName("Leg", corpulence, dress), out var model)) return model;
            var k = Key(corpulence, dress);
            if (!Legs.TryGetValue(k, out var m)) Legs[k] = m = VehicleMeshes.ToMesh($"Jambe {k}", PersonBuilder.Leg(corpulence, dress), 4);
            return m;
        }

        /// <summary>Construit une silhouette (corps et jambes) sous <paramref name="parent"/>, à l'origine, face à +z.</summary>
        /// <summary>Distance (m) au-delà de laquelle bras et avant-bras ne sont plus dessinés : à cette distance ils pèsent des appels de dessin pour quelques pixels.</summary>
        public const float FarMeters = 30f;

        /// <summary>Passe une silhouette en « loin » (bras et avant-bras cachés) ou la rétablit ; sans effet si l'état ne change pas.</summary>
        public static void SetFar(PersonParts p, bool far)
        {
            if (p.Far == far) return;
            p.Far = far;
            foreach (var r in new[] { p.ArmRendererL, p.ArmRendererR, p.ForeRendererL, p.ForeRendererR }) if (r != null) r.enabled = !far;
        }

        public static PersonParts Build(Transform parent, string name)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var p = new PersonParts { Root = root };
            var body = new GameObject("Corps");
            body.transform.SetParent(root.transform, false);
            p.BodyFilter = body.AddComponent<MeshFilter>();
            p.Body = body.AddComponent<MeshRenderer>();
            p.BodyTransform = body.transform;
            foreach (var left in new[] { true, false })
            {
                var arm = new GameObject(left ? "Bras gauche" : "Bras droit");
                arm.transform.SetParent(root.transform, false);
                var af = arm.AddComponent<MeshFilter>();
                var ar = arm.AddComponent<MeshRenderer>(); ar.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (left) { p.ArmL = arm.transform; p.ArmFilterL = af; p.ArmRendererL = ar; }
                else { p.ArmR = arm.transform; p.ArmFilterR = af; p.ArmRendererR = ar; }
                var fore = new GameObject("Avant-bras");
                fore.transform.SetParent(arm.transform, false);
                var ff = fore.AddComponent<MeshFilter>(); var fr = fore.AddComponent<MeshRenderer>(); fr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (left) { p.ForeL = fore.transform; p.ForeFilterL = ff; p.ForeRendererL = fr; }
                else { p.ForeR = fore.transform; p.ForeFilterR = ff; p.ForeRendererR = fr; }
                var leg = new GameObject(left ? "Jambe gauche" : "Jambe droite");
                leg.transform.SetParent(root.transform, false);
                leg.transform.localPosition = new Vector3(left ? -0.1f : 0.1f, PersonBuilder.HipHeight, 0f);
                var f = leg.AddComponent<MeshFilter>();
                var r = leg.AddComponent<MeshRenderer>();
                if (left) { p.LegL = leg.transform; p.LegFilterL = f; p.LegRendererL = r; }
                else { p.LegR = leg.transform; p.LegFilterR = f; p.LegRendererR = r; }
                var shin = new GameObject("Mollet");
                shin.transform.SetParent(leg.transform, false);
                shin.transform.localPosition = new Vector3(0f, -0.45f, 0f);
                var sf = shin.AddComponent<MeshFilter>(); var sr = shin.AddComponent<MeshRenderer>(); sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (left) { p.ShinL = shin.transform; p.ShinFilterL = sf; p.ShinRendererL = sr; }
                else { p.ShinR = shin.transform; p.ShinFilterR = sf; p.ShinRendererR = sr; }
            }
            return p;
        }

        /// <summary>Habille une silhouette d'après son « look » (tiré par la logique) : corpulence, tenue, coiffure, couleurs.</summary>
        public static void Dress(PersonParts p, int corpulence, int look, Color top, Func<Color, Material> material)
        {
            var outfit = Outfit(look);
            var hair = Hairstyle(look, outfit);
            var dress = outfit == 1;
            var skin = material(Skins[(look / 3) % Skins.Length]);
            var bottom = material(dress ? Wax[(look / 2) % Wax.Length] : Bottoms[(look / 5) % Bottoms.Length]);
            var mats = new[] { skin, material(top), bottom, material(Hair), material(Wax[(look / 3 + 1) % Wax.Length]), material(new Color(0.93f, 0.93f, 0.88f)) };
            var legX = corpulence == 2 ? 0.13f : corpulence == 0 ? 0.08f : 0.1f;
            p.LegL.localPosition = new Vector3(-legX, PersonBuilder.HipHeight, 0f);
            p.LegR.localPosition = new Vector3(legX, PersonBuilder.HipHeight, 0f);
            if (HasModel(BodyName(corpulence, outfit, hair)) && HasModel($"Thigh_{corpulence}_{outfit}"))
            {
                MeshRenderer[] none = null;
                void Set(MeshFilter f, MeshRenderer r, string name) { f.sharedMesh = ModelMeshes[name]; r.sharedMaterials = ModelMats(name, mats[0], mats[1], mats[2], mats[3], mats[4], mats[5]); }
                Set(p.BodyFilter, p.Body, BodyName(corpulence, outfit, hair));
                Set(p.LegFilterL, p.LegRendererL, $"Thigh_{corpulence}_{outfit}"); Set(p.LegFilterR, p.LegRendererR, $"Thigh_{corpulence}_{outfit}");
                Set(p.ShinFilterL, p.ShinRendererL, $"Shin_{corpulence}_{outfit}"); Set(p.ShinFilterR, p.ShinRendererR, $"Shin_{corpulence}_{outfit}");
                var wk = corpulence == 0 ? 0.82f : corpulence == 2 ? 1.32f : 1f;
                var shoulderX = 0.205f * wk;
                Set(p.ArmFilterL, p.ArmRendererL, ArmName(corpulence, outfit, 0)); Set(p.ArmFilterR, p.ArmRendererR, ArmName(corpulence, outfit, 1));
                Set(p.ForeFilterL, p.ForeRendererL, $"Fore_{corpulence}_{outfit}_0"); Set(p.ForeFilterR, p.ForeRendererR, $"Fore_{corpulence}_{outfit}_1");
                p.ArmL.localPosition = new Vector3(-shoulderX, PersonBuilder.HipHeight + 0.58f, 0f);
                p.ArmR.localPosition = new Vector3(shoulderX, PersonBuilder.HipHeight + 0.58f, 0f);
                p.ForeL.localPosition = new Vector3(-0.03f * wk, -0.28f, 0.02f);
                p.ForeR.localPosition = new Vector3(0.03f * wk, -0.28f, 0.02f);
                p.ArmL.gameObject.SetActive(true); p.ArmR.gameObject.SetActive(true);
                p.ShinL.gameObject.SetActive(true); p.ShinR.gameObject.SetActive(true);
                return;
            }
            // Repli : anciens modèles (Body_<c>_<robe>) ou silhouette procédurale ; les bras sont alors cuits dans le corps.
            p.ArmL.gameObject.SetActive(false); p.ArmR.gameObject.SetActive(false);
            p.ShinL.gameObject.SetActive(false); p.ShinR.gameObject.SetActive(false);
            p.BodyFilter.sharedMesh = Body(corpulence, dress);
            p.LegFilterL.sharedMesh = p.LegFilterR.sharedMesh = Leg(corpulence, dress);
            if (ModelMaterials.ContainsKey(ModelName("Body", corpulence, dress)))
            {
                p.Body.sharedMaterials = ModelMats(ModelName("Body", corpulence, dress), mats[0], mats[1], mats[2], mats[3], mats[4], mats[5]);
                p.LegRendererL.sharedMaterials = p.LegRendererR.sharedMaterials = ModelMats(ModelName("Leg", corpulence, dress), mats[0], mats[1], mats[2], mats[3], mats[4], mats[5]);
            }
            else
            {
                p.Body.sharedMaterials = mats;
                p.LegRendererL.sharedMaterials = p.LegRendererR.sharedMaterials = mats;
            }
        }

        /// <summary>
        /// Marche : cuisses qui balancent, genou de la jambe libre fléchi (jambe d'appui tendue), bras opposés aux jambes avec le coude
        /// qui plie quand le bras passe devant, buste qui pivote légèrement. À l'arrêt : tout droit.
        /// </summary>
        public static void Walk(PersonParts p, float metersMoved, float speed)
        {
            p.Phase += metersMoved * 4.2f;
            var a = PersonBuilder.Swing(p.Phase, speed, true);
            p.LegL.localRotation = Quaternion.Euler(a, 0f, 0f);
            p.LegR.localRotation = Quaternion.Euler(-a, 0f, 0f);
            if (p.ArmL == null || !p.ArmL.gameObject.activeSelf) return;
            var amp = Mathf.Min(28f, speed * 22f);
            var k = Mathf.Clamp01(amp / 10f);                      // 0 à l'arrêt, 1 en marche franche
            var c = Mathf.Cos(p.Phase); var sn = Mathf.Sin(p.Phase);
            p.ShinL.localRotation = Quaternion.Euler(k * 42f * Mathf.Max(0f, -c), 0f, 0f);
            p.ShinR.localRotation = Quaternion.Euler(k * 42f * Mathf.Max(0f, c), 0f, 0f);
            // Balancement naturel : environ 28° vers l'avant, 18° vers l'arrière, opposé à la jambe du même côté.
            var t = a / 28f;                                       // de -1 à 1, positif = jambe gauche en arrière = bras gauche en avant
            float Arm(float u) => -(u > 0f ? 28f : 18f) * u;
            p.ArmL.localRotation = Quaternion.Euler(Arm(t), 0f, 3f * k);
            p.ArmR.localRotation = Quaternion.Euler(Arm(-t), 0f, -3f * k);
            p.ForeL.localRotation = Quaternion.Euler(-k * (10f + 14f * Mathf.Max(0f, t)), 0f, 0f);   // coude légèrement fléchi, un peu plus en avant
            p.ForeR.localRotation = Quaternion.Euler(-k * (10f + 14f * Mathf.Max(0f, -t)), 0f, 0f);
            p.BodyTransform.localRotation = Quaternion.Euler(0f, -a * 0.25f, 0f);
        }
    }
}
