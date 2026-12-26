using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace MyCar;

/// <summary>Réservoir : le niveau du liquide montre la part des voitures dehors.</summary>
public class Reservoir : Grid
{
    public Reservoir(int dehors, int total)
    {
        Width = 150; Height = 236; Clip = new RectangleGeometry(new Rect(0, 0, 150, 236), 75, 75); var fond = new Rectangle(); fond.SetResourceReference(Shape.FillProperty, "Eau"); Children.Add(fond);
        var part = total == 0 ? 0 : (double)dehors / total; var c = new Canvas(); Children.Add(c); var h = 236 * Math.Max(part, .04);
        var eau = new Rectangle { Width = 150, Height = 236, Fill = new LinearGradientBrush(Theme.C("#4D9BFF"), Theme.C("#2746C9"), 90), RenderTransform = new TranslateTransform(0, 236) }; c.Children.Add(eau);
        var vagues = new Canvas { RenderTransform = new TranslateTransform(0, 236) }; c.Children.Add(vagues);
        foreach (var (r, op, s) in new[] { (129.0, 1.0, 7.0), (120.0, .55, 11.0) }) { var v = new Rectangle { Width = 300, Height = 300, RadiusX = r, RadiusY = r, Opacity = op, RenderTransformOrigin = new Point(.5, .5) }; v.SetResourceReference(Shape.FillProperty, "Eau"); var rot = new RotateTransform(); v.RenderTransform = rot; Canvas.SetLeft(v, -75); Canvas.SetTop(v, -288); vagues.Children.Add(v); if (SystemParameters.ClientAreaAnimation) rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(0, 360, TimeSpan.FromSeconds(s)) { RepeatBehavior = RepeatBehavior.Forever }); }
        eau.RenderTransform.Vers(TranslateTransform.YProperty, 236 - h, 1.2); vagues.RenderTransform.Vers(TranslateTransform.YProperty, 236 - h, 1.2);
        var n = U.T(dehors.ToString(), 50, 800); n.HorizontalAlignment = HorizontalAlignment.Center; var t = U.T($"sur {total} dehors", 14, 700); t.HorizontalAlignment = HorizontalAlignment.Center; var p = U.Pile(-4, n, t); p.VerticalAlignment = VerticalAlignment.Center; Children.Add(p); var bord = new Border { CornerRadius = new CornerRadius(75), BorderThickness = new Thickness(1.5) }; bord.SetResourceReference(Border.BorderBrushProperty, "Arete"); Children.Add(bord);
    }
}

