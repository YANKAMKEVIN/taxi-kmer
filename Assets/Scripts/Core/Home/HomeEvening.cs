using System;
using System.Collections.Generic;

namespace TaxiKmer.Core.Home
{
    /// <summary>Un repas du soir possible : coût par personne du foyer et effet sur la forme de la famille.</summary>
    [Serializable]
    public class RationData
    {
        public string id = "";
        public string label = "";
        /// <summary>Coût par personne du foyer (FCFA).</summary>
        public int costPerPerson;
        /// <summary>Variation de la forme de la famille (points, sur 100).</summary>
        public int forme;
    }

    /// <summary>Une facture du foyer (loyer, électricité, eau, école) et ce qui arrive quand on ne la paie pas.</summary>
    [Serializable]
    public class BillData
    {
        public string id = "";
        public string label = "";
        public int amount;
        /// <summary>Due tous les … jours, le soir du jour multiple (7 = chaque fin de semaine).</summary>
        public int everyDays = 7;
        /// <summary>Par enfant (montant × nombre d'enfants).</summary>
        public bool perChild;
        /// <summary>Échéances impayées avant la conséquence (0 = aucune conséquence).</summary>
        public int missedBeforeConsequence;
        /// <summary>Conséquence : « coupure » (électricité, eau), « ecole » (enfants renvoyés), « expulsion » (fin de partie).</summary>
        public string consequence = "";
        /// <summary>Message quand la conséquence arrive.</summary>
        public string consequenceText = "";
        /// <summary>Forme perdue chaque soir tant que la conséquence dure (coupure, enfants à la maison).</summary>
        public int formePerEvening;
    }

    /// <summary>Une situation familiale : adultes, enfants, factures.</summary>
    [Serializable]
    public class FamilyData
    {
        public string id = "";
        public string name = "";
        public int adults = 1;
        public int children;
        public BillData[] bills = Array.Empty<BillData>();
    }

    /// <summary>Maladie quand la famille est affaiblie (mal nourrie, sans eau ni lumière).</summary>
    [Serializable]
    public class SicknessData
    {
        /// <summary>Chance par soir quand la forme est sous <see cref="EveningConfig.formeWeak"/>.</summary>
        public float chanceWhenWeak = 0.3f;
        public int cost = 2500;
        public string text = "Un enfant est tombé malade : dispensaire et médicaments.";
        /// <summary>Forme regagnée après les soins.</summary>
        public int formeAfterCare = 5;
    }

    /// <summary>
    /// La soirée à la maison (jalon 7, demandé par Kevin le 09/12 : rationner, payer les factures, l'électricité, gérer
    /// ses dépenses ; données : Assets/Resources/Data/evening.json). Montants et conséquences : valeurs par défaut de
    /// Claude, à valider par Kevin (docs/tech/jalon-07.md).
    /// </summary>
    [Serializable]
    public class EveningConfig
    {
        public bool enabled = true;
        public string startFamily = "famille";
        public FamilyData[] families =
        {
            new FamilyData
            {
                id = "famille", name = "En couple, deux enfants", adults = 2, children = 2,
                bills = new[]
                {
                    new BillData
                    {
                        id = "loyer", label = "Loyer", amount = 2500, everyDays = 7, missedBeforeConsequence = 3, consequence = "expulsion",
                        consequenceText = "Trois loyers impayés : le bailleur vous met dehors. La famille repart au village.",
                    },
                    new BillData
                    {
                        id = "electricite", label = "Électricité", amount = 700, everyDays = 7, missedBeforeConsequence = 2, consequence = "coupure",
                        consequenceText = "Deux factures impayées : le courant est coupé à la maison.", formePerEvening = 3,
                    },
                    new BillData
                    {
                        id = "eau", label = "Eau", amount = 300, everyDays = 7, missedBeforeConsequence = 2, consequence = "coupure",
                        consequenceText = "Deux factures impayées : plus d'eau au robinet, il faut aller à la borne fontaine.", formePerEvening = 2,
                    },
                    new BillData
                    {
                        id = "ecole", label = "École des enfants", amount = 300, everyDays = 7, perChild = true, missedBeforeConsequence = 3, consequence = "ecole",
                        consequenceText = "Trois semaines impayées : les enfants sont renvoyés de l'école.", formePerEvening = 3,
                    },
                },
            },
            new FamilyData
            {
                id = "celibataire", name = "Célibataire", adults = 1, children = 0,
                bills = new[]
                {
                    new BillData
                    {
                        id = "loyer", label = "Loyer", amount = 1500, everyDays = 7, missedBeforeConsequence = 3, consequence = "expulsion",
                        consequenceText = "Trois loyers impayés : le bailleur te met dehors. Tu repars au village.",
                    },
                    new BillData
                    {
                        id = "electricite", label = "Électricité", amount = 400, everyDays = 7, missedBeforeConsequence = 2, consequence = "coupure",
                        consequenceText = "Deux factures impayées : le courant est coupé.", formePerEvening = 2,
                    },
                    new BillData
                    {
                        id = "eau", label = "Eau", amount = 200, everyDays = 7, missedBeforeConsequence = 2, consequence = "coupure",
                        consequenceText = "Deux factures impayées : plus d'eau au robinet.", formePerEvening = 2,
                    },
                },
            },
        };
        public RationData[] rations =
        {
            new RationData { id = "bien", label = "Bien manger", costPerPerson = 250, forme = 6 },
            new RationData { id = "normal", label = "Repas normal", costPerPerson = 120, forme = 2 },
            new RationData { id = "rationner", label = "Rationner", costPerPerson = 60, forme = -4 },
            new RationData { id = "sauter", label = "Sauter le repas", costPerPerson = 0, forme = -12 },
        };
        public string defaultRation = "normal";
        public int formeStart = 70;
        /// <summary>Sous ce seuil, la famille est affaiblie : la maladie guette.</summary>
        public int formeWeak = 30;
        public SicknessData sickness = new SicknessData();
    }

