# Cahier des charges : gestion des salles de l'école

Le module gère la réservation des salles, leur facturation, les réservations hebdomadaires et la liste d'attente.

**Ce document fait foi.** Si le code fait autre chose que ce qui est écrit ici, c'est un bug. Si le code fait exactement ce qui est écrit, ce n'est pas un bug, même s'il a l'air bizarre.

Les salles de l'école (implémentation en mémoire) :

| Code | Places | Tarif horaire HT | Remarque |
|------|--------|------------------|----------|
| A101 | 12 | 20,00 € | |
| B204 | 30 | 35,00 € | |
| C302 | 20 | 30,00 € | en maintenance |
| LABO | 16 | 41,75 € | |
| AMPHI | 120 | 90,00 € | |

---

## 1. Réserver une salle

`ReservationService.Reserver(codeSalle, creneau, participants, emailOrganisateur)`

| N° | Règle | Si la règle n'est pas respectée |
|----|-------|----------------------------------|
| R1 | La salle doit exister. | `SalleIntrouvableException` |
| R2 | La salle ne doit pas être en maintenance. | `SalleIndisponibleException` |
| R3 | La fin doit être strictement après le début. | `ReservationInvalideException` |
| R4 | Une réservation tient sur une seule journée. | `ReservationInvalideException` |
| R5 | Durée : 30 minutes minimum, 4 heures maximum, bornes incluses. | `ReservationInvalideException` |
| R6 | L'école est ouverte de 8 h à 20 h. Une réservation peut commencer à 8 h 00 et finir à 20 h 00. | `ReservationInvalideException` |
| R7 | On ne peut pas réserver dans le passé : le début doit être au moins égal à la date et l'heure actuelles. | `ReservationInvalideException` |
| R8 | Il faut au moins 1 participant. | `ReservationInvalideException` |
| R9 | Le nombre de participants ne doit pas dépasser la capacité de la salle. | `CapaciteDepasseeException` |
| R10 | Le créneau ne doit avoir aucune minute en commun avec une réservation **active** de la même salle. Deux créneaux bout à bout (10 h-12 h puis 12 h-14 h) sont autorisés. | `ConflitReservationException` |
| R11 | Une réservation enregistrée envoie **un seul e-mail de confirmation, à l'organisateur**. | — |
| R12 | Le prix TTC de la réservation est calculé selon la section 4 et enregistré dans la réservation. | — |

`VerifierDisponibilite(codeSalle, creneau, participants)` applique les règles R1 à R10 sans rien enregistrer.

## 2. Annuler une réservation

`ReservationService.Annuler(idReservation, emailDemandeur)`

| N° | Règle | Si la règle n'est pas respectée |
|----|-------|----------------------------------|
| R13 | La réservation doit exister. | `ReservationIntrouvableException` |
| R14 | Seul l'organisateur peut annuler. Les adresses e-mail sont comparées **sans tenir compte des majuscules** ni des espaces autour. | `AnnulationNonAutoriseeException` |
| R15 | Une réservation annulée n'est plus active : elle libère son créneau (voir R10). | — |
| R16 | L'annulation déclenche le traitement de la liste d'attente (section 6). | — |

## 3. Rechercher les salles disponibles

`ReservationService.RechercherSallesDisponibles(creneau, participants)`

| N° | Règle |
|----|-------|
| R17 | Le créneau doit respecter les règles R3 à R7. |
| R18 | Ne renvoie que les salles qui ont assez de places, qui sont libres sur tout le créneau et qui ne sont pas en maintenance. |
| R19 | Les salles sont triées par capacité croissante, puis par code. |
| R20 | Le résultat est une **liste figée** : il ne change pas si une réservation est faite après la recherche. |

## 4. Tarifs

`TarificationService.CalculerPrixTTC(salle, creneau, emailClient)`

| N° | Règle |
|----|-------|
| T1 | Le type de client dépend de son adresse e-mail (sans tenir compte des majuscules) : se termine par `@ecole.fr` → **personnel**, gratuit ; se termine par `@etudiant.ecole.fr` → **étudiant**, demi-tarif ; toute autre adresse → **externe**, plein tarif. |
| T2 | La durée est facturée au **quart d'heure entamé** : 1 h 10 est facturée 1 h 15. |
| T3 | Les minutes **après 18 h** sont majorées de 25 %. Seule la partie après 18 h est majorée. L'arrondi au quart d'heure s'applique séparément à la partie avant 18 h et à la partie après 18 h. |
| T4 | La remise étudiant s'applique au prix HT, majoration comprise. |
| T5 | TVA : 20 %. |
| T6 | Le prix TTC est arrondi au centime le plus proche. Un demi-centime est arrondi **au centime supérieur** : 12,525 € → 12,53 €. |

Exemple : B204 (35 € HT/h), client externe, 17 h-19 h → 1 h normale + 1 h majorée = 35 + 43,75 = 78,75 € HT → **94,50 € TTC**.

## 5. Réservations hebdomadaires

`ReservationRecurrenteService.ReserverChaqueSemaine(codeSalle, premierCreneau, nombreSemaines, participants, email)`

| N° | Règle | Si la règle n'est pas respectée |
|----|-------|----------------------------------|
| S1 | Une série compte de 1 à 15 semaines. | `ReservationInvalideException` |
| S2 | La série réserve le même créneau, le même jour de la semaine, pendant `nombreSemaines` semaines consécutives. |  |
| S3 | Les semaines où le jour tombe un **jour férié** sont sautées, sans être remplacées. |  |
| S4 | Toutes les réservations de la série portent le même `SerieId`. |  |
| S5 | **Tout ou rien** : si une seule occurrence est refusée (conflit, règle non respectée), aucune réservation de la série n'est enregistrée et aucun e-mail n'est envoyé. | L'exception de l'occurrence refusée |

## 6. Liste d'attente

`ListeAttenteService.Inscrire(codeSalle, creneau, participants, email)` et `TraiterLiberation(reservationAnnulee)`

| N° | Règle |
|----|-------|
| L1 | Une demande enregistre la date et l'heure de l'inscription. |
| L2 | Quand une réservation est annulée, on cherche les demandes de la même salle dont le créneau tient entièrement dans le créneau libéré. |
| L3 | Parmi elles, **seule la demande la plus ancienne** est prévenue par e-mail. |
| L4 | La demande prévenue est **retirée** de la liste d'attente. |
