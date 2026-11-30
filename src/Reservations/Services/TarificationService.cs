using Reservations.Models;

namespace Reservations.Services;

/// <summary>
/// Calcule le prix TTC d'une réservation.
/// Les règles sont dans docs/CAHIER_DES_CHARGES.md, section 4.
/// </summary>
public class TarificationService
{
    public const decimal TauxTva = 0.20m;
    public const decimal MajorationSoir = 0.25m;
    public const decimal RemiseEtudiant = 0.50m;
    public static readonly TimeSpan DebutSoiree = new(18, 0, 0);

    public static TypeClient ClassifierClient(string email)
    {
        var e = email.Trim().ToLowerInvariant();

        if (e.EndsWith("ecole.fr"))
            return TypeClient.Personnel;

        if (e.EndsWith("@etudiant.ecole.fr"))
            return TypeClient.Etudiant;

        return TypeClient.Externe;
    }

    public decimal CalculerPrixTTC(Salle salle, Creneau creneau, string emailClient)
    {
        var type = ClassifierClient(emailClient);
        if (type == TypeClient.Personnel)
            return 0m;

        var minutes = (int)creneau.Duree.TotalMinutes;
        var heuresFacturees = ArrondirAuQuartDHeure(minutes) / 60m;

        var taux = creneau.Fin.TimeOfDay > DebutSoiree ? 1m + MajorationSoir : 1m;
        var prixHT = salle.TarifHoraireHT * heuresFacturees * taux;

        if (type == TypeClient.Etudiant)
            prixHT *= 1m - RemiseEtudiant;

        var prixTTC = prixHT * (1m + TauxTva);
        return Math.Round(prixTTC, 2);
    }

    /// <summary>Arrondit un nombre de minutes au quart d'heure entamé.</summary>
    private static int ArrondirAuQuartDHeure(int minutes) => minutes / 15 * 15;
}
