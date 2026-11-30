namespace Reservations.Exceptions;

/// <summary>Classe de base de toutes les erreurs métier.</summary>
public abstract class ReservationException : Exception
{
    protected ReservationException(string message) : base(message) { }
}

/// <summary>Créneau, durée, horaires ou nombre de participants non valides.</summary>
public class ReservationInvalideException : ReservationException
{
    public ReservationInvalideException(string message) : base(message) { }
}

/// <summary>Plus de participants que de places dans la salle.</summary>
public class CapaciteDepasseeException : ReservationException
{
    public CapaciteDepasseeException(int capacite, int participants)
        : base($"Capacité dépassée : {participants} participants pour {capacite} places.") { }
}

/// <summary>Le créneau chevauche une réservation existante.</summary>
public class ConflitReservationException : ReservationException
{
    public ConflitReservationException(string codeSalle, object creneau)
        : base($"La salle {codeSalle} est déjà réservée sur le créneau {creneau}.") { }
}

/// <summary>Aucune salle ne porte ce code.</summary>
public class SalleIntrouvableException : ReservationException
{
    public SalleIntrouvableException(string codeSalle) : base($"Salle introuvable : {codeSalle}.") { }
}

/// <summary>La salle est en maintenance.</summary>
public class SalleIndisponibleException : ReservationException
{
    public SalleIndisponibleException(string codeSalle) : base($"La salle {codeSalle} est en maintenance.") { }
}

/// <summary>Aucune réservation ne porte cet identifiant.</summary>
public class ReservationIntrouvableException : ReservationException
{
    public ReservationIntrouvableException(Guid id) : base($"Réservation introuvable : {id}.") { }
}

/// <summary>La personne qui annule n'est pas l'organisateur.</summary>
public class AnnulationNonAutoriseeException : ReservationException
{
    public AnnulationNonAutoriseeException() : base("Seul l'organisateur peut annuler cette réservation.") { }
}
