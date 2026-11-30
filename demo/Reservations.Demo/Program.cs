using System.Globalization;
using System.Text;
using Reservations.Exceptions;
using Reservations.Infrastructure;
using Reservations.Models;
using Reservations.Services;

// ------------------------------------------------------------------
// Application de démonstration : utilisez-la pour EXPLORER le module.
// Elle ne remplace pas les tests : un bug n'est prouvé que par un test.
// ------------------------------------------------------------------

Console.OutputEncoding = Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");

var salles = new SalleRepositoryEnMemoire();
var reservations = new ReservationRepositoryEnMemoire();
var demandes = new ListeAttenteRepositoryEnMemoire();
var notifications = new NotificationConsole();
var horloge = new HorlogeSysteme();
var tarification = new TarificationService();
var attente = new ListeAttenteService(demandes, salles, notifications, horloge);
var service = new ReservationService(salles, reservations, notifications, horloge, tarification, attente);
var series = new ReservationRecurrenteService(service, new JoursFeriesFrance());
var toutes = new List<Reservation>();

if (args.Contains("--scenario"))
{
    Scenario();
    return;
}

while (true)
{
    Console.WriteLine();
    Titre("GESTION DES SALLES");
    Console.WriteLine("  1. Voir les salles");
    Console.WriteLine("  2. Réserver une salle");
    Console.WriteLine("  3. Voir les réservations");
    Console.WriteLine("  4. Annuler une réservation");
    Console.WriteLine("  5. Rechercher une salle libre");
    Console.WriteLine("  6. Réserver chaque semaine");
    Console.WriteLine("  7. S'inscrire en liste d'attente");
    Console.WriteLine("  8. Lancer le scénario de démonstration");
    Console.WriteLine("  0. Quitter");
    var choix = Demander("Votre choix");

    try
    {
        switch (choix)
        {
            case "1": AfficherSalles(); break;
            case "2": Reserver(); break;
            case "3": AfficherReservations(); break;
            case "4": Annuler(); break;
            case "5": Rechercher(); break;
            case "6": ReserverSerie(); break;
            case "7": InscrireAttente(); break;
            case "8": Scenario(); break;
            case "0": return;
            default: Console.WriteLine("Choix inconnu."); break;
        }
    }
    catch (ReservationException ex)
    {
        Erreur($"Refusé ({ex.GetType().Name}) : {ex.Message}");
    }
}

// ------------------------------- Actions -------------------------------

void AfficherSalles()
{
    Titre("SALLES");
    foreach (var s in salles.Toutes())
        Console.WriteLine($"  {s.Code,-6} {s.Capacite,4} places  {s.TarifHoraireHT,7:0.00} € HT/h  {(s.EnMaintenance ? "EN MAINTENANCE" : "")}");
}

void Reserver()
{
    var code = Demander("Salle (ex. B204)").ToUpperInvariant();
    var creneau = DemanderCreneau();
    var participants = DemanderEntier("Nombre de participants");
    var email = Demander("E-mail de l'organisateur");

    var r = service.Reserver(code, creneau, participants, email);
    toutes.Add(r);
    Ok($"Réservé : {r}  |  Prix : {r.PrixTTC:0.00} € TTC");
}

void AfficherReservations()
{
    Titre("RÉSERVATIONS");
    if (toutes.Count == 0) { Console.WriteLine("  (aucune)"); return; }
    for (var i = 0; i < toutes.Count; i++)
    {
        var r = toutes[i];
        Console.WriteLine($"  {i + 1,2}. {r,-40} {r.PrixTTC,8:0.00} €  {r.EmailOrganisateur}{(r.Annulee ? "  [ANNULÉE]" : "")}");
    }
}

void Annuler()
{
    AfficherReservations();
    if (toutes.Count == 0) return;
    var n = DemanderEntier("Numéro de la réservation à annuler");
    if (n < 1 || n > toutes.Count) { Console.WriteLine("Numéro inconnu."); return; }
    var email = Demander("Votre e-mail");
    service.Annuler(toutes[n - 1].Id, email);
    Ok("Réservation annulée.");
}

void Rechercher()
{
    var creneau = DemanderCreneau();
    var participants = DemanderEntier("Nombre de participants");
    var resultat = service.RechercherSallesDisponibles(creneau, participants);
    Titre($"SALLES LIBRES {creneau}");
    foreach (var s in resultat)
        Console.WriteLine($"  {s}");
}

void ReserverSerie()
{
    var code = Demander("Salle (ex. B204)").ToUpperInvariant();
    var creneau = DemanderCreneau();
    var semaines = DemanderEntier("Nombre de semaines");
    var participants = DemanderEntier("Nombre de participants");
    var email = Demander("E-mail de l'organisateur");

    var serie = series.ReserverChaqueSemaine(code, creneau, semaines, participants, email);
    toutes.AddRange(serie);
    Ok($"{serie.Count} réservation(s) créée(s) :");
    foreach (var r in serie) Console.WriteLine($"    {r}");
}

