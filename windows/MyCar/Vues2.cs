using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace MyCar;

/// <summary>Départ d'une voiture : location immédiate, réservation, ou remise d'une voiture déjà réservée.</summary>
public class VueLouer : Vue
{
    static readonly string[] Niveaux = ["Réserve", "1/4", "1/2", "3/4", "Plein"];
    Guid? voiture; Location? resa; bool pret;
    Choix quand = null!, essence = null!; Slider jours = null!; TextBox date = null!, heure = null!, nom = null!, tel = null!, naissance = null!, adresse = null!, permis = null!, permisLe = null!, km = null!, avance = null!, remarques = null!; Depot[] docs = [];
    Guid? clientId; WrapPanel tuiles = null!; StackPanel resume = null!; Border zoneDate = null!; TextBlock tJours = null!, tRetour = null!; StackPanel zoneKm = null!; Border zoneEssence = null!; Popup proposer = null!; bool remplit;
    Voiture? V => M.Voitures.Find(v => v.Id == voiture);
    public override Color Lumiere => V is { } v ? Theme.Ambiance(v.Couleur) : Theme.C("#2F7BFF");

    public void Avec(Voiture v) { resa = null; voiture = v.Id; pret = false; Fenetre.Vers(this); }
    public void Preparer(Location l) { resa = l; voiture = l.VoitureId; pret = false; Fenetre.Vers(this); }
    public override void Montrer() { if (!pret) Construire(); else Actualiser(); }
    public override void Actualiser() { if (!pret) return; if (resa != null && M.Locations.Find(l => l.Id == resa.Id) is not { Statut: "reservee" }) { resa = null; Construire(); return; } Tuiles(); Calculer(); }

    static DateTime? Jour(string s) => U.Date(s);
    static string? Iso(TextBox b, string nom) => b.Text.Trim() == "" ? null : Jour(b.Text) is { } d && d < DateTime.Today && d.Year > 1900 ? d.ToString("yyyy-MM-dd") : throw new ApiErreur($"{nom} : écrivez la date comme 18/04/1991");
    DateTimeOffset? Debut => resa != null ? resa.Debut : quand.Valeur == 0 ? DateTimeOffset.Now : Jour(date.Text) is { } d && TimeSpan.TryParseExact(heure.Text.Trim(), ["h\\:mm", "hh\\:mm"], CultureInfo.InvariantCulture, out var h) ? new DateTimeOffset(d + h) : null;
    int N => (int)jours.Value; bool Immediat => resa != null || quand.Valeur == 0;

