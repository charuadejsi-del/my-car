package app.mycar.controle

import android.app.Application
import android.graphics.Bitmap
import androidx.activity.ComponentActivity
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.padding
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.asAndroidBitmap
import androidx.compose.ui.test.captureToImage
import androidx.compose.ui.test.hasScrollToIndexAction
import androidx.compose.ui.test.isRoot
import androidx.compose.ui.test.junit4.createAndroidComposeRule
import androidx.compose.ui.test.onNodeWithText
import androidx.compose.ui.test.performClick
import androidx.compose.ui.test.performTouchInput
import androidx.compose.ui.test.swipeUp
import androidx.core.graphics.Insets
import androidx.core.view.WindowInsetsCompat
import androidx.compose.ui.unit.dp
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

@RunWith(RobolectricTestRunner::class)
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@Config(sdk = [35], qualifiers = "w393dp-h852dp-xhdpi", application = Application::class)
class EcransTest {
    @get:Rule val regle = createAndroidComposeRule<ComponentActivity>()
    private lateinit var vm: ControleVM
    private fun j(n: Long) = Instant.now().plus(Duration.ofDays(n)).minusSeconds(3600)
    private fun s(id: String, nom: String, gerant: String, demo: Boolean, fin: Long, bloquee: Boolean = false) = Societe(id, "ABC23$id", nom, gerant, "0555 00 00 0$id", "contact$id@exemple.dz", demo, j(fin), bloquee, Instant.now(), j(-20), 9, 4)

    @Before fun preparer() {
        vm = ControleVM(regle.activity.application); vm.connecte = true
        vm.societes = listOf(s("1", "Exemple Location Alger", "Karim Exemple", false, 214), s("2", "Oran Auto Exemple", "Samia Exemple", true, 5), s("3", "Exemple Cars Sétif", "Nabil Exemple", false, -2), s("4", "Blida Exemple Rent", "Omar Exemple", false, 12, true))
        vm.cles = listOf(Cle("a", "7KQ4-M2XZ-9RTB-HC5W", true, 7, "Agence de Tipaza, vu au salon", null, null, false, Instant.now()), Cle("b", "PW3E-8NLA-VD6S-2JGY", false, 365, "", null, null, false, j(-1)))
        regle.mainClock.autoAdvance = false; regle.setContent { Racine(vm) }
    }
    private fun photo(nom: String) {
        val barre = WindowInsetsCompat.Builder().setInsets(WindowInsetsCompat.Type.statusBars(), Insets.of(0, 64, 0, 0)).setInsets(WindowInsetsCompat.Type.navigationBars(), Insets.of(0, 0, 0, 48)).build().toWindowInsets()!!
        repeat(3) { regle.runOnUiThread { regle.activity.window.decorView.dispatchApplyWindowInsets(barre) }; regle.mainClock.advanceTimeBy(900) }
        val b = regle.onAllNodes(isRoot())[0].captureToImage().asAndroidBitmap().copy(Bitmap.Config.ARGB_8888, true)
        val p = android.graphics.Paint().apply { color = android.graphics.Color.WHITE; textSize = 32f; isAntiAlias = true; isFakeBoldText = true }
        android.graphics.Canvas(b).apply { drawText("09:41", 60f, 44f, p); drawText("85 %", 640f, 44f, p) }
        File("build/ecrans").apply { mkdirs() }.let { File(it, "$nom.png").outputStream().use { o -> b.compress(Bitmap.CompressFormat.PNG, 100, o) } }
    }
    @Test fun societes_puis_fiche() {
        photo("1_societes"); regle.onNodeWithText("Oran Auto Exemple").performClick(); photo("2_fiche"); assertEquals("2", vm.ouverte?.id)
    }
    @Test fun rien_sous_l_heure() { regle.onNode(hasScrollToIndexAction()).performTouchInput { swipeUp(startY = 1200f, endY = 900f, durationMillis = 600) }; photo("1b_societes_defile") }
    @Test fun cles() { regle.onNodeWithText("Clés").performClick(); photo("3_cles") }
    @Test fun connexion() { vm.connecte = false; photo("4_connexion") }
}

@RunWith(RobolectricTestRunner::class)
@GraphicsMode(GraphicsMode.Mode.NATIVE)
@Config(sdk = [35], qualifiers = "w393dp-h852dp-xhdpi", application = Application::class)
class CreationTest {
    @get:Rule val regle = createAndroidComposeRule<ComponentActivity>()
    @Test fun creer_une_cle() {
        val vm = ControleVM(regle.activity.application)
        regle.setContent { MyCarTheme(false) { Column(Modifier.background(Nuit.feuille).padding(22.dp)) { FormCle(vm) } } }
        fun photo(n: String) { val b = regle.onAllNodes(isRoot())[0].captureToImage().asAndroidBitmap(); File("build/ecrans").apply { mkdirs() }.let { File(it, "$n.png").outputStream().use { o -> b.compress(Bitmap.CompressFormat.PNG, 100, o) } } }
        regle.onNodeWithText("Abonnement").performClick(); regle.onNodeWithText("1 an").performClick(); regle.waitForIdle(); regle.onNodeWithText("Créer la clé, 1 an").assertExists(); photo("5_creer")
        vm.nouvelle = Cle("a", "7KQ4-M2XZ-9RTB-HC5W", false, 365, "", null, null, false, Instant.now()); regle.waitForIdle(); photo("6_prete")
    }
}
