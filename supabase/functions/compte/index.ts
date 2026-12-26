// Création des comptes MY CAR (téléphone + mot de passe, sans SMS).
// - "client"       : compte d'un client de l'application Android
// - "verifier_cle" : première page du logiciel de l'agence (téléphone + clé)
// - "activer"      : deuxième page (nom, société, email, mot de passe) ; la clé est consommée
import { createClient } from "jsr:@supabase/supabase-js@2";

const db = createClient(Deno.env.get("SUPABASE_URL")!, Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!, {
  auth: { persistSession: false, autoRefreshToken: false },
});
const json = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } });
const CLE_REFUSEE = "Clé d'activation incorrecte ou déjà utilisée";

// Même règle dans les applications : 0555 12 34 56 -> 213555123456@mycar.invalid
function identifiant(tel: string): string | null {
  let n = tel.replace(/\D/g, "");
  if (n.startsWith("00")) n = n.slice(2);
  else if (n.startsWith("0")) n = "213" + n.slice(1);
  return n.length >= 10 && n.length <= 15 ? `${n}@mycar.invalid` : null;
}

Deno.serve(async (req) => {
  if (req.method !== "POST") return json(405, { message: "Méthode non autorisée" });
  let b: Record<string, unknown>;
  try { b = await req.json(); } catch { return json(400, { message: "Requête invalide" }); }
  const t = (k: string, max: number) => String(b[k] ?? "").trim().slice(0, max);
  const action = t("action", 20), tel = t("telephone", 20), nom = t("nom", 80), cle = t("cle", 40), societe = t("societe", 80), courriel = t("email", 120);
  const mdp = String(b.mot_de_passe ?? "");
  if (!["client", "verifier_cle", "activer"].includes(action)) return json(400, { message: "Action inconnue" });

  const ip = (req.headers.get("x-forwarded-for") ?? "inconnue").split(",")[0].trim();
  const { data: permis } = await db.rpc("limiter_inscription", { p_ip: ip });
  if (permis !== true) return json(429, { message: "Trop d'essais, réessayez dans une heure" });

  const email = identifiant(tel);
  if (!email) return json(400, { message: "Numéro de téléphone invalide" });

  if (action !== "client") {
    const { data: k } = await db.rpc("verifier_cle", { p_cle: cle });
    if (!k?.length) return json(403, { message: CLE_REFUSEE });
    if (action === "verifier_cle") return json(200, k[0]);
    if (!nom || !societe) return json(400, { message: "Indiquez votre nom et le nom de la société" });
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/.test(courriel)) return json(400, { message: "Adresse email invalide" });
  } else if (!nom) return json(400, { message: "Indiquez votre nom" });
  if (mdp.length < 8 || mdp.length > 72) return json(400, { message: "Le mot de passe doit contenir au moins 8 caractères" });

  const { data, error } = await db.auth.admin.createUser({ email, password: mdp, email_confirm: true });
  if (error || !data.user) {
    const existe = error?.code === "email_exists" || /already/i.test(error?.message ?? "");
    if (!existe) console.error("createUser", error?.code, error?.message);
    return json(existe ? 409 : 500, { message: existe ? "Un compte existe déjà avec ce numéro" : "Création du compte impossible, réessayez" });
  }
  if (action === "activer") {
    const { data: ok, error: e } = await db.rpc("activer_societe", { p_user: data.user.id, p_cle: cle, p_nom: nom, p_societe: societe, p_telephone: tel, p_email: courriel });
    if (ok !== true) {
      if (e) console.error("activer_societe", e.message);
      await db.auth.admin.deleteUser(data.user.id);
      return json(e ? 500 : 403, { message: e ? "Activation impossible, réessayez" : CLE_REFUSEE });
    }
  }
  return json(200, { ok: true });
});