    void Construire()
    {
        // Éléments recréés à chaque ouverture : WPF interdit de rattacher un élément déjà placé.
        pret = false; tuiles = new() { Margin = new Thickness(0, 0, -12, 0) }; resume = new(); zoneDate = new(); derniereListe = ""; ColumnDefinitions.Clear(); RowDefinitions.Clear(); ColumnDefinitions.Add(new ColumnDefinition()); ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(392) }); this.Lignes("auto *");
        var c = resa?.Clients ?? new Client(); clientId = resa?.ClientId; static string D(DateOnly? d) => d?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "";
        quand = new Choix("Quand", ["Départ maintenant", "Réserver pour plus tard"], 0, 400); quand.Change += _ => Calculer(); date = new TextBox { Text = DateTime.Today.AddDays(1).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), MaxLength = 10 }; heure = new TextBox { Text = "10:00", MaxLength = 5 }; date.TextChanged += (_, _) => Calculer(); heure.TextChanged += (_, _) => Calculer();
        zoneDate.Child = U.Grille("170 12 100", U.Champ("Date de départ", date), U.Champ("Heure", heure).Col(2)); jours = new Slider { Minimum = 1, Maximum = 30, Value = resa != null ? Math.Min(30, Location.NbJours(resa.Debut, resa.FinPrevue)) : 4, IsSnapToTickEnabled = true, TickFrequency = 1, IsEnabled = resa == null }; jours.ValueChanged += (_, _) => Calculer(); System.Windows.Automation.AutomationProperties.SetName(jours, "Nombre de jours");
        tJours = U.T("", 32, 800); tRetour = U.T("", 14, 600, "Doux"); tJours.Width = 140;
        var duree = U.Verre(U.Pile(14, resa == null ? U.Grille("auto *", quand, zoneDate.Droite().Col(1)) : null, U.Grille("auto *", tJours, U.Pile(0, jours, tRetour.Droite()).Col(1))), 20);
        var fNom = U.Champ("Nom et prénom", c.Nom, out nom); var fTel = U.Champ("Téléphone", c.Telephone, out tel, 20); var fNe = U.Champ("Né(e) le, JJ/MM/AAAA", D(c.DateNaissance), out naissance, 10); var fAd = U.Champ("Adresse", c.Adresse, out adresse, 160); var fPe = U.Champ("Numéro de permis", c.PermisNumero, out permis, 40); var fPl = U.Champ("Permis délivré le", D(c.PermisDate), out permisLe, 10);
        zoneKm = U.Champ("Compteur au départ, en km", V?.Km.ToString() ?? "", out km, 7); var fAv = U.Champ("Reçu aujourd'hui, en DA", "", out avance, 9); var fRe = U.Champ("Remarques sur l'état", "", out remarques, 300); avance.TextChanged += (_, _) => Calculer();
        proposer = new Popup { PlacementTarget = nom, StaysOpen = false, AllowsTransparency = true }; nom.TextChanged += (_, _) => Proposer(); foreach (var b in new[] { nom, tel, naissance, adresse, permis, permisLe }) b.IsEnabled = resa == null;
        docs = [new Depot("Permis, recto", 84, c.PermisRecto, "documents"), new Depot("Permis, verso", 84, c.PermisVerso, "documents"), new Depot("Carte d'identité", 84, c.PieceIdentite, "documents")];
        essence = new Choix("Carburant", Niveaux, 4); zoneEssence = new Border { Child = U.Champ("Carburant au départ", essence) };
        static Grid Trois(UIElement a, UIElement b, UIElement x) => U.Grille("* 12 * 12 *", a, b.Col(2), x.Col(4));
        var client = U.Verre(U.Pile(14, U.T("Le client", 19, 800), Trois(fNom, fTel, fNe), Trois(fAd, fPe, fPl), Trois(docs[0], docs[1], docs[2])), 20); var etat = U.Verre(U.Pile(14, U.T("La voiture au départ", 19, 800), Trois(zoneKm, fAv, fRe), zoneEssence), 20);
        var g = U.Defile(U.Pile(14, tuiles, duree, client, etat).Marge(0, 0, 8)); Grid.SetRow(g, 1); g.Margin = new Thickness(0, 0, 10, 0);
        var droite = U.Verre(resume, 24).Col(1); Grid.SetRowSpan(droite, 2); Contenu(Titre(resa == null ? "Nouvelle location" : "Préparer le départ"), g, droite); pret = true; Tuiles(); Calculer();
    }

    void Tuiles()
    {
        tuiles.Children.Clear(); tuiles.Visibility = resa == null ? Visibility.Visible : Visibility.Collapsed; var d = Debut; var f = d?.AddDays(N);
        var libres = M.Voitures.Where(v => d == null || (M.Libre(v, d.Value, f!.Value) && !(Immediat && v.EnEntretien))).ToList(); if (resa == null && (V == null || !libres.Contains(V))) { voiture = libres.FirstOrDefault()?.Id; km.Text = V?.Km.ToString() ?? ""; Fenetre.Lumiere(Lumiere); }
        if (libres.Count == 0) tuiles.Children.Add(U.T("Aucune voiture libre à ces dates. Changez la durée ou la date.", 15, 700, "Alerte").Marge(12, 0, 0, 6));
        foreach (var v in libres)
        {
            var b = new Border { Width = 170, CornerRadius = new CornerRadius(24), BorderThickness = new Thickness(2), Padding = new Thickness(10, 10, 10, 12), Child = U.Pile(5, Photographie.De(v, 146, 66, 14), Centre(U.T(v.Nom, 15, 800)), Centre(U.T(v.PrixJour.Da() + " / jour", 13, 700, "Doux"))) }; b.SetResourceReference(Border.BackgroundProperty, v.Id == voiture ? "Verre" : "Champ"); if (v.Id == voiture) b.SetResourceReference(Border.BorderBrushProperty, "Encre"); else b.BorderBrush = Brushes.Transparent;
            var x = U.Nu(b, () => { voiture = v.Id; km.Text = v.Km.ToString(); Fenetre.Lumiere(Lumiere); Tuiles(); Calculer(); }, v.Nom); x.Margin = new Thickness(0, 0, 12, 12); tuiles.Children.Add(x);
        }
    }
    static TextBlock Centre(TextBlock t) { t.HorizontalAlignment = HorizontalAlignment.Center; return t; }

    string derniereListe = "";
    void Calculer()
    {
        if (!pret || resume == null || jours == null) return; var d = Debut; var n = resa != null ? Location.NbJours(resa.Debut, resa.FinPrevue) : N; var f = resa?.FinPrevue ?? d?.AddDays(n);
        zoneDate.Visibility = Immediat ? Visibility.Collapsed : Visibility.Visible; zoneKm.Visibility = zoneEssence.Visibility = Immediat ? Visibility.Visible : Visibility.Hidden; tJours.Text = U.Jours(n); tRetour.Text = f == null ? "Écrivez la date comme 27/12/2026 et l'heure comme 10:00" : $"Départ {d!.Value.LocalDateTime:ddd d MMM à HH:mm}, retour {f.Value.LocalDateTime:ddd d MMM à HH:mm}";
        if (resa == null) { var l = $"{d:yyyyMMddHH}{n}{quand.Valeur}"; if (l != derniereListe) { derniereListe = l; Tuiles(); } }
        resume.Children.Clear(); if (V is not { } v) { resume.Children.Add(U.T("Choisissez une voiture", 20, 800)); return; }
        var total = resa?.Total ?? v.PrixJour * n; var recu = U.Entier(avance.Text) ?? 0; var reste = total - (resa?.Paye ?? 0) - recu; var ok = f != null && (resa != null || d >= DateTimeOffset.Now.AddHours(-1));
        var bouton = U.BoutonAsync(resa != null || Immediat ? "Enregistrer le départ" : "Enregistrer la réservation", Enregistrer); bouton.MinHeight = 58; bouton.FontSize = 17; bouton.IsEnabled = ok;
        var annuler = resa == null ? null : U.BoutonAsync("Annuler la réservation", async () => { if (!Fenetre.Confirmer($"Annuler la réservation de {resa!.Clients.Nom} ?")) return; var rendu = resa.Paye > 0 && Fenetre.Confirmer($"{resa.Clients.Nom} a déjà payé {resa.Paye.Da()}. Lui avez-vous rendu cet argent ?\n\nOui : il est retiré de votre page Argent.\nNon : il reste compté comme reçu."); await M.Api.Ecrire(HttpMethod.Patch, $"locations?id=eq.{resa.Id}&statut=eq.reservee", rendu ? (object)new { statut = "annulee", paye = 0 } : new { statut = "annulee" }); resa = null; pret = false; Fenetre.Message("Réservation annulée"); await Fenetre.Recharger(); Fenetre.VersPlanning(); }, false);
        resume.Children.Add(U.Pile(13, Photographie.De(v, 340, 150, 20), U.Grille("* auto", U.T(v.Nom, 23, 800), U.Plaque(v.Immatriculation).Col(1)), U.Ligne("Départ", d == null ? "" : $"{d.Value.LocalDateTime:ddd d MMM, HH:mm}"), U.Ligne("Retour", f == null ? "" : $"{f.Value.LocalDateTime:ddd d MMM, HH:mm}"), U.Ligne("Durée", U.Jours(n)), U.Ligne("Prix par jour", (resa?.PrixJour ?? v.PrixJour).Da()), U.Ligne("Total", total.Da()), resa?.Paye > 0 ? U.Ligne("Déjà payé", resa.Paye.Da()) : null, U.Ligne("Reçu aujourd'hui", recu.Da()), U.Ligne("Caution à garder", v.Caution.Da()), U.Pile(-2, U.T("Reste à payer", 14, 700, "Doux"), U.T(Math.Max(0, reste).Da(), 42, 800)).Marge(0, 10), bouton, annuler));
    }

    void Proposer()
    {
        if (remplit || resa != null) return; clientId = null; var q = nom.Text.Trim(); var l = q.Length < 2 ? [] : M.Clients.Where(c => c.Nom.Contains(q, StringComparison.CurrentCultureIgnoreCase)).Take(5).ToList(); if (l.Count == 0) { proposer.IsOpen = false; return; }
        var p = new StackPanel { Width = Math.Max(260, nom.ActualWidth) }; foreach (var c in l) { var b = U.Nu(U.Pile(0, U.T(c.Nom, 15, 700), U.T(c.Telephone, 13, 600, "Doux")).Marge(12, 7), () => { remplit = true; clientId = c.Id; nom.Text = c.Nom; tel.Text = c.Telephone; adresse.Text = c.Adresse; permis.Text = c.PermisNumero; naissance.Text = c.DateNaissance?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? ""; permisLe.Text = c.PermisDate?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? ""; remplit = false; proposer.IsOpen = false; }, c.Nom); b.HorizontalContentAlignment = HorizontalAlignment.Left; p.Children.Add(b); }
        var cadre = new Border { Child = p, CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(1), Padding = new Thickness(6), Margin = new Thickness(0, 5, 0, 0) }; cadre.SetResourceReference(Border.BackgroundProperty, "Feuille"); cadre.SetResourceReference(Border.BorderBrushProperty, "Bord"); proposer.Child = cadre; proposer.IsOpen = true;
    }

    async Task Enregistrer()
    {
        var v = V!; if (nom.Text.Trim() == "") throw new ApiErreur("Écrivez le nom du client"); if (tel.Text.Count(char.IsAsciiDigit) < 9) throw new ApiErreur("Écrivez le téléphone du client"); var k = Immediat ? U.Entier(km.Text) ?? throw new ApiErreur("Indiquez le compteur au départ") : (int?)null; if (k < v.Km) throw new ApiErreur($"Le compteur ne peut pas être inférieur à {v.Km.Mil()} km");
        var dossier = $"{M.Dossier}/{Guid.NewGuid():N}"; var ch = new string?[3]; string? ne = resa == null ? Iso(naissance, "Date de naissance") : null, pl = resa == null ? Iso(permisLe, "Date du permis") : null; for (var i = 0; i < 3; i++) if (docs[i].Fichier is { } f) await M.Api.EnvoyerImage("documents", ch[i] = $"{dossier}/{i}.jpg", f);
        var client = new { id = clientId?.ToString() ?? "", nom = nom.Text.Trim(), telephone = tel.Text, date_naissance = ne, adresse = adresse.Text.Trim(), permis_numero = permis.Text.Trim(), permis_date = pl, permis_recto = ch[0], permis_verso = ch[1], piece_identite = ch[2] };
        if (resa != null) { if (ch.Any(x => x != null)) await M.Api.Rpc("enregistrer_client", new { p_client = client }); await M.Api.Rpc("remettre_voiture", new { p_location = resa.Id, p_km = k, p_carburant = essence.Texte, p_remarques = remarques.Text, p_paye = U.Entier(avance.Text) ?? 0 }); }
        else { var d = Debut!.Value; await M.Api.Rpc("creer_location", new { p_voiture = v.Id, p_client = client, p_debut = d.ToUniversalTime(), p_fin = d.AddDays(N).ToUniversalTime(), p_paye = U.Entier(avance.Text) ?? 0, p_km = k, p_carburant = essence.Texte, p_remarques = remarques.Text, p_depart_immediat = Immediat }); }
        Fenetre.Message(Immediat ? $"Départ enregistré, la {v.Nom} est louée" : $"Réservation enregistrée pour {nom.Text.Trim()}"); resa = null; pret = false; await Fenetre.Recharger(); Fenetre.Voitures.Choisir(v.Id);
    }
}

