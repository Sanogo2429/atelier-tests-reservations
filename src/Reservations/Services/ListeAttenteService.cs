using Reservations.Exceptions;
using Reservations.Interfaces;
using Reservations.Models;

namespace Reservations.Services;

/// <summary>
/// Liste d'attente : quand une réservation est annulée,
/// la personne qui attendait ce créneau est prévenue.
/// </summary>
public class ListeAttenteService
{
    private readonly IListeAttenteRepository _demandes;
    private readonly ISalleRepository _salles;
    private readonly INotificationService _notifications;
    private readonly IHorloge _horloge;

    public ListeAttenteService(
        IListeAttenteRepository demandes,
        ISalleRepository salles,
        INotificationService notifications,
        IHorloge horloge)
    {
        _demandes = demandes;
        _salles = salles;
        _notifications = notifications;
        _horloge = horloge;
    }

    public DemandeAttente Inscrire(string codeSalle, Creneau creneau, int participants, string email)
    {
        var salle = _salles.Trouver(codeSalle) ?? throw new SalleIntrouvableException(codeSalle);
        if (participants < 1 || participants > salle.Capacite)
            throw new ReservationInvalideException("Nombre de participants incompatible avec la salle.");

        var demande = new DemandeAttente(Guid.NewGuid(), codeSalle, creneau, participants, email, _horloge.Maintenant);
        _demandes.Ajouter(demande);
        return demande;
    }

    /// <summary>Appelée quand une réservation est annulée.</summary>
    public void TraiterLiberation(Reservation reservationAnnulee)
    {
        var demande = _demandes.ParSalle(reservationAnnulee.CodeSalle)
            .Where(d => reservationAnnulee.Creneau.Contient(d.Creneau))
            .FirstOrDefault();

        if (demande is null)
            return;

        _notifications.Envoyer(
            demande.Email,
            "Une salle s'est libérée",
            $"La salle {demande.CodeSalle} est libre sur le créneau {demande.Creneau}. Réservez-la vite !");
    }
}
