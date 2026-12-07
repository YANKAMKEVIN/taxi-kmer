using System.Linq;
using NUnit.Framework;
using TaxiKmer.Core.World;

namespace TaxiKmer.Core.Tests
{
    public class CityStyleTests
    {
        private static readonly float[] Square = { 0, 0, 10, 0, 10, 8, 0, 8 };

        [Test]
        public void Style_IsReproducible_AndTallerNearTheRoute()
        {
            var c = new CityStyleConfig();
            Assert.AreEqual(CityStyle.For(c, 42, 4, 10f).Levels, CityStyle.For(c, 42, 4, 10f).Levels, "Même bâtiment, même style");
            var near = Enumerable.Range(0, 400).Average(i => CityStyle.For(c, i, 4, 10f).Levels);
            var far = Enumerable.Range(0, 400).Average(i => CityStyle.For(c, i, 4, 500f).Levels);
            Assert.Greater(near, far + 0.8f, "Immeubles le long de la route, maisons basses plus loin");
            Assert.IsTrue(Enumerable.Range(0, 400).All(i => !CityStyle.For(c, i, 4, 500f).Detailed), "Pas de détails loin de la route");
            Assert.IsTrue(Enumerable.Range(0, 400).All(i => !CityStyle.For(c, i, 4, 500f).Shop), "Boutiques seulement près de la route");
        }

        [Test]
        public void Pick_FollowsWeights()
        {
            Assert.AreEqual(0, CityStyle.Pick(new[] { 1f, 1f }, 0.2));
            Assert.AreEqual(1, CityStyle.Pick(new[] { 1f, 1f }, 0.7));
            Assert.AreEqual(1, CityStyle.Pick(new[] { 0f, 1f }, 0.0));
            Assert.AreEqual(0, CityStyle.Pick(new float[0], 0.5));
        }

        [Test]
        public void Facade_ShopFacingTheRoad_GetsShuttersAndSign_AndEveryVertexHasUv()
        {
            var c = new CityStyleConfig();
            var s = new BuildingStyle { Levels = 2, Wall = 3, Roof = RoofKind.Concrete, Shop = true, Detailed = true, Window = 5, Sign = 7, Door = 12 };
            var set = new MeshSet();
            FacadeBuilder.Build(set, Square, s, c, (x, z, nx, nz) => nz < -0.5f); // la route est au sud (z négatif)
            Assert.Greater(set[CitySlot.Wall0 + 3].TriangleCount, 0, "Murs dans la variante tirée");
            Assert.Greater(set[CitySlot.Signs].TriangleCount, 0, "Une enseigne côté route");
            Assert.AreEqual(2, set[CitySlot.Signs].TriangleCount, "Une seule enseigne par boutique");
            Assert.Greater(set[CitySlot.Windows].TriangleCount, 4, "Fenêtres, rideaux, porte");
            Assert.Greater(set[CitySlot.RoofConcrete].TriangleCount, 0, "Dalle béton");
            foreach (var kv in set.Slots) Assert.AreEqual(kv.Value.Vertices.Count, kv.Value.Uvs.Count, $"UV pour chaque sommet ({kv.Key})");
            var top = set[CitySlot.Wall0 + 3].Vertices.Max(v => v.Y);
            Assert.AreEqual(2 * c.levelHeight + c.parapetHeight, top, 1e-4f, "Murs jusqu'à l'acrotère");
        }

        [Test]
        public void Facade_TinGable_OnFourCorners_RidgeAboveWalls_FarBuildingsPlain()
        {
            var c = new CityStyleConfig();
            var s = new BuildingStyle { Levels = 1, Roof = RoofKind.TinGable, Rust = true, Detailed = false };
            var set = new MeshSet();
            FacadeBuilder.Build(set, Square, s, c, (x, z, nx, nz) => true);
            var roof = set[CitySlot.RoofRust];
            Assert.AreEqual(4, roof.TriangleCount, "Deux pans de deux triangles");
            Assert.AreEqual(c.levelHeight + c.ridgeHeight, roof.Vertices.Max(v => v.Y), 1e-4f, "Faîte au-dessus des murs");
            Assert.AreEqual(0, set[CitySlot.Windows].TriangleCount, "Pas de fenêtres hors du rayon de détail");
        }
    
