# SmartCare — Backend

Mise à jour : 22 décembre 2026. Le dossier ne contenait que `Program.cs` et la configuration. Les controllers, services, entités et migrations étaient absents, et le projet ne compilait pas. Le backend a été reconstruit sur ce socle, sans supprimer `Program.cs` ni réinitialiser une base existante : `SmartCareDb` n’existait pas, la migration `InitialCreate` l’a créée vide.

## Architecture

```
HTTP → Controllers → Services → SmartCareDbContext → SQL Server
```

- Les controllers valident la forme HTTP et le rôle, puis délèguent.
- Les règles métier (créneaux, transitions, autorisation d’un rendez-vous) sont dans les services.
- `GlobalExceptionHandler` renvoie toujours un `ProblemDetails` avec un champ `code`.
- Les enums JSON sont des chaînes (`Pending`, `Patient`, `Monday`).
- Les instants sont en UTC. Le fuseau clinique est `Africa/Tunis` (`Clinic:TimeZoneId`).
- Mot de passe : `PasswordHasher<User>` d’ASP.NET Core Identity. Jamais renvoyé, jamais journalisé.
- JWT d’accès : 60 minutes, claim `sub` = id utilisateur, claim `role`.
- Refresh token : 14 jours, stocké uniquement sous forme de hash SHA-256, rotation à chaque usage. La réutilisation d’un jeton révoqué révoque toute la famille.
- Chaque requête authentifiée relit `Users.IsActive`.
- Un créneau occupé (`Pending` ou `Accepted`) porte `DoctorSlotKey` et `PatientSlotKey`. L’index unique SQL empêche deux réservations simultanées du même instant. Les statuts terminaux remettent ces clés à `NULL`.
- Les changements de rendez-vous passent dans une transaction `Serializable`.
- CORS : origines loopback en Development. `Cors:AllowedOrigins` est vide hors Development.
- `POST /api/auth/*` est limité à 20 requêtes par minute et par IP (HTTP 429).
- Notifications : enregistrements en base, lus par l’application. Un worker crée un rappel in-app dans les 24 heures précédant un rendez-vous accepté. Firebase Cloud Messaging n’est pas branché : les notifications push ne sont pas opérationnelles.
- E-mail : MailKit lit `Smtp:*`. L’hôte est vide, donc `POST /api/auth/forgot-password` répond **503** `email_not_configured`. La réinitialisation par e-mail n’est pas opérationnelle.

## Démarrage

`Jwt:Key` (au moins 32 caractères) est lu depuis les User Secrets en Development, pas depuis `appsettings.json`. La clé locale a été enregistrée dans le coffre de l’utilisateur, pas dans Git.

```powershell
dotnet run
```

URL locale : `http://localhost:5127`. Swagger : `http://localhost:5127/swagger` en Development. Santé : `GET /health`.

Compte administrateur : renseigner `Admin:Email`, `Admin:Password`, et éventuellement `Admin:FirstName` / `Admin:LastName` dans les User Secrets, puis redémarrer. Le seed ne remplace pas un compte déjà présent.

## Erreurs

Toutes les erreurs métier ont cette forme :

```json
{
  "status": 409,
  "title": "Conflit",
  "detail": "Ce créneau n'est pas disponible.",
  "code": "slot_unavailable"
}
```

Une erreur de formulaire (annotation) utilise le `ValidationProblemDetails` ASP.NET, avec `code` = `validation` et un objet `errors`.

| code | HTTP | Sens |
|---|---|---|
| validation | 400 | Donnée ou mot de passe invalide |
| invalid_credentials | 401 | E-mail ou mot de passe incorrect |
| invalid_token | 401 | Refresh token absent, expiré ou réutilisé |
| unauthorized | 401 | Session absente ou invalide |
| account_inactive | 403 | Compte désactivé après un mot de passe correct |
| forbidden | 403 | Rôle insuffisant |
| not_found | 404 | Ressource absente ou non visible par cet utilisateur |
| slot_unavailable | 409 | Créneau hors planning, passé, ou pendant une absence |
| slot_taken | 409 | Créneau déjà pris, y compris en concurrence |
| invalid_status | 409 | Transition de statut interdite |
| cancellation_too_late | 409 | Annulation patient trop proche de l’heure |
| no_show_too_early | 409 | Délai de grâce pas encore écoulé |
| schedule_conflict | 409 | Le nouveau planning contredit des rendez-vous à venir |
| conflict | 409 | Autre conflit (e-mail, spécialité, auto-désactivation) |
| email_not_configured | 503 | SMTP absent |
| server_error | 500 | Message générique, sans détail SQL |

