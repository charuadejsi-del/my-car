package app.mycar.client

import android.content.Context
import android.graphics.Bitmap
import android.graphics.ImageDecoder
import android.net.Uri
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import org.json.JSONArray
import org.json.JSONObject
import java.io.ByteArrayOutputStream
import java.io.IOException
import java.net.HttpURLConnection
import java.net.URL
import java.nio.ByteBuffer
import java.time.Instant
import java.time.LocalDate
import java.time.OffsetDateTime

class ApiErreur(message: String, val code: Int = 0) : Exception(message)

data class Voiture(
    val id: String, val marque: String, val modele: String, val annee: Int?, val carburant: String, val boite: String, val places: Int,
    val forme: String, val couleur: String, val prixJour: Int, val caution: Int, val photos: List<String>,
    val jours: Int, val total: Int, val libre: Boolean, val prochaine: Instant?, val nouvelle: Boolean,
) {
    val nom get() = "$marque $modele"
    val details get() = listOfNotNull(annee?.toString(), carburant.lowercase(), boite.lowercase()).joinToString(", ")
}

data class MaLocation(
    val id: String, val enCours: Boolean, val debut: Instant, val fin: Instant, val prixJour: Int, val total: Int, val paye: Int,
    val marque: String, val modele: String, val immatriculation: String, val forme: String, val couleur: String, val photos: List<String>,
    val prochaine: Instant?, val renouvellementEnAttente: Boolean,
)

data class Demande(val id: String, val renouvellement: Boolean, val statut: String, val voiture: String, val debut: Instant, val fin: Instant, val total: Int, val reponse: String, val traitee: Boolean)

data class Profil(
    val nom: String = "", val telephone: String = "", val naissance: LocalDate? = null, val adresse: String = "", val permis: String = "", val permisLe: LocalDate? = null,
    val permisRecto: String? = null, val permisVerso: String? = null, val piece: String? = null,
) { val complet get() = nom.isNotBlank() && telephone.isNotBlank() && permis.isNotBlank() }

private fun JSONObject.txt(k: String): String? = if (isNull(k)) null else optString(k)
private fun JSONObject.inst(k: String): Instant? = txt(k)?.let { OffsetDateTime.parse(it).toInstant() }
private fun JSONObject.jour(k: String): LocalDate? = txt(k)?.let(LocalDate::parse)
private fun JSONObject.liste(k: String): List<String> = optJSONArray(k)?.let { a -> List(a.length()) { a.getString(it) } } ?: emptyList()
private fun <T> JSONArray.objets(f: (JSONObject) -> T): List<T> = List(length()) { f(getJSONObject(it)) }

class Api(private val ctx: Context) {
    private val prefs = ctx.getSharedPreferences("session", Context.MODE_PRIVATE)
    private val verrou = Mutex()
    val connecte get() = prefs.contains("refresh")
    private val userId get() = prefs.getString("user", "")!!

    /** Même règle que la fonction serveur « compte » : 0555 12 34 56 devient 213555123456. */
    private fun identifiant(tel: String): String {
        var n = tel.filter(Char::isDigit)
        if (n.startsWith("00")) n = n.drop(2) else if (n.startsWith("0")) n = "213" + n.drop(1)
        if (n.length !in 10..15) throw ApiErreur("Numéro de téléphone invalide")
        return "$n@mycar.invalid"
    }

    private fun brut(methode: String, chemin: String, corps: ByteArray?, type: String, jeton: String?, entetes: Map<String, String> = emptyMap()): String {
        try {
            val c = URL(BuildConfig.URL + chemin).openConnection() as HttpURLConnection
            c.requestMethod = methode; c.connectTimeout = 12000; c.readTimeout = 25000
            c.setRequestProperty("apikey", BuildConfig.CLE)
            jeton?.let { c.setRequestProperty("Authorization", "Bearer $it") }
            entetes.forEach(c::setRequestProperty)
            if (corps != null) { c.doOutput = true; c.setRequestProperty("Content-Type", type); c.outputStream.use { it.write(corps) } }
            val code = c.responseCode
            val texte = (if (code < 400) c.inputStream else c.errorStream)?.bufferedReader()?.use { it.readText() }.orEmpty()
            if (code >= 400) {
                val o = runCatching { JSONObject(texte) }.getOrNull()
                val m = o?.let { it.txt("message") ?: it.txt("msg") ?: it.txt("error_description") }
                throw ApiErreur(if (o?.txt("error_code") == "invalid_credentials") "Numéro ou mot de passe incorrect" else m ?: "Le serveur ne répond pas, réessayez", code)
            }
            return texte
        } catch (e: IOException) { throw ApiErreur("Pas de connexion internet") }
    }

