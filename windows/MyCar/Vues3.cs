using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace MyCar;

/// <summary>Choix parmi plusieurs étiquettes, sur plusieurs lignes si besoin.</summary>
public class Puces : WrapPanel
{
    readonly List<(Border Fond, TextBlock Texte)> l = []; public int Valeur { get; private set; }
    public Puces(string nom, IEnumerable<string> options, int valeur)
    {
        Margin = new Thickness(0, 0, -8, -8);
        foreach (var o in options) { var k = l.Count; var t = U.T(o, 14, 700); var f = new Border { Child = t, Padding = new Thickness(15, 9, 15, 10), CornerRadius = new CornerRadius(20) }; l.Add((f, t)); var b = U.Nu(f, () => Mettre(k), $"{nom} : {o}"); b.Margin = new Thickness(0, 0, 8, 8); Children.Add(b); }
        Mettre(valeur);
    }
    void Mettre(int v) { Valeur = v; for (var i = 0; i < l.Count; i++) { l[i].Fond.SetResourceReference(Border.BackgroundProperty, i == v ? "Bouton" : "Champ"); l[i].Texte.SetResourceReference(TextBlock.ForegroundProperty, i == v ? "SurBouton" : "Encre"); } }
}

/// <summary>Reçu et dépensé pour les douze mois d'une année. Un clic sur un mois l'ouvre.</summary>
public class Graphique : Grid
{
    static readonly string[] Noms = ["janv.", "févr.", "mars", "avr.", "mai", "juin", "juil.", "août", "sept.", "oct.", "nov.", "déc."];
    public Graphique(IReadOnlyList<Bilan.Mois> mois, int an, int choisi, Action<int> ouvrir)
    {
        var max = Rond(mois.Count == 0 ? 0 : mois.Max(m => Math.Max(m.Recu, m.Depense))); ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto, MinWidth = 34 }); ColumnDefinitions.Add(new ColumnDefinition()); this.Lignes("* 26");
        // Repères : quatre intervalles égaux, traits fins et discrets.
        var axe = new Grid { Margin = new Thickness(0, 0, 10, 0) }; var traits = new Grid().Col(1); Children.Add(axe); Children.Add(traits);
        for (var i = 0; i <= 4; i++)
        {
            foreach (var g in new[] { axe, traits }) if (i < 4) g.RowDefinitions.Add(new RowDefinition());
            var haut = i < 4; var t = U.T(Court(max / 4 * (4 - i)), 12, 600, "Doux"); t.HorizontalAlignment = HorizontalAlignment.Right; t.VerticalAlignment = haut ? VerticalAlignment.Top : VerticalAlignment.Bottom; t.Margin = haut ? new Thickness(0, -8, 0, 0) : new Thickness(0, 0, 0, -8); axe.Children.Add(t.Col(0, haut ? i : 3));
            var r = new Border { Height = 1, VerticalAlignment = haut ? VerticalAlignment.Top : VerticalAlignment.Bottom }; r.SetResourceReference(Border.BackgroundProperty, "Bord"); if (haut) r.Opacity = .6; traits.Children.Add(r.Col(0, haut ? i : 3));
        }
        var colonnes = new UniformGrid { Rows = 1, Columns = 12 }.Col(1); SetRowSpan(colonnes, 2); Children.Add(colonnes);
        for (var i = 0; i < mois.Count; i++)
        {
            var (k, m) = (i, mois[i]); var nom = new DateTime(an, i + 1, 1).ToString("MMMM yyyy", U.Fr); var bulle = $"{nom}\nReçu : {m.Recu.Da()}\nDépensé : {m.Depense.Da()}\n{(m.Recu < m.Depense ? "Perte" : "Bénéfice")} : {(m.Recu - m.Depense).Da()}";
            FrameworkElement Barre(long v, string c, int rang) { v = Math.Max(0, v); var b = new Border { Width = 14, CornerRadius = new CornerRadius(4, 4, 0, 0), MinHeight = v > 0 ? 3 : 0, VerticalAlignment = VerticalAlignment.Stretch, RenderTransformOrigin = new Point(.5, 1), RenderTransform = new ScaleTransform(1, 0) }; b.SetResourceReference(Border.BackgroundProperty, c); b.RenderTransform.Vers(ScaleTransform.ScaleYProperty, 1, .7, new BackEase { Amplitude = .2, EasingMode = EasingMode.EaseOut }, k * .025); var g = new Grid { Margin = new Thickness(rang == 0 ? 0 : 2, 0, 0, 0) }.Lignes(FormattableString.Invariant($"{max - v}* {v}*")); g.Children.Add(b.Col(0, 1)); return g; }
            var barres = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Children = { Barre(m.Recu, "Recu", 0), Barre(m.Depense, "Sorti", 1) } }; var t = U.T(Noms[i], 12, i == choisi ? 800 : 600, i == choisi ? "Encre" : "Doux"); t.HorizontalAlignment = HorizontalAlignment.Center;
            var fond = new Border { CornerRadius = new CornerRadius(12), Margin = new Thickness(2, -8, 2, 0) }; SetRowSpan(fond, 2); if (i == choisi) fond.SetResourceReference(Border.BackgroundProperty, "Champ"); else { fond.Background = Brushes.Transparent; }
            var c = new Grid().Lignes("* 26"); c.Children.Add(fond); c.Children.Add(barres); c.Children.Add(t.Col(0, 1)); var bouton = U.Nu(c, () => ouvrir(k), nom); bouton.HorizontalContentAlignment = HorizontalAlignment.Stretch; bouton.VerticalContentAlignment = VerticalAlignment.Stretch; bouton.ToolTip = bulle; ToolTipService.SetInitialShowDelay(bouton, 80);
            bouton.MouseEnter += (_, _) => { if (k != choisi) { fond.SetResourceReference(Border.BackgroundProperty, "Champ"); fond.Opacity = .55; } }; bouton.MouseLeave += (_, _) => { if (k != choisi) { fond.Background = Brushes.Transparent; fond.Opacity = 1; } }; colonnes.Children.Add(bouton);
        }
    }
    /// <summary>Sommet de l'axe : 4 fois un pas rond.</summary>
    static long Rond(long v) { if (v <= 4000) return 4000; var p = Math.Pow(10, Math.Floor(Math.Log10(v / 4.0))); foreach (var k in new[] { 1, 1.5, 2, 2.5, 3, 4, 5, 6, 8, 10 }) if (k * p * 4 >= v) return (long)Math.Round(k * p * 4); return v; }
    static string Court(long v) => v >= 1_000_000 ? (v / 1_000_000.0).ToString("0.##", U.Fr) + " M" : v.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '\u00A0');
}