public class VueAccueil : Vue
{
    public override void Actualiser()
    {
        var auj = DateTime.Today; var taches = new StackPanel();
        void Tache(string heure, string teinte, string titre, string note, Voiture v, string bouton, Action a, bool principal)
        {
            var c = U.Verre(U.Pile(12, U.Grille("* auto", U.Pile(3, U.T(heure, 33, 800, teinte), U.T(titre, 18, 800), U.T(note, 14, 600, "Doux")), Photographie.De(v, 176, 92).Col(1)), U.Bouton(bouton, a, principal)), 20); c.Margin = new Thickness(0, 0, 0, 14); taches.Children.Add(c);
        }
        foreach (var l in M.Locations.Where(l => l.Statut == "en_cours" && l.F.Date <= auj).OrderBy(l => l.F)) if (M.V(l.VoitureId) is { } v)
        {
            var tard = l.F < DateTime.Now; Tache(l.F.Date == auj ? $"{l.F:HH:mm}" : l.F.Date == auj.AddDays(-1) ? $"Hier {l.F:HH:mm}" : $"{l.F:d MMM HH:mm}", tard ? "Alerte" : "Encre", (tard ? "En retard : " : "Retour : ") + v.Nom, $"{l.Clients.Nom}, {l.Clients.Telephone}", v, "Enregistrer le retour", () => Fenetre.Retour.Ouvrir(l), true);
        }
        foreach (var l in M.Locations.Where(l => l.Statut == "reservee" && l.D.Date <= auj).OrderBy(l => l.Debut)) if (M.V(l.VoitureId) is { } v)
            Tache($"{l.D:HH:mm}", "Encre", "Départ : " + v.Nom, $"{l.Clients.Nom}, {U.Jours(Location.NbJours(l.Debut, l.FinPrevue))}", v, "Préparer le départ", () => Fenetre.Louer.Preparer(l), true);
        if (taches.Children.Count == 0) taches.Children.Add(U.Verre(U.Pile(6, U.T("Rien à faire aujourd'hui", 19, 800), U.T("Les départs et les retours du jour s'affichent ici.", 14, 600, "Doux", true))));

        var st = M.Voitures.GroupBy(v => M.Statut(v)).GroupBy(g => (g.Key.Nom, g.Key.Teinte)).ToDictionary(g => g.Key, g => g.Sum(x => x.Count()));
        var pastilles = U.Pile(9); foreach (var ((n, c), k) in st.OrderBy(x => Array.IndexOf(["Disponible", "Louée", "En retard", "Réservée", "Entretien"], x.Key.Nom))) { var p = U.Pastille($"{k} {n.ToLower()}{(k > 1 && n is not ("Entretien" or "En retard") ? "s" : "")}", c); p.Margin = new Thickness(0, 0, 0, 9); pastilles.Children.Add(p); }
        pastilles.VerticalAlignment = VerticalAlignment.Center;
        var vid = U.Pile(0); foreach (var v in M.Voitures.OrderBy(v => v.VidangeReste).Take(5))
        {
            var c = Anneau.Teinte(v.VidangeReste); var piste = new Border { Height = 8, CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 5, 0, 14) }; piste.SetResourceReference(Border.BackgroundProperty, "Champ"); var part = Math.Clamp(1 - Math.Max(0, v.VidangeReste) / (double)v.VidangeIntervalle, .03, 1);
            var plein = new Border { CornerRadius = new CornerRadius(4) }; plein.SetResourceReference(Border.BackgroundProperty, c); piste.Child = U.Grille(FormattableString.Invariant($"{part:0.###}* {1 - part + .0001:0.###}*"), plein);
            vid.Children.Add(U.Grille("* auto", U.T(v.Nom, 15, 700), U.T(v.VidangeReste < 0 ? $"dépassée de {(-v.VidangeReste).Mil()} km" : $"dans {v.VidangeReste.Mil()} km", 14, 700, c).Col(1))); vid.Children.Add(piste);
        }
        var dehors = M.Voitures.Count(v => M.EnCours(v) != null);
        var flotte = U.Verre(U.Defile(U.Pile(18, U.T("Ma flotte", 19, 800), U.Rang(20, new Reservoir(dehors, M.Voitures.Count), pastilles), U.T("Vidanges à prévoir", 19, 800).Marge(0, 8), M.Voitures.Count > 0 ? vid : U.T("Ajoutez une voiture pour commencer.", 14, 600, "Doux"))));

        var dem = new StackPanel(); foreach (var d in M.Demandes) if (M.V(d.VoitureId) is { } v)
        {
            M.Profils.TryGetValue(d.UserId, out var p); var loc = M.Locations.Find(l => l.VoitureId == v.Id && l.Clients.UserId == d.UserId && l.Active); var libre = d.Type == "renouvellement" ? M.Libre(v, d.Debut, d.Fin, loc?.Id) : M.Libre(v, d.Debut, d.Fin);
            var oui = U.BoutonAsync("Accepter", async () => { await M.Api.Rpc("accepter_demande", new { p_id = d.Id }); Fenetre.Message(d.Type == "renouvellement" ? $"Renouvellement accepté, retour le {d.Fin.LocalDateTime:d MMMM}" : $"Location acceptée pour {p?.Nom}"); await Fenetre.Recharger(); });
            var non = U.BoutonAsync("Refuser", async () => { if (!Fenetre.Confirmer("Refuser cette demande ? Le client sera prévenu.")) return; await M.Api.Rpc("refuser_demande", new { p_id = d.Id, p_reponse = "" }); Fenetre.Message("Demande refusée"); await Fenetre.Recharger(); }, false);
            non.Margin = new Thickness(10, 0, 0, 0); oui.IsEnabled = libre;
            var c = U.Verre(U.Pile(10, U.Pile(2, U.T(p?.Nom is { Length: > 0 } nm ? nm : "Client", 17, 800), U.T(d.Type == "renouvellement" ? $"Renouveler la {v.Nom}, {U.Jours(d.Jours)}" : $"Louer la {v.Nom}, {U.Jours(d.Jours)}", 15), U.T($"{d.Debut.LocalDateTime:d MMM} au {d.Fin.LocalDateTime:d MMM}, {d.Total.Da()}", 14, 600, "Doux"), U.T($"{p?.Telephone}   Permis {p?.PermisNumero}", 14, 600, "Doux")), U.T(libre ? "La voiture est libre à ces dates" : "La voiture n'est plus libre", 14, 700, libre ? "Ok" : "Alerte"), U.Grille("* *", oui, non.Col(1))), 20); c.Margin = new Thickness(0, 0, 0, 14); dem.Children.Add(c);
        }
        if (dem.Children.Count == 0) dem.Children.Add(U.T("Aucune demande pour le moment.", 14, 600, "Doux").Marge(6));
        var g = U.Grille("1.25* 16 * 16 *", U.Defile(taches), flotte.Col(2), U.Pile(12, U.T("Demandes de l'application", 19, 800).Marge(6), U.Defile(dem)).Col(4)); Grid.SetRow(g, 1);
        var titre = Titre(U.Fr.TextInfo.ToTitleCase($"{auj:dddd}") + $"{auj: d MMMM}"); RowDefinitions.Clear(); this.Lignes("auto *"); Contenu(titre, g);
    }
}

