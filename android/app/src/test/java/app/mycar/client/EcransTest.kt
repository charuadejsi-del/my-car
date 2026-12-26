package app.mycar.client

import android.app.Application
import android.graphics.Bitmap
import androidx.activity.ComponentActivity
import androidx.compose.ui.graphics.asAndroidBitmap
import androidx.compose.ui.platform.ViewRootForTest
import androidx.compose.ui.semantics.SemanticsActions
import androidx.compose.ui.test.captureToImage
import androidx.compose.ui.test.hasScrollToIndexAction
import androidx.compose.ui.test.isRoot
import androidx.compose.ui.test.junit4.createAndroidComposeRule
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.performClick
import androidx.compose.ui.test.performSemanticsAction
import androidx.compose.ui.test.performTouchInput
import androidx.compose.ui.test.swipeUp
import androidx.core.graphics.Insets
import androidx.core.view.WindowInsetsCompat
import app.mycar.commun.*
import org.junit.Assert.assertEquals
import org.junit.Before
import org.junit.Rule
import org.junit.Test
import org.junit.runner.RunWith
import org.robolectric.RobolectricTestRunner
import org.robolectric.annotation.Config
import org.robolectric.annotation.GraphicsMode
import java.io.File
import java.time.Duration
import java.time.Instant

/** Affiche chaque écran avec des données d'exemple et enregistre une image dans build/ecrans. */
@RunWith(RobolectricTestRunner::class)
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@Config(sdk = [35], qualifiers = "w393dp-h852dp-xhdpi", application = Application::class)
class EcransTest {
    @get:Rule val regle = createAndroidComposeRule<ComponentActivity>()
    private lateinit var vm: AppVM

    private fun voiture(id: String, marque: String, modele: String, forme: String, couleur: String, prix: Int, libre: Boolean = true, nouvelle: Boolean = false) =
        Voiture(id, marque, modele, 2022, "Essence", "Manuelle", 5, forme, couleur, prix, 30000, emptyList(), 4, prix * 4, libre, if (libre) null else vm.debut.plus(Duration.ofDays(2)), nouvelle)

    @Before fun preparer() {
        vm = AppVM(regle.activity.application)
        vm.agence = Agence("s", "ABC234", "Agence Exemple", "0555000001", true)
        vm.voitures = listOf(voiture("1", "Dacia", "Logan", "berline", "#E8EDF3", 6000), voiture("2", "Peugeot", "208", "citadine", "#C9302C", 7500, nouvelle = true), voiture("3", "Dacia", "Duster", "suv", "#58724A", 9500), voiture("4", "Hyundai", "i10", "citadine", "#2463D1", 5500, libre = false))
        vm.profil = Profil(nom = "Client Exemple", telephone = "0555 00 00 07", permis = "16 0000 0000"); vm.profilCharge = true
        regle.mainClock.autoAdvance = false
        regle.setContent { Racine(vm) }
    }

    private fun photo(nom: String) {
        // Barre du téléphone simulée : 32 dp en haut, comme un écran avec encoche.
        val barre = WindowInsetsCompat.Builder().setInsets(WindowInsetsCompat.Type.statusBars(), Insets.of(0, 64, 0, 0)).setInsets(WindowInsetsCompat.Type.navigationBars(), Insets.of(0, 0, 0, 48)).build().toWindowInsets()!!
        repeat(3) { regle.runOnUiThread { regle.onAllNodes(isRoot()).fetchSemanticsNodes().forEach { (it.root as ViewRootForTest).view.rootView.dispatchApplyWindowInsets(barre) } }; regle.mainClock.advanceTimeBy(900) }
        val b = regle.onAllNodes(isRoot())[0].captureToImage().asAndroidBitmap().copy(Bitmap.Config.ARGB_8888, true)
        val p = android.graphics.Paint().apply { color = if (vm.clair) android.graphics.Color.BLACK else android.graphics.Color.WHITE; textSize = 32f; isAntiAlias = true; isFakeBoldText = true }
        android.graphics.Canvas(b).apply { drawText("09:41", 60f, 44f, p); drawText("85 %", 640f, 44f, p) }
        File("build/ecrans").apply { mkdirs() }.let { File(it, "$nom.png").outputStream().use { s -> b.compress(Bitmap.CompressFormat.PNG, 100, s) } }
    }

