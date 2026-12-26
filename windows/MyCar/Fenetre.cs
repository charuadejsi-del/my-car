using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using System.Windows.Threading;

namespace MyCar;

/// <summary>Un écran du logiciel. Montrer : à l'ouverture. Actualiser : quand les données du serveur ont changé.</summary>
public abstract class Vue : Grid
{
    public virtual Color Lumiere => Theme.C("#3C6BFF");
    public virtual void Montrer() => Actualiser();
    public virtual void Actualiser() { }
    protected static TextBlock Titre(string t) => U.T(t, 42, 800).Marge(12, 0, 0, 18);
    protected void Contenu(params UIElement[] x) { Children.Clear(); foreach (var e in x) Children.Add(e); }
}

public class Fenetre : Window
{
    static Fenetre I = null!;
    readonly Grid racine = new(), zone = new(), voileFeuille = new() { Background = new SolidColorBrush(Color.FromArgb(120, 2, 5, 16)), Visibility = Visibility.Collapsed, Opacity = 0 };
    readonly Ambiance ambiance = new(); readonly Goutte nav = new("Goutte") { Vertical = true, Rayon = 27, MargeInt = 2 };
    readonly Border toast = new() { CornerRadius = new CornerRadius(26), Padding = new Thickness(22, 13, 24, 14), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 10, 0, 0), RenderTransform = new TranslateTransform(0, -110), IsHitTestVisible = false };
    readonly Border connexion = new() { Visibility = Visibility.Collapsed }; readonly TextBlock badge = U.T("", 12, 800, "SurBouton"); readonly Border rondBadge; readonly TextBlock nomAgence; readonly Button boutonAbo; readonly Border bloque = new() { Visibility = Visibility.Collapsed };
    readonly (string Nom, string Icone, Vue Vue)[] vues; int courante = -1; UIElement? feuille; readonly SemaphoreSlim tour = new(1, 1);
    readonly DispatcherTimer minuteur = new() { Interval = TimeSpan.FromSeconds(20) }, finToast = new() { Interval = TimeSpan.FromSeconds(4) };

    public static VueVoitures Voitures { get; private set; } = null!; public static VueLouer Louer { get; private set; } = null!; public static VueRetour Retour { get; private set; } = null!; public static VueArgent Argent { get; private set; } = null!;

    public Fenetre()
    {
        I = this; Title = "MY CAR"; var ecran = SystemParameters.WorkArea; Width = Math.Min(1440, ecran.Width); Height = Math.Min(900, ecran.Height); MinWidth = Math.Min(980, ecran.Width); MinHeight = Math.Min(620, ecran.Height); WindowStartupLocation = WindowStartupLocation.CenterScreen; SnapsToDevicePixels = true; UseLayoutRounding = true;
        Icon = System.Windows.Media.Imaging.BitmapFrame.Create(new Uri("pack://application:,,,/mycar.ico")); SetResourceReference(BackgroundProperty, "Fond");
        if (ecran.Width < 1440 || ecran.Height < 900) WindowState = WindowState.Maximized;
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 48, ResizeBorderThickness = new Thickness(7), GlassFrameThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(0), UseAeroCaptionButtons = false });
        Voitures = new(); Louer = new(); Retour = new(); Argent = new();
        vues = [("Accueil", "accueil", new VueAccueil()), ("Voitures", "auto", Voitures), ("Louer", "cle", Louer), ("Retour", "retour", Retour), ("Planning", "cal", new VuePlanning()), ("Clients", "client", new VueClients()), ("Argent", "argent", Argent)];
        foreach (var v in vues) { v.Vue.Visibility = Visibility.Collapsed; v.Vue.RenderTransform = new TranslateTransform(); zone.Children.Add(v.Vue); }

        // Barre de titre
        nomAgence = U.T("Agence", 13, 700, "Doux"); boutonAbo = U.Nu(new Grid(), () => OuvrirFeuille(new FicheAbonnement()), "Mon abonnement"); boutonAbo.Visibility = Visibility.Collapsed; WindowChrome.SetIsHitTestVisibleInChrome(boutonAbo, true);
        Button Fen(string trace, string nom, Action a) { var b = U.Nu(new System.Windows.Shapes.Path { Data = Geometry.Parse(trace), StrokeThickness = 1, Width = 11, Height = 11, Stretch = Stretch.Uniform }, a, nom); ((System.Windows.Shapes.Path)b.Content).SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, "Encre"); b.Width = 46; b.Height = 42; WindowChrome.SetIsHitTestVisibleInChrome(b, true); return b; }
        var theme = U.Nu(U.Icone("soleil", 19), () => { Theme.Appliquer(!Theme.Clair); var f = System.IO.Path.Combine(App.Dossier, "clair"); Directory.CreateDirectory(App.Dossier); if (Theme.Clair) File.WriteAllText(f, ""); else File.Delete(f); }, "Changer le thème clair ou sombre"); theme.Width = theme.Height = 42; theme.ToolTip = "Thème clair ou sombre"; WindowChrome.SetIsHitTestVisibleInChrome(theme, true);
        var sortir = U.Nu(U.Icone("sortir", 19), () => { if (Confirmer("Se déconnecter du logiciel ?")) { M.Api.Deconnecter(); MontrerConnexion(); } }, "Se déconnecter"); sortir.Width = sortir.Height = 42; sortir.ToolTip = "Se déconnecter"; WindowChrome.SetIsHitTestVisibleInChrome(sortir, true);
        var barre = U.Grille("auto * auto", U.Rang(12, U.Plaque("MY CAR", 15), nomAgence, boutonAbo).Marge(20), U.Rang(0, sortir, theme, Fen("M0 5.5h11", "Réduire", () => WindowState = WindowState.Minimized), Fen("M.5.5h10v10H.5z", "Agrandir", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized), Fen("M0 0l11 11M11 0L0 11", "Fermer", Close)).Col(2));

        // Navigation
        nav.N = vues.Length; var liste = new StackPanel(); badge.HorizontalAlignment = HorizontalAlignment.Center; var rond = new Border { Child = badge, CornerRadius = new CornerRadius(9), MinWidth = 18, Height = 18, Padding = new Thickness(5, 0, 5, 0), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 6, 12, 0) }; rond.SetResourceReference(Border.BackgroundProperty, "Bouton");
        for (var i = 0; i < vues.Length; i++) { var k = i; var ic = U.Icone(vues[i].Icone, 24); var c = new Grid { Width = 72, Height = 74, Children = { U.Pile(4, ic, U.T(vues[i].Nom, 12, 700)) } }; ((StackPanel)c.Children[0]).VerticalAlignment = VerticalAlignment.Center; ((StackPanel)c.Children[0]).HorizontalAlignment = HorizontalAlignment.Center; if (i == 0) c.Children.Add(rond); var b = U.Nu(c, () => Aller(k), vues[i].Nom); b.Height = 80; liste.Children.Add(b); }
        rondBadge = rond;
        var rail = U.Verre(new Grid { Children = { nav, liste }, VerticalAlignment = VerticalAlignment.Top, Height = 80 * vues.Length }, 8, 32); rail.Width = 92; rail.Margin = new Thickness(16, 8, 16, 16);

        zone.Margin = new Thickness(0, 8, 16, 16); toast.SetResourceReference(Border.BackgroundProperty, "Bouton"); connexion.SetResourceReference(Border.BackgroundProperty, "Fond"); voileFeuille.MouseLeftButtonDown += (_, _) => FermerFeuille();
        var corps = U.Grille("auto *", rail, zone.Col(1)); Grid.SetRow(corps, 1);
        var tout = new Grid().Lignes("50 *"); tout.Children.Add(barre); tout.Children.Add(corps);
        bloque.SetResourceReference(Border.BackgroundProperty, "Fond"); foreach (var e in new UIElement[] { ambiance, tout, voileFeuille, bloque, connexion, toast }) racine.Children.Add(e);
        Panel.SetZIndex(barre, 5); Content = racine;

        // Sur un petit écran, tout est réduit proportionnellement au lieu d'être coupé.
        SizeChanged += (_, _) => { var m = WindowState == WindowState.Maximized ? 7 : 0; racine.Margin = new Thickness(m); var k = Math.Min(1, Math.Min((ActualWidth - 2 * m) / 1400, (ActualHeight - 2 * m) / 860)); racine.LayoutTransform = new ScaleTransform(k, k); };
        minuteur.Tick += async (_, _) => await Rafraichir(false); finToast.Tick += (_, _) => { finToast.Stop(); toast.RenderTransform.Vers(TranslateTransform.YProperty, -110, .4); };
        Loaded += async (_, _) => { if (M.Api.Connecte) await Demarrer(); else MontrerConnexion();
#if ESSAI
            await Essai.Lancer(this);
#endif
        };
    }

    async Task Demarrer() { connexion.Visibility = Visibility.Collapsed; Aller(0); await Rafraichir(true);
#if DEMO
        if (int.TryParse(Environment.GetEnvironmentVariable("MYCAR_VUE"), out var d)) { if (d == 20) { Aller(1); OuvrirFeuille(new FicheAbonnement()); } else if (d >= 60) Argent.Essai(d - 60); else if (d >= 10) { Aller(1); OuvrirFeuille(new FicheVoiture(d == 10 ? null : M.Voitures[1])); } else Aller(d); }
        if (Environment.GetEnvironmentVariable("MYCAR_CLAIR") == "1") Theme.Appliquer(true);
        return;
#endif
        if (M.Voitures.Count == 0 && M.Api.Connecte) Aller(1); minuteur.Start(); }

    string signature = "";
    /// <summary>Recharge les données ; l'écran n'est redessiné que si quelque chose a changé.</summary>
    async Task Rafraichir(bool dire)
    {
        // Le minuteur passe son tour si une lecture est en cours. Une action, elle, attend puis relit : sinon l'écran garderait les données d'avant.
        if (!dire && tour.CurrentCount == 0) return; await tour.WaitAsync();
        try
        {
            await M.Charger(); MontrerAbonnement(); if (M.Abo.Bloquee) { signature = ""; return; } var s = System.Text.Json.JsonSerializer.Serialize(new object[] { M.Voitures, M.Locations, M.Clients, M.Demandes });
            rondBadge.Visibility = M.Demandes.Count > 0 ? Visibility.Visible : Visibility.Collapsed; badge.Text = M.Demandes.Count.ToString();
            if (s != signature) { signature = s; if (courante >= 0) { vues[courante].Vue.Actualiser(); ambiance.Couleur(vues[courante].Vue.Lumiere); } }
        }
        catch (ApiErreur e) { if (!M.Api.Connecte) MontrerConnexion(); else if (dire) Message(e.Message, false); }
        finally { tour.Release(); }
    }
    public static Task Recharger() => I.Rafraichir(true);
    public static async Task Essayer(Func<Task> a) { try { await a(); } catch (ApiErreur e) { Message(e.Message, false); if (!M.Api.Connecte && I.minuteur.IsEnabled) I.MontrerConnexion(); } }