public class VueVoitures : Vue
{
    Guid? choisie; readonly Goutte g = new("Goutte") { Rayon = 28 }; double defile; int dernier;
    Voiture? V => M.Voitures.Find(v => v.Id == choisie) ?? M.Voitures.FirstOrDefault();
    public override Color Lumiere => V is { } v ? Theme.Ambiance(v.Couleur) : Theme.C("#2F7BFF");
    public void Choisir(Guid id) { choisie = id; Fenetre.Vers(this); }
    public override void Actualiser()
    {
        ColumnDefinitions.Clear(); RowDefinitions.Clear();
        if (V is not { } v)
        {
            var b = U.Bouton("Ajouter une voiture", () => Fenetre.OuvrirFeuille(new FicheVoiture(null)), true, "plus"); var c = U.Pile(16, new DessinVoiture("citadine", "#2463D1") { Width = 520 }, U.T("Ajoutez votre première voiture", 38, 800), U.T("Elle apparaîtra aussitôt dans l'application de vos clients.", 16, 600, "Doux"), b); c.HorizontalAlignment = HorizontalAlignment.Center; c.VerticalAlignment = VerticalAlignment.Center; Contenu(c); return;
        }
        choisie = v.Id; var (st, teinte, note) = M.Statut(v); var i = M.Voitures.IndexOf(v);
        var entete = U.Pile(4, U.Rang(12, U.Plaque(v.Immatriculation, 14), U.Pastille(st, teinte), U.T(note, 14, 600, "Doux"), v.Publiee ? null : U.Pastille("Masquée aux clients", "Attente")), U.T(v.Nom, 60, 800), U.T(v.Details, 17, 600, "Doux")); entete.Margin = new Thickness(12, 4, 0, 0);
        FrameworkElement scene = v.PhotoPrincipale != null ? new Photographie(v.PhotoPrincipale, new DessinVoiture(v.Forme, v.Couleur), 30) { MaxWidth = 860, MaxHeight = 470, Margin = new Thickness(12, 16, 12, 18) } : new Grid { Children = { new Ellipse { Height = 120, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(30, 0, 30, -36), Fill = new RadialGradientBrush(Color.FromArgb(150, Lumiere.R, Lumiere.G, Lumiere.B), Color.FromArgb(0, Lumiere.R, Lumiere.G, Lumiere.B)) }, new DessinVoiture(v.Forme, v.Couleur) }, MaxWidth = 840, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 20, 0) };
        var tr = new TranslateTransform(i >= dernier ? 130 : -130, 0); scene.RenderTransform = tr; if (i == dernier) tr.X = 0; tr.Vers(TranslateTransform.XProperty, 0, .75, U.Ressort); dernier = i;

