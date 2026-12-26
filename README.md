# MY CAR

Gestion d'une agence de location de voitures.

| Dossier | Contenu |
|---|---|
| `windows/` | Logiciel de l'agence, natif Windows (C#, WPF, .NET 10) |
| `android/` | Application des clients, native Android (Kotlin, Jetpack Compose) |
| `supabase/` | Base de données, règles d'accès et fonction de création des comptes |

## Compiler

```bash
cd android && ./gradlew :app:assembleRelease
```

```bash
dotnet publish windows/MyCar -c Release -o publication
```

L'APK de production est signé avec `android/keystore.properties` (`fichier`, `alias`, `motDePasse`), qui n'est jamais enregistré dans le dépôt. Sans ce fichier, une clé de test est utilisée. La même clé est obligatoire pour mettre à jour une application déjà installée.

## Contrôler

- Écrans Android : `./gradlew :app:testDebugUnitTest`, images dans `android/app/build/ecrans`.
- Écrans Windows sans serveur : `dotnet publish windows/MyCar -p:Demo=true`, puis `MYCAR_VUE=0` à `5`.

## Règles importantes

- Une voiture ne peut pas être louée deux fois aux mêmes dates : c'est la base de données qui l'interdit (`voiture_deja_louee`).
- Les prix et les durées sont calculés par le serveur, jamais par le téléphone.
- Un client voit uniquement ses demandes, ses locations et ses documents.
- La clé présente dans le code est la clé publique de Supabase. La clé `service_role` ne doit jamais y figurer.
- Le premier compte du gérant se crée avec un code d'installation à usage unique, gardé sous forme d'empreinte dans `private.installation`.