    /// <summary>Une facture à l'écran du soir : due ce soir et/ou en retard.</summary>
    public struct BillDue
    {
        public string Id;
        public string Label;
        /// <summary>Montant de l'échéance de ce soir (0 si rien n'est dû ce soir).</summary>
        public int DueTonight;
        /// <summary>Impayés des échéances précédentes.</summary>
        public int Arrears;
        /// <summary>Échéances impayées (avant ce soir).</summary>
        public int Missed;
        public int Total => DueTonight + Arrears;
        /// <summary>La conséquence (coupure, enfants renvoyés) est en cours.</summary>
        public bool ConsequenceActive;
        /// <summary>Encore un impayé et la conséquence tombe.</summary>
        public bool LastWarning;
        /// <summary>Prochaine échéance (jour), pour le portefeuille.</summary>
        public int NextDueDay;
    }

    /// <summary>Ce que la nuit a changé.</summary>
    public sealed class NightResult
    {
        public int FoodCost;
        public int CareCost;
        public int FormeBefore, FormeAfter;
        /// <summary>Expulsé : la partie s'arrête (comme un renvoi).</summary>
        public bool Evicted;
        public readonly List<string> Messages = new List<string>();
    }

    /// <summary>État de la maison d'un soir à l'autre (sauvegardé).</summary>
    [Serializable]
    public class HomeStateData
    {
        public string family = "";
        /// <summary>-1 = pas encore commencée (forme de départ).</summary>
        public int forme = -1;
        public BillStateData[] bills = Array.Empty<BillStateData>();
        public string lastRation = "";
        public bool evicted;
    }

    [Serializable]
    public class BillStateData
    {
        public string id = "";
        public int owed;
        public int missed;
        public bool consequence;
    }

    /// <summary>
    /// La soirée à la maison, logique pure : factures dues et impayées, repas choisi, nuit (forme, conséquences,
    /// maladie). L'argent vient de l'épargne du chauffeur (<see cref="Career.DriverCareer"/>), passée en paramètre.
    /// </summary>
    public sealed class HomeEvening
    {
        private readonly EveningConfig _config;
        private readonly Dictionary<string, BillStateData> _bills = new Dictionary<string, BillStateData>();
        private readonly HashSet<string> _paidTonight = new HashSet<string>();

        public FamilyData Family { get; }
        /// <summary>Forme de la famille (0 à 100).</summary>
        public int Forme { get; private set; }
        public RationData Ration { get; private set; }
        public bool Evicted { get; private set; }
        /// <summary>Soir en cours (jour qui vient de se terminer).</summary>
        public int Day { get; private set; }
        public EveningConfig Config => _config;

        public HomeEvening(EveningConfig config, HomeStateData state = null)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            Family = FindFamily(state != null && !string.IsNullOrEmpty(state.family) ? state.family : config.startFamily)
                ?? FindFamily(config.startFamily)
                ?? throw new ArgumentException($"Famille inconnue : {config.startFamily}");
            Forme = state != null && state.forme >= 0 ? Clamp(state.forme) : Clamp(config.formeStart);
            Evicted = state != null && state.evicted;
            if (state?.bills != null)
                foreach (var b in state.bills)
                    if (b != null && FindBill(b.id) != null)
                        _bills[b.id] = new BillStateData { id = b.id, owed = Math.Max(0, b.owed), missed = Math.Max(0, b.missed), consequence = b.consequence };
            Ration = FindRation(state != null && !string.IsNullOrEmpty(state.lastRation) ? state.lastRation : config.defaultRation)
                ?? FindRation(config.defaultRation) ?? (config.rations.Length > 0 ? config.rations[0] : new RationData());
        }

