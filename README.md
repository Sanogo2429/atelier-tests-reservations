# Kit atelier : méthodologie des tests (C#)

Ce module gère les salles de l'école : réservations, tarifs, réservations hebdomadaires et liste d'attente. Il compile et il a l'air de marcher.

**Il contient des bugs.** Combien ? On ne vous le dit pas. Votre mission : en trouver le plus possible, les prouver par des tests, puis les corriger.

Attention : certains morceaux de code ont l'air faux mais sont corrects. Corriger du code qui n'était pas buggé vous coûte des points. Seul un test, basé sur le cahier des charges, peut trancher.

---

## Contenu du kit

```
ReservationKit/
├── src/Reservations/          Le code à tester (les bugs sont quelque part par là)
│   ├── Models/                Salle, Reservation, Creneau, DemandeAttente
│   ├── Validation/            Les règles d'un créneau et des participants
│   ├── Services/              Réservation, tarifs, récurrence, liste d'attente
│   ├── Interfaces/            Dépôts, e-mails, horloge, jours fériés (à remplacer par des mocks)
│   ├── Infrastructure/        Implémentations en mémoire
│   └── Exceptions/            Les erreurs métier
├── demo/Reservations.Demo/    Une application console pour essayer le module
├── tests/Reservations.Tests/  Vos tests (xUnit + Moq), un exemple est fourni
├── docs/
│   ├── CAHIER_DES_CHARGES.md  Les règles métier : votre référence
│   └── BUGS.md                Votre rapport de bugs, à compléter
└── .github/workflows/         La pipeline qui lance les tests à chaque push
```

## Démarrer

Prérequis : le **SDK .NET 8** et Visual Studio 2022 (ou VS Code / Rider).

```bash
dotnet restore
dotnet build
dotnet test
```

Vous devez voir **1 test réussi**. Si c'est le cas, le kit est prêt.

Dans Visual Studio : ouvrez `ReservationKit.sln`, puis menu **Test › Explorateur de tests › Exécuter tout**.

## Essayer l'application

```bash
dotnet run --project demo/Reservations.Demo                 # menu interactif
dotnet run --project demo/Reservations.Demo -- --scenario   # scénario de démonstration
```

La démo sert à **explorer** : réserver, annuler, rechercher, voir les prix et les e-mails envoyés.
Si quelque chose vous paraît bizarre, comparez avec le cahier des charges… puis prouvez-le avec un test.
Tous les bugs ne se voient pas dans la démo.

## Mesurer la couverture

```bash
dotnet test --collect:"XPlat Code Coverage"
```

Le rapport est écrit dans `tests/Reservations.Tests/TestResults/…/coverage.cobertura.xml`.
Pour une version lisible en HTML :

```bash
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:coverage-report
```

Puis ouvrez `coverage-report/index.html`.

## La méthode, pour chaque bug

1. **Lire** une règle du cahier des charges.
2. **Écrire un test** qui vérifie cette règle, en pensant aux cas normaux, aux cas limites et aux cas d'erreur.
3. **Lancer le test.** S'il est **rouge**, vous avez trouvé un bug : notez-le dans `docs/BUGS.md`.
4. **Corriger** le code dans `src/`, sans modifier les interfaces publiques.
5. **Relancer tous les tests.** Le nouveau test doit passer au **vert**, et aucun autre ne doit casser.

Un bug corrigé sans test qui le prouve ne compte pas.

## Ce qu'on attend de vous

- Au moins un test par règle du cahier des charges.
- Des mocks Moq pour les dépôts, les notifications, l'horloge et les jours fériés : **aucun test ne doit dépendre de l'heure réelle**.
- Des `[Theory]` avec `[InlineData]` pour les cas limites et les calculs de prix.
- Des tests d'exceptions (`Assert.Throws<…>`).
- Une couverture d'au moins **70 %**.
- `docs/BUGS.md` complété.
- La pipeline GitHub Actions au vert.

## Règles

- Ne modifiez pas le cahier des charges : c'est lui qui fait foi.
- Un commit par bug corrigé, avec un message clair (`fix(R9): capacité exacte acceptée`).
- L'IA est autorisée, mais chaque membre du groupe doit pouvoir expliquer chaque test.

Bon courage !