#if ESSAI
    public static bool Confirmer(string q) => true;
#else
    public static bool Confirmer(string q) => MessageBox.Show(I, q, "MY CAR", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
#endif
    public static void Lumiere(Color c) => I.ambiance.Couleur(c);
    public static void Vers(Vue v) => I.Aller(Array.FindIndex(I.vues, x => x.Vue == v));
    public static void VersPlanning() => I.Aller(4);

    void Aller(int i)
    {
        if (i == courante) { vues[i].Vue.Montrer(); return; }
        if (courante >= 0) { var a = vues[courante].Vue; a.BeginAnimation(OpacityProperty, null); a.Visibility = Visibility.Collapsed; }
        courante = i; nav.Aller(i); var v = vues[i].Vue; v.Visibility = Visibility.Visible; v.Opacity = 0; v.Montrer(); ambiance.Couleur(v.Lumiere);
        v.Vers(OpacityProperty, 1, .32); var t = (TranslateTransform)v.RenderTransform; t.BeginAnimation(TranslateTransform.YProperty, null); t.Y = 26; t.Vers(TranslateTransform.YProperty, 0, .6, U.Ressort);
    }

    public static void Message(string t, bool ok = true)
    {
        I.toast.Child = U.Rang(11, U.Icone(ok ? "ok" : "x", 20, "SurBouton"), U.T(t, 15, 800, "SurBouton")); I.toast.RenderTransform.Vers(TranslateTransform.YProperty, 0, .55, U.Ressort); I.finToast.Stop(); I.finToast.Start();
    }

    public static void OuvrirFeuille(FrameworkElement contenu)
    {
        var f = new Border { Child = contenu, Width = 600, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(12), Padding = new Thickness(28), CornerRadius = new CornerRadius(30), BorderThickness = new Thickness(1), RenderTransform = new TranslateTransform(640, 0) };
        f.SetResourceReference(Border.BackgroundProperty, "Feuille"); f.SetResourceReference(Border.BorderBrushProperty, "Arete"); f.MouseLeftButtonDown += (_, e) => e.Handled = true;
        I.voileFeuille.Children.Clear(); I.voileFeuille.Children.Add(f); I.feuille = f; I.voileFeuille.Visibility = Visibility.Visible; I.voileFeuille.Vers(OpacityProperty, 1, .3); f.RenderTransform.Vers(TranslateTransform.XProperty, 0, .6, new BackEase { Amplitude = .22, EasingMode = EasingMode.EaseOut });
    }
    public static void FermerFeuille()
    {
        if (I.feuille == null) return; I.feuille.RenderTransform.Vers(TranslateTransform.XProperty, 640, .35); I.feuille = null;
        var a = new DoubleAnimation(0, TimeSpan.FromSeconds(.35)); a.Completed += (_, _) => { if (I.feuille == null) I.voileFeuille.Visibility = Visibility.Collapsed; }; I.voileFeuille.BeginAnimation(OpacityProperty, a);
    }

    void MontrerAbonnement()
    {
        var a = M.Abo; nomAgence.Text = a.Nom; boutonAbo.Visibility = Visibility.Visible; boutonAbo.Content = U.Pastille(a.Phrase, !a.Actif ? "Alerte" : a.Reste <= 5 ? "Attente" : a.Type == "demo" ? "Bleu" : "Ok");
        if (a.Bloquee && bloque.Visibility != Visibility.Visible)
        {
            FermerFeuille(); var c = U.Verre(U.Pile(16, U.T("Accès bloqué", 34, 800), U.T("Contactez le fournisseur de MY CAR pour rouvrir votre logiciel. Vos données sont conservées.", 16, 600, "Doux", true), U.BoutonAsync("Vérifier à nouveau", async () => { await Rafraichir(true); if (M.Abo.Bloquee) Message("L'accès est toujours bloqué", false); }), U.Bouton("Se déconnecter", () => { M.Api.Deconnecter(); bloque.Visibility = Visibility.Collapsed; MontrerConnexion(); }, false)), 34, 34); c.Width = 460; c.HorizontalAlignment = HorizontalAlignment.Center; c.VerticalAlignment = VerticalAlignment.Center;
            var fermer = CroixFermer(); bloque.Child = new Grid { Children = { new Ambiance(), c, fermer } };
        }
        bloque.Visibility = a.Bloquee ? Visibility.Visible : Visibility.Collapsed;
    }
    Button CroixFermer() { var b = U.Nu(U.Icone("x", 18), Close, "Fermer"); b.Width = b.Height = 46; b.HorizontalAlignment = HorizontalAlignment.Right; b.VerticalAlignment = VerticalAlignment.Top; WindowChrome.SetIsHitTestVisibleInChrome(b, true); return b; }

    void MontrerConnexion()
    {
        minuteur.Stop(); signature = ""; FermerFeuille(); var carte = new Border { Width = 480, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, RenderTransform = new TranslateTransform() };
        void Page(FrameworkElement contenu, bool avance) { carte.Child = U.Verre(contenu, 34, 34); var t = (TranslateTransform)carte.RenderTransform; t.BeginAnimation(TranslateTransform.XProperty, null); t.X = avance ? 90 : -90; t.Vers(TranslateTransform.XProperty, 0, .6, U.Ressort); carte.Opacity = 0; carte.Vers(OpacityProperty, 1, .3); }

        void PageUne(int onglet, string telephone, string laCle, bool avance)
        {
            var tel = new TextBox { MaxLength = 20, Text = telephone }; var mdp = new PasswordBox { MaxLength = 72 }; var cle = new TextBox { MaxLength = 24, CharacterCasing = CharacterCasing.Upper, Text = laCle };
            var zoneMdp = U.Champ("Mot de passe", mdp); var zoneCle = U.Champ("Clé d'activation", cle); var aide = U.T("", 14, 600, "Doux", true); var mode = new Choix("Connexion", ["Me connecter", "Première utilisation"], onglet);
            void Mode(int k) { zoneMdp.Visibility = k == 0 ? Visibility.Visible : Visibility.Collapsed; zoneCle.Visibility = k == 1 ? Visibility.Visible : Visibility.Collapsed; aide.Text = k == 1 ? "Entrez votre numéro et la clé donnée par votre fournisseur." : "Entrez le numéro et le mot de passe de votre société."; } Mode(onglet); mode.Change += Mode;
            var ok = U.BoutonAsync("Continuer", async () => { if (mode.Valeur == 0) { await M.Api.Connecter(tel.Text, mdp.Password); await Demarrer(); return; } var (type, jours) = await M.Api.VerifierCle(tel.Text, cle.Text); PageDeux(tel.Text, cle.Text, type, jours); }); ok.IsDefault = true;
            Page(U.Pile(16, new DessinVoiture("citadine", "#2463D1") { Width = 300 }, U.T("Bienvenue", 34, 800), mode, aide, U.Champ("Numéro de téléphone", tel), zoneMdp, zoneCle, ok), avance); tel.Focus();
        }
        void PageDeux(string tel, string cle, string type, int jours)
        {
            var fNom = U.Champ("Votre nom et prénom", "", out var nom); var fSoc = U.Champ("Nom de la société", "", out var societe); var fMail = U.Champ("Email", "", out var email, 120); var m1 = new PasswordBox { MaxLength = 72 }; var m2 = new PasswordBox { MaxLength = 72 };
            var ok = U.BoutonAsync("Ouvrir mon logiciel", async () => { if (nom.Text.Trim() == "" || societe.Text.Trim() == "") throw new ApiErreur("Écrivez votre nom et le nom de la société"); if (m1.Password.Length < 8) throw new ApiErreur("Le mot de passe doit contenir au moins 8 caractères"); if (m1.Password != m2.Password) throw new ApiErreur("Les deux mots de passe sont différents"); await M.Api.Activer(tel, cle, nom.Text, societe.Text, email.Text, m1.Password); await Demarrer(); Message($"Bienvenue, {societe.Text.Trim()}"); }); ok.IsDefault = true;
            Page(U.Pile(15, U.Pastille($"Clé acceptée : {(type == "demo" ? "démo" : "abonnement")} de {U.Jours(jours)}", "Ok"), U.T("Votre société", 34, 800), fNom, fSoc, fMail, U.Champ("Choisissez un mot de passe, 8 caractères au moins", m1), U.Champ("Répétez le mot de passe", m2), ok, U.Bouton("Retour", () => PageUne(1, tel, cle, false), false)), true); nom.Focus();
        }
        PageUne(0, "", "", true);
#if DEMO
        if (Environment.GetEnvironmentVariable("MYCAR_ABO") == "page2") PageDeux("0555000000", "", "demo", 7);
#endif
        connexion.Child = new Grid { Children = { new Ambiance(), carte, CroixFermer() } }; connexion.Visibility = Visibility.Visible;
    }
}