        // Quai des voitures
        const double L = 104; var quai = new StackPanel { Orientation = Orientation.Horizontal };
        foreach (var x in M.Voitures) { var point = new Ellipse { Width = 8, Height = 8, HorizontalAlignment = HorizontalAlignment.Center }; point.SetResourceReference(Shape.FillProperty, M.Statut(x).Teinte); var t = U.T(x.Modele, 13, 700); t.HorizontalAlignment = HorizontalAlignment.Center; t.MaxWidth = 92; var b = U.Nu(U.Pile(6, Photographie.De(x, 90, 46, 12), t, point), () => { choisie = x.Id; Actualiser(); Fenetre.Lumiere(Lumiere); }, x.Nom); b.Width = L; b.Height = 112; b.ToolTip = $"{x.Nom}, {M.Statut(x).Nom.ToLower()}"; quai.Children.Add(b); }
        if (g.Parent is Grid a) a.Children.Remove(g); g.N = M.Voitures.Count; g.Width = L * g.N; g.HorizontalAlignment = HorizontalAlignment.Left; g.Aller(i);
        var sv = new ScrollViewer { Content = new Grid { Children = { g, quai }, HorizontalAlignment = HorizontalAlignment.Left }, HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden, VerticalScrollBarVisibility = ScrollBarVisibility.Disabled, Focusable = false }; sv.PreviewMouseWheel += (_, e) => { sv.ScrollToHorizontalOffset(sv.HorizontalOffset - e.Delta); e.Handled = true; }; sv.ScrollChanged += (_, _) => defile = sv.HorizontalOffset; sv.ScrollToHorizontalOffset(defile);
        var dock = U.Verre(sv, 14, 32);

        // Panneau de droite
        var an = new Anneau(118); var ct = an.Vidange(v.VidangeReste, v.VidangeIntervalle); var infos = U.Pile(2, U.T("Vidange", 17, 800), U.T($"à {v.VidangeA.Mil()} km", 14, 600, "Doux"), U.T(Anneau.Phrase(v.VidangeReste), 14, 700, ct)); infos.VerticalAlignment = VerticalAlignment.Center;
        var h = U.Pile(0); var ll = M.Locations.Where(l => l.VoitureId == v.Id && l.Statut != "annulee").OrderByDescending(l => l.Debut).ToList();
        foreach (var l in ll.Take(6)) { var b = U.Boite(U.Grille("* auto", U.Pile(0, U.T(l.Clients.Nom, 14, 700), U.T($"{l.D:d MMM} au {l.FinPourAffichage:d MMM}" + (l.KmRetour - l.KmDepart is { } k ? $", {k.Mil()} km" : l.Statut == "reservee" ? ", réservée" : ", en cours"), 13, 600, "Doux")), U.T(l.Total.Da(), 14, 700).Col(1))); b.Margin = new Thickness(0, 0, 0, 8); h.Children.Add(b); }
        if (ll.Count == 0) h.Children.Add(U.T("Aucune location pour l'instant.", 14, 600, "Doux"));
        var jours = ll.Where(l => l.Statut != "reservee").Sum(l => Location.NbJours(l.Debut, l.FinReelle ?? DateTimeOffset.Now));
        var act = st switch { "Louée" or "En retard" => U.Bouton("Enregistrer le retour", () => Fenetre.Retour.Ouvrir(M.EnCours(v)!)), "Réservée" => U.Bouton("Préparer le départ", () => Fenetre.Louer.Preparer(M.Prochaine(v)!)), "Entretien" => U.BoutonAsync("Remettre en service", async () => { await M.Api.Ecrire(HttpMethod.Patch, $"voitures?id=eq.{v.Id}", new { en_entretien = false }); Fenetre.Message($"{v.Nom} est de nouveau disponible"); await Fenetre.Recharger(); }), _ => U.Bouton("Louer cette voiture", () => Fenetre.Louer.Avec(v)) };
        var vidange = U.Bouton("Vidange faite", () => Fenetre.OuvrirFeuille(new FicheVidange(v)), false); var modif = U.Bouton("Modifier", () => Fenetre.OuvrirFeuille(new FicheVoiture(v)), false); vidange.Padding = modif.Padding = new Thickness(8, 0, 8, 0); modif.Margin = new Thickness(10, 0, 0, 0);
        var prix = U.Rang(8, U.T(v.PrixJour.Da(), 38, 800), U.T("/ jour", 15, 700, "Doux")); var liste = U.Defile(h); Grid.SetRow(liste, 2);
        var bas = U.Pile(10, act, U.Grille("* *", vidange, modif.Col(1)), U.Bouton("Ajouter une voiture", () => Fenetre.OuvrirFeuille(new FicheVoiture(null)), false, "plus")); Grid.SetRow(bas, 3); var sousTitre = U.Grille("* auto", U.T("Dernières locations", 16, 800), U.T(jours > 0 ? $"{U.Jours(jours)} au total" : "", 13, 600, "Doux").Col(1)).Marge(0, 18, 0, 10); Grid.SetRow(sousTitre, 1);
        var cote = new Grid().Lignes("auto auto * auto"); foreach (var e in new UIElement[] { U.Pile(18, prix, U.Rang(16, an, infos), U.Pile(6, U.T("Compteur, en km", 13, 700, "Doux"), new Compteur(v.Km))), sousTitre, liste, bas }) cote.Children.Add(e);