## Authentification

Aucune de ces routes n’exige de JWT. Le corps est du JSON.

### POST /api/auth/register

Crée un patient actif et ouvre la session. HTTP 201.

```json
{
  "email": "patient@example.com",
  "password": "Password1!",
  "firstName": "Amir",
  "lastName": "Trabelsi",
  "phone": "20000000",
  "dateOfBirth": "1992-04-03"
}
```

Mot de passe : 8 à 128 caractères, une majuscule, une minuscule, un chiffre.

### POST /api/auth/login

```json
{ "email": "patient@example.com", "password": "Password1!" }
```

HTTP 200. Mauvais secret : 401, même message si l’e-mail est inconnu. Compte désactivé et mot de passe correct : 403 `account_inactive`.

### Réponse de session

`register`, `login` et `refresh` renvoient :

```json
{
  "accessToken": "...",
  "accessTokenExpiresAtUtc": "2026-12-22T10:00:00Z",
  "refreshToken": "...",
  "refreshTokenExpiresAtUtc": "2027-01-05T09:00:00Z",
  "user": {
    "id": 1,
    "email": "patient@example.com",
    "firstName": "Amir",
    "lastName": "Trabelsi",
    "phone": "20000000",
    "role": "Patient",
    "isActive": true,
    "patientId": 1,
    "dateOfBirth": "1992-04-03"
  }
}
```

Pour un médecin, `doctorId`, `specialtyId`, `specialtyName`, `licenseNumber`, `bio` et `consultationDurationMinutes` sont présents. `patientId` est l’id du profil patient, pas l’id utilisateur. `doctorId` est l’id à envoyer lors d’une réservation.

### POST /api/auth/refresh

```json
{ "refreshToken": "..." }
```

Le jeton présenté est révoqué et remplacé. Le renvoyer une seconde fois répond 401 et révoque aussi le jeton successeur.

### POST /api/auth/logout

```json
{ "refreshToken": "..." }
```

HTTP 204, y compris si le jeton est déjà inconnu.

### POST /api/auth/forgot-password et /api/auth/reset-password

`forgot-password` attend `{ "email": "..." }`. Sans SMTP : 503 pour tout le monde, sans indiquer si le compte existe. Avec SMTP configuré : 204, et un e-mail contient le jeton s’il existe un compte actif.

`reset-password` :

```json
{ "email": "patient@example.com", "token": "...", "newPassword": "Password2!" }
```

HTTP 204. Jeton invalide : 400. Tous les refresh tokens du compte sont révoqués.

## Compte connecté

Header `Authorization: Bearer {accessToken}`.

| Méthode | URL | Rôle | Résultat |
|---|---|---|---|
| GET | /api/account/me | tout rôle | profil |
| PUT | /api/account/profile | tout rôle | profil mis à jour |
| PUT | /api/account/password | tout rôle | 204 |

Profil :

```json
{ "firstName": "Amir", "lastName": "Trabelsi", "phone": "20000000", "dateOfBirth": "1992-04-03", "bio": null }
```

`dateOfBirth` n’est enregistrée que pour un patient. `bio` n’est enregistrée que pour un médecin. L’e-mail, le rôle et la spécialité ne se changent pas ici. Le changement de mot de passe exige `currentPassword` et `newPassword`, puis révoque les refresh tokens.

## Spécialités

| Méthode | URL | Rôle |
|---|---|---|
| GET | /api/specialties | authentifié. Patient et médecin : actives seulement. Admin : toutes |
| POST | /api/specialties | Admin, HTTP 201 |
| PUT | /api/specialties/{id} | Admin |
| DELETE | /api/specialties/{id} | Admin, 204. 409 si un médecin l’utilise |

```json
{ "name": "Cardiologie", "description": "Cœur et vaisseaux", "isActive": true }
```

Réponse : `{ "id": 1, "name": "Cardiologie", "description": "Cœur et vaisseaux", "isActive": true }`.

## Médecins

| Méthode | URL | Rôle |
|---|---|---|
| GET | /api/doctors?name=&specialtyId=&page=1&pageSize=20 | authentifié |
| GET | /api/doctors/{id} | authentifié |
| GET | /api/doctors/{id}/slots?date=2026-12-23 | authentifié |
| GET | /api/doctors/{id}/availability | authentifié |

