package app.mycar.commun

import android.content.Context
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import org.json.JSONArray
import org.json.JSONObject
import java.io.IOException
import java.net.HttpURLConnection
import java.net.URL
import java.time.Instant
import java.time.LocalDate
import java.time.OffsetDateTime
import java.util.Base64

class ApiErreur(message: String, val code: Int = 0) : Exception(message)

fun JSONObject.txt(k: String): String? = if (isNull(k)) null else optString(k)
fun JSONObject.inst(k: String): Instant? = txt(k)?.let { OffsetDateTime.parse(it).toInstant() }
fun JSONObject.jour(k: String): LocalDate? = txt(k)?.let(LocalDate::parse)
fun JSONObject.liste(k: String): List<String> = optJSONArray(k)?.let { a -> List(a.length()) { a.getString(it) } } ?: emptyList()
fun <T> JSONArray.objets(f: (JSONObject) -> T): List<T> = List(length()) { f(getJSONObject(it)) }

/** Accès au serveur Supabase et session, partagés par les applications MY CAR. */
open class Serveur(protected val ctx: Context) {
    private val prefs = ctx.getSharedPreferences("session", Context.MODE_PRIVATE)
    private val verrou = Mutex()
    private val memoire = ctx.getSharedPreferences("dernier_compte", Context.MODE_PRIVATE)
    val connecte get() = prefs.contains("refresh")
    val userId get() = prefs.getString("user", "")!!
    /** Dernier compte ouvert sur ce téléphone. Il survit à la déconnexion pour ne pas être retapé. */
    val dernierCompte: String? get() = memoire.getString("id", null)
    private fun retenir(jeton: String?) = runCatching { JSONObject(String(Base64.getUrlDecoder().decode(jeton!!.split('.')[1]))).txt("email") }.getOrNull()?.let { memoire.edit().putString("id", it).apply() }

    protected fun brut(methode: String, chemin: String, corps: ByteArray?, type: String, jeton: String?, entetes: Map<String, String> = emptyMap()): String {
        try {
            val c = URL(ADRESSE + chemin).openConnection() as HttpURLConnection
            c.requestMethod = methode; c.connectTimeout = 12000; c.readTimeout = 25000
            c.setRequestProperty("apikey", CLE_PUBLIQUE)
            jeton?.let { c.setRequestProperty("Authorization", "Bearer $it") }
            entetes.forEach(c::setRequestProperty)
            if (corps != null) { c.doOutput = true; c.setRequestProperty("Content-Type", type); c.outputStream.use { it.write(corps) } }
            val code = c.responseCode
            val texte = (if (code < 400) c.inputStream else c.errorStream)?.bufferedReader()?.use { it.readText() }.orEmpty()
            if (code >= 400) {
                val o = runCatching { JSONObject(texte) }.getOrNull()
                val m = o?.let { it.txt("message") ?: it.txt("msg") ?: it.txt("error_description") }
                throw ApiErreur(if (o?.txt("error_code") == "invalid_credentials") "Identifiant ou mot de passe incorrect" else m ?: "Le serveur ne répond pas, réessayez", code)
            }
            return texte
        } catch (e: IOException) { throw ApiErreur("Pas de connexion internet") }
    }
    protected fun public(chemin: String, o: JSONObject) = brut("POST", chemin, o.toString().toByteArray(), "application/json", null)

    private fun garder(o: JSONObject) { retenir(o.getString("access_token")); prefs.edit()
        .putString("jeton", o.getString("access_token")).putString("refresh", o.getString("refresh_token"))
        .putLong("expire", System.currentTimeMillis() + (o.getLong("expires_in") - 60) * 1000)
        .putString("user", o.getJSONObject("user").getString("id")).apply() }

    protected suspend fun jeton(): String? = verrou.withLock {
        val r = prefs.getString("refresh", null) ?: return null
        if (System.currentTimeMillis() < prefs.getLong("expire", 0)) return prefs.getString("jeton", null)
        try { garder(JSONObject(public("/auth/v1/token?grant_type=refresh_token", JSONObject().put("refresh_token", r)))) }
        catch (e: ApiErreur) {
            if (e.code in 400..403) { deconnecter(); throw ApiErreur("Reconnectez-vous") }
            throw e
        }
        prefs.getString("jeton", null)
    }

    protected suspend fun appel(methode: String, chemin: String, corps: ByteArray? = null, type: String = "application/json", entetes: Map<String, String> = emptyMap()) =
        withContext(Dispatchers.IO) { brut(methode, chemin, corps, type, jeton(), entetes) }
    protected suspend fun rpc(nom: String, o: JSONObject = JSONObject()) = appel("POST", "/rest/v1/rpc/$nom", o.toString().toByteArray())

    protected suspend fun ouvrirSession(email: String, mdp: String) = withContext(Dispatchers.IO) { garder(JSONObject(public("/auth/v1/token?grant_type=password", JSONObject().put("email", email).put("password", mdp)))) }
    fun deconnecter() { retenir(prefs.getString("jeton", null)); prefs.edit().clear().apply() }

    companion object {
        const val ADRESSE = "https://wrjaipsrnjifoiutkfzc.supabase.co"
        /** Clé publique : la sécurité est assurée par les règles d'accès de la base. */
        const val CLE_PUBLIQUE = "sb_publishable_yenSceMpPonKuNzdcqYThQ_AarB15kC"
    }
}
