using Reservations.Exceptions;
using Reservations.Interfaces;
using Reservations.Models;
using Reservations.Validation;

namespace Reservations.Services;

/// <summary>
/// Le cœur métier : réserver, annuler et rechercher des salles.
/// Les règles sont décrites dans docs/CAHIER_DES_CHARGES.md.
/// </summary>
public class ReservationService
{
    private readonly ISalleRepository _salles;
    private readonly IReservationRepository _reservations;
    private readonly INotificationService _notifications;
    private readonly IHorloge _horloge;
    private readonly TarificationService _tarification;
    private readonly ListeAttenteService _listeAttente;

    public ReservationService(
        ISalleRepository salles,
        IReservationRepository reservations,
        INotificationService notifications,
        IHorloge horloge,
        TarificationService tarification,
        ListeAttenteService listeAttente)
    {
        _salles = salles;
        _reservations = reservations;
        _notifications = notifications;
        _horloge = horloge;
        _tarification = tarification;
        _listeAttente = listeAttente;
    }

    /// <summary>
    /// Vérifie qu'une réservation serait acceptée, sans rien enregistrer.
    /// Lève l'exception correspondant à la première règle non respectée.
    /// </summary>
    public Salle VerifierDisponibilite(string codeSalle, Creneau creneau, int participants)
    {
        var salle = _salles.Trouver(codeSalle) ?? throw new SalleIntrouvableException(codeSalle);

        if (salle.EnMaintenance)
            throw new SalleIndisponibleException(codeSalle);

        ReglesReservation.VerifierCreneau(creneau, _horloge.Maintenant);
        ReglesReservation.VerifierParticipants(participants, salle);

        if (EstEnConflit(codeSalle, creneau))
            throw new ConflitReservationException(codeSalle, creneau);

        return salle;
    }

    public Reservation Reserver(string codeSalle, Creneau creneau, int participants, string emailOrganisateur, Guid? serieId = null)
    {
        var salle = VerifierDisponibilite(codeSalle, creneau, participants);

        var prix = _tarification.CalculerPrixTTC(salle, creneau, emailOrganisateur);
        var reservation = new Reservation(Guid.NewGuid(), codeSalle, creneau, participants, emailOrganisateur, prix, serieId);
        _reservations.Ajouter(reservation);

        _notifications.Envoyer(
            emailOrganisateur,
            "Réservation confirmée",
            $"Votre réservation {reservation} est confirmée. Montant : {prix:0.00} € TTC.");

        return reservation;
    }

    public void Annuler(Guid idReservation, string emailDemandeur)
    {
        var reservation = _reservations.Trouver(idReservation)
                          ?? throw new ReservationIntrouvableException(idReservation);

        if (!string.Equals(
   reservation.EmailOrganisateur.Trim(),
   emailDemandeur.Trim(),
   StringComparison.OrdinalIgnoreCase))
        {
            throw new AnnulationNonAutoriseeException();
        }

        reservation.Annulee = true;
        _reservations.MettreAJour(reservation);

        _listeAttente.TraiterLiberation(reservation);
    }

    public IEnumerable<Salle> RechercherSallesDisponibles(Creneau creneau, int participants)
    {
        ReglesReservation.VerifierCreneau(creneau, _horloge.Maintenant);

        return _salles.Toutes()
            .Where(s => !s.EnMaintenance)
            .Where(s => s.Capacite >= participants)
            .Where(s => !EstEnConflit(s.Code, creneau))
            .OrderBy(s => s.Capacite)
            .ThenBy(s => s.Code)
.ToList();
    }

    private bool EstEnConflit(string codeSalle, Creneau creneau)
    {
        return _reservations.ParSalle(codeSalle)
            .Any(r => !r.Annulee &&
                      r.Creneau.Chevauche(creneau));
    }
}