La recherche ne renvoie que les médecins actifs dont la spécialité est active. `name` filtre le prénom ou le nom. Page de 1 à 100.

```json
{
  "items": [
    {
      "id": 4,
      "firstName": "Ines",
      "lastName": "Ben Ali",
      "specialtyId": 1,
      "specialtyName": "Cardiologie",
      "bio": null,
      "consultationDurationMinutes": 30
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 1
}
```

L’e-mail, le téléphone et le numéro d’ordre ne sont pas dans cette carte publique.

Créneau :

```json
[
  {
    "startsAtUtc": "2026-12-23T07:00:00Z",
    "endsAtUtc": "2026-12-23T07:30:00Z",
    "clinicDate": "2026-12-23",
    "timeZone": "Africa/Tunis"
  }
]
```

`07:00Z` est `08:00` à Tunis. Une date passée renvoie `[]`. Au-delà de 90 jours : 400.

Disponibilités hebdomadaires, sans les motifs d’absence :

```json
{
  "doctorId": 4,
  "consultationDurationMinutes": 30,
  "windows": [
    { "dayOfWeek": "Monday", "start": "08:00:00", "end": "12:00:00" }
  ]
}
```

## Planning du médecin connecté

Rôle `Doctor`.

| Méthode | URL | Résultat |
|---|---|---|
| GET | /api/doctor/schedule | planning courant |
| PUT | /api/doctor/schedule | remplace toutes les plages |
| GET | /api/doctor/absences | liste, motif inclus |
| POST | /api/doctor/absences | HTTP 201 |
| DELETE | /api/doctor/absences/{id} | 204 |

```json
{
  "consultationDurationMinutes": 30,
  "windows": [
    { "dayOfWeek": "Monday", "start": "08:00:00", "end": "12:00:00" },
    { "dayOfWeek": "Monday", "start": "14:00:00", "end": "17:00:00" }
  ]
}
```

La durée est un multiple de 5, entre 10 et 120. Les plages d’un même jour ne se chevauchent pas. Un jour sans plage est non travaillé. Si des rendez-vous à venir ne tombent plus sur ce planning : 409 `schedule_conflict`.

Absence :

```json
{ "startsOn": "2026-12-24", "endsOn": "2026-12-26", "reason": "Congrès" }
```

Refusée s’il reste un rendez-vous `Pending` ou `Accepted` à venir sur ces dates.

## Rendez-vous

| Méthode | URL | Rôle |
|---|---|---|
| POST | /api/appointments | Patient, HTTP 201 |
| GET | /api/appointments?status=&from=&to=&upcoming=&page=&pageSize= | Patient : les siens. Médecin : les siens. Admin : tous |
| GET | /api/appointments/{id} | participant ou admin, sinon 404 |
| POST | /api/appointments/{id}/accept | Médecin propriétaire |
| POST | /api/appointments/{id}/reject | Médecin propriétaire |
| POST | /api/appointments/{id}/cancel | Patient, médecin propriétaire ou admin |
| POST | /api/appointments/{id}/complete | Médecin propriétaire |
| POST | /api/appointments/{id}/no-show | Médecin propriétaire |

Création. `startsAtUtc` doit être exactement un créneau renvoyé par `/slots`.

```json
{ "doctorId": 4, "startsAtUtc": "2026-12-23T07:00:00Z", "reason": "Contrôle" }
```

`upcoming=true` ne garde que `Pending` et `Accepted` dont l’heure est future, triés du plus proche au plus lointain. Sans ce filtre, le tri est du plus récent au plus ancien. `from` et `to` sont des dates cliniques `yyyy-MM-dd`. `status` vaut `Pending`, `Accepted`, `Rejected`, `Cancelled`, `Completed` ou `NoShow`.

```json
{
  "id": 10,
  "status": "Pending",
  "startsAtUtc": "2026-12-23T07:00:00Z",
  "endsAtUtc": "2026-12-23T07:30:00Z",
  "clinicDate": "2026-12-23",
  "timeZone": "Africa/Tunis",
  "doctorId": 4,
  "doctorName": "Ines Ben Ali",
  "specialtyName": "Cardiologie",
  "patientId": 1,
  "patientName": "Amir Trabelsi",
  "reason": "Contrôle",
  "decisionNote": null,
  "createdAtUtc": "2026-12-22T09:00:00Z"
}
```