        ColumnDefinitions.Add(new ColumnDefinition()); ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(364) });
        var gauche = new Grid { Margin = new Thickness(0, 0, 16, 0) }.Lignes("auto * auto"); Grid.SetRow(scene, 1); Grid.SetRow(dock, 2); foreach (var e in new UIElement[] { entete, scene, dock }) gauche.Children.Add(e);
        Contenu(gauche, U.Verre(cote, 22).Col(1));
    }
}

/// <summary>Case pour choisir une photo sur l'ordinateur ou la déposer.</summary>
public class Depot : Border
{
    public string? Fichier { get; private set; } readonly string texte;
    public Depot(string texte, double hauteur, string? dejaLa = null, string seau = "voitures")
    {
        this.texte = texte; Height = hauteur; CornerRadius = new CornerRadius(18); BorderThickness = new Thickness(1.5); Cursor = Cursors.Hand; AllowDrop = true; Focusable = true; SetResourceReference(BackgroundProperty, "Champ"); SetResourceReference(BorderBrushProperty, "Bord"); Vide(); System.Windows.Automation.AutomationProperties.SetName(this, texte);
        if (dejaLa != null) Child = new Photographie(dejaLa, null, 16, seau);
        MouseLeftButtonUp += (_, _) => Ouvrir(); KeyDown += (_, e) => { if (e.Key is Key.Enter or Key.Space) Ouvrir(); }; Drop += (_, e) => { if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } f) Mettre(f[0]); };
    }
    void Vide() { var t = U.T(texte, 13, 700); t.TextAlignment = TextAlignment.Center; var p = U.Pile(5, U.Icone("photo", 22), t); p.VerticalAlignment = VerticalAlignment.Center; Child = p; }
    void Ouvrir() { var d = new OpenFileDialog { Filter = "Photos|*.jpg;*.jpeg;*.png;*.bmp;*.webp", Title = texte }; if (d.ShowDialog() == true) Mettre(d.FileName); }
    void Mettre(string f) { try { var i = new System.Windows.Media.Imaging.BitmapImage(); i.BeginInit(); i.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad; i.DecodePixelWidth = 700; i.UriSource = new Uri(f); i.EndInit(); Child = new Border { CornerRadius = new CornerRadius(16), Background = new ImageBrush(i) { Stretch = Stretch.UniformToFill } }; Fichier = f; } catch (Exception e) when (e is NotSupportedException or System.IO.IOException or System.IO.FileFormatException) { Fenetre.Message("Cette image ne peut pas être lue", false); } }
}

