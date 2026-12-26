namespace TaxiKmer.Core.World
{
    /// <summary>Tenue et coiffure d'une personne, tirées de son « look » (entier fourni par la logique de jeu). Pure, testable.</summary>
    public static class PersonLook
    {
        public const int Outfits = 3, Hairstyles = 5;

        /// <summary>0 pantalon et chemise, 1 pagne ou robe, 2 boubou. Les passagers de moto (look % 3 == 1) n'ont jamais de pagne ni de boubou.</summary>
        public static int Outfit(int look)
        {
            look = look < 0 ? -look : look;
            return look % 3 == 0 ? 1 : (look % 3 == 2 && (look / 3) % 3 == 0 ? 2 : 0);
        }

        /// <summary>0 courts, 1 afro, 2 casquette, 3 ras, 4 foulard (le foulard va avec le pagne, la casquette jamais).</summary>
        public static int Hairstyle(int look, int outfit)
        {
            look = look < 0 ? -look : look;
            var h = (look / 4) % Hairstyles;
            if (h == 4 && outfit != 1) h = 0;
            if (h == 2 && outfit == 1) h = 1;
            return h;
        }
    }
}
