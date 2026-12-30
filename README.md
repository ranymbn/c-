# Bibliothèque ITBS — C# Windows Forms / MVC

Application de bureau Windows en C# (.NET 8), organisée en architecture MVC et avec une interface modernisée.

## Architecture
- `Models/` : objets métier et leurs règles (`AppUser`, `Book`, `Category`, `Loan`, `Zone`, `Place`, `Reservation`, `AccessCode`, `Notification`).
- `Views/` : écrans Windows Forms (`LoginView`, `RegisterView`, `MainView`) et éléments d'interface (`Theme`, `Icons`, `Widgets`, `MessageView`, `ReservationCard`, `SeatMapControl`).
- `Controllers/` : authentification, tableau de bord, catalogue, emprunts, réservations, espaces, accès par QR Code et notifications.
- `Data/` : accès SQLite (un repository par sujet) et initialisation du schéma.

Les vues présentent les données et transmettent les actions aux contrôleurs. Les contrôleurs portent les règles métier et utilisent la couche Data.

## Ouvrir et exécuter
1. Installer Visual Studio 2022 avec la charge de travail **Développement .NET Desktop**.
2. Installer le SDK **.NET 8**.
3. Extraire le ZIP.
4. Ouvrir `BibliothequeITBS.sln`.
5. Attendre la restauration NuGet.
6. Choisir le projet `BibliothequeITBS` comme projet de démarrage.
7. Faire **Générer > Générer la solution**, puis appuyer sur `F5`.

## Comptes de démonstration
- Étudiant : `etudiant` / `1234`
- Bibliothécaire : `biblio` / `1234`

La base est créée automatiquement dans `%LOCALAPPDATA%\\BibliothequeITBS\\bibliotheque.db`.

## Fonctionnalités
- Connexion avec deux rôles.
- Tableau de bord statistique.
- Catalogue, recherche, filtre, ajout, modification et suppression des livres.
- Demande, acceptation, retour et annulation des emprunts (par l'étudiant ou par le bibliothécaire).
- Annulation automatique des demandes non récupérées après 24 h et passage en retard.
- Gestion des zones et des places.
- Réservation avec contrôle des conflits de place et de créneau.
- Confirmation et annulation des réservations.
- QR Codes d'entrée et de sortie : code personnel de chaque réservation, ou code affiché par la bibliothèque, acceptés tous les deux par la borne.
- Notifications locales et marquage comme lues.

## Limites pédagogiques
- Le QR Code est généré mais le scan par webcam n'est pas encore intégré.
- Les règles automatiques sont vérifiées au lancement et chaque minute pendant que l'application tourne.
- La base SQLite est locale à l'ordinateur. Pour un usage multi-postes, prévoir une base centralisée et une authentification renforcée.
