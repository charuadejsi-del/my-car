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
4. À la fin de l'abonnement, seuls les retours, les vidanges et les encaissements restent possibles. Une nouvelle clé ou une prolongation rouvre tout.
5. La page « Argent » du logiciel PC montre l'argent reçu, les dépenses, le bénéfice, les sommes dues et le résultat de chaque voiture.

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
- Écrans Windows sans serveur : `dotnet publish windows/MyCar -p:Demo=true`, puis `MYCAR_VUE=0` à `5`, `6` pour la page Argent, `20` pour l'abonnement et `60` à `66` pour les listes et les fiches d'argent.

## Règles importantes

- Une voiture ne peut pas être louée deux fois aux mêmes dates : c'est la base de données qui l'interdit (`voiture_deja_louee`).
- Les prix et les durées sont calculés par le serveur, jamais par le téléphone.
- Un client voit uniquement ses demandes, ses locations et ses documents.
- La clé présente dans le code est la clé publique de Supabase. La clé `service_role` ne doit jamais y figurer.
- Chaque donnée porte l'identifiant de sa société. Les règles d'accès et les clés étrangères empêchent tout mélange entre sociétés.
- L'abonnement est contrôlé par le serveur : modifier le logiciel ne permet pas de le contourner.
- `locations.paye` ne se modifie jamais sans trace : la base note un paiement daté dans `paiements`, et la somme des paiements est toujours égale à `paye`.
- Le prix d'une vidange devient tout seul une dépense. Une dépense écrite à la main ne peut pas être de type vidange dans le logiciel, pour ne pas la compter deux fois.
- Les chiffres d'une société ne sont visibles que par elle, pas dans MY CAR Contrôle.
- L'application client n'affiche et n'enregistre jamais un profil qui n'est pas encore chargé ; la base refuse aussi d'effacer le nom, le permis ou les documents.
- Une clé d'activation ne sert qu'une fois. Seul un compte présent dans `proprietaires` peut en créer.