    private fun garder(o: JSONObject) = prefs.edit()
        .putString("jeton", o.getString("access_token")).putString("refresh", o.getString("refresh_token"))
        .putLong("expire", System.currentTimeMillis() + (o.getLong("expires_in") - 60) * 1000)
        .putString("user", o.getJSONObject("user").getString("id")).apply()

    private suspend fun jeton(): String? = verrou.withLock {
        val r = prefs.getString("refresh", null) ?: return null
        if (System.currentTimeMillis() < prefs.getLong("expire", 0)) return prefs.getString("jeton", null)
        try {
            garder(JSONObject(brut("POST", "/auth/v1/token?grant_type=refresh_token", JSONObject().put("refresh_token", r).toString().toByteArray(), "application/json", null)))
        } catch (e: ApiErreur) {
            if (e.code in 400..403) { deconnecter(); throw ApiErreur("Reconnectez-vous") }
            throw e
        }
        prefs.getString("jeton", null)
    }

    private suspend fun appel(methode: String, chemin: String, corps: ByteArray? = null, type: String = "application/json", entetes: Map<String, String> = emptyMap()) =
        withContext(Dispatchers.IO) { brut(methode, chemin, corps, type, jeton(), entetes) }

    private suspend fun rpc(nom: String, o: JSONObject = JSONObject()) = appel("POST", "/rest/v1/rpc/$nom", o.toString().toByteArray())

    suspend fun connecter(tel: String, mdp: String) = withContext(Dispatchers.IO) {
        garder(JSONObject(brut("POST", "/auth/v1/token?grant_type=password", JSONObject().put("email", identifiant(tel)).put("password", mdp).toString().toByteArray(), "application/json", null)))
    }

    suspend fun inscrire(nom: String, tel: String, mdp: String) {
        withContext(Dispatchers.IO) {
            identifiant(tel)
            brut("POST", "/functions/v1/compte", JSONObject().put("action", "client").put("nom", nom).put("telephone", tel).put("mot_de_passe", mdp).toString().toByteArray(), "application/json", null)
        }
        connecter(tel, mdp)
        enregistrerProfil(Profil(nom = nom, telephone = tel))
    }

    fun deconnecter() = prefs.edit().clear().apply()

    suspend fun voitures(debut: Instant, fin: Instant) = JSONArray(rpc("voitures_libres", JSONObject().put("p_debut", debut.toString()).put("p_fin", fin.toString()))).objets { o ->
        Voiture(o.getString("id"), o.getString("marque"), o.getString("modele"), if (o.isNull("annee")) null else o.getInt("annee"), o.getString("carburant"), o.getString("boite"), o.getInt("places"),
            o.getString("forme"), o.getString("couleur"), o.getInt("prix_jour"), o.getInt("caution"), o.liste("photos"), o.getInt("jours"), o.getInt("total"), o.getBoolean("libre"), o.inst("prochaine_reservation"), o.getBoolean("nouvelle"))
    }

    suspend fun locations() = JSONArray(rpc("mes_locations")).objets { o ->
        MaLocation(o.getString("id"), o.getString("statut") == "en_cours", o.inst("debut")!!, o.inst("fin_prevue")!!, o.getInt("prix_jour"), o.getInt("total"), o.getInt("paye"), o.getString("marque"), o.getString("modele"),
            o.getString("immatriculation"), o.getString("forme"), o.getString("couleur"), o.liste("photos"), o.inst("prochaine_reservation"), o.getBoolean("renouvellement_en_attente"))
    }