/// <summary>Argent de la société : reçu, dépensé, bénéfice, sommes dues et résultat de chaque voiture.</summary>
public class VueArgent : Vue
{
    bool annee, erreur; DateTime mois = new(DateTime.Today.Year, DateTime.Today.Month, 1); int onglet, demande; Bilan? b; (DateTime Mois, bool Annee, Guid Societe) affichee; List<Depense> depenses = []; List<Paiement> paiements = []; Border? cote;
    public override Color Lumiere => Theme.C("#1FBF85");
    (DateTime D, DateTime F) Periode => annee ? (new(mois.Year, 1, 1), new(mois.Year + 1, 1, 1)) : (mois, mois.AddMonths(1));
    string NomPeriode => annee ? $"année {mois.Year}" : mois.ToString("MMMM yyyy", U.Fr);
    static string Haut(string s) => char.ToUpper(s[0], U.Fr) + s[1..];

    public override void Montrer() { mois = new(DateTime.Today.Year, DateTime.Today.Month, 1); annee = false; if (affichee != (mois, annee, M.Abo.Id)) b = null; Dessiner(); _ = Charger(); }
    public override void Actualiser() => _ = Charger();

    public async Task Charger()
    {
        var n = ++demande; var (d, f) = Periode;
        try
        {
#if DEMO
            await Task.CompletedTask; (b, depenses, paiements) = Demo.Argent(d, f, mois);
#else
            static string J(DateTime x) => x.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture); static string H(DateTime x) => x.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
            var r1 = M.Api.Rpc("bilan", new { p_debut = J(d), p_fin = J(f), p_decalage = (int)TimeZoneInfo.Local.GetUtcOffset(DateTime.Now).TotalMinutes });
            var r2 = M.Api.Lire<List<Depense>>($"depenses?select=*&fait_le=gte.{J(d)}&fait_le=lt.{J(f)}&order=fait_le.desc,created_at.desc&limit=500");
            var r3 = M.Api.Lire<List<Paiement>>($"paiements?select=id,montant,recu_le,locations(clients(nom),voitures(marque,modele))&recu_le=gte.{H(d)}&recu_le=lt.{H(f)}&order=recu_le.desc&limit=500");
            await Task.WhenAll(r1, r2, r3); if (n != demande) return; (b, depenses, paiements) = (System.Text.Json.JsonSerializer.Deserialize<Bilan>(r1.Result, Api.J)!, r2.Result, r3.Result);
#endif
            erreur = false; affichee = (mois, annee, M.Abo.Id); Dessiner();
        }
        catch (ApiErreur e) { if (n != demande) return; erreur = true; if (b != null) (mois, annee, _) = affichee; Dessiner(); Fenetre.Message(e.Message, false); }
    }
    /// <summary>L'écran garde les chiffres précédents jusqu'à l'arrivée des nouveaux : jamais un mois affiché avec les chiffres d'un autre.</summary>
    void Aller(DateTime m, bool an) { mois = m; annee = an; _ = Charger(); }

    void Dessiner()
    {
        RowDefinitions.Clear(); ColumnDefinitions.Clear(); this.Lignes("auto *");
        Button Fl(string i, int sens, string nom) { var x = U.Nu(U.Icone(i, 22), () => Aller(annee ? mois.AddYears(sens) : mois.AddMonths(sens), annee), nom); x.Width = x.Height = 46; x.SetResourceReference(BackgroundProperty, "Champ"); x.ToolTip = nom; return x; }
        var suivante = Fl("droite", 1, annee ? "Année suivante" : "Mois suivant"); suivante.IsEnabled = Periode.F <= DateTime.Today; var nomP = U.T(Haut(annee ? mois.Year.ToString() : NomPeriode), 17, 800); nomP.HorizontalAlignment = HorizontalAlignment.Center; var type = new Choix("Période", ["Mois", "Année"], annee ? 1 : 0, 190); type.Change += k => { var auj = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1); Aller(mois > auj ? auj : mois, k == 1); };
        var barre = U.Rang(8, type, Fl("gauche", -1, annee ? "Année précédente" : "Mois précédent").Marge(8), new Border { Child = nomP, Width = 176, VerticalAlignment = VerticalAlignment.Center }, suivante); var titre = U.Grille("* auto", Titre("Argent"), barre.Col(1));
        if (b is not { } x) { var p = erreur ? U.Pile(14, U.T("Les chiffres ne sont pas arrivés", 28, 800), U.T("Vérifiez la connexion internet de cet ordinateur.", 16, 600, "Doux"), U.BoutonAsync("Réessayer", Charger)) : U.Pile(0, U.T("Calcul en cours", 19, 700, "Doux")); p.HorizontalAlignment = HorizontalAlignment.Center; p.VerticalAlignment = VerticalAlignment.Center; Contenu(titre, p.Col(0, 1)); return; }

        // Bénéfice de la période et argent reçu récemment
        static FrameworkElement Repere(string t, long v, string c) { var r = new Border { Width = 11, Height = 11, CornerRadius = new CornerRadius(4), VerticalAlignment = VerticalAlignment.Center }; r.SetResourceReference(Border.BackgroundProperty, c); return U.Rang(8, r, U.T(t, 15, 600, "Doux"), U.T(v.Da(), 15, 800)); }
        var gain = x.Recu - x.Depense; var heros = U.Pile(2, U.T($"{(gain < 0 ? "Perte" : "Bénéfice")}, {NomPeriode}", 15, 700, "Doux"), U.T(gain.Da(), 54, 800), U.Rang(26, Repere("Reçu", x.Recu, "Recu"), Repere("Dépensé", x.Depense, "Sorti"))); heros.VerticalAlignment = VerticalAlignment.Center;
        var tuiles = new UniformGrid { Rows = 2, Columns = 2, Margin = new Thickness(0, 0, -8, -8) }; foreach (var (t, v) in new[] { ("Reçu aujourd'hui", x.Aujourdhui), ("Reçu en 7 jours", x.SeptJours), ("Reçu ce mois", x.CeMois), ("Reçu cette année", x.CetteAnnee) }) { var c = U.Boite(U.Pile(0, U.T(t, 13, 600, "Doux"), U.T(v.Da(), 20, 800)), 16, 10, 18); c.Margin = new Thickness(0, 0, 8, 8); tuiles.Children.Add(c); }
        var resume = U.Verre(U.Grille("* 16 400", heros, tuiles.Col(2)), 22);

        var legende = U.Rang(18, Cle("Reçu", "Recu"), Cle("Dépensé", "Sorti")); var courbe = new Graphique(x.ParMois, mois.Year, annee ? -1 : mois.Month - 1, k => Aller(new DateTime(mois.Year, k + 1, 1), false)) { Margin = new Thickness(0, 16, 0, 0) }; Grid.SetRow(courbe, 1);
        var graphe = new Grid().Lignes("auto *"); graphe.Children.Add(U.Grille("* auto", U.T($"Mois par mois, {mois.Year}", 19, 800), legende.Col(1))); graphe.Children.Add(courbe); var carteG = U.Verre(graphe, 22); carteG.Margin = new Thickness(0, 14, 0, 14); Grid.SetRow(carteG, 1);

        var autos = new Grid().Lignes("auto auto *"); autos.Children.Add(U.Grille("* auto", U.T("Vos voitures, " + NomPeriode, 19, 800), U.T("Les dépenses sans voiture sont dans le total seulement.", 13, 600, "Doux").Col(1))); const string C = "* 220 118 118 118"; TextBlock Tete(string s, int c) { var t = U.T(s, 13, 700, "Doux").Col(c); if (c > 1) t.HorizontalAlignment = HorizontalAlignment.Right; return t; }
        var tetes = U.Grille(C, Tete("Voiture", 0), Tete("Jours loués", 1), Tete("Reçu", 2), Tete("Dépensé", 3), Tete("Résultat", 4)).Marge(0, 12, 14, 4); Grid.SetRow(tetes, 1); autos.Children.Add(tetes); var lignes = new StackPanel(); foreach (var v in x.Voitures) lignes.Children.Add(LigneAuto(v, C)); if (x.Voitures.Count == 0) lignes.Children.Add(U.T("Ajoutez une voiture pour voir ce qu'elle rapporte.", 14, 600, "Doux").Marge(0, 10)); var sv = U.Defile(lignes.Marge(0, 0, 14)); sv.ScrollChanged += (_, _) => tetes.Margin = new Thickness(0, 12, 14 + sv.ActualWidth - sv.ViewportWidth, 4); Grid.SetRow(sv, 2); autos.Children.Add(sv); var carteA = U.Verre(autos, 22); Grid.SetRow(carteA, 2);

        var gauche = new Grid { Margin = new Thickness(0, 0, 16, 0) }.Lignes("auto 1.05* *"); foreach (var e in new UIElement[] { resume, carteG, carteA }) gauche.Children.Add(e);
        cote = U.Verre(null, 20).Col(1); var corps = U.Grille("* 404", gauche, cote); Grid.SetRow(corps, 1); Contenu(titre, corps); Cote();
    }
    static FrameworkElement Cle(string t, string c) { var r = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(4), VerticalAlignment = VerticalAlignment.Center }; r.SetResourceReference(Border.BackgroundProperty, c); return U.Rang(7, r, U.T(t, 13, 700)); }
    static FrameworkElement Centre(FrameworkElement e) { e.VerticalAlignment = VerticalAlignment.Center; return e; }
    static FrameworkElement LigneAuto(Bilan.Auto v, string colonnes)
    {
        var p = v.JoursPossibles == 0 ? 0 : Math.Clamp(v.JoursLoues / (double)v.JoursPossibles, 0, 1); var piste = new Border { Height = 8, CornerRadius = new CornerRadius(4) }; piste.SetResourceReference(Border.BackgroundProperty, "Champ"); if (p > 0) { var plein = new Border { CornerRadius = new CornerRadius(4) }; plein.SetResourceReference(Border.BackgroundProperty, "Recu"); piste.Child = U.Grille(FormattableString.Invariant($"{p:0.###}* {1 - p + .0001:0.####}*"), plein); }
        var arret = v.JoursPossibles - v.JoursLoues; var jours = U.Pile(4, piste, U.T($"{U.Jours(v.JoursLoues)}{(arret > 0 ? $", {U.Jours(arret)} à l'arrêt" : "")}", 13, 600, "Doux")); jours.Margin = new Thickness(0, 0, 18, 0); jours.VerticalAlignment = VerticalAlignment.Center;
        TextBlock D(long n, int c, int gras) { var t = U.T(n.Da(), 15, gras).Col(c); t.HorizontalAlignment = HorizontalAlignment.Right; return t; }
        var auto = M.V(v.Id); var cadre = new Border { BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 7, 0, 7), Child = U.Grille(colonnes, U.Rang(11, auto != null ? Photographie.De(auto, 66, 36, 9) : null, Centre(U.Pile(0, U.T(v.Nom, 15, 700), auto == null ? U.T("retirée du parc", 12, 600, "Doux") : null))), jours.Col(1), D(v.Recu, 2, 600), D(v.Depense, 3, 600), D(v.Recu - v.Depense, 4, 800)) }; cadre.SetResourceReference(Border.BorderBrushProperty, "Bord"); return cadre;
    }

    /// <summary>Colonne de droite : dépenses, paiements reçus ou sommes à recevoir.</summary>
    void Cote()
    {
        if (b is not { } x || cote == null) return; var choix = new Choix("Liste", ["Dépenses", "Reçu", "À recevoir"], onglet); choix.Change += k => { onglet = k; Cote(); }; var l = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
        void Vide(string s) => l.Children.Add(U.T(s, 14, 600, "Doux", true).Marge(2, 6)); void Ajouter(FrameworkElement e) { e.Margin = new Thickness(0, 0, 0, 8); l.Children.Add(e); }
        FrameworkElement Total(string t, long v, string? note = null) { var p = U.Pile(0, U.T(t, 13, 700, "Doux"), U.T(v.Da(), 30, 800), note == null ? null : U.T(note, 13, 600, "Doux", true)); p.Margin = new Thickness(2, 0, 0, 14); return p; }
        FrameworkElement tete;
        if (onglet == 0)
        {
            tete = Total("Dépensé, " + NomPeriode, x.Depense); var max = x.Categories.Count == 0 ? 1 : Math.Max(1, x.Categories.Max(c => c.Montant));
            if (x.Categories.Count > 1) { var types = new StackPanel(); foreach (var c in x.Categories) { var k = Math.Clamp(c.Montant / (double)max, .02, 1); var plein = new Border { CornerRadius = new CornerRadius(4) }; plein.SetResourceReference(Border.BackgroundProperty, "Sorti"); types.Children.Add(U.Pile(4, U.Grille("* auto", U.T(Depense.NomDe(c.Categorie), 14, 700), U.T(c.Montant.Da(), 14, 700).Col(1)), new Border { Height = 7, Child = U.Grille(FormattableString.Invariant($"{k:0.###}* {1 - k + .0001:0.####}*"), plein) }).Marge(2, 0, 2, 11)); } types.Margin = new Thickness(0, 0, 0, 8); l.Children.Add(types); }
            foreach (var d in depenses)
            {
                var qui = d.VoitureId is { } id ? M.V(id)?.Nom ?? x.Voitures.Find(v => v.Id == id)?.Nom ?? "Voiture retirée" : null; var detail = string.Join(", ", new[] { d.FaitLe.ToString("d MMM", U.Fr), qui, d.Note == "" ? null : d.Note }.Where(s => s != null)); var texte = U.Pile(0, U.T(Depense.NomDe(d.Categorie), 15, 700), U.T(detail, 13, 600, "Doux")); texte.Margin = new Thickness(0, 0, 10, 0);
                var bouton = U.Nu(U.Boite(U.Grille("* auto auto", texte, (d.Facture != null ? U.Icone("photo", 17, "Doux") : new Grid()).Col(1).Marge(0, 0, 10), U.T(d.Montant.Da(), 15, 800).Col(2))), () => Fenetre.OuvrirFeuille(new FicheDepense(d, qui)), $"Modifier {Depense.NomDe(d.Categorie)}, {d.Montant.Da()}"); bouton.HorizontalContentAlignment = HorizontalAlignment.Stretch; bouton.ToolTip = d.Note == "" ? "Modifier" : d.Note; Ajouter(bouton);
            }
            if (depenses.Count == 0) Vide("Aucune dépense sur cette période. Ajoutez vos achats : pièces, carburant, assurance, loyer. Le prix des vidanges s'ajoute tout seul."); if (depenses.Count == 500) Vide("Seules les 500 dernières sont affichées. Le total compte tout.");
        }
        else if (onglet == 1)
        {
            tete = Total("Reçu des clients, " + NomPeriode, x.Recu);
            foreach (var p in paiements)
            {
                var croix = U.Nu(U.Icone("x", 14, "Doux"), async () => { if (Fenetre.Confirmer($"Supprimer {(p.Montant < 0 ? "ce remboursement" : "ce paiement")} de {Math.Abs(p.Montant).Da()} ?\n\nÀ utiliser si vous vous êtes trompé. La somme due par {p.Locations.Clients.Nom} est recalculée.")) await Fenetre.Essayer(async () => { await M.Api.Rpc("annuler_paiement", new { p_id = p.Id }); Fenetre.Message("Paiement supprimé"); await Fenetre.Recharger(); await Charger(); }); }, $"Supprimer le paiement de {p.Montant.Da()}"); croix.Width = croix.Height = 30; croix.ToolTip = "Supprimer ce paiement"; croix.Margin = new Thickness(6, 0, -6, 0);
                var texte = U.Pile(0, U.T(p.Locations.Clients.Nom, 15, 700), U.T((p.Montant < 0 ? "Remboursé le " + p.RecuLe.LocalDateTime.ToString("d MMM", U.Fr) : p.RecuLe.LocalDateTime.ToString("d MMM 'à' HH:mm", U.Fr)) + ", " + p.Locations.Voitures.Nom, 13, 600, "Doux")); texte.Margin = new Thickness(0, 0, 10, 0); Ajouter(U.Boite(U.Grille("* auto auto", texte, U.T(p.Montant.Da(), 15, 800).Col(1), croix.Col(2))));
            }
            if (paiements.Count == 0) Vide("Aucun paiement reçu sur cette période. Les montants écrits au départ et au retour s'ajoutent ici."); if (paiements.Count == 500) Vide("Seuls les 500 derniers sont affichés. Le total compte tout.");
        }
        else
        {
            var notes = new[] { x.Reservations > 0 ? $"Réservations à venir : {x.Reservations.Da()}" : null, x.Cautions > 0 ? $"Cautions gardées, à rendre : {x.Cautions.Da()}" : null }.Where(s => s != null); tete = Total("À recevoir des clients, à ce jour", x.ARecevoir, notes.Any() ? string.Join("\n", notes) : null);
            foreach (var d in x.Dus) { var enc = U.Bouton("Encaisser", () => Fenetre.OuvrirFeuille(new FicheEncaisser(d)), false); enc.MinHeight = 40; enc.Padding = new Thickness(16, 0, 16, 0); enc.VerticalAlignment = VerticalAlignment.Center; var texte = U.Pile(1, U.T(d.Client, 15, 700), U.T(d.Reste.Da(), 19, 800), U.T($"{d.Voiture}, {(d.Statut == "en_cours" ? "retour" : "rendue")} le {d.Fin.LocalDateTime.ToString("d MMM", U.Fr)}", 13, 600, "Doux"), U.T(d.Telephone, 13, 600, "Doux")); texte.Margin = new Thickness(0, 0, 10, 0); Ajouter(U.Boite(U.Grille("* auto", texte, enc.Col(1)), 14, 11)); }
            if (x.Dus.Count == 0) Vide("Personne ne vous doit d'argent.");
        }
        var g = new Grid().Lignes("auto auto * auto"); var ajouter = U.Bouton("Ajouter une dépense", () => Fenetre.OuvrirFeuille(new FicheDepense(null, null)), true, "plus"); ajouter.Margin = new Thickness(0, 14, 0, 0); choix.Margin = new Thickness(0, 0, 0, 16); var s = U.Defile(l); foreach (var (e, i) in new (UIElement, int)[] { (choix, 0), (tete, 1), (s, 2), (ajouter, 3) }) { Grid.SetRow(e, i); g.Children.Add(e); } cote.Child = g;
    }
#if DEMO
    /// <summary>Vues de contrôle : 0 à 2 pour les listes, 3 l'année, 4 à 6 les fiches.</summary>
    public void Essai(int k) { Fenetre.Vers(this); onglet = k < 3 ? k : 0; if (k == 3) Aller(mois, true); else Cote(); if (k == 4) Fenetre.OuvrirFeuille(new FicheDepense(null, null)); if (k == 5) Fenetre.OuvrirFeuille(new FicheDepense(depenses.First(d => d.VidangeId != null), "Dacia Logan")); if (k == 6) Fenetre.OuvrirFeuille(new FicheEncaisser(b!.Dus[0])); }
#endif
}

