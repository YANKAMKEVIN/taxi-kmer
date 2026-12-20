using System;
using System.Collections.Generic;
using TaxiKmer.Core.Day;
using TaxiKmer.Core.Incidents;


namespace TaxiKmer.Core.Rides
{
    /// <summary>Incidents de la journée (piéton renversé, contrôle de police, accrochages, poursuites). Sorti de Street.cs le 10/12.</summary>
    public sealed partial class Street
    {
        /// <summary>
        /// Le taxi du joueur a renversé un piéton à <paramref name="impactKmh"/> km/h (règle de Kevin) : blessé léger →
        /// hôpital, premiers soins payés et temps perdu ; blessé grave → garde à vue possible (la journée s'arrête,
        /// risque de saisie du taxi), sinon soins plus chers. Les passagers descendent sans payer.
        /// </summary>
        public AccidentOutcome PedestrianHit(AccidentConfig config, float impactKmh, Random random)
        {
            if (DayFinished) return new AccidentOutcome { Severity = InjurySeverity.None };
            var outcome = PedestrianAccident.Resolve(config, impactKmh, random);
            if (outcome.Severity == InjurySeverity.None) return outcome;

            Reputation?.PedestrianHit(outcome.Severity == InjurySeverity.Serious);
            if (outcome.PassengersLeave)
            {
                var passengers = new List<Client>(_shift.Cabin.Passengers);
                Reputation?.PassengersNotDelivered(passengers.Count);
                foreach (var p in passengers)
                {
                    _leftUnpaid++;
                    _leftUnpaidFares += p.ProposedFare;
                    _shift.Cabin.Remove(p);
                }
            }
            foreach (var c in _waiting) { c.State = RoadsideState.Waiting; c.Calling = false; }
            _shift.Ledger.AddExpense(outcome.Severity == InjurySeverity.Serious ? "Soins d'un piéton grièvement blessé" : "Premiers soins d'un piéton renversé", outcome.CareCost);
            _shift.Clock.AdvanceGameMinutes(outcome.LostGameMinutes);

            if (outcome.Arrested) Finish(arrested: true, seized: outcome.VehicleSeized);
            else if (_shift.Clock.IsOver && _shift.Cabin.PassengerCount == 0 && PendingRefusal == null) Finish();
            return outcome;
        }

        /// <summary>Libellé de la dépense d'un contrôle de police dans le bilan (« amendes et arrangements », vision 4.3).</summary>
        public const string PoliceExpenseLabel = "Contrôle de police";
        public const string ImpoundExpenseLabel = "Fourrière";

        /// <summary>
        /// Applique à la journée un contrôle de police terminé (jalon 4) : somme payée (dépense du bilan), temps perdu,
        /// réputation ; fourrière → frais de fourrière, les passagers descendent sans payer et la journée s'arrête ;
        /// arrestation (recherché après une fuite) → garde à vue, la journée s'arrête aussi.
        /// Rend false si le contrôle n'est pas terminé ou si la journée l'est déjà.
        /// </summary>
        public bool ApplyPoliceControl(Police.PoliceControl control, int impoundFee)
        {
            if (control == null || !control.Closed || DayFinished) return false;
            _shift.Ledger.AddExpense(PoliceExpenseLabel, control.Paid);
            Reputation?.Add(control.ReputationDelta);
            _shift.Clock.AdvanceGameMinutes(control.LostMinutes);
            if (control.Impounded || control.Arrested)
            {
                if (control.Impounded) _shift.Ledger.AddExpense(ImpoundExpenseLabel, Math.Max(0, impoundFee));
                LeaveUnpaid();
                Finish(arrested: control.Arrested, impounded: control.Impounded);
                return true;
            }
            if (_shift.Clock.IsOver && _shift.Cabin.PassengerCount == 0 && PendingRefusal == null) Finish();
            return true;
        }

        /// <summary>Tous les passagers descendent sans payer (comptés au bilan, réputation) ; rend leur nombre.</summary>
        private int LeaveUnpaid()
        {
            var passengers = new List<Client>(_shift.Cabin.Passengers);
            Reputation?.PassengersNotDelivered(passengers.Count);
            foreach (var p in passengers)
            {
                _leftUnpaid++;
                _leftUnpaidFares += p.ProposedFare;
                _shift.Cabin.Remove(p);
            }
            return passengers.Count;
        }

        public const string HitAndRunFoundLabel = "Accident avec fuite : retrouvé par la police";
        public const string AtFaultLabel = "Dégâts de l'autre véhicule";

        /// <summary>
        /// Accrochage (jalon 6) où le joueur est fautif : il paie les dégâts de l'autre, ou fuit (option B, tranché par Kevin
        /// le 21/11 : réputation perdue, et s'il est retrouvé par la police, il paie plus et perd du temps).
        /// </summary>
        public void ApplyAtFaultCollision(Road.CollisionOutcome collision, bool fled, Road.PlayerFlightOutcome flight)
        {
            if (DayFinished || !collision.PlayerAtFault) return;
            if (!fled || !flight.Fled)
            {
                _shift.Ledger.AddExpense(AtFaultLabel, Math.Max(0, collision.PaidToOther));
                _shift.Clock.AdvanceGameMinutes(Math.Max(0, collision.LostMinutes));
            }
            else
            {
                Reputation?.Add(flight.ReputationDelta);
                if (flight.Found)
                {
                    _shift.Ledger.AddExpense(HitAndRunFoundLabel, Math.Max(0, flight.Fine));
                    _shift.Clock.AdvanceGameMinutes(flight.LostMinutes);
                }
            }
            if (_shift.Clock.IsOver && _shift.Cabin.PassengerCount == 0 && PendingRefusal == null) Finish();
        }

        /// <summary>
        /// Accrochage (jalon 6) où l'autre est fautif et ne fuit pas (il paie ou négocie), ou fuit et le joueur le laisse
        /// partir : ce qu'il paie entre dans la recette (dédommagement, sans course) et le temps passe.
        /// </summary>
        public void ApplyOtherAtFaultCollision(Road.CollisionOutcome collision)
        {
            if (DayFinished || collision.PlayerAtFault) return;
            if (collision.Received > 0) _shift.Ledger.AddCompensation(collision.Received);
            _shift.Clock.AdvanceGameMinutes(Math.Max(0, collision.LostMinutes));
            if (_shift.Clock.IsOver && _shift.Cabin.PassengerCount == 0 && PendingRefusal == null) Finish();
        }

        /// <summary>Délit de fuite subi : résultat de la poursuite (temps perdu ; rattrapé, il paie les réparations).</summary>
        public void ApplyChase(Road.ChaseOutcome chase)
        {
            if (DayFinished || !chase.Chased) return;
            _shift.Clock.AdvanceGameMinutes(chase.LostMinutes);
            if (chase.Caught && chase.Received > 0) _shift.Ledger.AddCompensation(chase.Received);
            if (_shift.Clock.IsOver && _shift.Cabin.PassengerCount == 0 && PendingRefusal == null) Finish();
        }
    }
}