Refus, annulation : corps optionnel `{ "note": "Indisponible" }`. Acceptation, clôture et absence : corps vide.

Transitions :

- `Pending` → `Accepted` si le créneau est encore futur et couvert par le planning.
- `Pending` → `Rejected`.
- `Pending` → `Cancelled` par le patient, le médecin ou l’admin.
- `Accepted` → `Cancelled` par le patient seulement si l’heure est dans plus de 120 minutes. Le médecin et l’admin peuvent annuler tant que le rendez-vous n’a pas commencé.
- `Accepted` → `Completed` dès l’heure de début.
- `Accepted` → `NoShow` seulement après l’heure de début plus `Clinic:NoShowGraceMinutes` (15).

Un patient ne réserve pas dans le passé, hors planning, pendant une absence, au-delà de 90 jours, ni sur un intervalle qui chevauche un de ses rendez-vous actifs. Deux créations simultanées du même instant : une seule HTTP 201, l’autre HTTP 409 `slot_taken`.

Chaque transition utile crée une notification pour l’autre participant.

## Notifications in-app

| Méthode | URL | Résultat |
|---|---|---|
| GET | /api/notifications?unreadOnly=false | 100 dernières du compte connecté |
| POST | /api/notifications/{id}/read | 204 |
| POST | /api/notifications/read-all | 204 |

```json
{
  "id": 3,
  "type": "AppointmentRequested",
  "title": "Nouvelle demande de rendez-vous",
  "body": "Un patient a demandé un rendez-vous.",
  "isRead": false,
  "createdAtUtc": "2026-12-22T09:00:00Z",
  "appointmentId": 10
}
```

Types : `AppointmentRequested`, `AppointmentAccepted`, `AppointmentRejected`, `AppointmentCancelled`, `AppointmentCompleted`, `AppointmentNoShow`, `AppointmentReminder`.

## Administration

Rôle `Admin`.

| Méthode | URL | Rôle de l’action |
|---|---|---|
| GET | /api/admin/stats | compteurs |
| GET | /api/admin/users?role=&search=&page=&pageSize= | liste |
| PATCH | /api/admin/users/{id}/status | `{ "isActive": false }`, 204. Interdit sur soi-même |
| PUT | /api/admin/users/{id} | prénom, nom, téléphone |
| GET | /api/admin/patients?name=&page=&pageSize= | patients |
| GET | /api/admin/doctors?name=&specialtyId=&page=&pageSize= | médecins, avec e-mail et licence |
| POST | /api/admin/doctors | crée le compte médecin |
| PUT | /api/admin/doctors/{id} | spécialité, licence, bio, durée |

Création médecin :

```json
{
  "email": "medecin@example.com",
  "password": "Password1!",
  "firstName": "Ines",
  "lastName": "Ben Ali",
  "phone": "21000000",
  "specialtyId": 1,
  "licenseNumber": "TN-12345",
  "bio": "Cardiologue",
  "consultationDurationMinutes": 30
}
```

Le mot de passe n’est pas renvoyé. Sans SMTP, l’administrateur le transmet par un canal sûr. Il n’existe pas d’endpoint qui régénère un mot de passe temporaire dans la réponse.

`GET /api/admin/stats` :

```json
{
  "patients": 1,
  "doctors": 1,
  "specialties": 1,
  "pendingAppointments": 1,
  "acceptedAppointments": 0,
  "completedAppointments": 0,
  "cancelledAppointments": 0,
  "upcomingAppointments": 1
}
```

## Santé

`GET /health`, anonyme.

```json
{
  "status": "Healthy",
  "timestamp": "2026-12-22T09:00:00Z",
  "checks": [
    { "name": "database", "status": "Healthy", "durationMs": 4.2 }
  ]
}
```

## Ce qui reste hors de ce backend

- Application Flutter : le SDK Flutter n’est pas installé sur cette machine (`flutter` est absent du PATH). Aucun écran n’a été généré.
- Dashboard web administrateur.
- Notifications push Firebase.
- Envoi réel des e-mails de réinitialisation, tant que `Smtp:Host` et `Smtp:FromAddress` sont vides.
- `WeatherForecast.cs` est le modèle inutilisé du template Visual Studio. Il n’a pas de route.