/// <summary>Ajouter, modifier ou supprimer une dépense.</summary>
public class FicheDepense : Grid
{
    public FicheDepense(Depense? d, string? nomVoiture)
    {
        this.Lignes("auto * auto"); var fermer = U.Nu(U.Icone("x", 20), Fenetre.FermerFeuille, "Fermer"); fermer.Width = fermer.Height = 46; Children.Add(U.Grille("* auto", U.T(d == null ? "Ajouter une dépense" : "Modifier la dépense", 27, 800), fermer.Col(1)).Marge(0, 0, 0, 14)); var auto = d?.VidangeId != null;
        var fMontant = U.Champ("Montant, en DA", d?.Montant.ToString() ?? "", out var montant, 10); montant.Height = 60; montant.FontSize = 27; montant.FontWeight = FontWeights.ExtraBold; var fDate = U.Champ("Date, JJ/MM/AAAA", (d?.FaitLe.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), out var date, 10); var fNote = U.Champ("Note (facultatif)", d?.Note ?? "", out var note, 200);
        // Les vidanges viennent de « Vidange faite » : les proposer ici les compterait deux fois.
        var types = Depense.Types.Where(t => t.Cle != "vidange").ToArray(); var type = new Puces("Dépense", types.Select(t => t.Nom), Math.Max(0, Array.FindIndex(types, t => t.Cle == (d?.Categorie ?? "pieces"))));
        List<(Guid? Id, string Nom)> autos = [(null, "Aucune"), .. M.Voitures.Select(v => ((Guid?)v.Id, v.Nom + (M.Voitures.Count(w => w.Nom == v.Nom) > 1 ? $", {v.Immatriculation}" : "")))]; if (d?.VoitureId is { } id && M.V(id) == null) autos.Add((id, nomVoiture ?? "Voiture retirée")); var voiture = new Puces("Voiture", autos.Select(v => v.Nom), Math.Max(0, autos.FindIndex(v => v.Id == d?.VoitureId)));
        var facture = new Depot("Photo de la facture (facultatif)", 150, d?.Facture, "documents"); var voir = d?.Facture is { } chemin0 ? U.Bouton("Voir la facture en grand", () => Fenetre.OuvrirFeuille(new FicheFacture(d, nomVoiture)), false) : null;
        var s = U.Defile(U.Pile(18, fMontant, auto ? U.Boite(U.T($"Vidange{(nomVoiture == null ? "" : " de la " + nomVoiture)}, ajoutée automatiquement", 15, 700, "Encre", true), 16, 13) : U.Champ("Pour quoi ?", type), U.Grille("170 12 *", fDate, fNote.Col(2)), auto ? null : U.Champ("Pour quelle voiture ? (facultatif)", voiture), U.Pile(10, facture, voir)).Marge(0, 0, 8)); Grid.SetRow(s, 1); Children.Add(s);
        var ok = U.BoutonAsync("Enregistrer", async () =>
        {
            var m = U.Entier(montant.Text) is > 0 and var n ? n : throw new ApiErreur("Indiquez le montant de la dépense"); var j = U.Date(date.Text) ?? throw new ApiErreur("Écrivez la date comme 27/12/2026"); if (j > DateTime.Today) throw new ApiErreur("Cette date n'est pas encore arrivée"); if (j.Year < 2000) throw new ApiErreur("Vérifiez l'année de la date");
            var chemin = d?.Facture; if (facture.Fichier is { } f) await M.Api.EnvoyerImage("documents", chemin = $"{M.Dossier}/factures/{Guid.NewGuid():N}.jpg", f);
            var o = new { categorie = auto ? "vidange" : types[type.Valeur].Cle, montant = m, fait_le = j.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), note = note.Text.Trim(), voiture_id = auto ? d!.VoitureId : autos[voiture.Valeur].Id, facture = chemin };
            if (d == null) await M.Api.Ecrire(HttpMethod.Post, "depenses", o); else await M.Api.Ecrire(HttpMethod.Patch, $"depenses?id=eq.{d.Id}", o);
            if (d?.Facture is { } ancienne && ancienne != chemin) await M.Api.SupprimerImage("documents", ancienne); Fenetre.FermerFeuille(); Fenetre.Message($"Dépense de {m.Da()} enregistrée"); await Fenetre.Argent.Charger();
        }); ok.IsDefault = true;
        var supprimer = d == null ? null : U.BoutonAsync("Supprimer", async () => { if (!Fenetre.Confirmer($"Supprimer cette dépense de {d.Montant.Da()} ?")) return; await M.Api.Ecrire(HttpMethod.Delete, $"depenses?id=eq.{d.Id}", null); if (d.Facture != null) await M.Api.SupprimerImage("documents", d.Facture); Fenetre.FermerFeuille(); Fenetre.Message("Dépense supprimée"); await Fenetre.Argent.Charger(); }, false);
        var bas = supprimer == null ? U.Grille("*", ok) : U.Grille("* 12 auto", ok, supprimer.Col(2)); bas.Margin = new Thickness(0, 16, 0, 0); Grid.SetRow(bas, 2); Children.Add(bas); Loaded += (_, _) => { if (d == null) montant.Focus(); };
    }
}

