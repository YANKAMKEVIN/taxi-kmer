using System.Collections;
using System.Text;
using NUnit.Framework;
using TaxiKmer.Driving;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace TaxiKmer.PlayModeTests
{
    /// <summary>Le couloir de l'autopilote (voie de droite de l'itinéraire) est libre de tout collisionneur de décor.</summary>
    public class CorridorPlayTests
    {
        [UnityTest, Timeout(300000)]
        public IEnumerator RouteCorridor_HasNoSceneryCollider()
        {
            SaveService.DirectoryForTests = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "taxikmer-corridor-" + System.Guid.NewGuid());
            StreetView.TitleDone = true;
            SceneManager.LoadScene("Monde");
            yield return null;
            yield return new WaitForSeconds(3f);
            var street = Object.FindFirstObjectByType<StreetView>();
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var xz = (float[])typeof(StreetView).GetField("_xz", flags).GetValue(street);
            var cum = (float[])typeof(StreetView).GetField("_cum", flags).GetValue(street);
            var length = cum[cum.Length - 1];
            var bad = new StringBuilder();
            var count = 0;
            for (var d = 0f; d < length; d += 2f)
            {
                TaxiKmer.Core.World.WorldGeometry.SampleAlong(xz, cum, d, out var px, out var pz, out var dx, out var dz);
                var centre = new Vector3(px + dz * 1.8f, 1.0f, pz - dx * 1.8f); // voie de droite
                var rot = Quaternion.LookRotation(new Vector3(dx, 0f, dz));
                foreach (var h in Physics.OverlapBox(centre, new Vector3(0.9f, 0.4f, 1.2f), rot))
                {
                    if (h.isTrigger || h.GetComponentInParent<TaxiCar>() != null || h.GetComponentInParent<TrafficView>() != null) continue;
                    if (++count <= 10) bad.AppendLine($"à {d:F0} m : {h.name} ({h.transform.parent?.name})");
                }
            }
            SaveService.DirectoryForTests = null;
            StreetView.TitleDone = false;
            Assert.AreEqual(0, count, "Collisionneurs de décor dans la voie de droite :\n" + bad);
        }
    }
}
