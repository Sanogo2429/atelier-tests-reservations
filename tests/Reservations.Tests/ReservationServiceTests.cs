using Moq;
using Reservations.Interfaces;
using Reservations.Models;
using Reservations.Services;
using Reservations.Exceptions;

namespace Reservations.Tests;

/// <summary>
/// Un exemple pour vous montrer la structure : Arrange / Act / Assert,
/// avec des mocks Moq à la place de la base de données, des e-mails et de l'horloge.
/// Créez vos propres fichiers de tests à côté (un par service, par exemple).
/// </summary>
public class ReservationServiceTests
{
    // Une date fixe : vos tests ne doivent jamais dépendre de l'heure réelle.
    private static readonly DateTime Maintenant = new(2026, 3, 16, 9, 0, 0); // lundi 16 mars 2026, 9 h

    private readonly Mock<ISalleRepository> _salles = new();
    private readonly Mock<IReservationRepository> _reservations = new();
    private readonly Mock<IListeAttenteRepository> _listeAttente = new();
    private readonly Mock<INotificationService> _notifications = new();
    private readonly Mock<IHorloge> _horloge = new();

    public ReservationServiceTests()
    {
        _horloge.Setup(h => h.Maintenant).Returns(Maintenant);
        _salles.Setup(s => s.Trouver("B204")).Returns(new Salle("B204", 30, 35.00m, "accueil@ecole.fr"));
        _reservations.Setup(r => r.ParSalle(It.IsAny<string>())).Returns(new List<Reservation>());
        _listeAttente.Setup(l => l.ParSalle(It.IsAny<string>())).Returns(new List<DemandeAttente>());
    }

    private ReservationService CreerService()
    {
        var tarification = new TarificationService();
        var attente = new ListeAttenteService(_listeAttente.Object, _salles.Object, _notifications.Object, _horloge.Object);
        return new ReservationService(_salles.Object, _reservations.Object, _notifications.Object, _horloge.Object, tarification, attente);
    }

    [Fact]
    public void Reserver_CreneauLibre_EnregistreLaReservation()
    {
        // Arrange
        var service = CreerService();
        var creneau = new Creneau(new DateTime(2026, 3, 17, 10, 0, 0), new DateTime(2026, 3, 17, 12, 0, 0));

        // Act
        var reservation = service.Reserver("B204", creneau, 10, "prof@ecole.fr");

        // Assert
        Assert.Equal("B204", reservation.CodeSalle);
        _reservations.Verify(r => r.Ajouter(It.IsAny<Reservation>()), Times.Once);
    }
    [Fact]
    public void R11_Reserver_EnvoieConfirmationOrganisateur()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        string emailOrganisateur = "prof@ecole.fr";

        // Act
        service.Reserver("B204", creneau, 10, emailOrganisateur);

        // Assert
        _notifications.Verify(
            n => n.Envoyer(
                emailOrganisateur,
                It.IsAny<string>(),
                It.IsAny<string>()
            ),
            Times.Once()
        );