public class FicheFacture : Grid
{
    public FicheFacture(Depense d, string? nomVoiture)
    {
        this.Lignes("auto *"); var retour = U.Nu(U.Icone("gauche", 20), () => Fenetre.OuvrirFeuille(new FicheDepense(d, nomVoiture)), "Retour à la dépense"); retour.Width = retour.Height = 46; Children.Add(U.Grille("auto *", retour, U.T($"Facture, {d.Montant.Da()}", 24, 800).Col(1).Marge(10)).Marge(0, 0, 0, 14)); var image = new Image { Stretch = Stretch.Uniform }; Grid.SetRow(image, 1); Children.Add(image);
        Loaded += async (_, _) => { if (await M.Api.Image("documents", d.Facture!) is { } i) image.Source = i; else Fenetre.Message("Cette facture ne peut pas être affichée", false); };
    }
}

/// <summary>Un client paie ce qu'il devait encore.</summary>
public class FicheEncaisser : StackPanel
{
    public FicheEncaisser(Bilan.Du d)
    {
        var f = U.Champ("Reçu maintenant, en DA", d.Reste.ToString(), out var recu, 10); recu.Height = 60; recu.FontSize = 27; recu.FontWeight = FontWeights.ExtraBold; var reste = U.T("", 22, 800); void Reste() => reste.Text = Math.Max(0, d.Reste - (U.Entier(recu.Text) ?? 0)).Da(); recu.TextChanged += (_, _) => Reste(); Reste();
        var ok = U.BoutonAsync("Enregistrer le paiement", async () => { var m = U.Entier(recu.Text) is > 0 and var n ? n : throw new ApiErreur("Indiquez le montant reçu"); await M.Api.Rpc("encaisser", new { p_location = d.LocationId, p_montant = m }); Fenetre.FermerFeuille(); Fenetre.Message($"{m.Da()} reçus de {d.Client}"); await Fenetre.Recharger(); await Fenetre.Argent.Charger(); }); ok.IsDefault = true;
        foreach (var e in new UIElement[] { U.T("Argent reçu", 27, 800), U.T($"{d.Client}, {d.Voiture}", 17, 600, "Doux").Marge(0, 4, 0, 20), U.Pile(9, U.Ligne("Total de la location", d.Total.Da()), U.Ligne("Déjà payé", d.Paye.Da()), U.Ligne("Doit encore", d.Reste.Da())), f.Marge(0, 20, 0, 16), U.Grille("* auto", U.T("Restera à payer", 15, 600, "Doux"), reste.Col(1)).Marge(0, 0, 0, 22), ok, U.Bouton("Annuler", Fenetre.FermerFeuille, false).Marge(0, 10) }) Children.Add(e);
        Loaded += (_, _) => { recu.Focus(); recu.SelectAll(); };
    }
}
