using System;
using System.Linq;
using NUnit.Framework;
using TaxiKmer.Core.Home;

namespace TaxiKmer.Core.Tests
{
    /// <summary>La soirée à la maison (demande de Kevin du 09/12) : repas, factures, forme, impayés et leurs conséquences.</summary>
    public class HomeEveningTests
    {
        /// <summary>Épargne simulée : chaque dépense la fait baisser.</summary>
        private sealed class Wallet
        {
            public int Savings;
            public int Spend(int amount) => Savings -= amount;
        }

        private static HomeEvening Family(HomeStateData state = null) => new HomeEvening(new EveningConfig(), state);

        [Test]
        public void Defaults_FamilyOfFour_NormalMeal_BillsAtWeekEnd()
        {
            var h = Family();
            Assert.AreEqual("famille", h.Family.id);
            Assert.AreEqual(4, h.People);
            Assert.AreEqual("normal", h.Ration.id);
            Assert.AreEqual(70, h.Forme);
            Assert.AreEqual(480, h.RationCost(h.Ration), "Repas normal : 120 FCFA × 4 personnes.");
            h.Begin(3);
            Assert.IsEmpty(h.Bills(), "Rien à payer en milieu de semaine.");
            Assert.AreEqual(4, h.Bills(all: true).Count, "Le portefeuille montre toutes les factures à venir.");
            Assert.AreEqual(7, h.Bills(all: true)[0].NextDueDay);
            h.Begin(7);
            var bills = h.Bills();
            CollectionAssert.AreEqual(new[] { "loyer", "electricite", "eau", "ecole" }, bills.Select(b => b.Id));
            Assert.AreEqual(600, bills.Single(b => b.Id == "ecole").DueTonight, "École : 300 FCFA par enfant.");
            Assert.AreEqual(2500 + 700 + 300 + 600, h.BillsTotal());
        }

        [Test]
        public void Pay_OnlyWithEnoughSavings_ClearsTheBill()
        {
            var h = Family();
            h.Begin(7);
            Assert.IsFalse(h.CanPay("loyer", 2499));
            Assert.AreEqual(0, h.Pay("loyer", 2499), "Pas assez : rien payé.");
            Assert.AreEqual(2500, h.Pay("loyer", 5000));
            Assert.IsTrue(h.PaidTonight("loyer"));
            Assert.IsFalse(h.Bills().Any(b => b.Id == "loyer"), "Payé : il disparaît de la liste du soir.");
            Assert.AreEqual(0, h.Pay("loyer", 5000), "Pas deux fois.");
            Assert.AreEqual(0, h.Pay("inconnue", 5000));
        }

        [Test]
        public void Rations_CostAndForme()
        {
            var w = new Wallet { Savings = 10000 };
            var h = Family();
            h.Begin(1);
            Assert.IsTrue(h.ChooseRation("bien"));
            Assert.IsFalse(h.ChooseRation("festin"));
            var night = h.Sleep(w.Savings, w.Spend, new Random(1));
            Assert.AreEqual(1000, night.FoodCost);
            Assert.AreEqual(9000, w.Savings);
            Assert.AreEqual(76, h.Forme);

            h.Begin(2);
            h.ChooseRation("rationner");
            h.Sleep(w.Savings, w.Spend, new Random(1));
            Assert.AreEqual(9000 - 240, w.Savings);
            Assert.AreEqual(72, h.Forme);
        }

        [Test]
        public void NotEnoughMoney_EatsWhatItCanAfford()
        {
            var w = new Wallet { Savings = 300 };
            var h = Family();
            h.Begin(1);
            h.ChooseRation("bien");
            var night = h.Sleep(w.Savings, w.Spend, new Random(1));
            Assert.AreEqual(240, night.FoodCost, "Avec 300 FCFA : on rationne.");
            Assert.AreEqual(60, w.Savings);
            StringAssert.Contains("rationner", night.Messages[0]);
            Assert.AreEqual("bien", h.Ration.id, "Le choix du joueur reste le même pour le soir suivant.");

            var broke = new Wallet { Savings = -500 };
            h.Begin(2);
            night = h.Sleep(broke.Savings, broke.Spend, new Random(1));
            Assert.AreEqual(0, night.FoodCost, "Épargne à zéro ou négative : on ne mange pas.");
            Assert.AreEqual(-500, broke.Savings);
            Assert.AreEqual(70 - 4 - 12, h.Forme);
        }

