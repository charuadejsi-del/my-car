using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MyCar;

public class ApiErreur(string m, int code = 0) : Exception(m) { public int Code => code; }

public class Photo { public Guid Id { get; set; } public string Chemin { get; set; } = ""; public int Position { get; set; } }
public class Voiture
{
    public Guid Id { get; set; } public string Marque { get; set; } = ""; public string Modele { get; set; } = ""; public int? Annee { get; set; } public string Immatriculation { get; set; } = "";
    public string Carburant { get; set; } = "Essence"; public string Boite { get; set; } = "Manuelle"; public int Places { get; set; } = 5; public string Forme { get; set; } = "citadine"; public string Couleur { get; set; } = "#2463D1";
    public int PrixJour { get; set; } public int Caution { get; set; } public int Km { get; set; } public int VidangeDernierKm { get; set; } public int VidangeIntervalle { get; set; } = 10000;
    public bool EnEntretien { get; set; } public bool Publiee { get; set; } = true; public List<Photo> PhotosVoiture { get; set; } = [];
    public string Nom => $"{Marque} {Modele}";
    public string Details => string.Join(", ", new[] { Annee?.ToString(), Carburant.ToLower(), Boite.ToLower() }.Where(x => x != null));
    public int VidangeA => VidangeDernierKm + VidangeIntervalle;
    public int VidangeReste => VidangeA - Km;
    public string? PhotoPrincipale => PhotosVoiture.OrderBy(p => p.Position).FirstOrDefault()?.Chemin;
}
public class Client
{
    public Guid? Id { get; set; } public string Nom { get; set; } = ""; public string Telephone { get; set; } = ""; public DateOnly? DateNaissance { get; set; } public string Adresse { get; set; } = "";
    public string PermisNumero { get; set; } = ""; public DateOnly? PermisDate { get; set; } public string? PermisRecto { get; set; } public string? PermisVerso { get; set; } public string? PieceIdentite { get; set; }
    public Guid? UserId { get; set; }
}
public class Location
{
    public Guid Id { get; set; } public Guid VoitureId { get; set; } public Guid ClientId { get; set; } public string Statut { get; set; } = ""; public DateTimeOffset Debut { get; set; } public DateTimeOffset FinPrevue { get; set; } public DateTimeOffset? FinReelle { get; set; }
    public int PrixJour { get; set; } public int Total { get; set; } public int Paye { get; set; } public int Caution { get; set; } public int? KmDepart { get; set; } public int? KmRetour { get; set; } public string? CarburantDepart { get; set; }
    public string RemarquesDepart { get; set; } = ""; public Client Clients { get; set; } = new();
    public bool Active => Statut is "reservee" or "en_cours";
    public DateTime D => Debut.LocalDateTime; public DateTime F => FinPrevue.LocalDateTime; public DateTime FinPourAffichage => (FinReelle ?? FinPrevue).LocalDateTime;
    public static int NbJours(DateTimeOffset d, DateTimeOffset f) => Math.Max(1, (int)Math.Ceiling((f - d).TotalDays - 1e-6));
}
public class Demande
{
    public Guid Id { get; set; } public string Type { get; set; } = ""; public Guid UserId { get; set; } public Guid VoitureId { get; set; } public DateTimeOffset Debut { get; set; } public DateTimeOffset Fin { get; set; } public int Jours { get; set; } public int Total { get; set; }
}

/// <summary>Un achat ou une dépense de la société. VidangeId : ajoutée toute seule par « Vidange faite ».</summary>
public class Depense
{
    public Guid Id { get; set; } public string Categorie { get; set; } = "autre"; public int Montant { get; set; } public DateOnly FaitLe { get; set; } public string Note { get; set; } = ""; public Guid? VoitureId { get; set; } public string? Facture { get; set; } public Guid? VidangeId { get; set; }
    public static readonly (string Cle, string Nom)[] Types = [("pieces", "Pièces"), ("reparation", "Réparation"), ("carburant", "Carburant"), ("lavage", "Lavage"), ("assurance", "Assurance"), ("loyer", "Loyer"), ("salaires", "Salaires"), ("materiel", "Matériel"), ("impots", "Impôts"), ("autre", "Autre"), ("vidange", "Vidange")];
    public static string NomDe(string cle) => Array.Find(Types, t => t.Cle == cle).Nom ?? "Autre";
}
public class Paiement
{
    public class Lien { public Client Clients { get; set; } = new(); public Voiture Voitures { get; set; } = new(); }
    public Guid Id { get; set; } public int Montant { get; set; } public DateTimeOffset RecuLe { get; set; } public Lien Locations { get; set; } = new();
}
/// <summary>Chiffres de la page « Argent », calculés par le serveur.</summary>
public class Bilan
{
    public class Mois { public long Recu { get; set; } public long Depense { get; set; } }
    public class Type { public string Categorie { get; set; } = ""; public long Montant { get; set; } }
    public class Auto { public Guid Id { get; set; } public string Nom { get; set; } = ""; public long Recu { get; set; } public long Depense { get; set; } public int JoursLoues { get; set; } public int JoursPossibles { get; set; } }
    public class Du { public Guid LocationId { get; set; } public string Client { get; set; } = ""; public string Telephone { get; set; } = ""; public string Voiture { get; set; } = ""; public int Total { get; set; } public int Paye { get; set; } public string Statut { get; set; } = ""; public DateTimeOffset Fin { get; set; } public int Reste => Total - Paye; }
    public long Aujourdhui { get; set; } public long SeptJours { get; set; } public long CeMois { get; set; } public long CetteAnnee { get; set; } public long Recu { get; set; } public long Depense { get; set; } public long ARecevoir { get; set; } public long Reservations { get; set; } public long Cautions { get; set; }
    public List<Mois> ParMois { get; set; } = []; public List<Type> Categories { get; set; } = []; public List<Auto> Voitures { get; set; } = []; public List<Du> Dus { get; set; } = [];
}