/// <summary>Retour : compteur, kilomètres parcourus, durée réelle, vidange, paiement.</summary>
public class VueRetour : Vue
{
    Guid? id; bool pret; Location? L => M.Locations.Find(l => l.Id == id && l.Statut == "en_cours");
    public override Color Lumiere => L is { } l && M.V(l.VoitureId) is { } v ? Theme.Ambiance(v.Couleur) : Theme.C("#2F7BFF");
    public void Ouvrir(Location l) { id = l.Id; pret = false; Fenetre.Vers(this); }
    public override void Montrer() { pret = false; Actualiser(); }
    public override void Actualiser()
    {
        if (pret && L != null) return; pret = true; ColumnDefinitions.Clear(); RowDefinitions.Clear(); var ouvertes = M.Locations.Where(x => x.Statut == "en_cours" && M.V(x.VoitureId) != null).OrderBy(x => x.FinPrevue).ToList(); if (L == null) id = ouvertes.FirstOrDefault()?.Id;
        if (L is not { } l || M.V(l.VoitureId) is not { } v) { var p = U.Pile(14, U.T("Aucune voiture à rendre", 38, 800), U.T("Les voitures louées s'affichent ici pour enregistrer leur retour.", 16, 600, "Doux"), U.Bouton("Nouvelle location", () => Fenetre.Vers(Fenetre.Louer))); p.HorizontalAlignment = HorizontalAlignment.Center; p.VerticalAlignment = VerticalAlignment.Center; Contenu(p); return; }
        ColumnDefinitions.Add(new ColumnDefinition()); ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(432) }); this.Lignes("auto auto *");
        var titre = Titre($"Retour de la {v.Nom}"); var choix = new WrapPanel { Margin = new Thickness(0, 0, 0, 6) }; Grid.SetRow(choix, 1);
        if (ouvertes.Count > 1) foreach (var x in ouvertes) { var t = U.T($"{M.V(x.VoitureId)!.Modele}, {x.Clients.Nom}", 14, 700, x.Id == id ? "SurBouton" : "Encre"); var b = U.Nu(new Border { Child = t, Padding = new Thickness(16, 10, 16, 11), CornerRadius = new CornerRadius(22) }, () => { id = x.Id; Montrer(); Fenetre.Lumiere(Lumiere); }, t.Text); ((Border)b.Content).SetResourceReference(Border.BackgroundProperty, x.Id == id ? "Bouton" : "Champ"); b.Margin = new Thickness(0, 0, 8, 10); choix.Children.Add(b); }

        var dep = l.KmDepart ?? v.Km; var arrivee = new Compteur(dep); var parcourus = U.T("", 32, 800); var anneau = new Anneau(136); var phrase = U.T("", 15, 700); var saisie = new TextBox { MaxLength = 7, Height = 60, FontSize = 27, FontWeight = FontWeights.ExtraBold };
        var suite = new Choix("Après le retour", ["Disponible", "En entretien"], 0, 340); var essence = new Choix("Carburant au retour", ["Réserve", "1/4", "1/2", "3/4", "Plein"], 4); var fDeg = U.Champ("Dégâts ou remarques", "", out var degats, 300);
        // Une tolérance de deux heures évite de facturer un jour pour un petit retard.
        var prevus = Location.NbJours(l.Debut, l.FinPrevue); var reels = Location.NbJours(l.Debut, DateTimeOffset.Now.AddHours(-2)); var facture = Math.Max(l.Total, l.Total + Math.Max(0, reels - prevus) * l.PrixJour);
        var fTot = U.Champ("Montant total, en DA", facture.ToString(), out var total, 9); var fRec = U.Champ("Reçu aujourd'hui, en DA", Math.Max(0, facture - l.Paye).ToString(), out var recu, 9); var reste = U.T("", 22, 800); void Reste() => reste.Text = Math.Max(0, (U.Entier(total.Text) ?? 0) - l.Paye - (U.Entier(recu.Text) ?? 0)).Da(); total.TextChanged += (_, _) => Reste(); recu.TextChanged += (_, _) => Reste(); Reste();
        void Km() { var k = U.Entier(saisie.Text) ?? dep; arrivee.Valeur(k); parcourus.Text = saisie.Text == "" ? "" : k >= dep ? $"{(k - dep).Mil()} km parcourus" : "Vérifiez le chiffre"; var r = v.VidangeA - Math.Max(k, dep); var c = anneau.Vidange(r, v.VidangeIntervalle); phrase.Text = Anneau.Phrase(r); phrase.SetResourceReference(TextBlock.ForegroundProperty, c); }
        saisie.TextChanged += (_, _) => Km(); Km();
        var compteurs = U.Verre(U.Pile(18, U.Grille("* auto", U.Pile(8, U.T("Au départ", 14, 700, "Doux"), new Compteur(dep)), U.Pile(8, U.T("Au retour", 14, 700, "Doux"), arrivee).Col(1)), U.Grille("300 24 *", U.Champ("Tapez le compteur au retour, en km", saisie), new Border { Child = parcourus, VerticalAlignment = VerticalAlignment.Bottom, Padding = new Thickness(0, 0, 0, 8) }.Col(2))), 26);
        var infos = U.Pile(8, U.T($"Prochaine vidange à {v.VidangeA.Mil()} km", 19, 800), phrase, U.T("Après le retour, la voiture est", 14, 700, "Doux").Marge(0, 6), suite); infos.VerticalAlignment = VerticalAlignment.Center;
        var gauche = U.Defile(U.Pile(14, compteurs, U.Verre(U.Rang(28, anneau, infos), 24), U.Verre(U.Pile(14, U.Champ("Carburant au retour", essence), fDeg), 24)).Marge(0, 0, 8)); gauche.Margin = new Thickness(0, 0, 10, 0); Grid.SetRow(gauche, 2);
        var duree = DateTimeOffset.Now - l.Debut; var tard = l.F < DateTime.Now.AddHours(-2);
        var ok = U.BoutonAsync("Enregistrer le retour", async () =>
        {
            var k = U.Entier(saisie.Text) ?? throw new ApiErreur("Tapez le compteur au retour"); if (k < dep) throw new ApiErreur($"Le compteur doit être au moins {dep.Mil()} km"); if (k - dep > 20000 && !Fenetre.Confirmer($"{(k - dep).Mil()} km parcourus. Le chiffre est-il exact ?")) return;
            await M.Api.Rpc("enregistrer_retour", new { p_location = l.Id, p_km = k, p_carburant = essence.Texte, p_remarques = degats.Text, p_entretien = suite.Valeur == 1, p_total = U.Entier(total.Text) ?? l.Total, p_paye = U.Entier(recu.Text) ?? 0 });
            Fenetre.Lumiere(Theme.C("#1FBF85")); Fenetre.Message(suite.Valeur == 0 ? $"La {v.Nom} est de nouveau disponible dans l'application" : $"La {v.Nom} est envoyée à l'entretien"); await Fenetre.Recharger(); Fenetre.Voitures.Choisir(v.Id);
        }, true, "ok"); ok.MinHeight = 62; ok.FontSize = 17; Grid.SetRow(ok, 1);
        var details = U.Defile(U.Pile(13, Photographie.De(v, 380, 168, 22), U.Grille("* auto", U.T(l.Clients.Nom, 23, 800), U.Plaque(v.Immatriculation).Col(1)), U.T(l.Clients.Telephone, 15, 600, "Doux"), U.Ligne("Départ", $"{l.D:ddd d MMM, HH:mm}"), U.Ligne("Retour prévu", $"{l.F:ddd d MMM, HH:mm}"), U.Pile(-4, U.T("Durée de location", 14, 700, "Doux"), U.T(duree.TotalHours < 24 ? $"{Math.Max(1, (int)duree.TotalHours)} h" : U.Jours(reels), 52, 800)), tard ? U.T($"{U.Jours(Math.Max(1, reels - prevus))} de retard, ajouté au total", 14, 700, "Alerte") : null, U.Ligne("Déjà payé", l.Paye.Da()), U.Ligne("Caution à rendre", l.Caution.Da()), U.Grille("* 12 *", fTot, fRec.Col(2)), U.Grille("* auto", U.T("Reste à payer", 15, 600, "Doux"), reste.Col(1)), l.RemarquesDepart != "" ? U.T("État au départ : " + l.RemarquesDepart, 14, 600, "Doux", true) : null));
        var d = new Grid().Lignes("* auto"); ok.Margin = new Thickness(0, 14, 0, 0); d.Children.Add(details); d.Children.Add(ok); var droite = U.Verre(d, 24).Col(1); Grid.SetRowSpan(droite, 3); Contenu(titre, choix, gauche, droite); saisie.Focus();
    }
}

