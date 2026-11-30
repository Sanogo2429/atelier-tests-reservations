using Moq;
using Reservations.Interfaces;
using Reservations.Models;
using Reservations.Services;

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
}
