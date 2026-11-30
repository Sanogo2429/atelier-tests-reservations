namespace Reservations.Models;

public enum TypeClient
{
    /// <summary>Personnel de l'école : gratuit.</summary>
    Personnel,

    /// <summary>Étudiant : demi-tarif.</summary>
    Etudiant,

    /// <summary>Entreprise ou particulier extérieur : plein tarif.</summary>
    Externe,
}