public class VuePlanning : Vue
{
    DateTime debut = DateTime.Today.AddDays(-2); const int N = 14; public override Color Lumiere => Theme.C("#7A4DFF");
    static LinearGradientBrush Teinte(string a, string b) => new(Theme.C(a), Theme.C(b), 0);
    public override void Montrer() { debut = DateTime.Today.AddDays(-2); Actualiser(); }
    public override void Actualiser()
    {
        RowDefinitions.Clear(); this.Lignes("auto *"); Button Fl(string i, int j, string n) { var b = U.Nu(U.Icone(i, 22), () => { debut = debut.AddDays(j); Actualiser(); }, n); b.Width = b.Height = 46; b.SetResourceReference(BackgroundProperty, "Champ"); b.ToolTip = n; return b; }
        var auj = U.Bouton("Aujourd'hui", Montrer, false); auj.VerticalAlignment = VerticalAlignment.Center; auj.MinHeight = 46; var titre = U.Grille("* auto", Titre("Planning"), U.Rang(8, Fl("gauche", -7, "Semaine précédente"), auj, Fl("droite", 7, "Semaine suivante")).Col(1));
        const string C = "210 *"; var tetes = new UniformGrid { Rows = 1 }; for (var i = 0; i < N; i++) { var j = debut.AddDays(i); var t = U.T($"{j:ddd d}", 14, 800, j == DateTime.Today ? "SurBouton" : "Doux"); t.HorizontalAlignment = HorizontalAlignment.Center; var b = new Border { Child = t, Padding = new Thickness(9, 5, 9, 6), CornerRadius = new CornerRadius(15), HorizontalAlignment = HorizontalAlignment.Center }; if (j == DateTime.Today) b.SetResourceReference(Border.BackgroundProperty, "Bouton"); tetes.Children.Add(b); }
        var lignes = new StackPanel(); var fin = debut.AddDays(N); var rang = 0;
        foreach (var v in M.Voitures)
        {
            var piste = new Grid { Height = 64, ClipToBounds = true }; void Barre(DateTime a, DateTime b, string texte, Brush fond, string bulle, Action clic, bool attente = false)
            {
                if (b <= debut || a >= fin) return; double x = Math.Max(0, (a - debut).TotalDays), y = Math.Min(N, (b - debut).TotalDays); if (y - x < .35) y = x + .35; var t = U.T(texte, 13, 800); if (!attente) t.Foreground = Brushes.White;
                var c = U.Nu(new Border { Child = t, CornerRadius = new CornerRadius(19), Padding = new Thickness(14, 0, 10, 0), Height = 38, Background = fond }, clic, bulle); c.HorizontalContentAlignment = HorizontalAlignment.Stretch; c.ToolTip = bulle; c.Margin = new Thickness(2, 0, 2, 0); if (attente) { ((Border)c.Content).SetResourceReference(Border.BorderBrushProperty, "Attente"); ((Border)c.Content).BorderThickness = new Thickness(2); }
                var s = new ScaleTransform(0, 1); c.RenderTransform = s; s.Vers(ScaleTransform.ScaleXProperty, 1, .75, new BackEase { Amplitude = .15 }, rang * .035); piste.Children.Add(U.Grille(FormattableString.Invariant($"{x + .0001:0.####}* {y - x:0.####}* {Math.Max(.0001, N - y):0.####}*"), c.Col(1)));
            }
            foreach (var l in M.Locations.Where(l => l.VoitureId == v.Id && l.Statut != "annulee"))
            {
                var tard = l.Statut == "en_cours" && l.F < DateTime.Now; var f = l.Statut == "terminee" ? l.FinPourAffichage : tard ? DateTime.Now : l.F; var bulle = $"{l.Clients.Nom}, {l.Clients.Telephone}\n{l.D:ddd d MMM HH:mm} au {l.F:ddd d MMM HH:mm}\n{l.Total.Da()}";
                Barre(l.D, f, l.Clients.Nom, tard ? Teinte("#D92D20", "#FF7A59") : l.Statut switch { "en_cours" => Teinte("#2F6BFF", "#5AA2FF"), "reservee" => Teinte("#7443D6", "#A67BFF"), _ => Teinte("#46566B", "#64758C") }, bulle, () => { if (l.Statut == "en_cours") Fenetre.Retour.Ouvrir(l); else if (l.Statut == "reservee") Fenetre.Louer.Preparer(l); else Fenetre.Voitures.Choisir(v.Id); });
            }
            foreach (var d in M.Demandes.Where(d => d.VoitureId == v.Id)) Barre(d.Debut.LocalDateTime, d.Fin.LocalDateTime, "Demande" + (M.Profils.TryGetValue(d.UserId, out var p) ? " de " + p.Nom : ""), Brushes.Transparent, "Demande en attente, à traiter dans l'accueil", () => { }, true);
            if (v.EnEntretien) Barre(DateTime.Today, DateTime.Today.AddDays(1.7), "Entretien", Teinte("#8A5A00", "#C68A10"), "En entretien", () => Fenetre.Voitures.Choisir(v.Id));
            var nomV = U.Rang(10, Photographie.De(v, 76, 40, 10), U.T(v.Modele, 15, 800)); var cadre = new Border { BorderThickness = new Thickness(0, 1, 0, 0), Child = U.Grille(C, nomV, piste.Col(1)) }; cadre.SetResourceReference(Border.BorderBrushProperty, "Bord"); lignes.Children.Add(cadre); rang++;
        }
        var g = new Grid().Lignes("48 *"); g.Children.Add(U.Grille(C, tetes.Col(1))); var s = U.Defile(lignes); Grid.SetRow(s, 1); g.Children.Add(s); var cad = U.Verre(g, 18); Grid.SetRow(cad, 1); Contenu(titre, cad);
    }
}