        _notifications.Verify(
            n => n.Envoyer(
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<string>()
            ),
            Times.Once()
        );
    }
    [Theory]
    [InlineData("prof@ecole.fr")]
    [InlineData("PROF@ECOLE.FR")]
    [InlineData(" prof@ecole.fr ")]
    [InlineData(" PROF@ECOLE.FR ")]
    public void R14_Annuler_OrganisateurAutorise(string emailDemandeur)
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        var id = Guid.NewGuid();

        var reservation = new Reservation(
            id,
            "B204",
            creneau,
            10,
            "prof@ecole.fr",
            0m,
            null
        );

        _reservations.Setup(r => r.Trouver(id))
            .Returns(reservation);

        // Act
        service.Annuler(id, emailDemandeur);

        // Assert
        Assert.True(reservation.Annulee);

        _reservations.Verify(
            r => r.MettreAJour(reservation),
            Times.Once()
        );
    }

    [Fact]
    public void R14_Annuler_AutrePersonne_Refuse()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        var id = Guid.NewGuid();

        var reservation = new Reservation(
            id,
            "B204",
            creneau,
            10,
            "prof@ecole.fr",
            0m,
            null
        );

        _reservations.Setup(r => r.Trouver(id))
            .Returns(reservation);

        // Act + Assert
        Assert.Throws<AnnulationNonAutoriseeException>(
            () => service.Annuler(id, "autre@ecole.fr")
        );

        Assert.False(reservation.Annulee);

        _reservations.Verify(
            r => r.MettreAJour(It.IsAny<Reservation>()),
            Times.Never()
        );
    }
    [Fact]
    public void R15_ReservationAnnulee_LibereCreneau()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        var ancienneReservation = new Reservation(
            Guid.NewGuid(),
            "B204",
            creneau,
            10,
            "prof@ecole.fr",
            0m,
            null
        );

        ancienneReservation.Annulee = true;

        _reservations.Setup(r => r.ParSalle("B204"))
            .Returns(new List<Reservation>
            {
            ancienneReservation
            });

        // Act
        var nouvelleReservation = service.Reserver(
            "B204",
            creneau,
            10,
            "prof@ecole.fr"
        );

        // Assert
        Assert.Equal("B204", nouvelleReservation.CodeSalle);

        _reservations.Verify(
            r => r.Ajouter(It.IsAny<Reservation>()),
            Times.Once()
        );
    }

    [Fact]
    public void R10_ReservationActive_BloqueCreneau()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        var ancienneReservation = new Reservation(
            Guid.NewGuid(),
            "B204",
            creneau,
            10,
            "prof@ecole.fr",
            0m,
            null
        );

        ancienneReservation.Annulee = false;

        _reservations.Setup(r => r.ParSalle("B204"))
            .Returns(new List<Reservation>
            {
            ancienneReservation
            });

        // Act + Assert
        Assert.Throws<ConflitReservationException>(
            () => service.Reserver(
                "B204",
                creneau,
                10,
                "prof@ecole.fr"
            )
        );

        _reservations.Verify(
            r => r.Ajouter(It.IsAny<Reservation>()),
            Times.Never()
        );
    }
    [Fact]
    public void R18_Rechercher_ExclutSallesEnMaintenance()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        var salleDisponible = new Salle(
            "B204", 30, 35.00m, "accueil@ecole.fr"
        );

        var salleMaintenance = new Salle(
            "C302", 20, 30.00m, "accueil@ecole.fr"
        )
        {
            EnMaintenance = true
        };

        _salles.Setup(s => s.Toutes())
            .Returns(new List<Salle>
            {
            salleDisponible,
            salleMaintenance
            });

        // Act
        var resultat = service
            .RechercherSallesDisponibles(creneau, 10)
            .ToList();

        // Assert
        Assert.Contains(resultat, s => s.Code == "B204");

        Assert.DoesNotContain(
            resultat, s => s.Code == "C302"
        );
    }
    [Fact]
    public void R20_Rechercher_RetourneListeFigee()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        var salle = new Salle(
            "B204", 30, 35.00m, "accueil@ecole.fr"
        );

        var reservations = new List<Reservation>();

        _salles.Setup(s => s.Toutes())
            .Returns(new List<Salle> { salle });

        _reservations.Setup(r => r.ParSalle("B204"))
            .Returns(reservations);

        _reservations.Setup(
            r => r.Ajouter(It.IsAny<Reservation>())
        ).Callback<Reservation>(
            r => reservations.Add(r)
        );

        // Act
        var resultat = service
            .RechercherSallesDisponibles(creneau, 10);

        Assert.Contains(resultat, s => s.Code == "B204");

        service.Reserver(
            "B204", creneau, 10, "prof@ecole.fr"
        );

        // Assert
        Assert.Contains(resultat, s => s.Code == "B204");

        var nouvelleRecherche = service
            .RechercherSallesDisponibles(creneau, 10);

        Assert.DoesNotContain(
            nouvelleRecherche, s => s.Code == "B204"
        );
    }
    // R1 - Salle inexistante
    [Fact]
    public void R1_Reserver_SalleInexistante_LeveException()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        // Act et Assert
        Assert.Throws<SalleIntrouvableException>(() =>
            service.Reserver(
                "INCONNUE", creneau, 10, "prof@ecole.fr"
            )
        );
    }

    // R2 - Salle en maintenance
    [Fact]
    public void R2_Reserver_SalleEnMaintenance_LeveException()
    {
        // Arrange
        var service = CreerService();

        var salle = new Salle(
            "C302", 20, 30.00m, "accueil@ecole.fr"
        )
        {
            EnMaintenance = true
        };

        _salles.Setup(s => s.Trouver("C302"))
            .Returns(salle);

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        // Act et Assert
        Assert.Throws<SalleIndisponibleException>(() =>
            service.Reserver(
                "C302", creneau, 10, "prof@ecole.fr"
            )
        );
    }

    // R13 - Reservation inexistante
    [Fact]
    public void R13_Annuler_ReservationInexistante_LeveException()
    {
        // Arrange
        var service = CreerService();

        var idReservation = Guid.NewGuid();

        // Act et Assert
        Assert.Throws<ReservationIntrouvableException>(() =>
            service.Annuler(
                idReservation, "prof@ecole.fr"
            )
        );
    }
    // R3 a R7 - Verification des creneaux invalides

    [Theory]
    [InlineData("2026-03-17 12:00", "2026-03-17 10:00")] // R3
    [InlineData("2026-03-17 10:00", "2026-03-17 10:00")] // R3
    [InlineData("2026-03-17 19:00", "2026-03-18 09:00")] // R4
    [InlineData("2026-03-17 10:00", "2026-03-17 10:29")] // R5
    [InlineData("2026-03-17 10:00", "2026-03-17 14:01")] // R5
    [InlineData("2026-03-17 07:59", "2026-03-17 09:00")] // R6
    [InlineData("2026-03-17 19:00", "2026-03-17 20:01")] // R6
    [InlineData("2026-03-16 08:00", "2026-03-16 10:00")] // R7
    public void R3_R7_Reserver_CreneauInvalide_LeveException(
        string debut, string fin)
    {
        // Arrange
        var service = CreerService();

        // Act et Assert
        Assert.Throws<ReservationInvalideException>(() =>
        {
            var creneau = new Creneau(
                DateTime.Parse(debut),
                DateTime.Parse(fin)
            );

            service.Reserver(
                "B204", creneau, 10, "prof@ecole.fr"
            );
        });
    }
    // R9 - La capacité maximale doit être autorisée

    [Fact]
    public void R9_Reserver_CapaciteExacte_Autorisee()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        // Act
        var reservation = service.Reserver(
            "B204", creneau, 30, "prof@ecole.fr"
        );

        // Assert
        Assert.NotNull(reservation);

        _reservations.Verify(
            r => r.Ajouter(It.IsAny<Reservation>()),
            Times.Once
        );
    }
    // R5, R6, R7 et R8 - Valeurs limites autorisees

    [Theory]
    [InlineData("2026-03-17 08:00", "2026-03-17 08:30")]
    [InlineData("2026-03-17 16:00", "2026-03-17 20:00")]
    [InlineData("2026-03-16 09:00", "2026-03-16 10:00")]
    public void R5_R8_Reserver_ValeursLimites_Autorisees(
        string debut, string fin)
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            DateTime.Parse(debut),
            DateTime.Parse(fin)
        );

        // Act
        var reservation = service.Reserver(
            "B204", creneau, 1, "prof@ecole.fr"
        );

        // Assert
        Assert.NotNull(reservation);
    }


    // R8 - Refuser zero participant

    [Fact]
    public void R8_Reserver_ZeroParticipant_LeveException()
    {
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        Assert.Throws<ReservationInvalideException>(() =>
            service.Reserver(
                "B204", creneau, 0, "prof@ecole.fr"
            )
        );
    }


    // R9 - Refuser le depassement de capacite

    [Fact]
    public void R9_Reserver_CapaciteDepassee_LeveException()
    {
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        Assert.Throws<CapaciteDepasseeException>(() =>
            service.Reserver(
                "B204", creneau, 31, "prof@ecole.fr"
            )
        );
    }
    [Fact]
    public void R10_Reserver_CreneauxConsecutifs_Autorises()
    {
        // Arrange
        var service = CreerService();

        var premierCreneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        var reservationExistante = new Reservation(
            Guid.NewGuid(), "B204", premierCreneau,
            10, "prof@ecole.fr", 0m, null
        );

        _reservations.Setup(r => r.ParSalle("B204"))
            .Returns(new List<Reservation>
            {
            reservationExistante
            });

        var secondCreneau = new Creneau(
            new DateTime(2026, 3, 17, 12, 0, 0),
            new DateTime(2026, 3, 17, 14, 0, 0)
        );

        // Act
        var reservation = service.Reserver(
            "B204", secondCreneau, 10, "prof@ecole.fr"
        );

        // Assert
        Assert.NotNull(reservation);
    }
    [Fact]
    public void R17_Rechercher_CreneauInvalide_LeveException()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 10, 15, 0)
        );

        // Act et Assert
        Assert.Throws<ReservationInvalideException>(() =>
            service.RechercherSallesDisponibles(creneau, 10)
        );
    }
    [Fact]
    public void R18_R19_Rechercher_FiltreEtTrieLesSalles()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        _salles.Setup(s => s.Toutes())
            .Returns(new List<Salle>
            {
            new Salle("B204", 30, 35m, "accueil@ecole.fr"),
            new Salle("B102", 20, 30m, "accueil@ecole.fr"),
            new Salle("A101", 12, 20m, "accueil@ecole.fr"),
            new Salle("A102", 20, 30m, "accueil@ecole.fr"),
            new Salle("LABO", 16, 41.75m, "accueil@ecole.fr")
            });

        var reservationExistante = new Reservation(
            Guid.NewGuid(), "LABO", creneau,
            10, "prof@ecole.fr", 0m, null
        );

        _reservations.Setup(r => r.ParSalle("LABO"))
            .Returns(new List<Reservation>
            {
            reservationExistante
            });

        // Act
        var resultat = service
            .RechercherSallesDisponibles(creneau, 15)
            .Select(s => s.Code)
            .ToArray();

        // Assert
        Assert.Equal(
            new[] { "A102", "B102", "B204" },
            resultat
        );
    }
    // R12 - Verifier le prix TTC enregistre

    [Fact]
    public void R12_Reserver_EnregistrePrixTTC()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        // Act
        var reservation = service.Reserver(
            "B204", creneau, 10, "client@gmail.com"
        );

        // Assert
        Assert.Equal(84m, reservation.PrixTTC);

        _reservations.Verify(
            r => r.Ajouter(It.Is<Reservation>(
                res => res.PrixTTC == 84m)),
            Times.Once
        );
    }
    // R16 - Declencher le traitement de la liste d'attente

    [Fact]
    public void R16_Annuler_DeclencheListeAttente()
    {
        // Arrange
        var service = CreerService();

        var creneau = new Creneau(
            new DateTime(2026, 3, 17, 10, 0, 0),
            new DateTime(2026, 3, 17, 12, 0, 0)
        );

        var reservation = new Reservation(
            Guid.NewGuid(),
            "B204",
            creneau,
            10,
            "prof@ecole.fr",
            0m,
            null
        );

        var demande = new DemandeAttente(
            Guid.NewGuid(),
            "B204",
            creneau,
            10,
            "attente@gmail.com",
            Maintenant
        );

        _reservations.Setup(r => r.Trouver(reservation.Id))
            .Returns(reservation);

        _listeAttente.Setup(l => l.ParSalle("B204"))
            .Returns(new List<DemandeAttente>
            {
            demande
            });

        // Act
        service.Annuler(reservation.Id, "prof@ecole.fr");

        // Assert
        Assert.True(reservation.Annulee);

        _notifications.Verify(
            n => n.Envoyer(
                "attente@gmail.com",
                "Une salle s'est libérée",
                It.IsAny<string>()
            ),
            Times.Once
        );
    }
}
