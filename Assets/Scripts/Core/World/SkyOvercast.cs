namespace TaxiKmer.Core.World
{
    /// <summary>Couvert du ciel (0 = dégagé, 1 = pluie) : posé par la pluie (Driving), lu par la lumière du jour (Rendering).</summary>
    public static class SkyOvercast
    {
        public static float Level;
    }
}

namespace TaxiKmer.Core.World
{
    /// <summary>Interrupteur de comparaison : coupe étalonnage, bloom, vignette et occlusion ambiante (captures « sans post-traitement »).</summary>
    public static class PostFxSwitch
    {
        public static bool Off;
    }
}
