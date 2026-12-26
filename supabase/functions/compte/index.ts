// Création des comptes MY CAR (téléphone + mot de passe, sans SMS).
// - action "client" : compte d'un client de l'application Android
// - action "gerant" : premier compte de l'agence, protégé par un code d'installation à usage unique
import { createClient } from "jsr:@supabase/supabase-js@2";

const db = createClient(Deno.env.get("SUPABASE_URL")!, Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!, {
  auth: { persistSession: false, autoRefreshToken: false },
});
const json = (status: number, body: unknown) =>
  new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } });

// Même règle dans les deux applications : 0555 12 34 56 -> 213555123456@mycar.invalid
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
  const action = String(b.action ?? ""), tel = String(b.telephone ?? ""), mdp = String(b.mot_de_passe ?? "");
  const nom = String(b.nom ?? "").trim().slice(0, 80), code = String(b.code ?? "").trim();

  const ip = (req.headers.get("x-forwarded-for") ?? "inconnue").split(",")[0].trim();
  const { data: permis } = await db.rpc("limiter_inscription", { p_ip: ip });
  if (permis !== true) return json(429, { message: "Trop d'essais, réessayez dans une heure" });

  const email = identifiant(tel);
  if (!email) return json(400, { message: "Numéro de téléphone invalide" });
  if (mdp.length < 8 || mdp.length > 72) return json(400, { message: "Le mot de passe doit contenir au moins 8 caractères" });
  if (action !== "client" && action !== "gerant") return json(400, { message: "Action inconnue" });
  if (action === "client" && !nom) return json(400, { message: "Indiquez votre nom" });
  if (action === "gerant") {
    const { data: ok } = await db.rpc("verifier_code_gerant", { p_code: code });
    if (ok !== true) return json(403, { message: "Code d'installation incorrect ou déjà utilisé" });
  }

  const { data, error } = await db.auth.admin.createUser({ email, password: mdp, email_confirm: true });
  if (error || !data.user) {
    const existe = error?.code === "email_exists" || /already/i.test(error?.message ?? "");
    if (!existe) console.error("createUser", error?.code, error?.message);
    return json(existe ? 409 : 500, { message: existe ? "Un compte existe déjà avec ce numéro" : "Création du compte impossible, réessayez" });
  }
  const id = data.user.id;
  if (action === "gerant") {
    const { data: ok } = await db.rpc("installer_gerant", { p_user: id, p_code: code });
    if (ok !== true) { await db.auth.admin.deleteUser(id); return json(403, { message: "Code d'installation incorrect ou déjà utilisé" }); }
  }
  return json(200, { ok: true, nom });
});
