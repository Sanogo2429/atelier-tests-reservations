# Rapport de bugs : groupe [C.A.S.P.D]

Membres : [Cherif;Aka;Sanogo;Pascal;Dexta]

Un bug ne compte que s'il est **prouvé par un test** : le test échoue avant la correction et passe après.

| N° | Règle concernée | Fichier | Description du bug | Test qui le prouve | Correction apportée | Trouvé par |
|---|---|---|---|---|---|---|
| 1 | R11 | ReservationService.cs | Confirmation envoyée au responsable de salle au lieu de l'organisateur. | `R11_Reserver_EnvoieConfirmationOrganisateur` | Remplacement de `salle.EmailResponsable` par `emailOrganisateur`. | [cherif] |
| 2 | R14 | ReservationService.cs | Annulation refusée en cas de différences de casse ou d'espaces périphériques dans l'adresse e-mail. | `R14_Annuler_OrganisateurAutorise` | Utilisation de `Trim()` et de `StringComparison.OrdinalIgnoreCase`. | [Cherif] |
| 3 | R15 | ReservationService.cs | Une réservation annulée bloque encore le créneau. | `R15_ReservationAnnulee_LibereCreneau` | Ajout de `!r.Annulee` dans `EstEnConflit`. | [Cherif] |
| 4 | R18 | ReservationService.cs | Les salles en maintenance apparaissent dans la recherche. | `R18_Rechercher_ExclutSallesEnMaintenance` | Ajout de `.Where(s => !s.EnMaintenance)`. | [Cherif] |
| 5 | R20 | ReservationService.cs | Le résultat de recherche change après une nouvelle réservation à cause de l'exécution différée de LINQ. | `R20_Rechercher_RetourneListeFigee` | Ajout de `.ToList()` pour figer le résultat. | [Cherif] |
| 6 | R7 | ReglesReservation.cs | Une réservation à une heure passée de la journée est autorisée. | `R3_R7_Reserver_CreneauInvalide_LeveException` (16/03/2026, 08 h–10 h) | Comparaison de `creneau.Debut` avec `maintenant` plutôt que `maintenant.Date`. | [Cherif] |
| 7 | R5 | ReglesReservation.cs | Une durée de 4 h 01 est autorisée car seule la composante entière des heures est comparée. | `R3_R7_Reserver_CreneauInvalide_LeveException` (17/03/2026, 10 h–14 h 01) | Comparaison directe de `creneau.Duree` avec `DureeMax`. | [Cherif] |
<!-- | 8 | R9 | ReglesReservation.cs | Une réservation à capacité exacte est refusée. | `R9_Reserver_CapaciteExacte_Autorisee` | Remplacement de `>=` par `>` dans la vérification de capacité. | [Cherif] | -->

## Fausses pistes

| Fichier / méthode | Ce qu'on soupçonnait | Test qui prouve que c'est correct |
|---|---|---|
| À compléter si une fausse piste a réellement été constatée | — | — |

Aucune fausse piste formellement documentée dans cette contribution à ce stade.

## Couverture finale

Mesure intermédiaire du 9 décembre 2026, avant intégration du travail collectif.

- Tests : 33 réussis, 0 échoué, 0 ignoré.
- Couverture des lignes : 71 % (194 sur 273), contre 53,1 % initialement.
- Couverture des branches : 66,6 % (44 sur 66), contre 34,8 % initialement.
- Outils : xUnit, Moq, Coverlet et ReportGenerator.
- Extrait du rapport : 194 lignes couvertes, 79 non couvertes ; 44 branches couvertes sur 66.

Le seuil de 70 % de couverture des lignes est atteint sur la version actuelle. La mesure définitive sera actualisée après intégration des contributions du groupe.

## Ce qu'on a appris

Ce travail nous a permis de comprendre l'importance des tests unitaires pour détecter les bugs.
Nous avons appliqué la méthode Rouge – Correction – Vert afin de vérifier les corrections et prévenir les régressions.
Nous avons utilisé xUnit pour écrire les tests et Moq pour simuler les dépendances.
Enfin, la couverture du code nous a permis d'identifier les parties insuffisamment testées.
