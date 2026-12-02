using Moq;
using Reservations.Exceptions;
using Reservations.Interfaces;
using Reservations.Models;
using Reservations.Services;

namespace Reservations.Tests;

public class ReservationRecurrenteServiceTests
{
    private static readonly DateTime Maintenant = new(2026, 3, 16, 9, 0, 0);

    private readonly Mock<ISalleRepository> _salles = new();
    private readonly Mock<IReservationRepository> _reservations = new();
    private readonly Mock<IListeAttenteRepository> _listeAttente = new();
    private readonly Mock<INotificationService> _notifications = new();
    private readonly Mock<IHorloge> _horloge = new();
    private readonly Mock<IJoursFeries> _joursFeries = new();
    private readonly List<Reservation> _reservationsEnMemoire = new();

    public ReservationRecurrenteServiceTests()
    {
        _horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        _salles.Setup(s => s.Trouver("B204")).Returns(new Salle("B204", 30, 35.00m, "accueil@ecole.fr"));
        _reservations.Setup(r => r.ParSalle(It.IsAny<string>())).Returns(() => _reservationsEnMemoire);
        _listeAttente.Setup(l => l.ParSalle(It.IsAny<string>())).Returns(new List<DemandeAttente>());
        _reservations.Setup(r => r.Ajouter(It.IsAny<Reservation>()))
            .Callback<Reservation>(reservation => _reservationsEnMemoire.Add(reservation));
        _joursFeries.Setup(j => j.DeLAnnee(It.IsAny<int>())).Returns(new HashSet<DateTime>());
    }

