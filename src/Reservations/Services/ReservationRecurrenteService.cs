using Reservations.Exceptions;
using Reservations.Interfaces;
using Reservations.Models;

namespace Reservations.Services;

/// <summary>
/// Réservations répétées chaque semaine (un cours tous les mardis, par exemple).
/// </summary>
public class ReservationRecurrenteService
{
    public const int NombreMaxSemaines = 15;

    private readonly ReservationService _reservationService;
    private readonly IJoursFeries _joursFeries;

    public ReservationRecurrenteService(ReservationService reservationService, IJoursFeries joursFeries)
    {
        _reservationService = reservationService;
        _joursFeries = joursFeries;
    }

    public IReadOnlyList<Reservation> ReserverChaqueSemaine(
        string codeSalle, Creneau premierCreneau, int nombreSemaines, int participants, string emailOrganisateur)
    {
        if (nombreSemaines < 1 || nombreSemaines > NombreMaxSemaines)
            throw new ReservationInvalideException($"Une série compte de 1 à {NombreMaxSemaines} semaines.");

        var serieId = Guid.NewGuid();
        var occurrences = Occurrences(premierCreneau, nombreSemaines).ToList();

        foreach (var creneau in occurrences)
            _reservationService.VerifierDisponibilite(codeSalle, creneau, participants);

        var resultat = occurrences
            .Select(creneau => _reservationService.Reserver(
                codeSalle, creneau, participants, emailOrganisateur, serieId))
            .ToList();

        return resultat;
    }

    /// <summary>Les créneaux de la série, jours fériés exclus.</summary>
    private IEnumerable<Creneau> Occurrences(Creneau premier, int nombreSemaines)
    {
        for (var semaine = 0; semaine < nombreSemaines; semaine++)
        {
            var creneau = premier.DecalerDe(TimeSpan.FromDays(7 * semaine));
            var feries = _joursFeries.DeLAnnee(creneau.Debut.Year);

            if (feries.Any(jour => jour.Date == creneau.Debut.Date))
                continue;

            yield return creneau;
        }
    }
}