void InscrireAttente()
{
    var code = Demander("Salle (ex. B204)").ToUpperInvariant();
    var creneau = DemanderCreneau();
    var participants = DemanderEntier("Nombre de participants");
    var email = Demander("Votre e-mail");
    attente.Inscrire(code, creneau, participants, email);
    Ok("Inscrit en liste d'attente.");
}

// ------------------------------- Scénario -------------------------------

void Scenario()
{
    var jour = ProchainJourOuvre();
    Creneau C(int h1, int m1, int h2, int m2) => new(jour.AddHours(h1).AddMinutes(m1), jour.AddHours(h2).AddMinutes(m2));

    Titre($"SCÉNARIO DE DÉMONSTRATION : {jour:dddd d MMMM yyyy}");
    AfficherSalles();

    Etape("1. Un professeur réserve la B204 (30 places) pour sa classe de 30 étudiants, de 10 h à 12 h");
    Essayer(() => service.Reserver("B204", C(10, 0, 12, 0), 30, "prof.martin@ecole.fr"));

    Etape("2. Il réessaie avec 25 étudiants");
    var cours = Essayer(() => service.Reserver("B204", C(10, 0, 12, 0), 25, "prof.martin@ecole.fr"));

    Etape("3. Une étudiante réserve le LABO de 14 h à 15 h pour un projet");
    Essayer(() => service.Reserver("LABO", C(14, 0, 15, 0), 4, "lea.dupont@etudiant.ecole.fr"));

    Etape("4. Une entreprise loue l'AMPHI de 17 h à 19 h pour une conférence");
    Essayer(() => service.Reserver("AMPHI", C(17, 0, 19, 0), 80, "events@entreprise.com"));

    Etape("5. Quelqu'un tente de réserver la B204 de 11 h à 13 h (chevauche le cours)");
    Essayer(() => service.Reserver("B204", C(11, 0, 13, 0), 10, "club.robotique@ecole.fr"));

    Etape("6. Recherche d'une salle libre de 10 h à 12 h pour 15 personnes");
    foreach (var s in service.RechercherSallesDisponibles(C(10, 0, 12, 0), 15))
        Console.WriteLine($"    {s}{(s.EnMaintenance ? "  (en maintenance)" : "")}");

    Etape("7. Le professeur annule son cours (en tapant son e-mail avec une majuscule)");
    if (cours is not null)
        Essayer(() => { service.Annuler(cours.Id, "Prof.Martin@ecole.fr"); return cours; });

    Console.WriteLine();
    Console.WriteLine("Fin du scénario. Tout vous paraît normal ? Vérifiez avec le cahier des charges… et avec des tests.");
}

Reservation? Essayer(Func<Reservation> action)
{
    try
    {
        var r = action();
        if (!toutes.Contains(r)) toutes.Add(r);
        Ok($"OK : {r}  |  Prix : {r.PrixTTC:0.00} € TTC");
        return r;
    }
    catch (ReservationException ex)
    {
        Erreur($"Refusé ({ex.GetType().Name}) : {ex.Message}");
        return null;
    }
}

// ------------------------------- Saisie -------------------------------

Creneau DemanderCreneau()
{
    var date = DemanderDate("Date (jj/mm/aaaa)");
    var debut = DemanderHeure("Heure de début (hh:mm)");
    var fin = DemanderHeure("Heure de fin (hh:mm)");
    return new Creneau(date + debut, date + fin);
}

string Demander(string question)
{
    Console.Write($"  {question} : ");
    return (Console.ReadLine() ?? "").Trim();
}

int DemanderEntier(string question)
{
    while (true)
        if (int.TryParse(Demander(question), out var n)) return n;
}

DateTime DemanderDate(string question)
{
    while (true)
        if (DateTime.TryParseExact(Demander(question), "dd/MM/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return d;
}

TimeSpan DemanderHeure(string question)
{
    while (true)
        if (TimeSpan.TryParseExact(Demander(question), @"hh\:mm", CultureInfo.InvariantCulture, out var t)) return t;
}

DateTime ProchainJourOuvre()
{
    var jour = DateTime.Today.AddDays(1);
    var feries = new JoursFeriesFrance();
    while (jour.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday || feries.DeLAnnee(jour.Year).Contains(jour))
        jour = jour.AddDays(1);
    return jour;
}

// ------------------------------- Affichage -------------------------------

void Titre(string texte)
{
    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine($"== {texte} ==");
    Console.ResetColor();
}

void Etape(string texte)
{
    Console.WriteLine();
    Console.ForegroundColor = ConsoleColor.Yellow;
    Console.WriteLine(texte);
    Console.ResetColor();
}

void Ok(string texte)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"    {texte}");
    Console.ResetColor();
}

void Erreur(string texte)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"    {texte}");
    Console.ResetColor();
}
