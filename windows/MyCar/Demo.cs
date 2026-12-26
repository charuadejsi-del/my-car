#if DEMO
namespace MyCar;

/// <summary>Données d'exemple, compilées seulement avec -p:Demo=true pour contrôler l'affichage sans serveur.</summary>
static class Demo
{
    public static void Remplir()
    {
        if (M.Voitures.Count > 0) return; var a = DateTime.Today; var fini = Environment.GetEnvironmentVariable("MYCAR_ABO"); M.Abo = new Abonnement { Id = Guid.NewGuid(), Code = "K7M2QX", Nom = "Agence Exemple", Type = fini == "demo" ? "demo" : "abonnement", Fin = DateTimeOffset.Now.AddDays(fini == "fini" ? -1 : fini == "demo" ? 2.5 : 212), Actif = fini != "fini", Bloquee = fini == "bloque" };
        Voiture V(string ma, string mo, string im, string f, string c, int p, int km, int vid, bool ent = false) { var v = new Voiture { Id = Guid.NewGuid(), Marque = ma, Modele = mo, Immatriculation = im, Forme = f, Couleur = c, PrixJour = p, Km = km, VidangeDernierKm = vid - 10000, Annee = 2021, Caution = 30000, EnEntretien = ent }; M.Voitures.Add(v); return v; }
        Client C(string n, string t) { var c = new Client { Id = Guid.NewGuid(), Nom = n, Telephone = t, PermisNumero = "16 0000 0000", Adresse = "Alger", DateNaissance = new(1991, 4, 18) }; M.Clients.Add(c); return c; }
        void L(Voiture v, Client c, string s, DateTime d, DateTime f, int kd = 0, int? kr = null) => M.Locations.Add(new Location { Id = Guid.NewGuid(), VoitureId = v.Id, ClientId = c.Id!.Value, Clients = c, Statut = s, Debut = d, FinPrevue = f, FinReelle = s == "terminee" ? f : null, PrixJour = v.PrixJour, Total = v.PrixJour * Location.NbJours(d, f), Paye = s == "terminee" ? v.PrixJour * Location.NbJours(d, f) : 10000, Caution = 30000, KmDepart = s == "reservee" ? null : kd, KmRetour = kr });
        Voiture clio = V("Renault", "Clio 4", "04512 118 16", "citadine", "#C9302C", 6500, 84210, 85000), logan = V("Dacia", "Logan", "11873 120 16", "berline", "#E8EDF3", 6000, 47300, 55000), i10 = V("Hyundai", "i10", "02954 121 09", "citadine", "#2463D1", 5500, 61480, 65000), pic = V("Kia", "Picanto", "07731 122 16", "citadine", "#E7A315", 5500, 38900, 40000), golf = V("Volkswagen", "Golf 7", "15620 117 16", "citadine", "#66767F", 10000, 129640, 130000), dus = V("Dacia", "Duster", "03348 123 35", "suv", "#58724A", 9500, 22150, 30000), p208 = V("Peugeot", "208", "09017 123 16", "citadine", "#B7C2CC", 7500, 31400, 40000), dob = V("Fiat", "Doblo", "06682 124 31", "suv", "#D3D9DF", 8000, 98020, 98000, true), sym = V("Renault", "Symbol", "13405 119 16", "berline", "#37444F", 6000, 68600, 70000);
        Client k = C("Karim Exemple", "0555000007"), s = C("Samia Exemple", "0555000008"), n = C("Nabil Exemple", "0555000003"), y = C("Yacine Exemple", "0555000004"), o = C("Omar Exemple", "0555000005"), li = C("Lina Exemple", "0555000006"); li.UserId = Guid.NewGuid();
        L(clio, k, "en_cours", a.AddDays(-4).AddHours(10), a.AddDays(2).AddHours(10), 84210); L(clio, s, "terminee", a.AddDays(-12).AddHours(10), a.AddDays(-7).AddHours(10), 83090, 84210); L(clio, o, "reservee", a.AddDays(8).AddHours(10), a.AddDays(11).AddHours(10));
        L(i10, s, "en_cours", a.AddDays(-5).AddHours(10), a.AddHours(23.9), 61480); L(golf, n, "en_cours", a.AddDays(-4).AddHours(18), a.AddDays(-1).AddHours(18), 129640); L(pic, y, "reservee", a.AddHours(14), a.AddDays(4).AddHours(14)); L(dus, o, "en_cours", a.AddDays(-2).AddHours(9), a.AddDays(7).AddHours(9), 22150); L(p208, li, "reservee", a.AddDays(6).AddHours(10), a.AddDays(10).AddHours(10));
        M.Profils[li.UserId.Value] = li; M.Demandes.Add(new Demande { Id = Guid.NewGuid(), Type = "location", UserId = li.UserId.Value, VoitureId = sym.Id, Debut = a.AddDays(3).AddHours(10), Fin = a.AddDays(7).AddHours(10), Jours = 4, Total = 24000 });
    }
}
#endif