    @Test fun explorer_puis_fiche() {
        photo("1_explorer")
        regle.onNodeWithText("Peugeot 208").performClick()
        photo("2_fiche")
        assertEquals("2", vm.ouverte?.id)
        regle.onNodeWithText("Réserver cette voiture").performClick()
        assertEquals(true, vm.feuille)
    }

    @Test fun rien_sous_l_heure() {
        regle.onNode(hasScrollToIndexAction()).performTouchInput { swipeUp(startY = 1200f, endY = 780f, durationMillis = 600) }
        photo("1b_explorer_defile")
    }

    @Test fun demande() {
        vm.connecte = true; vm.ouverte = vm.voitures!![1]; vm.feuille = true
        photo("2b_demande")
        // La feuille ouverte ne monte jamais sous l'heure et la batterie.
        val n = regle.onNodeWithText("Vos informations").fetchSemanticsNode(); println("FEUILLE racines=${regle.onAllNodes(isRoot()).fetchSemanticsNodes().size} haut=${n.positionInWindow.y} racine=${n.root!!.semanticsOwner.rootSemanticsNode.size}")
        org.junit.Assert.assertTrue(n.positionInWindow.y > 64f)
    }

    /** Après une déconnexion : numéro déjà écrit, onglet « Me connecter ». */
    @Test fun reconnexion() {
        vm.connecte = false; vm.numero = "0555 00 00 07"; vm.onglet = 2
        photo("3b_reconnexion")
        regle.onNodeWithText("0555 00 00 07").assertExists()
        regle.onNodeWithText("Nom et prénom").assertDoesNotExist()
    }

    /** Tant que les informations ne sont pas arrivées, aucun formulaire vide n'est montré. */
    @Test fun profil_non_charge() {
        vm.connecte = true; vm.profil = Profil(); vm.profilCharge = false; vm.profilErreur = "Pas de connexion internet"; vm.onglet = 2
        photo("5b_profil_non_charge")
        regle.onNodeWithText("Réessayer").assertExists()
        regle.onNodeWithText("Enregistrer").assertDoesNotExist()
    }

    @Test fun deconnexion_confirmee() {
        vm.connecte = true; vm.numero = "0555 00 00 07"; vm.onglet = 2
        photo("5c_profil")
        regle.onNodeWithText("Me déconnecter").performSemanticsAction(SemanticsActions.OnClick)
        photo("5d_se_deconnecter")
        regle.onNodeWithText("Rester").assertExists()
    }

    @Test fun agence() {
        vm.agence = null
        photo("0_agence")
    }

    @Test fun compte() {
        vm.connecte = false; vm.profil = Profil()
        regle.onNodeWithText("Profil").performClick()
        photo("3_compte")
    }

    @Test fun ma_location() {
        vm.connecte = true
        vm.locations = listOf(MaLocation("a", true, Instant.now().minus(Duration.ofDays(4)), Instant.now().plus(Duration.ofHours(47)), 6500, 39000, 20000, "Renault", "Clio 4", "04512 118 16", "citadine", "#C9302C", emptyList(), Instant.now().plus(Duration.ofDays(7)), false))
        vm.demandes = listOf(Demande("d", false, "en_attente", "Dacia Logan", vm.debut, vm.fin, 24000, "", false))
        regle.onNodeWithText("Ma location").performClick()
        photo("4_location")
    }

    @Test fun profil_clair() {
        vm.connecte = true; vm.changerTheme()
        regle.onNodeWithText("Profil").performClick()
        photo("5_profil_clair")
    }
}