    private ReservationRecurrenteService CreerService()
    {
        var tarification = new TarificationService();
        var attente = new ListeAttenteService(_listeAttente.Object, _salles.Object, _notifications.Object, _horloge.Object);
        var reservations = new ReservationService(_salles.Object, _reservations.Object, _notifications.Object,
            _horloge.Object, tarification, attente);
        return new ReservationRecurrenteService(reservations, _joursFeries.Object);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(16)]
    public void S1_NombreSemainesHorsLimites_DeclencheReservationInvalide(int nombreSemaines)
    {
        var service = CreerService();
        var creneau = new Creneau(new DateTime(2026, 3, 17, 10, 0, 0), new DateTime(2026, 3, 17, 11, 0, 0));

        Assert.Throws<ReservationInvalideException>(() =>
            service.ReserverChaqueSemaine("B204", creneau, nombreSemaines, 10, "prof@ecole.fr"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(15)]
    public void S1_NombreSemainesAuxLimitesEstAccepte(int nombreSemaines)
    {
        var service = CreerService();
        var creneau = new Creneau(new DateTime(2026, 3, 17, 10, 0, 0), new DateTime(2026, 3, 17, 12, 0, 0));

        var resultat = service.ReserverChaqueSemaine("B204", creneau, nombreSemaines, 10, "prof@ecole.fr");

        Assert.Equal(nombreSemaines, resultat.Count);
    }

    [Fact]
    public void S2_SeriesReserveChaqueMemeJourPendantSemainesConsecutives()
    {
        var service = CreerService();
        var creneau = new Creneau(new DateTime(2026, 3, 17, 10, 0, 0), new DateTime(2026, 3, 17, 12, 0, 0));

        var resultat = service.ReserverChaqueSemaine("B204", creneau, 3, 10, "prof@ecole.fr");

        Assert.Collection(resultat,
            r => Assert.Equal(new DateTime(2026, 3, 17, 10, 0, 0), r.Creneau.Debut),
            r => Assert.Equal(new DateTime(2026, 3, 24, 10, 0, 0), r.Creneau.Debut),
            r => Assert.Equal(new DateTime(2026, 3, 31, 10, 0, 0), r.Creneau.Debut));
        Assert.All(resultat, r => Assert.Equal(DayOfWeek.Tuesday, r.Creneau.Debut.DayOfWeek));
        Assert.All(resultat, r => Assert.Equal(TimeSpan.FromHours(10), r.Creneau.Debut.TimeOfDay));
        Assert.All(resultat, r => Assert.Equal(TimeSpan.FromHours(12), r.Creneau.Fin.TimeOfDay));
        Assert.Equal(TimeSpan.FromDays(7), resultat[1].Creneau.Debut - resultat[0].Creneau.Debut);
    }

    [Fact]
    public void S3_JourFerieEstSauteSansEtreRemplace()
    {
        var service = CreerService();
        var creneau = new Creneau(new DateTime(2026, 3, 31, 10, 0, 0), new DateTime(2026, 3, 31, 12, 0, 0));
        _joursFeries.Setup(j => j.DeLAnnee(2026))
            .Returns(new HashSet<DateTime> { new(2026, 4, 7) });

        var resultat = service.ReserverChaqueSemaine("B204", creneau, 3, 10, "prof@ecole.fr");

        Assert.Equal(2, resultat.Count);
        Assert.DoesNotContain(resultat, r => r.Creneau.Debut.Date == new DateTime(2026, 4, 7));
    }

    [Fact]
    public void S4_ToutesLesReservationsOntLeMemeSerieId()
    {
        var service = CreerService();
        var creneau = new Creneau(new DateTime(2026, 3, 17, 10, 0, 0), new DateTime(2026, 3, 17, 12, 0, 0));

        var resultat = service.ReserverChaqueSemaine("B204", creneau, 2, 10, "prof@ecole.fr");

        Assert.NotEmpty(resultat);
        Assert.All(resultat, r => Assert.Equal(resultat[0].SerieId, r.SerieId));
        Assert.NotNull(resultat[0].SerieId);
    }

    [Fact]
    public void S5_RefusUlterieurAnnuleTouteLaSerieSansE_mail()
    {
        var service = CreerService();
        var creneau = new Creneau(new DateTime(2026, 3, 17, 10, 0, 0), new DateTime(2026, 3, 17, 12, 0, 0));
        _reservationsEnMemoire.Add(new Reservation(
            Guid.NewGuid(), "B204", new Creneau(new DateTime(2026, 3, 24, 10, 0, 0), new DateTime(2026, 3, 24, 12, 0, 0)),
            10, "autre@ecole.fr", 84m));

        Assert.Throws<ConflitReservationException>(() =>
            service.ReserverChaqueSemaine("B204", creneau, 3, 10, "prof@ecole.fr"));

        Assert.DoesNotContain(_reservationsEnMemoire, r => r.EmailOrganisateur == "prof@ecole.fr");
        _notifications.Verify(n => n.Envoyer(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void R9_CapaciteExacteEstAccepteePourUneSerie()
    {
        var service = CreerService();
        var creneau = new Creneau(new DateTime(2026, 3, 17, 10, 0, 0), new DateTime(2026, 3, 17, 11, 0, 0));

        var resultat = service.ReserverChaqueSemaine("B204", creneau, 1, 30, "prof@ecole.fr");

        Assert.Single(resultat);
    }

    [Fact]
    public void R7_OccurrenceDansLeJourAvantMaintenantEstRefusee()
    {
        var service = CreerService();
        var creneau = new Creneau(new DateTime(2026, 3, 16, 8, 0, 0), new DateTime(2026, 3, 16, 9, 0, 0));

        Assert.Throws<ReservationInvalideException>(() =>
            service.ReserverChaqueSemaine("B204", creneau, 1, 10, "prof@ecole.fr"));
    }

    [Fact]
    public void R10_ReservationAnnuleeNeCreerPasDeConflitDansUneSerie()
    {
        var service = CreerService();
        var creneau = new Creneau(new DateTime(2026, 3, 17, 10, 0, 0), new DateTime(2026, 3, 17, 12, 0, 0));
        _reservationsEnMemoire.Add(new Reservation(
            Guid.NewGuid(), "B204", creneau, 10, "autre@ecole.fr", 84m) { Annulee = true });

        var resultat = service.ReserverChaqueSemaine("B204", creneau, 1, 10, "prof@ecole.fr");

        Assert.Single(resultat);
    }
}