        private static int Clamp(int forme) => Math.Max(0, Math.Min(100, forme));

        private FamilyData FindFamily(string id)
        {
            foreach (var f in _config.families ?? Array.Empty<FamilyData>()) if (f != null && f.id == id) return f;
            return null;
        }

        private BillData FindBill(string id)
        {
            foreach (var b in Family?.bills ?? Array.Empty<BillData>()) if (b.id == id) return b;
            return null;
        }

        public RationData FindRation(string id)
        {
            foreach (var r in _config.rations ?? Array.Empty<RationData>()) if (r.id == id) return r;
            return null;
        }

        public int People => Math.Max(1, Family.adults + Family.children);

        public int RationCost(RationData r) => r == null ? 0 : Math.Max(0, r.costPerPerson) * People;

        /// <summary>Montant d'une échéance pour ce foyer.</summary>
        public int Amount(BillData b) => Math.Max(0, b.amount) * (b.perChild ? Family.children : 1);

        /// <summary>La facture tombe le soir du jour <paramref name="day"/> (jours multiples de everyDays).</summary>
        public static bool DueOn(BillData b, int day) => day >= 1 && day % Math.Max(1, b.everyDays) == 0;

        private BillStateData State(string id)
        {
            if (!_bills.TryGetValue(id, out var s)) _bills[id] = s = new BillStateData { id = id };
            return s;
        }

        /// <summary>Commence le soir du jour <paramref name="day"/> (le jour qui vient de se terminer).</summary>
        public void Begin(int day)
        {
            Day = Math.Max(1, day);
            _paidTonight.Clear();
        }

        /// <summary>Factures de ce soir : dues ce soir ou en retard ; payées ce soir exclues. Toutes, pour le portefeuille, si <paramref name="all"/>.</summary>
        public List<BillDue> Bills(bool all = false)
        {
            var list = new List<BillDue>();
            foreach (var b in Family.bills ?? Array.Empty<BillData>())
            {
                var amount = Amount(b);
                if (amount <= 0) continue;
                _bills.TryGetValue(b.id, out var s);
                var paid = _paidTonight.Contains(b.id);
                var due = !paid && DueOn(b, Day) ? amount : 0;
                var arrears = paid ? 0 : s?.owed ?? 0;
                if (!all && due + arrears == 0) continue;
                var missed = paid ? 0 : s?.missed ?? 0;
                var every = Math.Max(1, b.everyDays);
                list.Add(new BillDue
                {
                    Id = b.id,
                    Label = b.label,
                    DueTonight = due,
                    Arrears = arrears,
                    Missed = missed,
                    ConsequenceActive = s != null && s.consequence,
                    LastWarning = b.missedBeforeConsequence > 0 && due > 0 && missed + 1 >= b.missedBeforeConsequence && !(s != null && s.consequence),
                    NextDueDay = (Day / every + 1) * every,
                });
            }
            return list;
        }

        /// <summary>Total des factures de ce soir.</summary>
        public int BillsTotal()
        {
            var t = 0;
            foreach (var b in Bills()) t += b.Total;
            return t;
        }

        /// <summary>Paie une facture (échéance de ce soir et retards) avec l'épargne ; false si elle ne suffit pas.</summary>
        public bool CanPay(string billId, int savings)
        {
            foreach (var b in Bills()) if (b.Id == billId) return b.Total > 0 && savings >= b.Total;
            return false;
        }

        /// <summary>
        /// Paie la facture : rend le montant à retirer de l'épargne (0 si impossible). Les retards sont soldés et la
        /// conséquence levée (courant rétabli, enfants réinscrits).
        /// </summary>
        public int Pay(string billId, int savings)
        {
            if (!CanPay(billId, savings)) return 0;
            var total = 0;
            foreach (var b in Bills()) if (b.Id == billId) total = b.Total;
            var s = State(billId);
            s.owed = 0;
            s.missed = 0;
            s.consequence = false;
            _paidTonight.Add(billId);
            return total;
        }

        public bool PaidTonight(string billId) => _paidTonight.Contains(billId);

        /// <summary>Repas choisi ce soir ; false si inconnu.</summary>
        public bool ChooseRation(string id)
        {
            var r = FindRation(id);
            if (r == null) return false;
            Ration = r;
            return true;
        }

