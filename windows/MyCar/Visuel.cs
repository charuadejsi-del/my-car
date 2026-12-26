using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace MyCar;

/// <summary>Couleurs du thème, publiées comme ressources pour changer sans recréer l'écran.</summary>
public static class Theme
{
    public static bool Clair { get; private set; }
    static readonly Dictionary<string, (string Nuit, string Jour)> T = new()
    {
        ["Encre"] = ("#F3F7FF", "#0B1533"), ["Doux"] = ("#B4ECF2FF", "#B30B1533"), ["Fond"] = ("#070C1A", "#DDE5F4"), ["Champ"] = ("#18FFFFFF", "#C0FFFFFF"), ["Bord"] = ("#2BFFFFFF", "#F2FFFFFF"),
        ["Bouton"] = ("#F5F8FF", "#0B1533"), ["SurBouton"] = ("#0A1330", "#FFFFFF"), ["Feuille"] = ("#FC101830", "#FCEFF3FC"), ["Goutte"] = ("#2BFFFFFF", "#FFFFFFFF"), ["Eau"] = ("#2A3656", "#E9EEF8"),
        ["Ok"] = ("#3DDC97", "#08744A"), ["Bleu"] = ("#6EA8FF", "#1D55C0"), ["Violet"] = ("#C7A6FF", "#6B3FC0"), ["Alerte"] = ("#FF7564", "#B4230F"), ["Attente"] = ("#FFC457", "#8A5A00"),
        ["Recu"] = ("#2F6BFF", "#2F6BFF"), ["Sorti"] = ("#D9661F", "#D9661F"), // paire contrôlée pour les daltoniens, en clair et en sombre
    };
    public static void Appliquer(bool clair)
    {
        Clair = clair; var r = Application.Current.Resources;
        foreach (var (k, (n, j)) in T) r[k] = Gele(new SolidColorBrush(C(clair ? j : n)));
        var (a, b) = clair ? ("#D0FFFFFF", "#8CFFFFFF") : ("#24FFFFFF", "#0DFFFFFF");
        r["Verre"] = Gele(new LinearGradientBrush([new(C(a), 0), new(C(b), .5), new(C(b), .7), new(C(a), 1)], new Point(0, 0), new Point(1, 1)));
        r["Arete"] = Gele(new LinearGradientBrush(C(clair ? "#FFFFFFFF" : "#66FFFFFF"), C(clair ? "#CCFFFFFF" : "#1EFFFFFF"), 90));
    }
    static T Gele<T>(T f) where T : Freezable { f.Freeze(); return f; }
    public static Color C(string h) { try { return (Color)ColorConverter.ConvertFromString(h); } catch (FormatException) { return Colors.SteelBlue; } }
    public static Brush B(string cle) => (Brush)Application.Current.Resources[cle];
    /// <summary>La lumière de l'écran suit la peinture ; les teintes neutres reçoivent un bleu.</summary>
    public static Color Ambiance(string hex)
    {
        var c = C(hex); double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0, mx = Math.Max(r, Math.Max(g, b)), mn = Math.Min(r, Math.Min(g, b)), s = mx == 0 ? 0 : (mx - mn) / mx;
        if (s < .28) return new[] { C("#4E8DFF"), C("#22C7B8"), C("#7C78FF") }[(c.R + c.G + c.B) % 3];
        double k = 1 / mx, bas = Math.Max(s, .75); byte F(double x) => (byte)Math.Round(255 * Math.Clamp(1 - (1 - (x * k)) / s * bas, 0, 1));
        return Color.FromRgb(F(r), F(g), F(b));
    }
}