/// <summary>Ajouter ou modifier une voiture.</summary>
public class FicheVoiture : Grid
{
    static readonly string[] Carb = ["Essence", "Diesel", "GPL", "Hybride", "Électrique"], Formes = ["citadine", "berline", "suv"], Coul = ["#E8EDF3", "#B7C2CC", "#66767F", "#23282F", "#C9302C", "#E7A315", "#58724A", "#22A79B", "#2463D1", "#5B3FA8"], Vues = ["Photo principale", "Avant", "Arrière", "Intérieur", "Coffre"];
    public FicheVoiture(Voiture? v)
    {
        this.Lignes("auto * auto"); var n = v ?? new Voiture(); var forme = Math.Max(0, Array.IndexOf(Formes, n.Forme)); var couleur = n.Couleur;
        var fermer = U.Nu(U.Icone("x", 20), Fenetre.FermerFeuille, "Fermer"); fermer.Width = fermer.Height = 46; Children.Add(U.Grille("* auto", U.T(v == null ? "Ajouter une voiture" : "Modifier la voiture", 27, 800), fermer.Col(1)).Marge(0, 0, 0, 14));
        var depots = Vues.Select((t, i) => new Depot(t, i == 0 ? 190 : 82, n.PhotosVoiture.Find(p => p.Position == i)?.Chemin)).ToArray(); var petites = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(-5, 0, -5, 0) }; foreach (var d in depots.Skip(1)) { d.Margin = new Thickness(5, 0, 5, 0); petites.Children.Add(d); }
        var ma = U.Champ("Marque", n.Marque, out var marque, 40); var mo = U.Champ("Modèle", n.Modele, out var modele, 40); var im = U.Champ("Immatriculation", n.Immatriculation, out var plaque, 20); var an = U.Champ("Année", n.Annee?.ToString() ?? "", out var annee, 4);
        var pr = U.Champ("Prix par jour, en DA", v == null ? "" : n.PrixJour.ToString(), out var prix, 9); var ca = U.Champ("Caution, en DA", v == null ? "" : n.Caution.ToString(), out var caution, 9); var pl = U.Champ("Places", n.Places.ToString(), out var places, 2);
        var km = U.Champ("Compteur, en km", v == null ? "" : n.Km.ToString(), out var compteur, 7); var vd = U.Champ("Dernière vidange à, en km", v == null ? "" : n.VidangeDernierKm.ToString(), out var derniere, 7); var vi = U.Champ("Vidange tous les, en km", n.VidangeIntervalle.ToString(), out var intervalle, 6);
        var carb = new Choix("Carburant", Carb, Math.Max(0, Array.IndexOf(Carb, n.Carburant))); var boite = new Choix("Boîte", ["Manuelle", "Automatique"], n.Boite == "Automatique" ? 1 : 0); var pub = new Choix("Application", ["Visible par les clients", "Masquée"], n.Publiee ? 0 : 1);
        var apercu = new Border { Height = 92 }; void Dessin() => apercu.Child = new DessinVoiture(Formes[forme], couleur); Dessin();
        var ch = new Choix("Forme", ["Citadine", "Berline", "SUV"], forme); ch.Change += k => { forme = k; Dessin(); };
        var nuancier = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var c in Coul) { var b = U.Nu(new Ellipse { Width = 30, Height = 30, Fill = new SolidColorBrush(Theme.C(c)), Stroke = Brushes.Gray, StrokeThickness = 1 }, () => { couleur = c; Dessin(); }, "Couleur " + c); b.Width = b.Height = 38; nuancier.Children.Add(b); }
        Grid Deux(UIElement a, UIElement b) => U.Grille("* 12 *", a, b.Col(2)); Grid Trois(UIElement a, UIElement b, UIElement c) => U.Grille("* 12 * 12 *", a, b.Col(2), c.Col(4));
        var s = U.Defile(U.Pile(13, depots[0], petites, Deux(ma, mo), Trois(im, an, pl), U.Champ("Carburant", carb), U.Champ("Boîte de vitesses", boite), Deux(pr, ca), Trois(km, vd, vi), U.Champ("Dessin et couleur, si vous n'avez pas de photo", ch), U.Grille("* auto", nuancier, apercu.Col(1)), U.Champ("Dans l'application", pub)).Marge(0, 0, 8)); Grid.SetRow(s, 1); Children.Add(s);
        var ok = U.BoutonAsync(v == null ? "Enregistrer et publier" : "Enregistrer", async () =>
        {
            if (marque.Text.Trim() == "" || modele.Text.Trim() == "" || plaque.Text.Trim().Length < 3) throw new ApiErreur("Remplissez la marque, le modèle et l'immatriculation");
            var p = U.Entier(prix.Text) is > 0 and var x ? x : throw new ApiErreur("Indiquez le prix par jour"); var k = U.Entier(compteur.Text) ?? throw new ApiErreur("Indiquez le compteur de la voiture"); var pas = U.Entier(intervalle.Text) is >= 1000 and <= 60000 and var y ? y : throw new ApiErreur("L'intervalle de vidange doit être entre 1 000 et 60 000 km");
            var o = new { marque = marque.Text.Trim(), modele = modele.Text.Trim(), immatriculation = plaque.Text.Trim(), annee = U.Entier(annee.Text) is >= 1980 and <= 2100 and var a ? a : (int?)null, places = Math.Clamp(U.Entier(places.Text) ?? 5, 1, 60), carburant = carb.Texte, boite = boite.Texte, prix_jour = p, caution = U.Entier(caution.Text) ?? 0, km = k, vidange_dernier_km = Math.Min(U.Entier(derniere.Text) ?? k, k), vidange_intervalle = pas, forme = Formes[forme], couleur, publiee = pub.Valeur == 0 };
            var id = v?.Id ?? System.Text.Json.JsonSerializer.Deserialize<List<Voiture>>(await M.Api.Ecrire(HttpMethod.Post, "voitures", o), Api.J)![0].Id; if (v != null) await M.Api.Ecrire(HttpMethod.Patch, $"voitures?id=eq.{id}", o); v ??= new Voiture { Id = id };
            for (var i = 0; i < depots.Length; i++) if (depots[i].Fichier is { } f)
            {
                var ancien = v.PhotosVoiture.Find(z => z.Position == i); var chemin = $"{M.Dossier}/{id}/{Guid.NewGuid():N}.jpg"; await M.Api.EnvoyerImage("voitures", chemin, f); await M.Api.Ecrire(HttpMethod.Post, "photos_voiture", new { voiture_id = id, chemin, position = i });
                if (ancien != null) { await M.Api.Ecrire(HttpMethod.Delete, $"photos_voiture?id=eq.{ancien.Id}", null); await M.Api.SupprimerImage("voitures", ancien.Chemin); }
            }
            Fenetre.FermerFeuille(); Fenetre.Message(pub.Valeur == 0 ? $"{o.marque} {o.modele} est visible dans l'application" : $"{o.marque} {o.modele} est enregistrée"); await Fenetre.Recharger(); Fenetre.Voitures.Choisir(id);
        });
        Button? retirer = v == null ? null : U.BoutonAsync("Retirer du parc", async () => { if (M.Locations.Any(l => l.VoitureId == v.Id && l.Active)) throw new ApiErreur("Cette voiture a une location en cours ou réservée"); if (!Fenetre.Confirmer($"Retirer la {v.Nom} ? Elle disparaît du logiciel et de l'application, son historique est conservé.")) return; await M.Api.Ecrire(HttpMethod.Patch, $"voitures?id=eq.{v.Id}", new { archivee = true, publiee = false }); Fenetre.FermerFeuille(); Fenetre.Message($"{v.Nom} retirée"); await Fenetre.Recharger(); }, false);
        var bas = retirer == null ? U.Grille("*", ok) : U.Grille("* 12 auto", ok, retirer.Col(2)); bas.Margin = new Thickness(0, 16, 0, 0); Grid.SetRow(bas, 2); Children.Add(bas);
    }
}

public class FicheVidange : StackPanel
{
    public FicheVidange(Voiture v)
    {
        var km = U.Champ("Compteur au moment de la vidange, en km", v.Km.ToString(), out var k, 7); var co = U.Champ("Prix de la vidange, en DA (ajouté à vos dépenses)", "", out var c, 9);
        foreach (var e in new UIElement[] { U.T("Vidange faite", 27, 800), U.T(v.Nom, 17, 600, "Doux").Marge(0, 4, 0, 18), km, co.Marge(0, 14, 0, 20), U.BoutonAsync("Enregistrer la vidange", async () => { var n = U.Entier(k.Text) ?? throw new ApiErreur("Indiquez le compteur"); await M.Api.Rpc("faire_vidange", new { p_voiture = v.Id, p_km = n, p_cout = U.Entier(c.Text) }); Fenetre.FermerFeuille(); Fenetre.Message($"Prochaine vidange à {(n + v.VidangeIntervalle).Mil()} km"); await Fenetre.Recharger(); }), U.Bouton("Annuler", Fenetre.FermerFeuille, false).Marge(0, 10) }) Children.Add(e);
    }
}
