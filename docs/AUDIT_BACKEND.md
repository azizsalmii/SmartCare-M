# SmartCare — Audit Backend (Phase 1)

> Statut au 22 décembre 2026, après reprise : le constat ci-dessous décrit le dossier **avant** reconstruction. Les sources métier étaient absentes. Elles ont été reconstruites sur `Program.cs`. Le contrat actuel est dans `docs/BACKEND.md`. La base `SmartCareDb` n’existait pas ; la migration `InitialCreate` l’a créée vide. Aucune base existante n’a été réinitialisée.

Date : 22 décembre 2026  
Périmètre : dossier `c:\Users\AZI.SALMI\Downloads\smartcare` uniquement.  
Méthode : inventaire disque, lecture de chaque fichier source, `dotnet build`.  
Règle : aucun endpoint n’est documenté s’il n’est pas présent dans le code compilable.

## Verdict

Le dépôt n’est pas un backend SmartCare utilisable. C’est un hôte ASP.NET Core dont la composition (`Program.cs`) décrit une architecture complète, mais dont les projets de code métier sont absents.

| Constat | Preuve |
|---|---|
| Compilation | **Échec**. 5 erreurs `CS0234`. |
| Git | Aucun dépôt `.git`. Aucun historique récupérable. |
| Flutter | Aucun projet Dart dans ce dossier. |
| Endpoints métier | **Zéro**. Aucun controller sur le disque. |
| Migrations EF | **Aucune**. |
| User Secrets JWT | Dossier `4bb1058b-cf0d-4142-ae49-e5dc9b192997` **absent**. `Jwt:Key` n’est pas dans `appsettings.json`. |

`dotnet build` (SDK 11.0.101, cible `net8.0`) échoue sur :

- `SmartCare.API.Data`
- `SmartCare.API.Handlers`
- `SmartCare.API.Models`
- `SmartCare.API.Services`
- `SmartCare.API.Settings`

Ces espaces de noms sont importés par `Program.cs` et n’ont aucun fichier `.cs` correspondant.

Conséquence pour le frontend : **il n’existe aucun contrat JSON réel** (DTO, route, code HTTP métier) à intégrer. Inventer des URL à partir du cahier des charges violerait la consigne du projet.

## Inventaire réel des fichiers

| Fichier | Rôle observé |
|---|---|
| `Program.cs` | Composition racine. Seul fichier métier substantiel. |
| `SmartCare.API.csproj` | Web API `net8.0`, nullable, implicit usings. |
| `SmartCare.API.csproj.Backup.tmp` | Ancien csproj (autre `UserSecretsId`, sans MailKit). |
| `appsettings.json` | SQL Server, JWT partiel, clinique, SMTP, CORS. |
| `appsettings.Development.json` | Niveaux de log seulement. |
| `SmartCare.API.http` | Un seul appel : `GET /health`. |
| `WeatherForecast.cs` | Modèle du template Visual Studio. **Non référencé.** Aucune route. |
| `SmartCare.API.csproj.user` | Profil de debug `https`. |

Packages déclarés :

- `Microsoft.AspNetCore.Authentication.JwtBearer` 8.0.11
- `Microsoft.EntityFrameworkCore.SqlServer` 8.0.11
- `Microsoft.EntityFrameworkCore.Tools` 8.0.11
- `Swashbuckle.AspNetCore` 6.6.2
- `MailKit` 5.0.0

MailKit est référencé. `Program.cs` n’enregistre aucun client SMTP. La section `Smtp` de `appsettings.json` a un hôte et une adresse expéditeur vides. L’envoi d’e-mails n’est pas branché dans le code présent.

## Ce que `Program.cs` configure réellement

Ces comportements existent dans le fichier d’entrée. Ils ne peuvent pas s’exécuter tant que les types manquants ne sont pas restaurés, car le projet ne compile pas.

### Pipeline HTTP

Ordre observé :

1. Gestionnaire d’exceptions global (`UseExceptionHandler` + `AddProblemDetails`).
2. Swagger et Swagger UI **uniquement en Development**.
3. Forwarded headers (`X-Forwarded-For`, `X-Forwarded-Proto`).
4. Redirection HTTPS.
5. CORS politique `Frontend`.
6. Rate limiter.
7. Authentification JWT puis autorisation.
8. `GET /health`.
9. `MapControllers()` — aucun controller à mapper.
10. `AdminSeeder.SeedAsync` au démarrage — type absent.