/// <summary>Abonnement de la société, clé de prolongation, code et QR à donner aux clients.</summary>
public class FicheAbonnement : Grid
{
    public FicheAbonnement()
    {
        var a = M.Abo; this.Lignes("auto *"); var x = U.Nu(U.Icone("x", 20), Fenetre.FermerFeuille, "Fermer"); x.Width = x.Height = 46; Children.Add(U.Grille("* auto", U.T(a.Nom, 27, 800), x.Col(1)).Marge(0, 0, 0, 16));
        var cle = new TextBox { MaxLength = 24, CharacterCasing = CharacterCasing.Upper }; var qr = new Border { Background = Brushes.White, CornerRadius = new CornerRadius(22), Padding = new Thickness(18), Width = 250, Height = 250, HorizontalAlignment = HorizontalAlignment.Center, Child = new Image { Source = Qr("MYCAR:" + a.Code) } }; RenderOptions.SetBitmapScalingMode(qr.Child, BitmapScalingMode.NearestNeighbor);
        var code = U.T(a.Code, 44, 800); code.HorizontalAlignment = HorizontalAlignment.Center;
        var s = U.Defile(U.Pile(16, U.Verre(U.Pile(10, U.Pastille(a.Phrase, a.Actif ? "Ok" : "Alerte"), U.Ligne(a.Actif ? "Fin" : "Terminé le", $"{a.Fin.LocalDateTime:dddd d MMMM yyyy à HH:mm}"), a.Actif ? null : U.T("Vous pouvez encore enregistrer les retours. Pour louer à nouveau, entrez une nouvelle clé.", 14, 600, "Doux", true)), 20),
            U.Verre(U.Pile(12, U.T("J'ai une nouvelle clé", 19, 800), U.Champ("Clé d'activation", cle), U.BoutonAsync("Prolonger mon abonnement", async () => { await M.Api.Rpc("utiliser_cle", new { p_cle = cle.Text }); await Fenetre.Recharger(); Fenetre.FermerFeuille(); Fenetre.Message($"Abonnement prolongé jusqu'au {M.Abo.Fin.LocalDateTime:d MMMM yyyy}"); })), 20),
            U.Verre(U.Pile(12, U.T("Pour vos clients", 19, 800), U.T("Vos clients installent l'application MY CAR, puis entrent ce code ou scannent ce QR. Ils ne voient que vos voitures.", 14, 600, "Doux", true), code, qr, U.Bouton("Copier le code", () => { Clipboard.SetText(a.Code); Fenetre.Message("Code copié"); }, false)), 20)).Marge(0, 0, 8)); Grid.SetRow(s, 1); Children.Add(s);
    }
    static System.Windows.Media.Imaging.BitmapSource Qr(string t)
    {
        using var d = QRCoder.QRCodeGenerator.GenerateQrCode(t, QRCoder.QRCodeGenerator.ECCLevel.M); using var p = new QRCoder.PngByteQRCode(d); var i = new System.Windows.Media.Imaging.BitmapImage(); i.BeginInit(); i.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad; i.StreamSource = new MemoryStream(p.GetGraphic(12, false)); i.EndInit(); i.Freeze(); return i;
    }
}