public class VueClients : Vue
{
    Guid? choisi; string filtre = ""; readonly StackPanel liste = new(); readonly Border fiche = new(); bool pret; public override Color Lumiere => Theme.C("#22A7C8");
    public override void Actualiser()
    {
        if (!pret)
        {
            pret = true; this.Lignes("auto *"); ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(400) }); ColumnDefinitions.Add(new ColumnDefinition()); var q = new TextBox { MaxLength = 60 }; q.TextChanged += (_, _) => { filtre = q.Text.Trim(); Liste(); };
            var g = new Grid().Lignes("auto *"); g.Children.Add(U.Champ("Chercher un nom ou un téléphone", q).Marge(0, 0, 0, 14)); var s = U.Defile(liste); Grid.SetRow(s, 1); g.Children.Add(s); var a = U.Verre(g, 20); Grid.SetRow(a, 1); fiche.Margin = new Thickness(16, 0, 0, 0); Contenu(Titre("Clients"), a, fiche.Col(1, 1));
        }
        Liste();
    }
    void Liste()
    {
        liste.Children.Clear(); var ch = new string(filtre.Where(char.IsAsciiDigit).ToArray()); var l = M.Clients.Where(c => filtre == "" || c.Nom.Contains(filtre, StringComparison.CurrentCultureIgnoreCase) || (ch.Length > 1 && c.Telephone.Contains(ch))).ToList(); if (choisi == null || !l.Any(c => c.Id == choisi)) choisi = l.FirstOrDefault()?.Id;
        if (l.Count == 0) liste.Children.Add(U.T(M.Clients.Count == 0 ? "Vos clients s'ajoutent à la première location." : "Aucun client trouvé.", 14, 600, "Doux", true));
        foreach (var c in l.Take(200)) { var b = U.Nu(new Border { CornerRadius = new CornerRadius(18), Padding = new Thickness(14, 9, 14, 10), Child = U.Pile(0, U.T(c.Nom, 16, 700), U.T(c.Telephone, 13, 600, "Doux")) }, () => { choisi = c.Id; Liste(); }, c.Nom); b.HorizontalContentAlignment = HorizontalAlignment.Stretch; if (c.Id == choisi) ((Border)b.Content).SetResourceReference(Border.BackgroundProperty, "Champ"); liste.Children.Add(b); }
        if (M.Clients.Find(c => c.Id == choisi) is not { } k) { fiche.Child = null; return; }
        var loc = M.Locations.Where(x => x.ClientId == k.Id && x.Statut != "annulee").OrderByDescending(x => x.Debut).ToList(); var h = new StackPanel(); foreach (var x in loc) { var b = U.Boite(U.Grille("* auto auto", U.Pile(0, U.T(M.V(x.VoitureId)?.Nom ?? "Voiture retirée", 15, 700), U.T($"{x.D:d MMM yyyy} au {x.FinPourAffichage:d MMM yyyy}, {U.Jours(Location.NbJours(x.Debut, x.FinReelle ?? x.FinPrevue))}", 13, 600, "Doux")), U.T(x.KmRetour - x.KmDepart is { } q ? $"{q.Mil()} km" : x.Statut == "reservee" ? "Réservée" : "En cours", 14, 700, "Doux").Col(1).Marge(0, 0, 24), U.T(x.Total.Da(), 15, 800).Col(2))); b.Margin = new Thickness(0, 0, 0, 8); h.Children.Add(b); }
        FrameworkElement Doc(string t, string? c) => c != null ? U.Pile(6, U.T(t, 13, 700, "Doux"), new Photographie(c, null, 16, "documents") { Height = 150 }) : U.Pile(6, U.T(t, 13, 700, "Doux"), U.Boite(new Grid { Height = 132, Children = { new Border { Child = U.T("Pas de photo", 13, 600, "Doux"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } } }));
        var du = loc.Sum(x => Math.Max(0, x.Total - x.Paye));
        fiche.Child = U.Verre(U.Defile(U.Pile(18, U.Grille("* auto", U.T(k.Nom, 32, 800), (du > 0 ? U.Pastille($"Doit {du.Da()}", "Alerte") : U.Pastille(k.UserId != null ? "Utilise l'application" : "Client de l'agence", "Ok")).Col(1)), U.Grille("* 30 *", U.Pile(9, U.Ligne("Téléphone", k.Telephone), U.Ligne("Adresse", k.Adresse), U.Ligne("Né(e) le", k.DateNaissance?.ToString("d MMMM yyyy") ?? "")), U.Pile(9, U.Ligne("Permis", k.PermisNumero), U.Ligne("Délivré le", k.PermisDate?.ToString("d MMMM yyyy") ?? ""), U.Ligne("Locations", loc.Count.ToString())).Col(2)), U.Grille("* 12 * 12 *", Doc("Permis, recto", k.PermisRecto), Doc("Permis, verso", k.PermisVerso).Col(2), Doc("Carte d'identité", k.PieceIdentite).Col(4)), U.T("Historique", 19, 800), h)), 28);
    }
}