public class Abonnement
{
    public Guid Id { get; set; } public string Code { get; set; } = ""; public string Nom { get; set; } = ""; public string GerantNom { get; set; } = ""; public string Type { get; set; } = "demo"; public DateTimeOffset Fin { get; set; } public bool Bloquee { get; set; } public bool Actif { get; set; }
    public int Reste => Math.Max(0, (int)Math.Ceiling((Fin - DateTimeOffset.Now).TotalDays));
    public string Phrase => Bloquee ? "Accès bloqué" : !Actif ? "Abonnement terminé" : (Type == "demo" ? "Démo, " : "Abonnement, ") + (Reste > 1 ? $"{Reste} jours restants" : Reste == 1 && Fin.LocalDateTime.Date > DateTime.Today ? "1 jour restant" : $"se termine à {Fin.LocalDateTime:HH:mm}");
}

/// <summary>Accès au serveur Supabase. La session est chiffrée pour l'utilisateur Windows courant.</summary>
public class Api
{
    const string Url = "https://wrjaipsrnjifoiutkfzc.supabase.co", Cle = "sb_publishable_yenSceMpPonKuNzdcqYThQ_AarB15kC"; // clé publique
    public static readonly JsonSerializerOptions J = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
    static readonly string Dossier = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MyCar"), Fichier = Path.Combine(Dossier, "session.dat");
    readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(30) };
    readonly SemaphoreSlim verrou = new(1, 1);
    readonly Dictionary<string, BitmapSource> images = [];
    string? jeton, renouveler; DateTime expire;

    public Api()
    {
        try { if (File.Exists(Fichier)) renouveler = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(Fichier), null, DataProtectionScope.CurrentUser)); } catch (Exception e) when (e is CryptographicException or IOException) { }
    }
#if DEMO
    public bool Connecte => Environment.GetEnvironmentVariable("MYCAR_VUE") != "connexion";
#else
    public bool Connecte => renouveler != null;
