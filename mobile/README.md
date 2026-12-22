# SmartCare mobile

Application Flutter des espaces patient et médecin. Elle appelle l’API ASP.NET décrite dans `docs/BACKEND.md`.

```powershell
$env:PATH = "C:\Users\AZI.SALMI\flutter\bin;" + $env:PATH
cd mobile
flutter run -d windows
```

Sur un émulateur Android, l’application utilise `http://10.0.2.2:5127`. Ailleurs, `http://127.0.0.1:5127`. Pour changer l’adresse :

```powershell
flutter run --dart-define=API_BASE_URL=http://192.168.1.20:5127
```

Le serveur doit tourner (`dotnet run` à la racine du dépôt). Au démarrage en développement, une clinique de démonstration est créée si elle n’existe pas encore.

| Rôle | E-mail | Mot de passe |
| --- | --- | --- |
| Patient | leila.benali@smartcare.local | Patient#2026 |
| Patient | karim.trabelsi@smartcare.local | Patient#2026 |
| Patient | ines.hamdi@smartcare.local | Patient#2026 |
| Médecin | amira.mansouri@smartcare.local | Doctor#2026 |
| Médecin | youssef.gharbi@smartcare.local | Doctor#2026 |
| Médecin | sarah.mejri@smartcare.local | Doctor#2026 |
| Médecin | nadia.cherif@smartcare.local | Doctor#2026 |
| Admin | admin@smartcare.local | Admin#2026 |

L’inscription mobile crée un autre patient. L’administrateur n’a pas d’espace mobile.

Sous Windows, la compilation des plugins demande le mode développeur (symlinks) et la charge « Développement Desktop en C++ » de Visual Studio, y compris les outils CMake. Flutter détecte aujourd’hui SQL Server Management Studio comme installation la plus récente, donc `flutter run -d windows` échoue. En attendant, Chrome fonctionne :

```powershell
flutter run -d chrome --no-version-check
```
