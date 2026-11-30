namespace Reservations.Models;

/// <summary>
/// Une salle de l'école.
/// </summary>
public class Salle
{
    public string Code { get; }
    public int Capacite { get; }
    public decimal TarifHoraireHT { get; }
    public string EmailResponsable { get; }
    public bool EnMaintenance { get; set; }

    public Salle(string code, int capacite, decimal tarifHoraireHT, string emailResponsable, bool enMaintenance = false)
    {
        Code = code;
        Capacite = capacite;
        TarifHoraireHT = tarifHoraireHT;
        EmailResponsable = emailResponsable;
        EnMaintenance = enMaintenance;
    }

    public override string ToString() => $"{Code} ({Capacite} places)";
}
