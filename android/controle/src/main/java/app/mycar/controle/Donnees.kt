package app.mycar.controle

import android.app.Application
import android.content.Context
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import app.mycar.commun.*
import kotlinx.coroutines.launch
import org.json.JSONArray
import org.json.JSONObject
import java.time.Duration
import java.time.Instant
import kotlin.math.ceil

enum class Etat(val nom: String) { ACTIVE("Abonnée"), DEMO("Démo"), FINIE("Terminée"), BLOQUEE("Bloquée") }

data class Societe(
    val id: String, val code: String, val nom: String, val gerant: String, val telephone: String, val email: String, val demo: Boolean, val fin: Instant,
    val bloquee: Boolean, val activite: Instant?, val inscrite: Instant, val voitures: Int, val enCours: Int,
) {
    val etat get() = when { bloquee -> Etat.BLOQUEE; fin <= Instant.now() -> Etat.FINIE; demo -> Etat.DEMO; else -> Etat.ACTIVE }
    /** Jours restants, 0 si l'abonnement est terminé. */
    val reste get() = ceil(Duration.between(Instant.now(), fin).toMinutes() / 1440.0).toInt().coerceAtLeast(0)
}
data class Cle(val id: String, val code: String, val demo: Boolean, val jours: Int, val note: String, val societe: String?, val utilisee: Instant?, val annulee: Boolean, val creee: Instant)
data class Mouvement(val type: String, val jours: Int, val parCle: Boolean, val le: Instant)

fun duree(jours: Int) = when { jours == 365 || jours == 730 -> if (jours == 365) "1 an" else "2 ans"; jours >= 30 && jours % 30 == 0 -> "${jours / 30} mois"; else -> joursTxt(jours) }

class Api(ctx: Context) : Serveur(ctx) {
    suspend fun connecter(email: String, mdp: String) {
        ouvrirSession(email.trim(), mdp)
        if (JSONArray(appel("GET", "/rest/v1/proprietaires?select=user_id")).length() == 0) { deconnecter(); throw ApiErreur("Ce compte n'est pas celui du propriétaire") }
    }
    suspend fun societes() = JSONArray(rpc("tableau_societes")).objets { o ->
        Societe(o.getString("id"), o.getString("code"), o.getString("nom"), o.getString("gerant_nom"), o.getString("telephone"), o.getString("email"), o.getString("type") == "demo", o.inst("fin")!!,
            o.getBoolean("bloquee"), o.inst("derniere_activite"), o.inst("created_at")!!, o.getInt("voitures"), o.getInt("en_cours"))
    }
    private fun lire(o: JSONObject) = Cle(o.getString("id"), o.getString("code"), o.getString("type") == "demo", o.getInt("jours"), o.getString("note"), o.txt("societe_id"), o.inst("utilisee_le"), o.getBoolean("annulee"), o.inst("creee_le")!!)
    suspend fun cles() = JSONArray(appel("GET", "/rest/v1/cles?select=*&order=creee_le.desc&limit=300")).objets(::lire)
    suspend fun mouvements(id: String) = JSONArray(appel("GET", "/rest/v1/prolongations?select=*&societe_id=eq.$id&order=le.desc&limit=50")).objets { Mouvement(it.getString("type"), it.getInt("jours"), it.getString("origine") == "cle", it.inst("le")!!) }
    suspend fun creerCle(demo: Boolean, jours: Int, note: String) = lire(JSONObject(rpc("creer_cle", JSONObject().put("p_type", if (demo) "demo" else "abonnement").put("p_jours", jours).put("p_note", note))))
    suspend fun annulerCle(id: String) { rpc("annuler_cle", JSONObject().put("p_id", id)) }
    suspend fun prolonger(id: String, demo: Boolean, jours: Int) { rpc("prolonger_societe", JSONObject().put("p_id", id).put("p_type", if (demo) "demo" else "abonnement").put("p_jours", jours)) }
    suspend fun arreter(id: String) { rpc("arreter_abonnement", JSONObject().put("p_id", id)) }
    suspend fun bloquer(id: String, oui: Boolean) { rpc("bloquer_societe", JSONObject().put("p_id", id).put("p_bloquee", oui)) }
}

class ControleVM(app: Application) : AndroidViewModel(app) {
    val api = Api(app)
    private val reglages = app.getSharedPreferences("reglages", Context.MODE_PRIVATE)
    var clair by mutableStateOf(reglages.getBoolean("clair", false)); private set
    var connecte by mutableStateOf(api.connecte)
    var onglet by mutableIntStateOf(0)
    var societes by mutableStateOf<List<Societe>?>(null)
    var cles by mutableStateOf<List<Cle>>(emptyList())
    var ouverte by mutableStateOf<Societe?>(null); private set
    var mouvements by mutableStateOf<List<Mouvement>>(emptyList())
    var creation by mutableStateOf(false)
    var nouvelle by mutableStateOf<Cle?>(null)
    var occupe by mutableStateOf(false); private set
    var message by mutableStateOf<String?>(null)
    var horsLigne by mutableStateOf<String?>(null)

    fun changerTheme() { clair = !clair; reglages.edit().putBoolean("clair", clair).apply() }

    /** Numéro de la dernière lecture : une réponse lente ne remplace jamais une réponse plus récente. */
    private var lecture = 0
    suspend fun rafraichir() {
        if (!api.connecte) { connecte = false; return }
        val n = ++lecture
        try { val s = api.societes(); val c = api.cles(); if (n != lecture) return; societes = s; cles = c; ouverte = ouverte?.let { o -> societes?.find { it.id == o.id } }; horsLigne = null } catch (e: ApiErreur) { horsLigne = e.message }
        connecte = api.connecte
    }
    private fun lancer(fait: String? = null, action: suspend () -> Unit) {
        if (occupe) return
        occupe = true
        viewModelScope.launch { try { action(); fait?.let { message = it } } catch (e: ApiErreur) { message = e.message } finally { occupe = false; connecte = api.connecte } }
    }
    fun connecter(email: String, mdp: String) = lancer { api.connecter(email, mdp); Suivi.programmer(getApplication()); rafraichir() }
    fun deconnecter() { lecture++; api.deconnecter(); connecte = false; societes = null; cles = emptyList(); ouverte = null; onglet = 0 }
    fun ouvrir(s: Societe?) { ouverte = s; mouvements = emptyList(); if (s != null) viewModelScope.launch { try { mouvements = api.mouvements(s.id) } catch (e: ApiErreur) { message = e.message } } }
    fun creerCle(demo: Boolean, jours: Int, note: String) = lancer { nouvelle = api.creerCle(demo, jours, note); rafraichir() }
    fun annulerCle(c: Cle) = lancer("Clé annulée") { api.annulerCle(c.id); rafraichir() }
    private fun surSociete(s: Societe, fait: String, action: suspend () -> Unit) = lancer(fait) { action(); rafraichir(); mouvements = api.mouvements(s.id) }
    fun prolonger(s: Societe, demo: Boolean, jours: Int) = surSociete(s, "${s.nom} : ${duree(jours)} de plus") { api.prolonger(s.id, demo, jours) }
    fun arreter(s: Societe) = surSociete(s, "Abonnement de ${s.nom} terminé") { api.arreter(s.id) }
    fun bloquer(s: Societe, oui: Boolean) = surSociete(s, if (oui) "${s.nom} est bloquée" else "${s.nom} est débloquée") { api.bloquer(s.id, oui) }
}
