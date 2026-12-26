package app.mycar.client

import android.app.Application
import android.graphics.Bitmap
import androidx.activity.ComponentActivity
import androidx.compose.ui.graphics.asAndroidBitmap
import androidx.compose.ui.test.captureToImage
import androidx.compose.ui.test.isRoot
import androidx.compose.ui.test.junit4.createAndroidComposeRule
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.performClick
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
        vm.profil = Profil(nom = "Client Exemple", telephone = "0555 00 00 07", permis = "16 0000 0000")
        regle.mainClock.autoAdvance = false
        regle.setContent { Racine(vm) }
    }

    private fun photo(nom: String) {
        repeat(3) { regle.mainClock.advanceTimeBy(900) }
        val b = regle.onAllNodes(isRoot())[0].captureToImage().asAndroidBitmap()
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