### JSON

Les enums des controllers (s’ils existaient) seraient sérialisés en **chaînes** (`JsonStringEnumConverter`), pas en entiers.

### Base de données

```
Server=.\SQLEXPRESS;Database=SmartCareDb;Trusted_Connection=True;TrustServerCertificate=True;
```

`SmartCareDbContext` est enregistré avec SQL Server. Le contexte, les entités et les migrations ne sont pas dans le dossier. L’audit ne peut pas confirmer le schéma, les index, ni les contraintes d’unicité (doubles réservations incluses).

### Santé

`GET /health` est le **seul endpoint dont l’URL est écrite dans le code**.

Réponse prévue (le handler `DatabaseHealthCheck` est absent, donc cette route n’est pas exécutable aujourd’hui) :

```json
{
  "status": "Healthy | Degraded | Unhealthy",
  "timestamp": "2026-12-22T00:00:00Z",
  "checks": [
    { "name": "database", "status": "Healthy", "durationMs": 1.2 }
  ]
}
```

Pas d’authentification sur `/health` dans le code lu.

### JWT (configuration, pas les endpoints login)

| Paramètre | Valeur observée |
|---|---|
| Issuer | `SmartCare.API` |
| Audience | `SmartCare.Clients` |
| Expiration | 60 minutes (`ExpirationMinutes`) |
| Clé | **Absente** d’`appsettings.json`. Longueur minimale exigée : 32 caractères, sinon `InvalidOperationException` au démarrage. |
| Claim sujet | `sub` = identifiant utilisateur entier (`User.Id`) |
| Claim rôle | `JwtSettings.RoleClaimType` (constante dans un type absent) |
| `MapInboundClaims` | `false` (les rôles ne sont pas réécrits vers le claim long SOAP) |
| Horloge | `ClockSkew` = 1 minute |
| Contrôle actif | À chaque requête authentifiée, lecture de `Users.Id` / `Users.IsActive`. Compte inactif ou introuvable : token rejeté. |

Swagger attend le JWT **sans** le préfixe `Bearer` dans le champ (le schéma HTTP bearer l’ajoute).

Types utilisateur visibles depuis ce fichier : entité `User` avec au minimum `int Id` et `bool IsActive`. Le hash de mot de passe prévu est `IPasswordHasher<User>` (ASP.NET Identity hasher), pas un stockage en clair.

### CORS

- Development : toute origine **loopback** (localhost).
- Hors Development : liste `Cors:AllowedOrigins`, aujourd’hui **vide**. Un client web de production serait refusé.

### Limitation de débit

Politique nommée `auth` : 20 requêtes / minute / adresse IP, file d’attente 0, rejet **HTTP 429**.  
La politique est enregistrée. Aucun controller présent ne lui applique `[EnableRateLimiting("auth")]`. Elle est donc inactive sur des routes métier inexistantes. Le middleware global est bien branché.

### Clinique

| Clé | Valeur |
|---|---|
| `Clinic:TimeZoneId` | `Africa/Tunis` |
| `Clinic:NoShowGraceMinutes` | 15 |

Ces valeurs ne sont consommées par aucun service présent sur le disque.

### Services enregistrés (implémentations absentes)

| Interface | Implémentation | Domaine probable d’après le nom |
|---|---|---|
| `IAuthService` | `AuthService` | Inscription, connexion |
| `ITokenService` | `TokenService` | JWT / refresh |
| `IAccountService` | `AccountService` | Compte courant |
| `IPatientService` | `PatientService` | Patients |
| `IDoctorService` | `DoctorService` | Médecins |
| `ISpecialtyService` | `SpecialtyService` | Spécialités |
| `IAppointmentService` | `AppointmentService` | Rendez-vous |
| `IAvailabilityService` | `AvailabilityService` | Disponibilités |
| `IUserAdminService` | `UserAdminService` | Administration des comptes |
| `IStatsService` | `StatsService` | Statistiques |
| `ICurrentUserService` | `CurrentUserService` | Utilisateur de la requête |

Enregistrer un service dans `Program.cs` **ne crée pas** une route HTTP. Sans controller, ces services ne sont pas exposés.

## Cartographie des endpoints

