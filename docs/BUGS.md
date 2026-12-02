# Rapport de bugs : groupe [nom du groupe]

Membres : [prénom nom], [prénom nom], [prénom nom]

Un bug ne compte que s'il est **prouvé par un test** : le test échoue avant la correction et passe après.

| N° | Règle concernée | Fichier | Description du bug | Test qui le prouve | Correction apportée | Trouvé par |
|----|-----------------|---------|--------------------|--------------------|---------------------|-----------|
| 1 | S3 | `ReservationRecurrenteService.cs` | La comparaison des jours fériés comparait directement `DateTime`, alors que les jours fériés sont enregistrés à minuit. | `S3_JourFerieEstSauteSansEtreRemplace` | Comparaison faite sur la partie date uniquement. | Groupe |
| 2 | S5 | `ReservationRecurrenteService.cs` | Les réservations étaient enregistrées une par une : une occurrence ultérieure refusée pouvait laisser les précédentes enregistrées et des e-mails envoyés. | `S5_RefusUlterieurAnnuleTouteLaSerieSansE_mail` | Toutes les occurrences sont vérifiées avant toute réservation ou notification. | Groupe |
| 3 | R9/S5 | `ReglesReservation.cs` | La capacité exacte était refusée à cause d'une comparaison `>=` au lieu de `>`. | `R9_CapaciteExacteEstAccepteePourUneSerie` | Une salle accepte exactement autant de participants que sa capacité. | Groupe |
| 4 | R7/S5 | `ReglesReservation.cs` | Une réservation commençant avant l'heure actuelle mais dans la journée courante n'était pas considérée comme passée. | `R7_OccurrenceDansLeJourAvantMaintenantEstRefusee` | Comparaison faite sur la date et l'heure actuelles complètes. | Groupe |
| 5 | R10/S5 | `ReservationService.cs` | Une réservation annulée restait considérée active dans la détection des conflits. | `R10_ReservationAnnuleeNeCreerPasDeConflitDansUneSerie` | Les réservations annulées sont exclues de la détection de conflit. | Groupe |

## Fausses pistes

Le code qu'on a cru buggé, et le test qui a montré qu'il était correct :

| Fichier / méthode | Ce qu'on soupçonnait | Test qui prouve que c'est correct |
|-------------------|----------------------|-----------------------------------|
| | | |

## Couverture finale

- Couverture des lignes : 54,68 % sur l'ensemble des lignes du projet, soit 146 lignes couvertes sur 267.
- Rapport XPlat : `tests/Reservations.Tests/TestResults/9c31b8ed-9624-4008-8a8f-bbd6999cf2e4/coverage.cobertura.xml`
- Périmètre de cette modification : tests et corrections des règles S1 à S5.

## Ce qu'on a appris

Une réservation hebdomadaire doit être validée comme une série entière avant tout ajout en base. Les jours fériés doivent être comparés par date, sans tenir compte de l'heure. Toutes les occurrences doivent partager le même identifiant de série, tandis qu'une occurrence refusée interdit l'enregistrement complet de la série. Les réservations annulées ne doivent plus créer de conflit. Enfin, les tests doivent utiliser une horloge simulée pour rester indépendants de l'heure réelle.
