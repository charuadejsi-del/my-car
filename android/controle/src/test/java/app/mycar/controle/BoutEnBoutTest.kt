package app.mycar.controle

import android.app.Application
import androidx.test.core.app.ApplicationProvider
import app.mycar.commun.ApiErreur
import kotlinx.coroutines.delay
import kotlinx.coroutines.runBlocking
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Assume.assumeTrue
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.annotation.Config
import java.io.File

/** Le propriétaire en face du vrai logiciel de l'agence, sur le serveur. Lancé seulement si ESSAI_DOSSIER est défini. */
@RunWith(RobolectricTestRunner::class)
@Config(sdk = [35], application = Application::class)
class BoutEnBoutTest {
    @Test fun parcours_proprietaire() = runBlocking {
        val chemin = System.getenv("ESSAI_DOSSIER"); assumeTrue(chemin != null); val d = File(chemin!!)
        fun dire(s: String) = File(d, "proprietaire.log").appendText("${java.time.LocalTime.now().toString().take(8)} $s\n")
        suspend fun attendre(f: String) { for (i in 0..200) { if (File(d, f).exists()) return; delay(1000) }; error("fichier attendu : $f") }
        val api = Api(ApplicationProvider.getApplicationContext<Application>()); suspend fun a() = api.societes().first { it.nom == "Essai Location A" }
        assertTrue(runCatching { api.connecter(System.getenv("ESSAI_EMAIL")!!, "mauvais-mot-de-passe") }.exceptionOrNull() is ApiErreur)
        api.connecter(System.getenv("ESSAI_EMAIL")!!, System.getenv("ESSAI_MDP")!!); dire("OK    connexion propriétaire")
        val ka = api.creerCle(true, 3, "Essai A"); val kb = api.creerCle(false, 30, "Essai B"); File(d, "cleB").writeText(kb.code); File(d, "cleA").writeText(ka.code); dire("OK    clés démo 3 jours et abonnement 1 mois créées")
        attendre("a_activee"); a().let { assertEquals(3, it.reste); assertEquals(Etat.DEMO, it.etat); dire("OK    société vue : ${it.nom}, ${it.gerant}, ${it.email}, ${it.etat.nom} ${it.reste} jours") }
        assertTrue(api.cles().first { it.id == ka.id }.utilisee != null); assertTrue(runCatching { api.annulerCle(ka.id) }.isFailure); dire("OK    la clé A est marquée utilisée")
        attendre("parcours_fini"); api.arreter(a().id); assertEquals(Etat.FINIE, a().etat); File(d, "arrete").writeText("1"); dire("OK    abonnement arrêté")
        attendre("arret_vu"); File(d, "cleC").writeText(api.creerCle(true, 7, "").code); attendre("cle_c_utilisee"); assertEquals(7, a().reste); dire("OK    société prolongée par une nouvelle clé de 7 jours")
        api.bloquer(a().id, true); assertEquals(Etat.BLOQUEE, a().etat); File(d, "bloque").writeText("1"); attendre("blocage_vu"); api.bloquer(a().id, false); File(d, "debloque").writeText("1"); attendre("deblocage_vu"); dire("OK    blocage puis déblocage")
        api.prolonger(a().id, false, 365); a().let { assertEquals(372, it.reste); assertEquals(Etat.ACTIVE, it.etat) }; assertEquals(4, api.mouvements(a().id).size); dire("OK    prolongée d'un an depuis le téléphone"); dire("FINI")
    }
}
