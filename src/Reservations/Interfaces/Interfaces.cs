using Reservations.Models;

namespace Reservations.Interfaces;

/// <summary>Accès aux salles (base de données en production).</summary>
public interface ISalleRepository
{
    Salle? Trouver(string code);
    IEnumerable<Salle> Toutes();
}

/// <summary>Accès aux réservations (base de données en production).</summary>
public interface IReservationRepository
{
    Reservation? Trouver(Guid id);
    IEnumerable<Reservation> ParSalle(string codeSalle);
    void Ajouter(Reservation reservation);
    void MettreAJour(Reservation reservation);
}

/// <summary>
/// Accès à la liste d'attente.
/// Attention : comme une vraie base de données sans ORDER BY,
/// ParSalle ne garantit AUCUN ordre particulier.
/// </summary>
public interface IListeAttenteRepository
{
    IEnumerable<DemandeAttente> ParSalle(string codeSalle);
    void Ajouter(DemandeAttente demande);
    void Retirer(Guid idDemande);
}

/// <summary>Envoi des e-mails.</summary>
public interface INotificationService
{
    void Envoyer(string destinataire, string sujet, string message);
}

/// <summary>Donne la date et l'heure actuelles.</summary>
public interface IHorloge
{
    DateTime Maintenant { get; }
}

/// <summary>Jours fériés : chaque date est un jour à minuit (sans heure).</summary>
public interface IJoursFeries
{
    IReadOnlySet<DateTime> DeLAnnee(int annee);
}
