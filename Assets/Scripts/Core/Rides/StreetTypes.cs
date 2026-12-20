using System;
using System.Collections.Generic;
using TaxiKmer.Core.Day;
using TaxiKmer.Core.Incidents;


namespace TaxiKmer.Core.Rides
{
    /// <summary>Réglages des clients au bord de la route (données : Assets/Resources/Data/street.json).</summary>
    [Serializable]
    public class StreetConfig
    {
        /// <summary>Clients qui attendent au plus à chaque lieu (toutes directions).</summary>
        public int maxWaitingPerStop = 3;
        /// <summary>Un nouveau client arrive à un lieu incomplet toutes les … secondes réelles.</summary>
        public float spawnIntervalSeconds = 20f;
        /// <summary>Écart entre deux clients qui attendent au même lieu (m, le long de la route).</summary>
        public float clientSpacingMeters = 4f;
        /// <summary>Un client annonce sa destination quand le taxi arrive vers lui à moins de … m.</summary>
        public float announceDistanceMeters = 45f;
        /// <summary>Le taxi doit s'arrêter à moins de … m du client accepté pour le faire monter.</summary>
        public float boardDistanceMeters = 12f;
        /// <summary>Si le taxi dépasse le client accepté de plus de … m, le client n'est plus accepté.</summary>
        public float missedDistanceMeters = 25f;
        /// <summary>Zone de dépose autour d'un lieu (m, le long de la route).</summary>
        public float stopRadiusMeters = 30f;
        /// <summary>Au-delà de cet écart à l'itinéraire (m), le taxi n'est plus « sur la route » des clients.</summary>
        public float maxLateralMeters = 20f;
        /// <summary>En dessous de cette vitesse (km/h), le taxi est arrêté : montée et descente possibles.</summary>
        public float stoppedKmh = 3f;
        /// <summary>Un client accepté attend le taxi au plus … s ; ensuite il refait signe aux autres (jalon 2).</summary>
        public float acceptedPatienceSeconds = 30f;
        /// <summary>
        /// Pour faire monter, le taxi doit être arrêté du côté du client : écart à l'axe d'au moins … m de son côté
        /// (0 = au moins sur sa moitié de chaussée ; un client ne traverse pas la route pour monter).
        /// </summary>
        public float curbSideMinMeters = 0f;
    }

    /// <summary>Position du taxi par rapport à l'itinéraire.</summary>
    public struct TaxiOnRoute
    {
        /// <summary>Distance le long de l'itinéraire (m).</summary>
        public float Along;
        /// <summary>+1 en direction d'Étoudi (fin de l'itinéraire), -1 vers le dispensaire.</summary>
        public int Direction;
        /// <summary>Écart à l'axe de l'itinéraire (m), positif à droite dans le sens vers Étoudi, négatif à gauche.</summary>
        public float Lateral;
        public float SpeedKmh;
    }

    public enum RoadsideState
    {
        Waiting,
        Accepted,
    }

    /// <summary>Un client qui attend au bord de la route.</summary>
    public sealed class RoadsideClient
    {
        public Client Client { get; }
        public Stop Pickup { get; }
        /// <summary>Position le long de l'itinéraire (m).</summary>
        public float Along { get; }
        /// <summary>Sens où il veut aller : +1 vers Étoudi, -1 vers le dispensaire. Il attend du côté droit de ce sens.</summary>
        public int Direction { get; }
        internal int Slot { get; }
        public RoadsideState State { get; internal set; }
        /// <summary>Il annonce sa destination et son prix au taxi qui arrive (« Étoudi, 500 ! »).</summary>
        public bool Calling { get; internal set; }
        /// <summary>Depuis combien de secondes il attend le taxi du joueur qui l'a accepté.</summary>
        public float AcceptedSeconds { get; internal set; }

        internal RoadsideClient(Client client, Stop pickup, float along, int direction, int slot)
        {
            Client = client;
            Pickup = pickup;
            Along = along;
            Direction = direction;
            Slot = slot;
        }
    }

    public enum HonkResult
    {
        /// <summary>Personne n'annonce sa destination devant le taxi.</summary>
        NobodyCalling,
        Accepted,
        /// <summary>Accepté, mais il faudra faire changer un passager de banquette pour le faire monter.</summary>
        AcceptedNeedsMove,
        /// <summary>Il ne rentre pas, même en faisant changer quelqu'un de place : il reste au bord de la route.</summary>
        NoRoom,
    }

    public enum StreetActionKind
    {
        None,
        Board,
        Drop,
        /// <summary>Après l'heure de fin, avec des passagers encore à bord : terminer quand même (ils ne paient pas).</summary>
        EndDay,
        /// <summary>Arrêté à la station-service, réservoir pas plein : acheter du carburant (jalon 3).</summary>
        Refuel,
    }

    /// <summary>Action proposée par le bouton contextuel.</summary>
    public struct StreetAction
    {
        public StreetActionKind Kind;
        /// <summary>Board : le client accepté à faire monter.</summary>
        public RoadsideClient Client;
        /// <summary>Board : passager à faire changer de banquette d'abord (null si inutile).</summary>
        public Client MoveFirst;
        /// <summary>Drop : le lieu où l'on est.</summary>
        public Stop Stop;
        /// <summary>Drop : nombre de passagers qui descendent ici.</summary>
        public int Count;
        /// <summary>Refuel : la station, et ce qu'un appui achèterait (litres, prix).</summary>
        public Fuel.StationData Station;
        public float FuelLitres;
        public int FuelCost;
    }

    /// <summary>Pourquoi un client n'attend plus le joueur (pour le message à l'écran).</summary>
    public enum ClientLostReason
    {
        /// <summary>Accepté, mais le taxi a mis trop de temps : il refait signe aux autres.</summary>
        GaveUp,
        /// <summary>Il est monté dans un taxi concurrent.</summary>
        TookOtherTaxi,
    }

    public struct ClientLost
    {
        public RoadsideClient Client;
        public ClientLostReason Reason;
        /// <summary>C'était le client accepté par le joueur.</summary>
        public bool WasAccepted;
        /// <summary>TookOtherTaxi : parti sur un mototaxi.</summary>
        public bool ByMoto;
    }

    public struct StreetOutcome
    {
        public StreetActionKind Kind;
        public BoardResult Board;
        public Client Boarded;
        public Client Moved;
        public int Paid;
        public List<Client> Dropped;
        /// <summary>Refuel : litres achetés et prix payé.</summary>
        public float FuelLitres;
        public int FuelCost;
        /// <summary>Drop : passager qui refuse de payer (null sinon) ; Paid compte les pourboires (Tips).</summary>
        public PaymentRefusal Refusal;
        public int Tips;
    }
}
