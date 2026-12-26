using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;

namespace MyCar;

public partial class App : Application
{
    public static readonly string Dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MyCar");
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentCulture = CultureInfo.DefaultThreadCurrentUICulture = U.Fr;
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("fr-FR")));
        DispatcherUnhandledException += (_, x) =>
        {
            try { Directory.CreateDirectory(Dossier); File.AppendAllText(Path.Combine(Dossier, "erreurs.log"), $"{DateTime.Now:s} {x.Exception}\n\n"); } catch (IOException) { }
            x.Handled = MainWindow?.IsLoaded == true; Fenetre.Message("Une erreur est survenue, réessayez", false);
        };
        Theme.Appliquer(File.Exists(Path.Combine(Dossier, "clair")));
        (MainWindow = new Fenetre()).Show();
    }
}