#endif

    static string Identifiant(string tel)
    {
        var n = new string(tel.Where(char.IsAsciiDigit).ToArray());
        n = n.StartsWith("00") ? n[2..] : n.StartsWith('0') ? "213" + n[1..] : n;
        return n.Length is >= 10 and <= 15 ? n + "@mycar.invalid" : throw new ApiErreur("Numéro de téléphone invalide");
    }

    async Task<byte[]> Brut(HttpMethod m, string chemin, HttpContent? corps, string? auth, params (string, string)[] entetes)
    {
        using var r = new HttpRequestMessage(m, Url + chemin) { Content = corps };
        r.Headers.Add("apikey", Cle);
        if (auth != null) r.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth);
        foreach (var (k, v) in entetes) r.Headers.TryAddWithoutValidation(k, v);
        try
        {
            using var rep = await http.SendAsync(r); var o = await rep.Content.ReadAsByteArrayAsync();
            if (rep.IsSuccessStatusCode) return o;
            JsonNode? n = null; try { n = JsonNode.Parse(o); } catch (JsonException) { }
            var msg = n?["error_code"]?.ToString() == "invalid_credentials" ? "Numéro ou mot de passe incorrect" : n?["message"]?.ToString() ?? n?["msg"]?.ToString() ?? "Le serveur ne répond pas, réessayez";
            if (msg.Contains("voitures_immatriculation_key")) msg = "Une voiture avec cette immatriculation existe déjà";
            throw new ApiErreur(msg, (int)rep.StatusCode);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException) { throw new ApiErreur("Pas de connexion internet"); }
    }
    static StringContent Json(object o) => new(o is JsonNode n ? n.ToJsonString() : JsonSerializer.Serialize(o, J), Encoding.UTF8, "application/json");

    void Garder(byte[] o)
    {
        var n = JsonNode.Parse(o)!; jeton = (string)n["access_token"]!; renouveler = (string)n["refresh_token"]!; expire = DateTime.UtcNow.AddSeconds((int)n["expires_in"]! - 60);
        Directory.CreateDirectory(Dossier); File.WriteAllBytes(Fichier, ProtectedData.Protect(Encoding.UTF8.GetBytes(renouveler), null, DataProtectionScope.CurrentUser));
    }
    async Task<string> Jeton()
    {
        await verrou.WaitAsync();
        try
        {
            if (renouveler == null) throw new ApiErreur("Connectez-vous", 401);
            if (jeton != null && DateTime.UtcNow < expire) return jeton;
            try { Garder(await Brut(HttpMethod.Post, "/auth/v1/token?grant_type=refresh_token", Json(new { refresh_token = renouveler }), null)); }
            catch (ApiErreur e) when (e.Code is >= 400 and <= 403) { Deconnecter(); throw new ApiErreur("Reconnectez-vous", 401); }
            return jeton!;
        }
        finally { verrou.Release(); }
    }
    public void Deconnecter() { jeton = renouveler = null; try { File.Delete(Fichier); } catch (IOException) { } }

    public async Task Connecter(string tel, string mdp)
    {
        Garder(await Brut(HttpMethod.Post, "/auth/v1/token?grant_type=password", Json(new { email = Identifiant(tel), password = mdp }), null));
        if ((await Lire<List<JsonObject>>("gerants?select=user_id")).Count == 0) { Deconnecter(); throw new ApiErreur("Ce compte n'a pas accès au logiciel. Utilisez une clé d'activation."); }
    }
    /// <summary>Première page : le numéro et la clé donnée par le fournisseur. Renvoie le type et la durée.</summary>
    public async Task<(string Type, int Jours)> VerifierCle(string tel, string cle)
    {
        _ = Identifiant(tel); var n = JsonNode.Parse(await Brut(HttpMethod.Post, "/functions/v1/compte", Json(new { action = "verifier_cle", telephone = tel, cle }), null))!; return ((string)n["type"]!, (int)n["jours"]!);
    }
    /// <summary>Deuxième page : crée la société et consomme la clé.</summary>
    public async Task Activer(string tel, string cle, string nom, string societe, string email, string mdp)
    {
        await Brut(HttpMethod.Post, "/functions/v1/compte", Json(new { action = "activer", telephone = tel, cle, nom, societe, email, mot_de_passe = mdp }), null); await Connecter(tel, mdp);
    }

    public async Task<T> Lire<T>(string requete) => JsonSerializer.Deserialize<T>(await Brut(HttpMethod.Get, "/rest/v1/" + requete, null, await Jeton()), J)!;
    public async Task<string> Rpc(string nom, object args) => Encoding.UTF8.GetString(await Brut(HttpMethod.Post, "/rest/v1/rpc/" + nom, Json(args), await Jeton())).Trim('"', '\n');
    public async Task<string> Ecrire(HttpMethod m, string requete, object? o) => Encoding.UTF8.GetString(await Brut(m, "/rest/v1/" + requete, o == null ? null : Json(o), await Jeton(), ("Prefer", "return=representation")));

    /// <summary>Redresse, réduit à 1600 px et envoie une photo en JPEG.</summary>
    public async Task EnvoyerImage(string seau, string chemin, string fichier)
    {
        byte[] o;
        try
        {
            var f = BitmapFrame.Create(new Uri(fichier), BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.OnLoad);
            BitmapSource s = f; double angle = 0;
            try { angle = (f.Metadata as BitmapMetadata)?.GetQuery("/app1/ifd/{ushort=274}") switch { (ushort)3 => 180, (ushort)6 => 90, (ushort)8 => 270, _ => 0 }; } catch (Exception e) when (e is NotSupportedException or InvalidOperationException or ArgumentException) { }
            var k = Math.Min(1.0, 1600.0 / Math.Max(f.PixelWidth, f.PixelHeight));
            if (k < 1) s = new TransformedBitmap(s, new ScaleTransform(k, k));
            if (angle != 0) s = new TransformedBitmap(s, new RotateTransform(angle));
            var enc = new JpegBitmapEncoder { QualityLevel = 85 }; enc.Frames.Add(BitmapFrame.Create(s)); using var ms = new MemoryStream(); enc.Save(ms); o = ms.ToArray();
        }
        catch (Exception e) when (e is NotSupportedException or IOException or FileFormatException or System.Runtime.InteropServices.COMException) { throw new ApiErreur("Cette image ne peut pas être lue. Choisissez un fichier JPG ou PNG."); }
        var c = new ByteArrayContent(o); c.Headers.ContentType = new("image/jpeg");
        await Brut(HttpMethod.Post, $"/storage/v1/object/{seau}/{chemin}", c, await Jeton(), ("x-upsert", "true"));
    }
    public async Task SupprimerImage(string seau, string chemin) => await Brut(HttpMethod.Delete, $"/storage/v1/object/{seau}/{chemin}", null, await Jeton());

    public async Task<BitmapSource?> Image(string seau, string chemin)
    {
        if (images.TryGetValue(seau + chemin, out var b)) return b;
        try
        {
            var o = seau == "voitures" ? await Brut(HttpMethod.Get, "/storage/v1/object/public/voitures/" + chemin, null, null) : await Brut(HttpMethod.Get, $"/storage/v1/object/authenticated/{seau}/{chemin}", null, await Jeton());
            var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.StreamSource = new MemoryStream(o); i.EndInit(); i.Freeze();
            return images[seau + chemin] = i;
        }
        catch (Exception e) when (e is ApiErreur or NotSupportedException or FileFormatException) { return null; }
    }
}