/// <summary>Petites fabriques d'éléments pour écrire les écrans de façon lisible.</summary>
public static class U
{
    public static readonly CultureInfo Fr = CultureInfo.GetCultureInfo("fr-FR");
    public static readonly FontFamily Police = new(new Uri("pack://application:,,,/"), "./Polices/#Manrope");
    public static string Da(this int n) => n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '\u00A0') + "\u00A0DA";
    public static string Da(this long n) => n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '\u00A0') + "\u00A0DA";
    public static string Mil(this int n) => n.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '\u00A0');
    public static string Jours(int n) => n > 1 ? $"{n} jours" : $"{n} jour";
    /// <summary>« 1 500 », « 6.000 » et « 1500,00 » sont compris ; les centimes sont ignorés.</summary>
    public static int? Entier(string s) => int.TryParse(new string(System.Text.RegularExpressions.Regex.Replace(s.Trim(), @"[.,]\d{1,2}$", "").Where(char.IsAsciiDigit).ToArray()), out var n) ? n : null;
    public static DateTime? Date(string s) => DateTime.TryParseExact(s.Trim(), ["dd/MM/yyyy", "d/M/yyyy"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;

    public static TextBlock T(string t, double taille = 15, int gras = 600, string c = "Encre", bool retour = false)
    {
        var b = new TextBlock { Text = t, FontSize = taille, FontWeight = FontWeight.FromOpenTypeWeight(gras), FontFamily = Police, TextWrapping = retour ? TextWrapping.Wrap : TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
        b.SetResourceReference(TextBlock.ForegroundProperty, c); return b;
    }
    public static T Marge<T>(this T e, double g, double h = 0, double d = 0, double b = 0) where T : FrameworkElement { e.Margin = new Thickness(g, h, d, b); return e; }
    public static T Col<T>(this T e, int c, int l = 0, int etale = 1) where T : UIElement { Grid.SetColumn(e, c); Grid.SetRow(e, l); Grid.SetColumnSpan(e, etale); return e; }
    public static T Droite<T>(this T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Right; return e; }
    public static T Gauche<T>(this T e) where T : FrameworkElement { e.HorizontalAlignment = HorizontalAlignment.Left; return e; }
    public static StackPanel Pile(double esp, params UIElement?[] x) => Empiler(Orientation.Vertical, esp, x);
    public static StackPanel Rang(double esp, params UIElement?[] x) => Empiler(Orientation.Horizontal, esp, x);
    static StackPanel Empiler(Orientation o, double esp, UIElement?[] x)
    {
        var p = new StackPanel { Orientation = o }; var premier = true;
        foreach (var e in x) { if (e == null) continue; if (!premier && e is FrameworkElement f) f.Margin = o == Orientation.Vertical ? new Thickness(f.Margin.Left, f.Margin.Top + esp, f.Margin.Right, f.Margin.Bottom) : new Thickness(f.Margin.Left + esp, f.Margin.Top, f.Margin.Right, f.Margin.Bottom); p.Children.Add(e); premier = false; }
        return p;
    }
    /// <summary>Grille : « * », « 2* », « auto » ou un nombre de pixels par colonne.</summary>
    public static Grid Grille(string colonnes, params UIElement[] x)
    {
        var g = new Grid(); foreach (var c in colonnes.Split(' ')) g.ColumnDefinitions.Add(new ColumnDefinition { Width = L(c) });
        foreach (var e in x) g.Children.Add(e); return g;
    }
    public static Grid Lignes(this Grid g, string lignes) { foreach (var l in lignes.Split(' ')) g.RowDefinitions.Add(new RowDefinition { Height = L(l) }); return g; }
    static GridLength L(string s) => s == "auto" ? GridLength.Auto : s.EndsWith('*') ? new GridLength(s.Length == 1 ? 1 : double.Parse(s[..^1], CultureInfo.InvariantCulture), GridUnitType.Star) : new GridLength(double.Parse(s, CultureInfo.InvariantCulture));
    public static Border Verre(UIElement? e, double marge = 22, double rayon = 28)
    {
        var b = new Border { Child = e, Padding = new Thickness(marge), CornerRadius = new CornerRadius(rayon), BorderThickness = new Thickness(1) };
        b.SetResourceReference(Border.BackgroundProperty, "Verre"); b.SetResourceReference(Border.BorderBrushProperty, "Arete"); return b;
    }
    public static Border Boite(UIElement e, double g = 14, double h = 9, double rayon = 16) { var b = new Border { Child = e, Padding = new Thickness(g, h, g, h), CornerRadius = new CornerRadius(rayon) }; b.SetResourceReference(Border.BackgroundProperty, "Champ"); return b; }
    public static Button Bouton(string texte, Action action, bool principal = true, string? icone = null)
    {
        var t = new TextBlock { Text = texte, VerticalAlignment = VerticalAlignment.Center };
        var b = new Button { Style = (Style)Application.Current.FindResource(principal ? "Principal" : "Secondaire"), Content = icone == null ? t : Rang(9, Icone(icone, 19, null), t) };
        b.Click += (_, _) => action(); return b;
    }
    /// <summary>Bouton qui se bloque pendant l'action et affiche l'erreur éventuelle.</summary>
    public static Button BoutonAsync(string texte, Func<Task> action, bool principal = true, string? icone = null)
    {
        Button b = null!; b = Bouton(texte, async () => { b.IsEnabled = false; try { await Fenetre.Essayer(action); } finally { b.IsEnabled = true; } }, principal, icone); return b;
    }
    public static Button Nu(UIElement contenu, Action action, string nom) { var b = new Button { Style = (Style)Application.Current.FindResource("Nu"), Content = contenu }; System.Windows.Automation.AutomationProperties.SetName(b, nom); b.Click += (_, _) => action(); return b; }
    public static StackPanel Champ(string label, FrameworkElement e) { System.Windows.Automation.AutomationProperties.SetName(e, label); return Pile(6, T(label, 13, 600, "Doux"), e); }
    public static StackPanel Champ(string label, string valeur, out TextBox b, int max = 80) { b = new TextBox { Text = valeur, MaxLength = max }; return Champ(label, b); }
    public static Grid Ligne(string a, string b, double taille = 15) => Grille("* auto", T(a, taille, 600, "Doux"), T(b, taille, 700).Col(1));
    public static Border Pastille(string t, string c)
    {
        var p = new Ellipse { Width = 8, Height = 8 }; p.SetResourceReference(Shape.FillProperty, c); var b = Boite(Rang(7, p, T(t, 13, 700, c)), 13, 5, 16); b.HorizontalAlignment = HorizontalAlignment.Left; b.VerticalAlignment = VerticalAlignment.Center; return b;
    }
    public static Border Plaque(string t, double taille = 13) => new() { Background = Brushes.White, BorderBrush = new SolidColorBrush(Theme.C("#0A1330")), BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(7), Padding = new Thickness(9, 1, 9, 2), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, Child = new TextBlock { Text = t, FontFamily = Police, FontWeight = FontWeights.ExtraBold, FontSize = taille, Foreground = new SolidColorBrush(Theme.C("#0A1330")) } };
    public static ScrollViewer Defile(UIElement e) => new() { Content = e, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };

    public static readonly Dictionary<string, string> Traces = new()
    {
        ["accueil"] = "M4 11l8-7 8 7v9h-5v-6H9v6H4z", ["auto"] = "M3 17v-5l2-5h14l2 5v5zM3 12h18M6 17v2M18 17v2M7 14.5h1M16 14.5h1", ["cle"] = "M10 12a3.5 3.5 0 1 1-7 0 3.5 3.5 0 0 1 7 0zM10 12h11v4M17 12v3", ["retour"] = "M9 14l-5-5 5-5M4 9h10a6 6 0 0 1 0 12h-3",
        ["argent"] = "M4 7h13a3 3 0 0 1 3 3v7a3 3 0 0 1-3 3H7a3 3 0 0 1-3-3zM4 7l11-3v3M16 13.5h.6",
        ["cal"] = "M4 5h16v15H4zM4 10h16M9 3v4M15 3v4", ["client"] = "M16 8a4 4 0 1 1-8 0 4 4 0 0 1 8 0zM4 21c1-5 4-6 8-6s7 1 8 6", ["soleil"] = "M16 12a4 4 0 1 1-8 0 4 4 0 0 1 8 0zM12 2v2M12 20v2M2 12h2M20 12h2M5 5l1.5 1.5M17.5 17.5L19 19M19 5l-1.5 1.5M6.5 17.5L5 19",
        ["plus"] = "M12 5v14M5 12h14", ["x"] = "M6 6l12 12M18 6L6 18", ["ok"] = "M5 13l4 4L19 7", ["photo"] = "M4 8h4l2-3h4l2 3h4v11H4zM15.5 13a3.5 3.5 0 1 1-7 0 3.5 3.5 0 0 1 7 0z", ["gauche"] = "M15 5l-7 7 7 7", ["droite"] = "M9 5l7 7-7 7", ["sortir"] = "M14 4h5v16h-5M4 12h10M10 8l4 4-4 4",
    };
    /// <summary>teinte null : l'icône prend la couleur du texte du bouton.</summary>
    public static FrameworkElement Icone(string n, double taille = 22, string? teinte = "Encre")
    {
        var p = new Path { Data = Geometry.Parse(Traces[n]), StrokeThickness = 1.9, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round };
        if (teinte != null) p.SetResourceReference(Shape.StrokeProperty, teinte); else p.SetBinding(Shape.StrokeProperty, new System.Windows.Data.Binding("Foreground") { RelativeSource = new(System.Windows.Data.RelativeSourceMode.FindAncestor, typeof(Button), 1) });
        return new Viewbox { Width = taille, Height = taille, Child = new Canvas { Width = 24, Height = 24, Children = { p } }, VerticalAlignment = VerticalAlignment.Center };
    }
    public static void Vers(this IAnimatable e, DependencyProperty p, double a, double sec, IEasingFunction? f = null, double delai = 0) => e.BeginAnimation(p, new DoubleAnimation(a, TimeSpan.FromSeconds(SystemParameters.ClientAreaAnimation ? sec : 0)) { EasingFunction = f ?? new QuinticEase(), BeginTime = TimeSpan.FromSeconds(delai) });
    public static readonly BackEase Ressort = new() { Amplitude = .55, EasingMode = EasingMode.EaseOut };
}

/// <summary>Lumière d'ambiance : deux lueurs qui dérivent lentement et changent de couleur en fondu.</summary>
public class Ambiance : Canvas
{
    readonly List<GradientStop> stops = []; Color actuelle = Theme.C("#2F7BFF");
    public Ambiance()
    {
        IsHitTestVisible = false; ClipToBounds = true; Lueur(-160, -330, 1050, .60, 110, 70, 15); Lueur(560, 240, 1150, .40, -130, -90, 19); Couleur(actuelle);
    }
    void Lueur(double x, double y, double t, double alpha, double dx, double dy, double sec)
    {
        var b = new RadialGradientBrush(); foreach (var (o, a) in new[] { (0.0, alpha), (.55, alpha * .38), (1.0, 0) }) { var s = new GradientStop(Colors.Transparent, o); s.SetValue(OpaciteProperty, a); stops.Add(s); b.GradientStops.Add(s); }
        var tr = new TranslateTransform(); var e = new Ellipse { Width = t, Height = t * .82, Fill = b, RenderTransform = tr }; SetLeft(e, x); SetTop(e, y); Children.Add(e);
        if (!SystemParameters.ClientAreaAnimation) return;
        foreach (var (p, v) in new[] { (TranslateTransform.XProperty, dx), (TranslateTransform.YProperty, dy) }) tr.BeginAnimation(p, new DoubleAnimation(0, v, TimeSpan.FromSeconds(sec)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
    }
    static readonly DependencyProperty OpaciteProperty = DependencyProperty.RegisterAttached("Opacite", typeof(double), typeof(Ambiance));
    public void Couleur(Color c)
    {
        actuelle = c;
        foreach (var s in stops) s.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(Color.FromArgb((byte)(255 * (double)s.GetValue(OpaciteProperty)), c.R, c.G, c.B), TimeSpan.FromSeconds(1.1)) { EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut } });
    }
}

/// <summary>Pastille « goutte » : le bord qui avance part vite, l'autre le rattrape en rebondissant.</summary>
public class Goutte : FrameworkElement
{
    public static readonly DependencyProperty AProperty = DependencyProperty.Register("A", typeof(double), typeof(Goutte), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty BProperty = DependencyProperty.Register("B", typeof(double), typeof(Goutte), new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty FondProperty = DependencyProperty.Register("Fond", typeof(Brush), typeof(Goutte), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
    public int N = 1; public bool Vertical; public double Rayon = 99, MargeInt = 4; int choix;
    public Goutte(string fond) { IsHitTestVisible = false; SetResourceReference(FondProperty, fond); }
    public void Aller(int i, bool anime = true)
    {
        var avance = i > choix; choix = i;
        var vif = new CubicEase { EasingMode = EasingMode.EaseOut }; double s = anime ? 1 : 0;
        this.Vers(AProperty, i, (avance ? .62 : .30) * s, avance ? U.Ressort : vif); this.Vers(BProperty, i + 1, (avance ? .30 : .62) * s, avance ? vif : U.Ressort);
    }
    protected override void OnRender(DrawingContext d)
    {
        if (choix < 0) return;
        double l = (Vertical ? ActualHeight : ActualWidth) / N, a = (double)GetValue(AProperty) * l + MargeInt, b = (double)GetValue(BProperty) * l - MargeInt, e = (Vertical ? ActualWidth : ActualHeight) - 2 * MargeInt;
        if (b <= a || e <= 0) return; var r = Math.Min(Rayon, Math.Min(e, b - a) / 2);
        d.DrawRoundedRectangle((Brush)GetValue(FondProperty), null, Vertical ? new Rect(MargeInt, a, e, b - a) : new Rect(a, MargeInt, b - a, e), r, r);
    }
}

/// <summary>Choix segmenté avec goutte.</summary>
public class Choix : Border
{
    readonly Goutte g = new("Bouton"); readonly List<TextBlock> textes = []; public int Valeur { get; private set; } public event Action<int>? Change; public string Texte => textes[Math.Max(0, Valeur)].Text;
    public Choix(string nom, string[] options, int valeur = 0, double largeur = double.NaN)
    {
        Height = 46; CornerRadius = new CornerRadius(23); BorderThickness = new Thickness(1); SetResourceReference(BackgroundProperty, "Champ"); SetResourceReference(BorderBrushProperty, "Bord"); if (!double.IsNaN(largeur)) { Width = largeur; HorizontalAlignment = HorizontalAlignment.Left; }
        g.N = options.Length; var p = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1 };
        for (var i = 0; i < options.Length; i++) { var k = i; var t = U.T(options[i], 14, 700); textes.Add(t); p.Children.Add(U.Nu(t, () => { Mettre(k); Change?.Invoke(k); }, $"{nom} : {options[i]}")); }
        Child = new Grid { Children = { g, p } }; Mettre(valeur, false);
    }
    public void Mettre(int v, bool anime = true) { Valeur = v; g.Aller(v, anime); for (var i = 0; i < textes.Count; i++) textes[i].SetResourceReference(TextBlock.ForegroundProperty, i == v ? "SurBouton" : "Encre"); }
}

/// <summary>Compteur kilométrique dont les chiffres roulent.</summary>
public class Compteur : StackPanel
{
    readonly TranslateTransform[] t = new TranslateTransform[6]; const double H = 38;
    public Compteur(int km)
    {
        Orientation = Orientation.Horizontal;
        for (var i = 0; i < 6; i++)
        {
            var pile = new StackPanel { RenderTransform = t[i] = new TranslateTransform() }; for (var k = 0; k < 10; k++) { var x = U.T(k.ToString(), 29, 800); x.Height = H; x.LineHeight = H; x.LineStackingStrategy = LineStackingStrategy.BlockLineHeight; x.HorizontalAlignment = HorizontalAlignment.Center; pile.Children.Add(x); }
            var b = U.Boite(new Border { Height = H, ClipToBounds = true, Child = new Canvas { Width = 22, Height = H, Children = { new Border { Width = 22, Child = pile } } } }, 6, 7, 12); b.Margin = new Thickness(i == 0 ? 0 : 5, 0, 0, 0); Children.Add(b);
        }
        Valeur(km);
    }
    public void Valeur(int km) { var s = Math.Clamp(km, 0, 999999).ToString("000000"); for (var i = 0; i < 6; i++) t[i].Vers(TranslateTransform.YProperty, -(s[i] - '0') * H, .85, new BackEase { Amplitude = .25, EasingMode = EasingMode.EaseOut }, i * .03); }
}

/// <summary>Anneau de progression animé.</summary>
public class Anneau : Grid
{
    class Arc : FrameworkElement
    {
        public static readonly DependencyProperty PartProperty = DependencyProperty.Register("Part", typeof(double), typeof(Arc), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty TeinteProperty = DependencyProperty.Register("Teinte", typeof(Brush), typeof(Arc), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
        public static readonly DependencyProperty PisteProperty = DependencyProperty.Register("Piste", typeof(Brush), typeof(Arc), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));
        protected override void OnRender(DrawingContext d)
        {
            double e = ActualWidth * .085, r = (ActualWidth - e) / 2, p = Math.Clamp((double)GetValue(PartProperty), .02, .999); var c = new Point(ActualWidth / 2, ActualHeight / 2); d.DrawEllipse(null, new Pen((Brush)GetValue(PisteProperty), e), c, r, r);
            var g = new StreamGeometry(); using (var x = g.Open()) { x.BeginFigure(new Point(c.X, c.Y - r), false, false); var a = 2 * Math.PI * p - Math.PI / 2; x.ArcTo(new Point(c.X + r * Math.Cos(a), c.Y + r * Math.Sin(a)), new Size(r, r), 0, p > .5, SweepDirection.Clockwise, true, false); }
            d.DrawGeometry(null, new Pen((Brush)GetValue(TeinteProperty), e) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }, g);
        }
    }
    readonly Arc arc = new(); readonly TextBlock gros = U.T("", 21, 800), petit = U.T("km", 12, 600, "Doux");
    public Anneau(double taille) { Width = Height = taille; arc.SetResourceReference(Arc.PisteProperty, "Champ"); gros.HorizontalAlignment = petit.HorizontalAlignment = HorizontalAlignment.Center; var p = U.Pile(-2, gros, petit); p.VerticalAlignment = VerticalAlignment.Center; Children.Add(arc); Children.Add(p); }
    /// <summary>Jauge de vidange : pleine quand il faut la faire.</summary>
    public string Vidange(int reste, int intervalle) { var c = Teinte(reste); gros.Text = Math.Abs(reste).Mil(); petit.Text = reste < 0 ? "km de trop" : "km"; arc.SetResourceReference(Arc.TeinteProperty, c); arc.Vers(Arc.PartProperty, 1 - Math.Max(0, reste) / (double)Math.Max(1, intervalle), 1.1); return c; }
    public static string Teinte(int reste) => reste < 1000 ? "Alerte" : reste < 2000 ? "Attente" : "Ok";
    public static string Phrase(int reste) => reste < 0 ? "Dépassée, à faire maintenant" : reste < 1000 ? "À faire très bientôt" : $"Il reste {reste.Mil()} km";
}

/// <summary>Dessin de la voiture, utilisé tant qu'il n'y a pas de photo.</summary>
public class DessinVoiture : FrameworkElement
{
    const string Fin = "L548.4 198A54 54 0 1 0 441.6 198L203.4 198A54 54 0 1 0 96.6 198Z";
    static readonly Dictionary<string, (Geometry Corps, Geometry[] Vitres)> F = new()
    {
        ["citadine"] = (G("M38 196C30 184 29 160 44 150C62 137 112 127 174 120C214 86 250 62 300 56C360 47 450 47 508 56C536 66 562 96 578 119C598 126 606 140 607 160C608 179 606 190 598 198" + Fin), [G("M194 117C228 90 260 71 302 66L330 65L330 115Z"), G("M342 64C400 60 460 61 502 67C522 76 542 96 554 113L342 115Z")]),
        ["berline"] = (G("M38 196C30 184 29 160 44 150C62 137 112 127 174 120C214 88 250 64 300 58C330 55 366 54 396 57C436 63 476 90 502 112C540 116 574 118 586 121C606 128 611 144 610 164C610 182 606 192 598 198" + Fin), [G("M194 117C228 91 260 72 302 67L330 66L330 115Z"), G("M342 66L392 67C422 72 454 92 478 112L342 115Z")]),
        ["suv"] = (G("M38 196C30 184 29 152 46 138C68 124 116 115 168 108C200 76 230 45 276 39C338 32 456 33 522 40C552 46 574 80 586 108C603 116 609 132 608 158C608 180 606 190 598 198" + Fin), [G("M188 105C216 80 242 55 280 50L324 49L324 103Z"), G("M336 49L436 50L436 103L336 103Z"), G("M448 50L508 52C530 60 548 82 560 102L448 103Z")]),
    };
    static readonly Geometry Seuil = G("M206 184L439 184L442 198L203 198Z"), Reflet = G("M50 147C170 131 430 126 600 146"), Joints = G("M336 119C338 145 336 170 332 184M452 119C458 140 452 160 438 172M206 122C196 146 200 170 210 184"), Phare = G("M42 151C58 144 80 141 98 142C92 152 84 156 72 157C60 158 50 160 41 163Z"), Feu = G("M586 127C600 134 606 148 606 162L584 156C582 144 582 134 586 127Z"), Retro = G("M172 105h24c7 0 11 6 11 14l-33 1c-8 0-10-15-2-15z");
    static Geometry G(string s) { var g = Geometry.Parse(s); g.Freeze(); return g; }
    readonly string forme; readonly Color p;
    public DessinVoiture(string forme, string couleur) { this.forme = F.ContainsKey(forme) ? forme : "citadine"; p = Theme.C(couleur); }
    static Color Mel(Color a, Color b, double t) => Color.FromRgb((byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
    static SolidColorBrush S(Color c, double a = 1) => new(Color.FromArgb((byte)(255 * a), c.R, c.G, c.B));
    protected override Size MeasureOverride(Size d) { var w = double.IsInfinity(d.Width) ? (double.IsInfinity(d.Height) ? 320 : d.Height * 2.56) : d.Width; return !double.IsInfinity(d.Height) && w / 2.56 > d.Height ? new Size(d.Height * 2.56, d.Height) : new Size(w, w / 2.56); }
    protected override void OnRender(DrawingContext d)
    {
        var k = Math.Min(ActualWidth / 640, ActualHeight / 250); if (k <= 0) return;
        d.PushTransform(new MatrixTransform(k, 0, 0, k, (ActualWidth - 640 * k) / 2, (ActualHeight - 250 * k) / 2));
        var (corps, vitres) = F[forme]; Pen Trait(Brush b, double e) => new(b, e) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        d.DrawEllipse(S(Colors.Black, .42), null, new Point(320, 236), 296, 9);
        d.DrawGeometry(new LinearGradientBrush([new(Mel(p, Colors.White, .42), 0), new(p, .45), new(Mel(p, Colors.Black, .12), .62), new(Mel(p, Colors.Black, .5), 1)], new Point(0, 0), new Point(0, 1)), null, corps);
        d.PushClip(corps); d.DrawRectangle(S(Colors.Black, .2), null, new Rect(20, 172, 600, 34)); d.DrawGeometry(null, Trait(S(Colors.White, .55), 5), Reflet); d.Pop();
        var verre = new LinearGradientBrush([new(Theme.C("#6F8BA8"), 0), new(Theme.C("#1B2A3C"), .35), new(Theme.C("#0B121C"), .6), new(Theme.C("#2D4258"), .78), new(Theme.C("#0E1622"), 1)], new Point(0, 0), new Point(1, 1));
        foreach (var v in vitres) d.DrawGeometry(verre, Trait(S(Theme.C("#05080D")), 4), v);
        d.DrawGeometry(S(Theme.C("#0A0D12"), .75), null, Seuil); d.DrawGeometry(null, Trait(S(Colors.Black, .32), 1.6), Joints); d.DrawGeometry(S(Mel(p, Colors.Black, .2)), null, Retro);
        foreach (var x in new[] { 292.0, 410 }) d.DrawLine(Trait(S(Mel(p, Colors.White, .6)), 5), new Point(x, 134), new Point(x + 24, 134));
        d.DrawGeometry(S(Theme.C("#FFF6D0")), null, Phare); d.DrawGeometry(S(Theme.C("#FF3B30")), null, Feu);
        foreach (var x in new[] { 150.0, 495 })
        {
            var o = new Point(x, 190); var jante = new LinearGradientBrush([new(Colors.White, 0), new(Theme.C("#8F9AA8"), .5), new(Theme.C("#E4E9EF"), 1)], new Point(x - 32, 158), new Point(x + 32, 222)) { MappingMode = BrushMappingMode.Absolute };
            d.DrawEllipse(S(Theme.C("#0A0D12")), null, o, 47, 47); d.DrawEllipse(S(Theme.C("#1A2029")), null, o, 33, 33);
            for (var i = 0; i < 5; i++) { var a = i * 2 * Math.PI / 5 - Math.PI / 2; d.DrawLine(Trait(jante, 9), o, new Point(x + 29 * Math.Cos(a), 190 + 29 * Math.Sin(a))); }
            d.DrawEllipse(null, new Pen(jante, 5), o, 32, 32); d.DrawEllipse(S(Theme.C("#E8EDF3")), null, o, 9, 9); d.DrawEllipse(S(Theme.C("#5A6572")), null, o, 4, 4);
        }
        d.Pop();
    }
}

/// <summary>Photo du serveur, avec le dessin de la voiture en attendant ou à défaut.</summary>
public class Photographie : Border
{
    public Photographie(string? chemin, FrameworkElement? defaut, double rayon, string seau = "voitures")
    {
        Child = defaut; CornerRadius = new CornerRadius(rayon); if (chemin != null) _ = Charger(seau, chemin);
    }
    async Task Charger(string seau, string chemin)
    {
        if (await M.Api.Image(seau, chemin) is not { } i) return;
        Child = null; Background = new ImageBrush(i) { Stretch = Stretch.UniformToFill }; Opacity = 0; this.Vers(OpacityProperty, 1, .35);
    }
    public static FrameworkElement De(Voiture v, double largeur, double hauteur, double rayon = 16) => new Photographie(v.PhotoPrincipale, new DessinVoiture(v.Forme, v.Couleur) { Width = largeur, VerticalAlignment = VerticalAlignment.Center }, rayon) { Width = largeur, Height = hauteur };
}
