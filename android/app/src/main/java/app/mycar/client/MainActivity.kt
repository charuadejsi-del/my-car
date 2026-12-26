package app.mycar.client

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.SystemBarStyle
import androidx.activity.compose.BackHandler
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.spring
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.unit.dp
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LocalLifecycleOwner
import androidx.lifecycle.repeatOnLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import app.mycar.commun.*
import com.kyant.backdrop.backdrops.layerBackdrop
import com.kyant.backdrop.backdrops.rememberLayerBackdrop
import kotlinx.coroutines.delay

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContent {
            val vm: AppVM = viewModel()
            LaunchedEffect(vm.clair) {
                val s = if (vm.clair) SystemBarStyle.light(0, 0) else SystemBarStyle.dark(0)
                enableEdgeToEdge(s, s)
            }
            // Actualisation toutes les 15 secondes : une voiture ajoutée à l'agence apparaît d'elle-même.
            val cycle = LocalLifecycleOwner.current
            LaunchedEffect(cycle) { cycle.repeatOnLifecycle(Lifecycle.State.RESUMED) { while (true) { vm.rafraichir(); delay(15_000) } } }
            Racine(vm)
        }
    }
}

@Composable
fun Racine(vm: AppVM) = MyCarTheme(vm.clair) {
    val t = LocalT.current
    var derniere by remember { mutableStateOf(vm.ouverte) }
    vm.ouverte?.let { derniere = it }
    val fiche by animateFloatAsState(if (vm.ouverte != null) 1f else 0f, spring(.86f, 340f), label = "fiche")
    val lumiere = when { vm.agence == null -> Color(0xFF2F7BFF); vm.ouverte != null -> ambiance(vm.ouverte!!.couleur); vm.onglet == 1 -> vm.locations.firstOrNull()?.let { ambiance(it.couleur) } ?: Color(0xFFFF4636); vm.onglet == 2 -> Color(0xFF7A4DFF); else -> Color(0xFF2F7BFF) }
    val fond = rememberLayerBackdrop()
    Box(Modifier.fillMaxSize().background(t.fond)) {
        Box(Modifier.fillMaxSize().layerBackdrop(fond)) {
            Ambiance(lumiere)
            Box(Modifier.fillMaxSize().sousBarreEtat()) { if (vm.agence == null) EcranAgence(vm) else for (i in 0..2) {
                val a by animateFloatAsState(if (vm.onglet == i) 1f else 0f, spring(1f, 520f), label = "onglet$i")
                if (a > 0.01f) Box(Modifier.fillMaxSize().graphicsLayer {
                    alpha = a * (1f - fiche); val e = .97f + .03f * a - .04f * fiche; scaleX = e; scaleY = e
                    translationX = -fiche * size.width * .24f; translationY = (1f - a) * 26.dp.toPx()
                }) { when (i) { 0 -> EcranExplorer(vm); 1 -> EcranLocation(vm); else -> EcranProfil(vm) } }
            } }
        }
        if (vm.agence != null) {
            if (fiche > 0.005f) derniere?.let { v -> Box(Modifier.fillMaxSize().graphicsLayer { translationX = (1f - fiche) * size.width }) { EcranFiche(v, vm) } }
            BarreOnglets(fond, listOf("Explorer" to I.AUTO, "Ma location" to I.CLE, "Profil" to I.CLIENT), vm.onglet, Modifier.align(Alignment.BottomCenter).navigationBarsPadding().padding(horizontal = 18.dp, vertical = 14.dp).graphicsLayer { translationY = fiche * 180.dp.toPx() }) { vm.message = null; vm.onglet = it }
        }
        Annonce(vm.message.takeIf { !vm.feuille }) { vm.message = null }
    }
    if (vm.feuille) FeuilleDemande(vm)
    BackHandler(vm.ouverte != null && !vm.feuille) { vm.ouverte = null }
    BackHandler(vm.ouverte == null && vm.onglet != 0 && vm.agence != null) { vm.onglet = 0 }
}
