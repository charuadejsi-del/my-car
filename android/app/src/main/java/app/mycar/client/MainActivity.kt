package app.mycar.client

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.SystemBarStyle
import androidx.activity.compose.BackHandler
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.spring
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.slideInVertically
import androidx.compose.animation.slideOutVertically
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.selected
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LocalLifecycleOwner
import androidx.lifecycle.repeatOnLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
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
fun Racine(vm: AppVM) {
    val t = if (vm.clair) Jour else Nuit
    val couleurs = if (vm.clair) lightColorScheme(primary = Color(0xFF1D55C0), surface = t.feuille, surfaceContainerHigh = t.feuille, onSurface = t.encre, primaryContainer = Color(0xFFCFE0FF), onPrimaryContainer = t.encre)
    else darkColorScheme(primary = Color(0xFF8AB6FF), surface = t.feuille, surfaceContainerHigh = t.feuille, onSurface = t.encre, primaryContainer = Color(0xFF274B8F), onPrimaryContainer = t.encre)
    MaterialTheme(couleurs) {
        CompositionLocalProvider(LocalT provides t) {
            var derniere by remember { mutableStateOf(vm.ouverte) }
            vm.ouverte?.let { derniere = it }
            val fiche by animateFloatAsState(if (vm.ouverte != null) 1f else 0f, spring(.86f, 340f), label = "fiche")
            val lumiere = when { vm.ouverte != null -> ambiance(vm.ouverte!!.couleur); vm.onglet == 1 -> vm.locations.firstOrNull()?.let { ambiance(it.couleur) } ?: Color(0xFFFF4636); vm.onglet == 2 -> Color(0xFF7A4DFF); else -> Color(0xFF2F7BFF) }
            val fond = rememberLayerBackdrop()
            Box(Modifier.fillMaxSize().background(t.fond)) {
                Box(Modifier.fillMaxSize().layerBackdrop(fond)) {
                    Ambiance(lumiere)
                    for (i in 0..2) {
                        val a by animateFloatAsState(if (vm.onglet == i) 1f else 0f, spring(1f, 520f), label = "onglet$i")
                        if (a > 0.01f) Box(Modifier.fillMaxSize().graphicsLayer {
                            alpha = a * (1f - fiche); val e = .97f + .03f * a - .04f * fiche; scaleX = e; scaleY = e
                            translationX = -fiche * size.width * .24f; translationY = (1f - a) * 26.dp.toPx()
                        }) { when (i) { 0 -> EcranExplorer(vm); 1 -> EcranLocation(vm); else -> EcranProfil(vm) } }
                    }
                }
                if (fiche > 0.005f) derniere?.let { v -> Box(Modifier.fillMaxSize().graphicsLayer { translationX = (1f - fiche) * size.width }) { EcranFiche(v, vm) } }
                Row(Modifier.align(Alignment.BottomCenter).navigationBarsPadding().padding(horizontal = 18.dp, vertical = 14.dp).graphicsLayer { translationY = fiche * 180.dp.toPx() }
                    .fillMaxWidth().height(70.dp).verreFlottant(fond).goutte(3, vm.onglet, t.encre.copy(alpha = .16f), 6.dp)) {
                    listOf(Triple("Explorer", I.AUTO, 0), Triple("Ma location", I.CLE, 1), Triple("Profil", I.CLIENT, 2)).forEach { (n, i, k) ->
                        Column(Modifier.weight(1f).fillMaxHeight().touche(role = Role.Tab) { vm.message = null; vm.onglet = k }.semantics { selected = vm.onglet == k }, Arrangement.Center, Alignment.CenterHorizontally) { Icone(i, 23.dp, t.encre); T(n, taille = 11.sp, gras = 800) }
                    }
                }
                AnimatedVisibility(vm.message != null && !vm.feuille, Modifier.align(Alignment.TopCenter).statusBarsPadding().padding(12.dp), enter = slideInVertically(spring(.6f, 380f)) { -it * 2 } + fadeIn(), exit = slideOutVertically { -it * 2 } + fadeOut()) {
                    var texte by remember { mutableStateOf("") }; vm.message?.let { texte = it }
                    Box(Modifier.clip(CircleShape).background(t.bouton).padding(horizontal = 22.dp, vertical = 14.dp)) { T(texte, gras = 700, c = t.surBouton) }
                }
            }
            LaunchedEffect(vm.message) { if (vm.message != null) { delay(4500); vm.message = null } }
            if (vm.feuille) FeuilleDemande(vm)
            BackHandler(vm.ouverte != null && !vm.feuille) { vm.ouverte = null }
            BackHandler(vm.ouverte == null && vm.onglet != 0) { vm.onglet = 0 }
        }
    }
}
