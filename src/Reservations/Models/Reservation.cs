namespace Reservations.Models;

/// <summary>
/// Une réservation de salle sur un créneau.
/// </summary>
public class Reservation
{
    public Guid Id { get; }
    public string CodeSalle { get; }
    public Creneau Creneau { get; }
    public int Participants { get; }
    public string EmailOrganisateur { get; }
    public decimal PrixTTC { get; }

    /// <summary>Identifiant commun aux réservations d'une même série hebdomadaire (null sinon).</summary>
    public Guid? SerieId { get; }

    public bool Annulee { get; set; }

    public Reservation(Guid id, string codeSalle, Creneau creneau, int participants,
                       string emailOrganisateur, decimal prixTTC, Guid? serieId = null)
    {
        Id = id;
        CodeSalle = codeSalle;
        Creneau = creneau;
        Participants = participants;
        EmailOrganisateur = emailOrganisateur;
        PrixTTC = prixTTC;
        SerieId = serieId;
    }

    public override string ToString() => $"{CodeSalle} {Creneau} ({Participants} pers.)";
}