| Méthode | URL | Source | Auth | Statut |
|---|---|---|---|---|
| GET | `/health` | `Program.cs` | Anonyme | Déclaré. Inexécutable : le projet ne compile pas (`DatabaseHealthCheck` manquant). |
| * | `/swagger` | Swashbuckle, Development seulement | Anonyme | Inexécutable pour la même raison. |

Aucun autre verbe, aucune autre URL, aucun DTO de requête ou de réponse, aucun code 400/401/403/404/409 métier n’est présent dans le code source.

Les fonctionnalités du cahier des charges (register, login, refresh, logout, profil, mot de passe, médecins, spécialités, disponibilités, absences, rendez-vous, no-show, statistiques, notifications) sont **non vérifiables**. Elles ne sont ni confirmées ni infirmées par une implémentation : l’implémentation n’est pas dans ce dossier.

## Écarts avec le cahier des charges

| Attendu par la spec | Constat dans ce dossier |
|---|---|
| Controllers, Models, DTOs, Services, Data | Seuls les `using` et les `AddScoped` subsistent. |
| Migrations EF et schéma SQL | Absents. Base `SmartCareDb` non inspectable depuis le code. |
| Register / Login / rôles | Non présents. Le pipeline JWT et le hasher sont préparés. |
| Refresh token, logout, reset password | Non présents. `ITokenService` est seulement enregistré. |
| Patients, médecins, spécialités, rendez-vous, disponibilités, absences | Non présents. |
| Terminer un rendez-vous / patient absent | Non présents. `NoShowGraceMinutes` est une config orpheline. |
| Filtres, pagination, validation, autorisations par rôle | Non présents. `AddAuthorization()` sans politique nommée. |
| Health check | Déclaré, dépendance manquante. |
| Gestion des dates / fuseau | Config `Africa/Tunis` seulement. |
| Tests unitaires / intégration | Aucun projet de test. |
| Notifications FCM | Aucune dépendance Firebase, aucun endpoint device-token. |
| Frontend Flutter | Absent. |

`WeatherForecast.cs` est un résidu du modèle Visual Studio. Il ne fait pas partie du domaine médical et n’a pas de controller.

## Risques concrets avant toute reprise

1. **Sources perdues ou jamais copiées.** Sans git, la seule voie propre est de retrouver le dossier d’origine (autre machine, archive, OneDrive). Une recherche locale (`Downloads`, `Documents`, `Desktop`, `source`, OneDrive) n’a rien trouvé d’autre.
2. **Démarrage impossible même après restauration des fichiers** tant que `Jwt:Key` (≥ 32 caractères) n’est pas dans les User Secrets. Ne pas commiter cette clé.
3. **CORS production vide** : le dashboard web ne pourra pas appeler l’API hors localhost tant que `Cors:AllowedOrigins` n’est pas rempli.
4. **SMTP non branché** : reset de mot de passe par e-mail ne peut pas être considéré comme fait.
5. **Rate limit `auth` non appliqué** à des actions : à revérifier sur les futurs controllers login/register.
6. **Contrôle `IsActive` à chaque requête** : bon réflexe sécurité, coût d’un aller SQL par appel authentifié. À conserver, pas à retirer sans raison.
7. Le csproj backup a un autre `UserSecretsId` (`49a1fe15-...`). Le fichier courant utilise `4bb1058b-...`. Les secrets d’une ancienne machine ne correspondent pas à l’id actuel.

## Ce qu’il ne faut pas faire ensuite

- Ne pas générer un client Flutter Dio calé sur des URL supposées (`/api/auth/login`, `/api/doctors`, etc.).
- Ne pas recréer le backend « from scratch » en écrasant `Program.cs` : ce fichier est le seul contrat d’infrastructure encore fiable (JWT, CORS, health, DI, fuseau, rate limit).
- Ne pas modifier le schéma SQL : il n’y a pas de migration à faire évoluer.

## Condition pour passer en Phase 2

Fournir les sources manquantes (dossiers `Controllers`, `Services`, `Models`, `DTOs`, `Data`, `Migrations`, `Handlers`, `Settings`), **ou** confirmer explicitement que ces sources sont perdues et qu’il faut reconstruire le backend en respectant `Program.cs` et le cahier des charges.

Tant que ce point n’est pas tranché, l’application Flutter ne peut pas être connectée à une API réelle.