        /// <summary>
        /// La nuit : le repas est payé (le moins cher qui rentre dans l'épargne si le choix ne rentre pas ; rien si
        /// l'épargne est vide), les factures dues et non payées passent en retard, les conséquences tombent, la forme
        /// bouge, la maladie peut frapper une famille affaiblie (soins payés même à crédit). Rend ce qui a changé ;
        /// <paramref name="spend"/> retire de l'épargne et rend l'épargne restante.
        /// </summary>
        public NightResult Sleep(int savings, Func<int, int> spend, Random random)
        {
            var result = new NightResult { FormeBefore = Forme };
            if (Evicted) return result;

            // Repas : on ne mange que ce qu'on peut payer.
            var ration = Ration;
            if (RationCost(ration) > Math.Max(0, savings))
            {
                RationData best = null;
                foreach (var r in _config.rations)
                    if (RationCost(r) <= Math.Max(0, savings) && (best == null || r.forme > best.forme)) best = r;
                ration = best ?? ration;
                if (best != null && best != Ration) result.Messages.Add($"Pas assez d'argent : {best.label.ToLowerInvariant()} ce soir.");
            }
            var food = RationCost(ration) <= Math.Max(0, savings) ? RationCost(ration) : 0;
            if (food > 0) savings = spend(food);
            result.FoodCost = food;
            var delta = food == 0 && RationCost(ration) > 0 ? FindRationForme("sauter", -12) : ration.forme;

            // Factures dues et impayées → retard ; conséquences.
            foreach (var b in Family.bills ?? Array.Empty<BillData>())
            {
                var amount = Amount(b);
                if (amount <= 0) continue;
                var s = State(b.id);
                if (DueOn(b, Day) && !_paidTonight.Contains(b.id))
                {
                    s.owed += amount;
                    s.missed++;
                    if (b.missedBeforeConsequence > 0 && s.missed >= b.missedBeforeConsequence && !s.consequence)
                    {
                        s.consequence = true;
                        if (!string.IsNullOrEmpty(b.consequenceText)) result.Messages.Add(b.consequenceText);
                        if (b.consequence == "expulsion") Evicted = true;
                    }
                }
                if (s.consequence) delta -= Math.Max(0, b.formePerEvening);
            }
            result.Evicted = Evicted;

            Forme = Clamp(Forme + delta);
            if (Forme < _config.formeWeak && _config.sickness != null && random.NextDouble() < _config.sickness.chanceWhenWeak && !Evicted)
            {
                var cost = Math.Max(0, _config.sickness.cost);
                if (cost > 0) savings = spend(cost);
                result.CareCost = cost;
                result.Messages.Add(_config.sickness.text);
                Forme = Clamp(Forme + _config.sickness.formeAfterCare);
            }
            result.FormeAfter = Forme;
            return result;
        }

        private int FindRationForme(string id, int fallback) => FindRation(id)?.forme ?? fallback;

        /// <summary>État d'une facture à l'écran du soir (retard, coupure, dernier avertissement).</summary>
        public string BillStatus(BillDue b)
        {
            var bill = FindBill(b.Id);
            if (b.ConsequenceActive)
                return bill?.consequence == "coupure" ? (b.Id == "eau" ? "Eau coupée" : "Courant coupé")
                    : bill?.consequence == "ecole" ? "Enfants renvoyés" : "En retard";
            if (b.LastWarning) return bill?.consequence == "expulsion" ? "Dernier avertissement du bailleur" : "Dernier avertissement";
            if (b.Arrears > 0) return $"Dont {Core.Day.DaySummary.Money(b.Arrears)} en retard";
            return "À payer ce soir";
        }

        /// <summary>Résumé du portefeuille pour le menu pause : prochaine facture et retards.</summary>
        public string WalletLine(int savings, int today)
        {
            Begin(Math.Max(1, today));
            var next = int.MaxValue;
            var owed = 0;
            var tonight = false;
            foreach (var b in Bills(all: true))
            {
                owed += b.Arrears;
                tonight |= b.DueTonight > 0;
                if (b.NextDueDay < next) next = b.NextDueDay;
            }
            var line = $"Épargne : {Core.Day.DaySummary.Money(savings)}";
            if (tonight) line += " · factures ce soir";
            else if (next != int.MaxValue) line += $" · factures dans {next - today} j";
            if (owed > 0) line += $" · {Core.Day.DaySummary.Money(owed)} d'impayés";
            return line + $" · famille {FormeLabel(Forme).ToLowerInvariant()}";
        }

        /// <summary>Mot pour la forme de la famille.</summary>
        public static string FormeLabel(int forme) =>
            forme >= 70 ? "En forme" : forme >= 45 ? "Fatiguée" : forme >= 30 ? "Affaiblie" : "Mal en point";

        /// <summary>État à sauvegarder.</summary>
        public HomeStateData Snapshot()
        {
            var bills = new List<BillStateData>();
            foreach (var kv in _bills)
                if (kv.Value.owed > 0 || kv.Value.missed > 0 || kv.Value.consequence)
                    bills.Add(new BillStateData { id = kv.Key, owed = kv.Value.owed, missed = kv.Value.missed, consequence = kv.Value.consequence });
            return new HomeStateData { family = Family.id, forme = Forme, bills = bills.ToArray(), lastRation = Ration?.id ?? "", evicted = Evicted };
        }
    }
}
