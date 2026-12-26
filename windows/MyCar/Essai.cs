#if ESSAI
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace MyCar;

/// <summary>Test de bout en bout, compilé seulement avec -p:Essai=true : remplit les vrais écrans et clique sur les vrais boutons.</summary>
static class Essai
{
    static Fenetre F = null!; static readonly string Journal = Environment.GetEnvironmentVariable("ESSAI_JOURNAL")!;
    static void Dire(string s) => File.AppendAllText(Journal, $"{DateTime.Now:HH:mm:ss} {s}\n");
    static IEnumerable<T> Tous<T>(DependencyObject r) where T : DependencyObject { for (var i = 0; i < VisualTreeHelper.GetChildrenCount(r); i++) { var c = VisualTreeHelper.GetChild(r, i); if (c is UIElement { Visibility: not Visibility.Visible }) continue; if (c is T t) yield return t; foreach (var x in Tous<T>(c)) yield return x; } }
    static string Texte(Button b) => string.Concat(Tous<TextBlock>(b).Select(t => t.Text));
    static void Ecrire(string champ, string v) { var c = Tous<Control>(F).Last(x => x is TextBox or PasswordBox && AutomationProperties.GetName(x) == champ); if (c is TextBox t) t.Text = v; else ((PasswordBox)c).Password = v; }
    static async Task Cliquer(string b)
    {
        for (var i = 0; i < 25; i++)
        {
            await Task.Delay(200);
            if (Tous<Button>(F).LastOrDefault(x => x.IsEnabled && (Texte(x) == b || AutomationProperties.GetName(x) == b)) is not { } x) continue;
            x.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent)); return;
        }
        throw new Exception("bouton introuvable : " + b);
    }
    static async Task Attendre(string quoi, Func<bool> ok, bool recharger = false, int sec = 60) { for (var i = 0; i < sec * 2; i++) { if (ok()) { Dire("OK    " + quoi); return; } await Task.Delay(500); if (recharger && i % 4 == 0) await Fenetre.Recharger(); } throw new Exception("délai dépassé : " + quoi); }

    public static async Task Lancer(Fenetre f)
    {
        F = f; string E(string n) => Environment.GetEnvironmentVariable(n)!;
        try
        {
            string Doss(string n) => Path.Combine(E("ESSAI_DOSSIER"), n); void Signal(string n, string t = "1") => File.WriteAllText(Doss(n), t); async Task Fichier(string n) => await Attendre("signal " + n, () => File.Exists(Doss(n)), false, 200);
            await Fichier("cleA"); await Task.Delay(500); await Cliquer("Première utilisation"); await Task.Delay(300); Ecrire("Numéro de téléphone", E("ESSAI_TEL")); Ecrire("Clé d'activation", "AAAA-BBBB-CCCC-DDDD"); await Cliquer("Continuer"); await Attendre("fausse clé refusée", () => Tous<TextBlock>(F).Any(t => t.Text.StartsWith("Clé d'activation incorrecte")));
            Ecrire("Clé d'activation", File.ReadAllText(Doss("cleA")).ToLower()); await Cliquer("Continuer"); await Attendre("deuxième page ouverte : clé de 3 jours", () => Tous<TextBlock>(F).Any(t => t.Text == "Clé acceptée : démo de 3 jours"));
            Ecrire("Votre nom et prénom", "Gérant Essai"); Ecrire("Nom de la société", "Essai Location A"); Ecrire("Email", "essai@exemple.dz"); Ecrire("Choisissez un mot de passe, 8 caractères au moins", E("ESSAI_MDP")); Ecrire("Répétez le mot de passe", E("ESSAI_MDP")); await Cliquer("Ouvrir mon logiciel");
            await Attendre("société activée, logiciel ouvert", () => M.Api.Connecte && M.Abo.Nom == "Essai Location A" && Tous<Button>(F).Any(b => Texte(b) == "Ajouter une voiture")); Dire("      " + M.Abo.Phrase); Signal("a_activee"); Signal("codeA", M.Abo.Code);
            await Cliquer("Ajouter une voiture"); await Task.Delay(700); Ecrire("Marque", "Essai"); Ecrire("Modèle", "Bout en bout"); Ecrire("Immatriculation", "ESSAI-E2E"); Ecrire("Prix par jour, en DA", "6 000"); Ecrire("Caution, en DA", "30000"); Ecrire("Compteur, en km", "47300"); Ecrire("Dernière vidange à, en km", "45000");
            var depot = Tous<Depot>(F).First(); typeof(Depot).GetMethod("Mettre", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(depot, [E("ESSAI_PHOTO")]); await Cliquer("Enregistrer et publier");
            await Attendre("voiture ajoutée avec sa photo", () => M.Voitures.Count == 1 && M.Voitures[0].PhotoPrincipale != null); var v = M.Voitures[0].Id;
            await Attendre("demande de location reçue de l'application Android", () => M.Demandes.Any(d => d.Type == "location"), true, 100);
            await Cliquer("Accueil"); await Task.Delay(900); Dire("      client : " + M.Profils.Values.First().Nom); await Cliquer("Accepter");
            await Attendre("location acceptée", () => M.Locations.Any(l => l.Statut == "reservee") && M.Demandes.Count == 0); var id = M.Locations[0].Id;
            await Attendre("demande de renouvellement reçue", () => M.Demandes.Any(d => d.Type == "renouvellement"), true, 100); await Cliquer("Accueil"); await Task.Delay(900); await Cliquer("Accepter");
            await Attendre("renouvellement accepté, total 36 000 DA", () => M.Locations[0].Total == 36000 && M.Demandes.Count == 0);
            Fenetre.Louer.Preparer(M.Locations[0]); await Task.Delay(900); Ecrire("Compteur au départ, en km", "47300"); Ecrire("Reçu aujourd'hui, en DA", "10000"); await Cliquer("Enregistrer le départ");
            await Attendre("départ enregistré", () => M.Locations[0].Statut == "en_cours" && M.Locations[0].Paye == 10000);
            Fenetre.Retour.Ouvrir(M.Locations[0]); await Task.Delay(900); Ecrire("Tapez le compteur au retour, en km", "47000"); await Cliquer("Enregistrer le retour"); await Task.Delay(1500); Dire(M.Locations[0].Statut == "en_cours" ? "OK    compteur trop bas refusé" : "ERREUR compteur trop bas accepté");
            Ecrire("Tapez le compteur au retour, en km", "48135"); await Cliquer("Enregistrer le retour");
            await Attendre("retour enregistré, 835 km, tout payé", () => M.Locations[0] is { Statut: "terminee", KmRetour: 48135, Paye: 36000 } && M.V(v)!.Km == 48135);
            Dire("      statut de la voiture : " + M.Statut(M.V(v)!).Nom); await Task.Delay(700); await Cliquer("Vidange faite"); await Task.Delay(700); Ecrire("Prix de la vidange, en DA (ajouté à vos dépenses)", "3 000"); await Cliquer("Enregistrer la vidange"); await Attendre("vidange enregistrée, prochaine à 58 135 km", () => M.V(v)!.VidangeA == 58135);
            // Page Argent
            bool Lu(string t) => Tous<TextBlock>(F).Any(x => x.Text.Replace('\u00A0', ' ') == t); async Task Lit(string quoi, params string[] t) => await Attendre(quoi, () => t.All(Lu));
            await Cliquer("Argent"); await Lit("argent : 36 000 reçus, vidange 3 000 comptée, bénéfice 33 000", "36 000 DA", "3 000 DA", "33 000 DA", "Vidange");
            await Cliquer("Ajouter une dépense"); await Task.Delay(700); Ecrire("Montant, en DA", "0"); await Cliquer("Enregistrer"); await Attendre("dépense sans montant refusée", () => Tous<TextBlock>(F).Any(t => t.Text.StartsWith("Indiquez le montant")));
            Ecrire("Montant, en DA", "1 500,00"); Ecrire("Date, JJ/MM/AAAA", DateTime.Today.AddDays(1).ToString("dd/MM/yyyy")); await Cliquer("Enregistrer"); await Attendre("date future refusée", () => Tous<TextBlock>(F).Any(t => t.Text.StartsWith("Cette date n'est pas")));
            Ecrire("Date, JJ/MM/AAAA", DateTime.Today.ToString("dd/MM/yyyy")); await Cliquer("Dépense : Carburant"); await Cliquer("Voiture : Essai Bout en bout"); Ecrire("Note (facultatif)", "Plein d'essai"); var facture = Tous<Depot>(F).First(x => AutomationProperties.GetName(x).StartsWith("Photo de la facture")); typeof(Depot).GetMethod("Mettre", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(facture, [E("ESSAI_PHOTO")]); await Cliquer("Enregistrer");
            await Lit("dépense de 1 500 avec facture, bénéfice 31 500", "1 500 DA", "4 500 DA", "31 500 DA", "Carburant");
            await Cliquer("Modifier Carburant, 1\u00A0500\u00A0DA"); await Task.Delay(900); await Cliquer("Voir la facture en grand"); await Attendre("facture affichée en grand", () => Tous<Image>(F).Any(i => i.Source is { Width: > 100 })); await Cliquer("Retour à la dépense"); await Task.Delay(900); Ecrire("Montant, en DA", "2500"); await Cliquer("Enregistrer"); await Lit("dépense corrigée, bénéfice 30 500", "2 500 DA", "30 500 DA");
            await Cliquer("Modifier Carburant, 2\u00A0500\u00A0DA"); await Task.Delay(900); await Cliquer("Supprimer"); await Lit("dépense supprimée, bénéfice 33 000", "33 000 DA"); await Attendre("plus de carburant dans la liste", () => !Lu("Carburant"));
            Fenetre.Louer.Avec(M.V(v)!); await Task.Delay(900); await Cliquer("Quand : Réserver pour plus tard"); await Task.Delay(500); Ecrire("Date de départ", DateTime.Today.AddDays(20).ToString("dd/MM/yyyy")); Ecrire("Nom et prénom", "Client Annulé"); Ecrire("Téléphone", "0600 00 00 02"); Ecrire("Reçu aujourd'hui, en DA", "2000"); await Cliquer("Enregistrer la réservation"); await Attendre("réservation avec 2 000 d'avance", () => M.Locations.Any(l => l.Statut == "reservee" && l.Paye == 2000));
            await Cliquer("Argent"); await Lit("avance comptée : 38 000", "38 000 DA"); Fenetre.Louer.Preparer(M.Locations.First(l => l.Statut == "reservee")); await Task.Delay(900); await Cliquer("Annuler la réservation"); await Attendre("réservation annulée et remboursée", () => M.Locations.Any(l => l is { Statut: "annulee", Paye: 0 })); await Cliquer("Argent"); await Lit("argent rendu : retour à 36 000", "36 000 DA", "33 000 DA"); await Cliquer("Liste : Reçu"); await Lit("remboursement écrit dans la liste", "-2 000 DA", "26 000 DA");
            Fenetre.Louer.Avec(M.V(v)!); await Task.Delay(900); Ecrire("Nom et prénom", "Client Comptoir"); Ecrire("Téléphone", "0600 00 00 01"); Ecrire("Né(e) le, JJ/MM/AAAA", "18/04/1991"); await Cliquer("Enregistrer le départ"); await Attendre("location directe au comptoir", () => M.Locations.Any(l => l.Statut == "en_cours" && l.Clients.Nom == "Client Comptoir"));
            await Cliquer("Argent"); await Cliquer("Liste : À recevoir"); await Lit("24 000 à recevoir du client au comptoir", "24 000 DA", "Client Comptoir"); await Cliquer("Encaisser"); await Task.Delay(900); Ecrire("Reçu maintenant, en DA", "99999"); await Cliquer("Enregistrer le paiement"); await Attendre("somme trop grande refusée", () => Tous<TextBlock>(F).Any(t => t.Text.StartsWith("Le client doit seulement")));
            Ecrire("Reçu maintenant, en DA", "5000"); await Cliquer("Enregistrer le paiement"); await Lit("5 000 encaissés, reste 19 000", "19 000 DA", "41 000 DA"); await Cliquer("Liste : Reçu"); await Cliquer("Supprimer le paiement de 5\u00A0000\u00A0DA"); await Lit("paiement supprimé, retour à 36 000", "36 000 DA"); await Cliquer("Liste : À recevoir"); await Lit("la dette est revenue à 24 000", "24 000 DA");
            await Cliquer("Période : Année"); await Lit("vue de l'année", $"Bénéfice, année {DateTime.Today.Year}", "33 000 DA"); await Cliquer("Année précédente"); await Lit("année précédente vide", $"Bénéfice, année {DateTime.Today.Year - 1}", "0 DA"); await Cliquer("Planning"); await Task.Delay(900); await Cliquer("Clients"); await Task.Delay(900);
            Signal("parcours_fini"); await Attendre("abonnement arrêté, vu dans le logiciel", () => !M.Abo.Actif && Tous<TextBlock>(F).Any(t => t.Text == "Abonnement terminé"), true, 60);
            await Cliquer("Voitures"); await Task.Delay(600); await Cliquer("Ajouter une voiture"); await Task.Delay(700); Ecrire("Marque", "Interdite"); Ecrire("Modèle", "X"); Ecrire("Immatriculation", "ESSAI-NON"); Ecrire("Prix par jour, en DA", "1000"); Ecrire("Compteur, en km", "1"); await Cliquer("Enregistrer et publier"); await Attendre("ajout refusé après la fin", () => Tous<TextBlock>(F).Any(t => t.Text.StartsWith("Votre abonnement est terminé"))); await Cliquer("Fermer"); await Task.Delay(600);
            Fenetre.Retour.Ouvrir(M.Locations.First(l => l.Statut == "en_cours")); await Task.Delay(900); Ecrire("Tapez le compteur au retour, en km", "48200"); await Cliquer("Enregistrer le retour"); await Attendre("retour toujours possible après la fin", () => M.Locations.All(l => l.Statut != "en_cours")); Signal("arret_vu");
            await Fichier("cleC"); await Cliquer("Mon abonnement"); await Task.Delay(900); Ecrire("Clé d'activation", File.ReadAllText(Doss("cleC"))); await Cliquer("Prolonger mon abonnement"); await Attendre("nouvelle clé acceptée", () => M.Abo.Actif && M.Abo.Reste == 7); Signal("cle_c_utilisee");
            await Fichier("bloque"); await Attendre("écran « Accès bloqué »", () => Tous<TextBlock>(F).Any(t => t.Text == "Accès bloqué") && M.Voitures.Count == 0, true); Signal("blocage_vu"); await Fichier("debloque"); await Cliquer("Vérifier à nouveau"); await Attendre("logiciel rouvert avec ses données", () => M.Voitures.Count == 1 && !Tous<TextBlock>(F).Any(t => t.Text == "Accès bloqué"), true); Signal("deblocage_vu");
            Dire("FINI");
        }
        catch (Exception e) { Dire("ECHEC " + e.Message + " | dernier message : " + string.Join(" ", Tous<TextBlock>(F).TakeLast(1).Select(t => t.Text))); }
    }
}
#endif
