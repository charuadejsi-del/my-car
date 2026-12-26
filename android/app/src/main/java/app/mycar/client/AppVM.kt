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
import app.mycar.commun.*
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.launch
import java.time.Instant
import java.time.LocalDate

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
    var agence by mutableStateOf(api.agence)
    var feuille by mutableStateOf(false)
    var envoyee by mutableStateOf(false)
    var connecte by mutableStateOf(api.connecte)
    var profil by mutableStateOf(Profil())
    /** Vrai quand les informations du serveur sont arrivées : avant, rien n'est affiché ni enregistré. */
    var profilCharge by mutableStateOf(false)
    var profilErreur by mutableStateOf<String?>(null)
    var numero by mutableStateOf(api.dernierNumero)
    var compteExiste by mutableStateOf(false)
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

    fun choisirAgence(code: String) = lancer { api.choisirAgence(code); agence = api.agence; voitures = null; ouverte = null; onglet = 0; rafraichir() }
    fun changerAgence() { api.oublierAgence(); agence = null; voitures = null; locations = emptyList(); demandes = emptyList() }

    private suspend fun chargerProfil() {
        if (profilCharge || !api.connecte) return
        val qui = api.userId
        try {
            val p = api.profil()
            if (qui == api.userId && !profilCharge) { profil = p.copy(telephone = p.telephone.ifBlank { api.dernierNumero.orEmpty() }); profilCharge = true; profilErreur = null }
        } catch (e: ApiErreur) { profilErreur = e.message }
    }
    fun rechargerProfil() = lancer { profilErreur = null; chargerProfil() }

    suspend fun rafraichir() = coroutineScope { launch { chargerProfil() }; catalogue() }

    /** Numéro de la dernière lecture : une réponse lente ne remplace jamais une réponse plus récente. */
    private var lecture = 0
    private suspend fun catalogue() {
        if (api.agence == null) return
        val d = debut; val f = fin; val n = ++lecture
        try {
            val v = api.voitures(d, f)
            if (api.agence == null || n != lecture) return
            if (d == debut && f == fin) { voitures = v; ouverte = ouverte?.let { o -> v.find { it.id == o.id } ?: o } }
            if (api.connecte) {
                val l = api.locations(); val q = api.demandes(v.associate { it.id to it.nom })
                if (n != lecture) return
                locations = l; demandes = q
            }
            horsLigne = null
        } catch (e: ApiErreur) { horsLigne = e.message }
        connecte = api.connecte
    }

    private fun lancer(action: suspend () -> Unit) {
        if (occupe) return
        occupe = true
        viewModelScope.launch {
            try { action() } catch (e: ApiErreur) { message = e.message } finally { occupe = false; connecte = api.connecte; numero = api.dernierNumero }
        }
    }

    private fun viderCompte() { lecture++; profil = Profil(); profilCharge = false; profilErreur = null; locations = emptyList(); demandes = emptyList() }
    private suspend fun ouvrir(tel: String, mdp: String) {
        api.connecter(tel, mdp); viderCompte(); rafraichir()
        if (profilCharge && profil.nom.isNotBlank() && !feuille) message = "Bonjour ${profil.nom.trim()}, vos informations sont là"
    }
    fun connecter(tel: String, mdp: String) = lancer { ouvrir(tel, mdp) }
    fun inscrire(nom: String, tel: String, mdp: String) = lancer {
        try { api.inscrire(nom, tel, mdp); viderCompte(); rafraichir() }
        catch (e: ApiErreur) {
            if (e.code != 409) throw e
            // Le client a déjà un compte : on l'ouvre s'il a tapé le bon mot de passe, sinon on l'envoie vers « Me connecter ».
            try { ouvrir(tel, mdp) } catch (refus: ApiErreur) { if (refus.code != 400) throw refus; compteExiste = true; throw ApiErreur("Vous avez déjà un compte avec ce numéro. Entrez son mot de passe.") }
        }
    }
    fun deconnecter() { api.deconnecter(); connecte = false; numero = api.dernierNumero; viderCompte() }
    private fun exigerProfil() { if (!profilCharge) throw ApiErreur("Vos informations ne sont pas encore chargées. Vérifiez votre connexion puis réessayez.") }

    fun ajouterDocument(quel: Int, uri: Uri) = lancer {
        exigerProfil()
        val c = api.envoyerDocument(listOf("permis_recto", "permis_verso", "piece_identite")[quel], uri)
        profil = when (quel) { 0 -> profil.copy(permisRecto = c); 1 -> profil.copy(permisVerso = c); else -> profil.copy(piece = c) }
        api.enregistrerProfil(profil)
    }

    fun enregistrerProfil() = lancer { exigerProfil(); api.enregistrerProfil(profil); message = "Profil enregistré" }

    fun envoyerDemande() = lancer {
        val v = ouverte ?: return@lancer
        exigerProfil()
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
