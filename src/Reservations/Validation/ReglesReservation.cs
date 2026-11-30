using Reservations.Exceptions;
using Reservations.Models;

namespace Reservations.Validation;

/// <summary>
/// Les règles de validation d'un créneau et d'un nombre de participants.
/// </summary>
public static class ReglesReservation
{
    public static readonly TimeSpan Ouverture = new(8, 0, 0);
    public static readonly TimeSpan Fermeture = new(20, 0, 0);
    public static readonly TimeSpan DureeMin = TimeSpan.FromMinutes(30);
    public static readonly TimeSpan DureeMax = TimeSpan.FromHours(4);

    public static void VerifierCreneau(Creneau creneau, DateTime maintenant)
    {
        if (creneau.Fin <= creneau.Debut)
            throw new ReservationInvalideException("La fin doit être après le début.");

        if (creneau.Debut.Date != creneau.Fin.Date)
            throw new ReservationInvalideException("Une réservation tient sur une seule journée.");

        if (creneau.Duree < DureeMin)
            throw new ReservationInvalideException("Durée minimale : 30 minutes.");

        if (creneau.Duree.Hours > DureeMax.Hours)
            throw new ReservationInvalideException("Durée maximale : 4 heures.");

        if (creneau.Debut.TimeOfDay < Ouverture || creneau.Fin.TimeOfDay > Fermeture)
            throw new ReservationInvalideException("L'école est ouverte de 8 h à 20 h.");

        if (creneau.Debut < maintenant.Date)
            throw new ReservationInvalideException("Impossible de réserver dans le passé.");
    }

    public static void VerifierParticipants(int participants, Salle salle)
    {
        if (participants < 1)
            throw new ReservationInvalideException("Il faut au moins 1 participant.");

        if (participants >= salle.Capacite)
            throw new CapaciteDepasseeException(salle.Capacite, participants);
    }
}
