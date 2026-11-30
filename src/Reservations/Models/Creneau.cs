namespace Reservations.Models;

/// <summary>
/// Un intervalle de temps [Debut ; Fin[ : le début est inclus, la fin est exclue.
/// </summary>
public readonly record struct Creneau(DateTime Debut, DateTime Fin)
{
    public TimeSpan Duree => Fin - Debut;

    /// <summary>
    /// Vrai si les deux créneaux ont au moins une minute en commun.
    /// Deux créneaux bout à bout (10 h-12 h et 12 h-14 h) ne se chevauchent pas.
    /// </summary>
    public bool Chevauche(Creneau autre)
    {
        var debutDedans = Debut >= autre.Debut && Debut < autre.Fin;
        var finDedans = Fin > autre.Debut && Fin <= autre.Fin;
        return debutDedans || finDedans;
    }

    /// <summary>Vrai si <paramref name="autre"/> tient entièrement dans ce créneau.</summary>
    public bool Contient(Creneau autre) => Debut <= autre.Debut && autre.Fin <= Fin;

    public Creneau DecalerDe(TimeSpan decalage) => new(Debut + decalage, Fin + decalage);

    public override string ToString() => $"{Debut:dd/MM/yyyy HH:mm}-{Fin:HH:mm}";
}
