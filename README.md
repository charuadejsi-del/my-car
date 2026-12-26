# MY CAR

Logiciel de gestion pour les sociétés de location de voitures, vendu par abonnement.

| Dossier | Contenu |
|---|---|
| `windows/` | Logiciel de l'agence, natif Windows (C#, WPF, .NET 10) |
| `android/app` | Application des clients d'une agence, native Android (Kotlin, Jetpack Compose) |
| `android/controle` | « MY CAR Contrôle » : clés d'activation et abonnements, pour le propriétaire du logiciel |
| `android/commun` | Design et accès au serveur, partagés par les deux applications Android |
| `supabase/` | Base de données, règles d'accès et fonction de création des comptes |

## Fonctionnement

1. Le propriétaire crée une clé (démo ou abonnement) dans MY CAR Contrôle et l'envoie à la société.
2. La société entre son numéro et la clé dans le logiciel PC, puis son nom, le nom de la société et son email.
3. Ses clients entrent le code de l'agence, ou scannent son QR, et ne voient que ses voitures.
4. À la fin de l'abonnement, seuls les retours restent possibles. Une nouvelle clé ou une prolongation rouvre tout.

## Compiler

```bash
cd android && ./gradlew assembleRelease
```

```bash
dotnet publish windows/MyCar -c Release -o publication
```

L'APK de production est signé avec `android/keystore.properties` (`fichier`, `alias`, `motDePasse`), qui n'est jamais enregistré dans le dépôt. Sans ce fichier, une clé de test est utilisée. La même clé est obligatoire pour mettre à jour une application déjà installée.

## Contrôler

- Écrans Android : `./gradlew testDebugUnitTest`, images dans `android/*/build/ecrans`.
- Écrans Windows sans serveur : `dotnet publish windows/MyCar -p:Demo=true`, puis `MYCAR_VUE=0` à `5`, ou `20` pour l'abonnement.

## Règles importantes

- Une voiture ne peut pas être louée deux fois aux mêmes dates : c'est la base de données qui l'interdit (`voiture_deja_louee`).
- Les prix et les durées sont calculés par le serveur, jamais par le téléphone.
- Un client voit uniquement ses demandes, ses locations et ses documents.
- La clé présente dans le code est la clé publique de Supabase. La clé `service_role` ne doit jamais y figurer.
- Chaque donnée porte l'identifiant de sa société. Les règles d'accès et les clés étrangères empêchent tout mélange entre sociétés.
- L'abonnement est contrôlé par le serveur : modifier le logiciel ne permet pas de le contourner.
- Une clé d'activation ne sert qu'une fois. Seul un compte présent dans `proprietaires` peut en créer.
