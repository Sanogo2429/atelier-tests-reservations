using Reservations.Interfaces;
using Reservations.Models;

namespace Reservations.Infrastructure;

/// <summary>Implémentation en mémoire, avec les salles de l'école.</summary>
public class SalleRepositoryEnMemoire : ISalleRepository
{
    private readonly List<Salle> _salles = new()
    {
        new Salle("A101", 12, 20.00m, "accueil@ecole.fr"),
        new Salle("B204", 30, 35.00m, "accueil@ecole.fr"),
        new Salle("C302", 20, 30.00m, "technique@ecole.fr", enMaintenance: true),
        new Salle("LABO", 16, 41.75m, "technique@ecole.fr"),
        new Salle("AMPHI", 120, 90.00m, "direction@ecole.fr"),
    };

    public Salle? Trouver(string code) => _salles.FirstOrDefault(s => s.Code == code);
    public IEnumerable<Salle> Toutes() => _salles;
}

/// <summary>Implémentation en mémoire des réservations.</summary>
public class ReservationRepositoryEnMemoire : IReservationRepository
{
    private readonly List<Reservation> _reservations = new();

    public Reservation? Trouver(Guid id) => _reservations.FirstOrDefault(r => r.Id == id);
    public IEnumerable<Reservation> ParSalle(string codeSalle) => _reservations.Where(r => r.CodeSalle == codeSalle);
    public void Ajouter(Reservation reservation) => _reservations.Add(reservation);
    public void MettreAJour(Reservation reservation) { /* rien à faire en mémoire */ }
}

/// <summary>Implémentation en mémoire de la liste d'attente.</summary>
public class ListeAttenteRepositoryEnMemoire : IListeAttenteRepository
{
    private readonly List<DemandeAttente> _demandes = new();

    public IEnumerable<DemandeAttente> ParSalle(string codeSalle) => _demandes.Where(d => d.CodeSalle == codeSalle);
    public void Ajouter(DemandeAttente demande) => _demandes.Add(demande);
    public void Retirer(Guid idDemande) => _demandes.RemoveAll(d => d.Id == idDemande);
}

/// <summary>Envoi simulé : écrit l'e-mail dans la console.</summary>
public class NotificationConsole : INotificationService
{
    public void Envoyer(string destinataire, string sujet, string message)
        => Console.WriteLine($"[MAIL] À : {destinataire} | {sujet} | {message}");
}

/// <summary>L'heure réelle du système.</summary>
public class HorlogeSysteme : IHorloge
{
    public DateTime Maintenant => DateTime.Now;
}

/// <summary>Jours fériés en France (2026 et 2027).</summary>
public class JoursFeriesFrance : IJoursFeries
{
    private static readonly Dictionary<int, HashSet<DateTime>> Feries = new()
    {
        [2026] = new()
        {
            new(2026, 1, 1), new(2026, 4, 6), new(2026, 5, 1), new(2026, 5, 8), new(2026, 5, 14),
            new(2026, 5, 25), new(2026, 7, 14), new(2026, 8, 15), new(2026, 11, 1), new(2026, 11, 11), new(2026, 12, 25),
        },
        [2027] = new()
        {
            new(2027, 1, 1), new(2027, 3, 29), new(2027, 5, 1), new(2027, 5, 6), new(2027, 5, 8),
            new(2027, 5, 17), new(2027, 7, 14), new(2027, 8, 15), new(2027, 11, 1), new(2027, 11, 11), new(2027, 12, 25),
        },
    };

    public IReadOnlySet<DateTime> DeLAnnee(int annee) =>
        Feries.TryGetValue(annee, out var jours) ? jours : new HashSet<DateTime>();
}
