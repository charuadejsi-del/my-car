package app.mycar.client

import android.app.Application
import android.graphics.Bitmap
import android.graphics.Canvas
import android.graphics.Color
import android.net.Uri
import androidx.test.core.app.ApplicationProvider
import kotlinx.coroutines.delay
import kotlinx.coroutines.runBlocking
import app.mycar.commun.*
import org.junit.Assert.assertEquals
import org.junit.Assert.assertTrue
import org.junit.Assume.assumeTrue
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.annotation.Config
import org.robolectric.annotation.GraphicsMode
import java.io.File
import java.time.Duration
import java.time.LocalDate

/** Parcours réel d'un client sur le serveur, en face du logiciel de l'agence. Lancé seulement si ESSAI_TEL_CLIENT est défini. */
@RunWith(RobolectricTestRunner::class)
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@Config(sdk = [35], application = Application::class)
class BoutEnBoutTest {
    private fun dire(s: String) { File(System.getenv("ESSAI_JOURNAL_CLIENT")!!).appendText("${java.time.LocalTime.now().toString().take(8)} $s\n") }

    @Test fun parcours_client() = runBlocking {
        val tel = System.getenv("ESSAI_TEL_CLIENT"); assumeTrue(tel != null)
        val ctx = ApplicationProvider.getApplicationContext<Application>(); val api = Api(ctx); val mdp = System.getenv("ESSAI_MDP")!!
        val debut = LocalDate.now().plusDays(1).atTime(10, 0).atZone(ZONE).toInstant(); val fin = debut.plus(Duration.ofDays(4))
        val code = File(System.getenv("ESSAI_DOSSIER")!!, "codeA"); for (i in 0..150) { if (code.exists()) break; delay(1000) }
        assertTrue(runCatching { api.choisirAgence("ZZZZZZ") }.isFailure); api.choisirAgence("MYCAR:" + code.readText()); dire("OK    agence trouvée par son QR : ${api.agence!!.nom}")
        var v: Voiture? = null
        for (i in 0..50) { v = api.voitures(debut, fin).firstOrNull(); if (v != null && v.photos.isNotEmpty()) break; delay(2000) }
        assertTrue(v!!.libre); assertEquals(24000, v.total); assertEquals(listOf("Essai Bout en bout"), api.voitures(debut, fin).map { it.nom }); dire("OK    seule la voiture de l'agence A est visible, photo : ${v.photos.size}")
        assertEquals(200, (java.net.URL(Api.photo(v.photos[0])).openConnection() as java.net.HttpURLConnection).responseCode); dire("OK    photo téléchargeable")
        api.inscrire("Client Mobile", tel!!, mdp); dire("OK    compte client créé")
        val refus = runCatching { api.demanderLocation(v.id, debut, fin) }.exceptionOrNull(); dire("OK    sans permis : ${refus?.message}"); assertTrue(refus is ApiErreur)
        val f = File(ctx.cacheDir, "p.jpg"); val b = Bitmap.createBitmap(2400, 1500, Bitmap.Config.ARGB_8888); Canvas(b).drawColor(Color.LTGRAY); f.outputStream().use { b.compress(Bitmap.CompressFormat.JPEG, 90, it) }
        val doc = api.envoyerDocument("permis_recto", Uri.fromFile(f)); api.enregistrerProfil(api.profil().copy(permis = "16 0000", permisRecto = doc, naissance = LocalDate.of(1993, 9, 12))); dire("OK    permis envoyé")
        api.demanderLocation(v.id, debut, fin); dire("OK    demande envoyée")
        var l: MaLocation? = null; for (i in 0..50) { l = api.locations().firstOrNull(); if (l != null) break; delay(2000) }
        assertEquals(24000, l!!.total); dire("OK    location acceptée par l'agence")
        assertTrue(api.voitures(debut, fin).none { it.libre }); dire("OK    la voiture n'est plus proposée à ces dates")
        api.demanderRenouvellement(l.id, 2); dire("OK    renouvellement demandé")
        for (i in 0..50) { l = api.locations().firstOrNull(); if (l != null && l.total == 36000) break; delay(2000) }
        assertEquals(fin.plus(Duration.ofDays(2)), l!!.fin); dire("OK    renouvellement accepté, nouveau retour ${l.fin.complet()}")
        assertEquals(listOf("acceptee", "acceptee"), api.demandes(emptyMap()).map { it.statut })
        // Déconnexion puis retour, comme sur le téléphone : tout doit revenir sans rien retaper.
        suspend fun attendre(quoi: String, ok: () -> Boolean) { for (i in 0..60) { org.robolectric.Shadows.shadowOf(android.os.Looper.getMainLooper()).idle(); if (ok()) { dire("OK    $quoi"); return }; delay(500) }; error("délai dépassé : $quoi") }
        val vm = AppVM(ctx); vm.rafraichir(); attendre("profil chargé à l'ouverture") { vm.profilCharge && vm.profil.permis == "16 0000" }
        vm.deconnecter(); assertTrue(!vm.connecte && !vm.profilCharge && vm.profil == Profil())
        val vm2 = AppVM(ctx); assertEquals("0500 00 00 12", vm2.numero); dire("OK    numéro retenu après la déconnexion : ${vm2.numero}")
        vm2.enregistrerProfil(); attendre("formulaire non chargé refusé") { vm2.message?.startsWith("Vos informations ne sont pas encore") == true }
        vm2.inscrire("Client Mobile", vm2.numero!!, "mauvais-mot-de-passe"); attendre("compte existant : renvoi vers « Me connecter »") { vm2.compteExiste && vm2.message?.startsWith("Vous avez déjà un compte") == true && !vm2.occupe }
        vm2.connecter(vm2.numero!!, mdp); attendre("reconnexion : nom, permis, naissance et photo revenus") { vm2.profilCharge && !vm2.occupe }
        assertEquals("Client Mobile", vm2.profil.nom); assertEquals("16 0000", vm2.profil.permis); assertEquals(LocalDate.of(1993, 9, 12), vm2.profil.naissance); assertEquals(doc, vm2.profil.permisRecto)
        vm2.deconnecter(); vm2.inscrire("Autre nom", vm2.numero!!, mdp); attendre("« Créer un compte » avec un compte existant : ouvert sans rien effacer") { vm2.profilCharge && !vm2.occupe }; assertEquals("Client Mobile", vm2.profil.nom); assertEquals(doc, vm2.profil.permisRecto)
        api.enregistrerProfil(Profil()); assertEquals("16 0000", api.profil().permis); assertEquals(doc, api.profil().permisRecto); dire("OK    formulaire vide : le serveur garde les informations"); dire("FINI")
    }
}