/// <summary>Données de l'agence gardées en mémoire et rafraîchies toutes les 20 secondes.</summary>
public static class M
{
    public static readonly Api Api = new();
    public static List<Voiture> Voitures = []; public static List<Location> Locations = []; public static List<Client> Clients = []; public static List<Demande> Demandes = []; public static Dictionary<Guid, Client> Profils = [];

    public static Abonnement Abo = new() { Actif = true };
    public static string Dossier => Abo.Id.ToString();

    public static async Task Charger()
    {
#if DEMO
        Demo.Remplir(); await Task.CompletedTask;
#else
        Abo = JsonSerializer.Deserialize<List<Abonnement>>(await Api.Rpc("mon_abonnement", new { }), Api.J)!.FirstOrDefault() ?? throw new ApiErreur("Société introuvable");
        if (Abo.Bloquee) { (Voitures, Locations, Clients, Demandes) = ([], [], [], []); return; }
        var v = Api.Lire<List<Voiture>>("voitures?select=*,photos_voiture(id,chemin,position)&archivee=eq.false&order=created_at");
        var l = Api.Lire<List<Location>>("locations?select=*,clients(*)&order=debut.desc&limit=1000");
        var c = Api.Lire<List<Client>>("clients?select=*&order=nom");
        var d = Api.Lire<List<Demande>>("demandes?select=*&statut=eq.en_attente&order=created_at");
        await Task.WhenAll(v, l, c, d);
        if (d.Result.Count > 0) Profils = (await Api.Lire<List<Client>>($"profils?select=*&user_id=in.({string.Join(',', d.Result.Select(x => x.UserId).Distinct())})")).ToDictionary(x => x.UserId!.Value);
        (Voitures, Locations, Clients, Demandes) = (v.Result, l.Result, c.Result, d.Result);
#endif
    }
    public static Voiture? V(Guid id) => Voitures.Find(v => v.Id == id);
    public static Location? EnCours(Voiture v) => Locations.Find(l => l.VoitureId == v.Id && l.Statut == "en_cours");
    public static Location? Prochaine(Voiture v) => Locations.Where(l => l.VoitureId == v.Id && l.Statut == "reservee").MinBy(l => l.Debut);
    public static bool Libre(Voiture v, DateTimeOffset d, DateTimeOffset f, Guid? sauf = null) => !Locations.Any(l => l.VoitureId == v.Id && l.Active && l.Id != sauf && l.Debut < f && (l.Statut == "en_cours" && l.FinPrevue < DateTimeOffset.Now ? DateTimeOffset.Now : l.FinPrevue) > d);
    /// <summary>Statut affiché et clé de sa couleur.</summary>
    public static (string Nom, string Teinte, string Note) Statut(Voiture v)
    {
        if (EnCours(v) is { } l) return l.F < DateTime.Now ? ("En retard", "Alerte", $"Attendue depuis {l.F:dddd d MMM à HH:mm}") : ("Louée", "Bleu", $"Retour {l.F:dddd d MMMM à HH:mm}");
        if (v.EnEntretien) return ("Entretien", "Attente", "Masquée dans l'application");
        var r = Prochaine(v);
        if (r != null && r.D.Date <= DateTime.Today) return ("Réservée", "Violet", $"Départ {r.D:dddd à HH:mm}");
        return ("Disponible", "Ok", r != null ? $"Libre jusqu'au {r.D:d MMMM}" : "Libre maintenant");
    }
}