    // Le nom de la voiture vient du catalogue : les clients n'ont pas accès à la table des voitures.
    suspend fun demandes(noms: Map<String, String>) = JSONArray(appel("GET", "/rest/v1/demandes?select=*&user_id=eq.$userId&order=created_at.desc&limit=20")).objets { o ->
        Demande(o.getString("id"), o.getString("type") == "renouvellement", o.getString("statut"), noms[o.getString("voiture_id")] ?: "Votre voiture", o.inst("debut")!!, o.inst("fin")!!, o.getInt("total"), o.getString("reponse"), !o.isNull("traitee_le"))
    }

    suspend fun demanderLocation(voiture: String, debut: Instant, fin: Instant) { rpc("demander_location", JSONObject().put("p_voiture", voiture).put("p_debut", debut.toString()).put("p_fin", fin.toString())) }
    suspend fun demanderRenouvellement(location: String, jours: Int) { rpc("demander_renouvellement", JSONObject().put("p_location", location).put("p_jours", jours)) }
    suspend fun annulerDemande(id: String) { rpc("annuler_demande", JSONObject().put("p_id", id)) }

    suspend fun profil(): Profil {
        val a = JSONArray(appel("GET", "/rest/v1/profils?select=*&user_id=eq.$userId"))
        val o = a.optJSONObject(0) ?: return Profil()
        return Profil(o.getString("nom"), o.getString("telephone"), o.jour("date_naissance"), o.getString("adresse"), o.getString("permis_numero"), o.jour("permis_date"), o.txt("permis_recto"), o.txt("permis_verso"), o.txt("piece_identite"))
    }

    suspend fun enregistrerProfil(p: Profil) {
        jeton() ?: throw ApiErreur("Connectez-vous d'abord")
        val o = JSONObject().put("user_id", userId).put("nom", p.nom.trim()).put("telephone", p.telephone.trim()).put("date_naissance", p.naissance?.toString() ?: JSONObject.NULL).put("adresse", p.adresse.trim())
            .put("permis_numero", p.permis.trim()).put("permis_date", p.permisLe?.toString() ?: JSONObject.NULL).put("permis_recto", p.permisRecto ?: JSONObject.NULL).put("permis_verso", p.permisVerso ?: JSONObject.NULL)
            .put("piece_identite", p.piece ?: JSONObject.NULL).put("updated_at", Instant.now().toString())
        appel("POST", "/rest/v1/profils?on_conflict=user_id", o.toString().toByteArray(), entetes = mapOf("Prefer" to "resolution=merge-duplicates"))
    }

    /** Réduit la photo (1600 px au maximum) puis l'envoie dans le dossier privé du client. */
    suspend fun envoyerDocument(nom: String, uri: Uri): String {
        val octets = withContext(Dispatchers.IO) {
            try {
                val lu = ctx.contentResolver.openInputStream(uri)?.use { it.readBytes() } ?: throw IOException()
                val image = ImageDecoder.decodeBitmap(ImageDecoder.createSource(ByteBuffer.wrap(lu))) { d, info, _ ->
                    d.allocator = ImageDecoder.ALLOCATOR_SOFTWARE
                    val grand = maxOf(info.size.width, info.size.height)
                    if (grand > 1600) d.setTargetSize(info.size.width * 1600 / grand, info.size.height * 1600 / grand)
                }
                ByteArrayOutputStream().also { image.compress(Bitmap.CompressFormat.JPEG, 82, it) }.toByteArray()
            } catch (e: Exception) { throw ApiErreur("Cette photo ne peut pas être lue") }
        }
        val chemin = "$userId/$nom.jpg"
        appel("POST", "/storage/v1/object/documents/$chemin", octets, "image/jpeg", mapOf("x-upsert" to "true"))
        return chemin
    }

    companion object { fun photo(chemin: String) = "${BuildConfig.URL}/storage/v1/object/public/voitures/$chemin" }
}
