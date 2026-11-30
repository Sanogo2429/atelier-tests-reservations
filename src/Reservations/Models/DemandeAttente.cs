namespace Reservations.Models;

/// <summary>
/// Une personne qui attend qu'une salle se libère sur un créneau.
/// </summary>
public class DemandeAttente
{
    public Guid Id { get; }
    public string CodeSalle { get; }
    public Creneau Creneau { get; }
    public int Participants { get; }
    public string Email { get; }
    public DateTime DateDemande { get; }

    public DemandeAttente(Guid id, string codeSalle, Creneau creneau, int participants, string email, DateTime dateDemande)
    {
        Id = id;
        CodeSalle = codeSalle;
        Creneau = creneau;
        Participants = participants;
        Email = email;
        DateDemande = dateDemande;
    }
}