        [Test]
        public void Style_PhotoFacade_MatchesLevels_OnlyNearTheRoute()
        {
            var c = new CityStyleConfig();
            var near = Enumerable.Range(0, 400).Select(i => CityStyle.For(c, i, 4, 10f)).ToList();
            Assert.Greater(near.Count(s => s.HasFacade), 200, "La plupart des bâtiments près de la route ont une façade photo");
            Assert.IsTrue(near.Where(s => s.HasFacade).All(s => c.facadeLevels[s.Facade] == s.Levels), "Image au bon nombre de niveaux");
            Assert.IsTrue(Enumerable.Range(0, 400).All(i => !CityStyle.For(c, i, 4, 500f).HasFacade), "Rien loin de la route");
            Assert.AreEqual(-1, CityStyle.FacadeFor(c, 7, 3), "Aucune image de R+6");
            Assert.IsFalse(near.Any(s => s.HasFacade && c.facadeLevels[s.Facade] == 0), "Le mur de clôture n'est jamais tiré pour un immeuble");
        }

        [Test]
        public void Facade_Photo_OnTheRouteWallOnly_UvsInsideItsCell()
        {
            var c = new CityStyleConfig();
            var s = new BuildingStyle { Levels = 3, Roof = RoofKind.Concrete, Shop = true, Detailed = true, HasFacade = true, Facade = 1 };
            var set = new MeshSet();
            FacadeBuilder.Build(set, Square, s, c, (x, z, nx, nz) => nz < -0.5f); // la route est au sud
            var photo = set[CitySlot.Facades];
            Assert.AreEqual(2, photo.TriangleCount, "Une image sur le mur sud (10 m)");
            Assert.IsTrue(photo.Vertices.All(v => v.Z < 0f), "Devant le mur côté route");
            Assert.AreEqual(3 * c.levelHeight + c.parapetHeight, photo.Vertices.Max(v => v.Y), 1e-4f, "Sur toute la hauteur");
            Assert.AreEqual(0, set[CitySlot.Signs].TriangleCount, "La photo remplace la devanture dessinée");
            // Case 1 : deuxième colonne (sur quatre), rangée du haut.
            Assert.IsTrue(photo.Uvs.All(uv => uv.U > 0.25f && uv.U < 0.5f && uv.V > 0.8f && uv.V < 1f), "Dans sa case de l'atlas");
            Assert.Greater(set[CitySlot.Windows].TriangleCount, 0, "Fenêtres dessinées sur les autres murs");
        }

        [Test]
        public void PhotoQuads_RepeatOnWideWalls_CropOnNarrowOnes()
        {
            var c = new CityStyleConfig();
            var wide = new MeshData();
            FacadeBuilder.PhotoQuads(wide, 0f, 0f, 1f, 0f, 36f, 0f, 6f, 0f, -1f, 0, c);
            Assert.AreEqual(6, wide.TriangleCount, "36 m de mur, image de 12 m : trois fois");
            var narrow = new MeshData();
            FacadeBuilder.PhotoQuads(narrow, 0f, 0f, 1f, 0f, 3f, 0f, 3f, 0f, -1f, 0, c);
            var span = narrow.Uvs.Max(uv => uv.U) - narrow.Uvs.Min(uv => uv.U);
            Assert.AreEqual(0.125f, span, 0.01f, "3 m sur 6 : la moitié centrale de l'image (case d'un quart de largeur d'atlas)");
            Assert.AreEqual(3, FacadeBuilder.NextSameHeight(c, 2, 1), "Après la maison en tôle (1 niveau), le call-box");
            Assert.AreEqual(17, FacadeBuilder.NextSameHeight(c, 2, 4), "Cinquième façade d'un niveau : le vulcanisateur");
            Assert.AreEqual(2, FacadeBuilder.NextSameHeight(c, 2, 6), "Six façades d'un niveau : on revient à la première");
            Assert.AreEqual(9, FacadeBuilder.NextSameHeight(c, 1, 1), "R+3 : l'autre immeuble de quatre niveaux");
            var row = new MeshData();
            FacadeBuilder.PhotoQuads(row, 0f, 0f, 1f, 0f, 18f, 0f, 3f, 0f, -1f, 2, c, true);
            // Premier sommet de chaque image (bas gauche) : sa case de l'atlas.
            var cells = Enumerable.Range(0, row.Uvs.Count / 4).Select(q => row.Uvs[q * 4])
                .Select(uv => (int)(uv.U * c.facadeColumns) + c.facadeColumns * (int)((1f - uv.V) * c.facadeRows)).ToList();
            CollectionAssert.AreEqual(new[] { 2, 3, 5 }, cells, "Trois façades d'un niveau côte à côte, pas trois fois la même");
            var none = new MeshData();
            FacadeBuilder.PhotoQuads(none, 0f, 0f, 1f, 0f, 3f, 0f, 3f, 0f, -1f, 99, c);
            Assert.AreEqual(0, none.TriangleCount, "Case hors de l'atlas ignorée");
        }
    }
}