        [Test]
        public void UnpaidBills_PileUp_ThenTheLightsGoOut_PayingRestoresThem()
        {
            var w = new Wallet { Savings = 100000 };
            var h = Family();
            h.ChooseRation("sauter"); // ne coûte rien : on ne regarde que les factures
            h.Begin(7);
            var night = h.Sleep(w.Savings, w.Spend, new Random(1));
            Assert.IsEmpty(night.Messages, "Un impayé : pas encore de coupure.");
            h.Begin(14);
            var elec = h.Bills().Single(b => b.Id == "electricite");
            Assert.AreEqual(700, elec.Arrears);
            Assert.AreEqual(700, elec.DueTonight);
            Assert.IsTrue(elec.LastWarning, "Encore un impayé et c'est la coupure.");
            night = h.Sleep(w.Savings, w.Spend, new Random(1));
            Assert.IsTrue(night.Messages.Any(m => m.Contains("courant est coupé")));
            Assert.IsTrue(night.Messages.Any(m => m.Contains("plus d'eau")));
            Assert.IsFalse(night.Evicted);

            h.Begin(15);
            Assert.IsTrue(h.Bills().Single(b => b.Id == "electricite").ConsequenceActive);
            Assert.AreEqual(1400, h.Pay("electricite", w.Savings), "On paie les deux factures en retard d'un coup.");
            Assert.IsFalse(h.Bills(all: true).Single(b => b.Id == "electricite").ConsequenceActive, "Courant rétabli.");
        }

        [Test]
        public void ThreeUnpaidRents_Eviction_EndsTheCareer()
        {
            var w = new Wallet { Savings = 0 };
            var h = Family();
            h.ChooseRation("sauter");
            NightResult night = null;
            foreach (var day in new[] { 7, 14, 21 })
            {
                h.Begin(day);
                night = h.Sleep(w.Savings, w.Spend, new Random(5));
            }
            Assert.IsTrue(night.Evicted);
            Assert.IsTrue(h.Evicted);
            Assert.IsTrue(night.Messages.Any(m => m.Contains("dehors")));
            Assert.IsTrue(h.Snapshot().evicted);
        }

        [Test]
        public void WeakFamily_FallsSick_CareIsPaidEvenOnCredit()
        {
            var w = new Wallet { Savings = 0 };
            var h = Family(new HomeStateData { forme = 20 });
            var cfg = h.Config;
            cfg.sickness.chanceWhenWeak = 1f;
            h.Begin(1);
            var night = h.Sleep(w.Savings, w.Spend, new Random(1));
            Assert.AreEqual(2500, night.CareCost);
            Assert.AreEqual(-2500, w.Savings, "Les soins se paient, même à crédit.");
            Assert.AreEqual(20 - 12 + 5, h.Forme);

            var healthy = Family();
            healthy.Config.sickness.chanceWhenWeak = 1f;
            healthy.Begin(1);
            Assert.AreEqual(0, healthy.Sleep(10000, s => 10000 - s, new Random(1)).CareCost, "Famille en forme : pas de maladie.");
        }

        [Test]
        public void Forme_StaysBetween0And100_Labels()
        {
            var h = Family(new HomeStateData { forme = 98 });
            h.ChooseRation("bien");
            h.Begin(1);
            h.Sleep(10000, s => 10000 - s, new Random(1));
            Assert.AreEqual(100, h.Forme);
            Assert.AreEqual("En forme", HomeEvening.FormeLabel(100));
            Assert.AreEqual("Fatiguée", HomeEvening.FormeLabel(50));
            Assert.AreEqual("Mal en point", HomeEvening.FormeLabel(10));
        }

        [Test]
        public void Texts_BillStatus_WalletLine()
        {
            var h = Family(new HomeStateData { bills = new[] { new BillStateData { id = "electricite", owed = 1400, missed = 2, consequence = true } } });
            Assert.AreEqual("Épargne : 3 000 FCFA · factures dans 4 j · 1 400 FCFA d'impayés · famille en forme", h.WalletLine(3000, 3));
            Assert.AreEqual("Épargne : 3 000 FCFA · factures ce soir · 1 400 FCFA d'impayés · famille en forme", h.WalletLine(3000, 7));
            h.Begin(7);
            var bills = h.Bills();
            Assert.AreEqual("Courant coupé", h.BillStatus(bills.Single(b => b.Id == "electricite")));
            Assert.AreEqual("À payer ce soir", h.BillStatus(bills.Single(b => b.Id == "loyer")));
            var late = Family(new HomeStateData { bills = new[] { new BillStateData { id = "loyer", owed = 5000, missed = 2 } } });
            late.Begin(21);
            Assert.AreEqual("Dernier avertissement du bailleur", late.BillStatus(late.Bills().Single(b => b.Id == "loyer")));
            late.Begin(22);
            Assert.AreEqual("Dont 5 000 FCFA en retard", late.BillStatus(late.Bills().Single(b => b.Id == "loyer")));
        }

        [Test]
        public void Snapshot_KeepsOnlyWhatMatters_UnknownBillsIgnored()
        {
            var h = Family(new HomeStateData
            {
                family = "inconnue", forme = 150,
                bills = new[] { new BillStateData { id = "loyer", owed = 2500, missed = 1 }, new BillStateData { id = "gaz", owed = 900, missed = 1 } },
            });
            Assert.AreEqual("famille", h.Family.id, "Famille inconnue : celle du départ.");
            Assert.AreEqual(100, h.Forme);
            var snap = h.Snapshot();
            Assert.AreEqual(1, snap.bills.Length);
            Assert.AreEqual("loyer", snap.bills[0].id);
        }
    }
}
