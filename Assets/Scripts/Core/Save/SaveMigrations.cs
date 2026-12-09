using System;

namespace TaxiKmer.Core.Save
{
    /// <summary>
    /// Mise à jour d'une sauvegarde écrite par une version plus ancienne du jeu. Un champ ajouté prend tout seul sa
    /// valeur par défaut à la lecture (JsonUtility et System.Text.Json ignorent ce qui manque) ; une étape n'est
    /// nécessaire que si le sens d'un champ change. Chaque étape fait passer de la version n à n + 1.
    /// </summary>
    public static class SaveMigrations
    {
        /// <summary>Version écrite par ce jeu. À augmenter à chaque changement du contenu, avec son étape ci-dessous.</summary>
        public const int CurrentVersion = 7;

        public static void Upgrade(SaveData data, int fromVersion)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (fromVersion > CurrentVersion) throw new InvalidOperationException($"Sauvegarde version {fromVersion} plus récente que le jeu ({CurrentVersion}).");
            for (var v = Math.Max(fromVersion, 0); v < CurrentVersion; v++)
                Step(data, v);
            data.version = CurrentVersion;
            Repair(data);
        }

        /// <summary>Étape v → v + 1. Version 0 = fichier sans numéro (n'existe pas encore en vrai).</summary>
        private static void Step(SaveData data, int from)
        {
            switch (from)
            {
                case 0:
                    break; // version 1 : premier format, rien à transformer
                case 1:
                    // Version 2 : épargne, versements manqués, renvoi. Les anciens bilans comptaient le versement
                    // comme payé : on le reporte, et l'épargne repart de zéro (l'argent ne passait pas d'un jour à l'autre).
                    if (data.career?.history != null)
                        foreach (var r in data.career.history)
                            if (r.versementPaid == 0 && r.versementMissing == 0) r.versementPaid = r.versement;
                    break;
                case 2:
                    // Version 3 : réservoir réel. Niveau inconnu → réservoir de départ (fuel.json) ; le carburant de la
                    // journée en cours se comptait à la distance : rien d'acheté.
                    if (data.career != null) data.career.fuelLitres = -1f;
                    if (data.day != null) { data.day.tankLitres = -1f; data.day.fuelBoughtLitres = 0f; data.day.fuelBoughtCost = 0; }
                    break;
                case 3:
                    // Version 4 : réputation. Inconnue → réputation de départ (reputation.json).
                    if (data.career != null)
                    {
                        data.career.reputation = -1;
                        if (data.career.history != null) foreach (var r in data.career.history) { r.reputation = -1; r.reputationChange = 0; }
                    }
                    if (data.day != null) { data.day.reputationDayStart = -1; data.day.reputation = -1; }
                    break;
                case 4:
                    // Version 5 : fourrières comptées (le propriétaire renvoie à la 2ᵉ) et dégâts du taxi (jalon 6). Avant : aucun.
                    if (data.career != null) { data.career.impounds = 0; data.career.vehicleDamage = 0f; }
                    break;
                case 5:
                    // Version 6 : dates des papiers (renouvellement automatique, décision de Kevin du 21/11). Avant, ils
                    // ne se renouvelaient jamais et partaient du jour 1 : on garde ce départ ; ce qui est arrivé à
                    // échéance se renouvelle au début de la prochaine journée.
                    if (data.career != null) data.career.papers = Array.Empty<PaperDayData>();
                    break;
                case 6:
                    // Version 7 : la maison (soirée, factures, forme de la famille, demandée par Kevin le 09/12). Avant :
                    // pas de maison, elle commence au prochain soir.
                    if (data.career != null) data.career.home = new Home.HomeStateData();
                    break;
            }
        }

        /// <summary>Remet d'aplomb ce qu'un fichier, même valide, pourrait avoir d'incohérent (tableaux absents, valeurs hors bornes).</summary>
        private static void Repair(SaveData data)
        {
            if (data.career == null) data.career = new CareerData();
            if (data.career.history == null) data.career.history = Array.Empty<DayRecordData>();
            if (data.career.papers == null) data.career.papers = Array.Empty<PaperDayData>();
            if (data.career.home == null) data.career.home = new Home.HomeStateData();
            if (data.career.home.bills == null) data.career.home.bills = Array.Empty<Home.BillStateData>();
            if (data.career.home.forme > 100) data.career.home.forme = 100;
            if (data.career.missedVersementDays == null) data.career.missedVersementDays = Array.Empty<int>();
            if (data.career.dayNumber < 1) data.career.dayNumber = 1;
            if (data.day == null) { data.day = new DayProgressData(); data.hasDayInProgress = false; }
            if (data.day.expenses == null) data.day.expenses = Array.Empty<ExpenseData>();
            if (data.day.passengers == null) data.day.passengers = Array.Empty<PassengerData>();
            if (data.day.elapsedRealSeconds < 0f) data.day.elapsedRealSeconds = 0f;
            if (data.day.taxiDirection != -1) data.day.taxiDirection = 1;
            if (data.career.impounds < 0) data.career.impounds = 0;
            if (!(data.career.vehicleDamage >= 0f)) data.career.vehicleDamage = 0f;
            if (data.career.vehicleDamage > 100f) data.career.vehicleDamage = 100f;
        }
    }
}
