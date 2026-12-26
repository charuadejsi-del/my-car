package app.mycar.client

import android.app.Application
import android.content.Context
import android.net.Uri
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import androidx.lifecycle.AndroidViewModel
import androidx.lifecycle.viewModelScope
import kotlinx.coroutines.launch
import java.time.Instant
import java.time.LocalDate
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import java.util.Locale

val ZONE: ZoneId get() = ZoneId.systemDefault()
private val COURT = DateTimeFormatter.ofPattern("EEE d MMM", Locale.FRANCE)
private val HEURE = DateTimeFormatter.ofPattern("HH:mm")
fun LocalDate.court(): String = COURT.format(this)
fun Instant.court(): String = COURT.format(atZone(ZONE))
fun Instant.complet(): String = court() + ", " + HEURE.format(atZone(ZONE))
fun Int.da(): String = "%,d".format(Locale.US, this).replace(',', '\u00A0') + "\u00A0DA"
fun joursTxt(n: Int) = if (n > 1) "$n jours" else "$n jour"

class AppVM(app: Application) : AndroidViewModel(app) {
    val api = Api(app)
    private val reglages = app.getSharedPreferences("reglages", Context.MODE_PRIVATE)

    var clair by mutableStateOf(reglages.getBoolean("clair", false)); private set
    var onglet by mutableIntStateOf(0)
    var depart by mutableStateOf(LocalDate.now().plusDays(1)); private set
    var jours by mutableIntStateOf(4); private set
    var voitures by mutableStateOf<List<Voiture>?>(null)
    var horsLigne by mutableStateOf<String?>(null)
    var ouverte by mutableStateOf<Voiture?>(null)
    var feuille by mutableStateOf(false)
    var envoyee by mutableStateOf(false)
    var connecte by mutableStateOf(api.connecte)
    var profil by mutableStateOf(Profil())
    var profilCharge by mutableStateOf(false)
    var locations by mutableStateOf<List<MaLocation>>(emptyList())
    var demandes by mutableStateOf<List<Demande>>(emptyList())
    var occupe by mutableStateOf(false); private set
    var message by mutableStateOf<String?>(null)

    val debut: Instant get() = depart.atTime(10, 0).atZone(ZONE).toInstant()
    val fin: Instant get() = depart.plusDays(jours.toLong()).atTime(10, 0).atZone(ZONE).toInstant()

    fun changerTheme() { clair = !clair; reglages.edit().putBoolean("clair", clair).apply() }

    fun choisirDates(d: LocalDate, n: Int) {
        depart = d; jours = n.coerceIn(1, 60); voitures = null
        viewModelScope.launch { rafraichir() }
    }

    suspend fun rafraichir() {
        val d = debut; val f = fin
        try {
            val v = api.voitures(d, f)
            if (d == debut && f == fin) { voitures = v; ouverte = ouverte?.let { o -> v.find { it.id == o.id } ?: o } }
            if (api.connecte) {
                locations = api.locations()
                demandes = api.demandes(v.associate { it.id to it.nom })
                if (!profilCharge) { profil = api.profil(); profilCharge = true }
            }
            horsLigne = null
        } catch (e: ApiErreur) { horsLigne = e.message }
        connecte = api.connecte
    }

    private fun lancer(action: suspend () -> Unit) {
        if (occupe) return
        occupe = true
        viewModelScope.launch {
            try { action() } catch (e: ApiErreur) { message = e.message } finally { occupe = false; connecte = api.connecte }
        }
    }

    fun connecter(tel: String, mdp: String) = lancer { api.connecter(tel, mdp); profilCharge = false; rafraichir() }
    fun inscrire(nom: String, tel: String, mdp: String) = lancer { api.inscrire(nom, tel, mdp); profilCharge = false; rafraichir() }
    fun deconnecter() { api.deconnecter(); connecte = false; profil = Profil(); profilCharge = false; locations = emptyList(); demandes = emptyList() }

    fun ajouterDocument(quel: Int, uri: Uri) = lancer {
        val c = api.envoyerDocument(listOf("permis_recto", "permis_verso", "piece_identite")[quel], uri)
        profil = when (quel) { 0 -> profil.copy(permisRecto = c); 1 -> profil.copy(permisVerso = c); else -> profil.copy(piece = c) }
        api.enregistrerProfil(profil)
    }

    fun enregistrerProfil() = lancer { api.enregistrerProfil(profil); message = "Profil enregistré" }

    fun envoyerDemande() = lancer {
        val v = ouverte ?: return@lancer
        api.enregistrerProfil(profil)
        api.demanderLocation(v.id, debut, fin)
        envoyee = true
        Suivi.programmer(getApplication())
        rafraichir()
    }

    fun renouveler(l: MaLocation, n: Int) = lancer { api.demanderRenouvellement(l.id, n); message = "Demande envoyée à l'agence"; Suivi.programmer(getApplication()); rafraichir() }
    fun annuler(d: Demande) = lancer { api.annulerDemande(d.id); rafraichir() }

    fun fermerFeuille() { feuille = false; if (envoyee) { envoyee = false; ouverte = null; onglet = 1 } }
}
