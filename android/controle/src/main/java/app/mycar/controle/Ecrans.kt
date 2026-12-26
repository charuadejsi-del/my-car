package app.mycar.controle

import android.content.ClipData
import android.content.ClipboardManager
import android.content.Context
import android.content.Intent
import android.net.Uri
import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.SystemBarStyle
import androidx.activity.compose.BackHandler
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.animation.AnimatedContent
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.spring
import androidx.compose.foundation.background
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.AlertDialog
import androidx.compose.material3.ExperimentalMaterial3Api
import androidx.compose.material3.ModalBottomSheet
import androidx.compose.material3.TextButton
import androidx.compose.material3.rememberModalBottomSheetState
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.lifecycle.Lifecycle
import androidx.lifecycle.compose.LocalLifecycleOwner
import androidx.lifecycle.repeatOnLifecycle
import androidx.lifecycle.viewmodel.compose.viewModel
import app.mycar.commun.*
import com.kyant.backdrop.backdrops.layerBackdrop
import com.kyant.backdrop.backdrops.rememberLayerBackdrop
import kotlinx.coroutines.delay

private val VIOLET = Color(0xFF7A4DFF)

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContent {
            val vm: ControleVM = viewModel()
            LaunchedEffect(vm.clair) { val s = if (vm.clair) SystemBarStyle.light(0, 0) else SystemBarStyle.dark(0); enableEdgeToEdge(s, s) }
            val cycle = LocalLifecycleOwner.current
            LaunchedEffect(cycle) { cycle.repeatOnLifecycle(Lifecycle.State.RESUMED) { while (true) { vm.rafraichir(); delay(15_000) } } }
            Racine(vm)
        }
    }
}

@Composable
fun Racine(vm: ControleVM) = MyCarTheme(vm.clair) {
    val t = LocalT.current; var derniere by remember { mutableStateOf(vm.ouverte) }; vm.ouverte?.let { derniere = it }
    val fiche by animateFloatAsState(if (vm.ouverte != null) 1f else 0f, spring(.86f, 340f), label = "fiche")
    val lumiere = vm.ouverte?.let { if (it.etat == Etat.ACTIVE) Color(0xFF1FBF85) else if (it.etat == Etat.DEMO) Color(0xFF2F7BFF) else Color(0xFFFF4636) } ?: if (vm.onglet == 1) Color(0xFFFFA51F) else VIOLET
    val fond = rememberLayerBackdrop()
    Box(Modifier.fillMaxSize().background(t.fond)) {
        Box(Modifier.fillMaxSize().layerBackdrop(fond)) {
            Ambiance(lumiere)
            Box(Modifier.fillMaxSize().sousBarreEtat()) { if (!vm.connecte) EcranConnexion(vm) else for (i in 0..2) {
                val a by animateFloatAsState(if (vm.onglet == i) 1f else 0f, spring(1f, 520f), label = "onglet$i")
                if (a > 0.01f) Box(Modifier.fillMaxSize().graphicsLayer { alpha = a * (1f - fiche); translationX = -fiche * size.width * .24f; translationY = (1f - a) * 26.dp.toPx() }) { when (i) { 0 -> EcranSocietes(vm); 1 -> EcranCles(vm); else -> EcranReglages(vm) } }
            } }
        }
        if (vm.connecte) {
            if (fiche > 0.005f) derniere?.let { s -> Box(Modifier.fillMaxSize().graphicsLayer { translationX = (1f - fiche) * size.width }) { EcranSociete(s, vm) } }
            BarreOnglets(fond, listOf("Sociétés" to I.SOCIETE, "Clés" to I.CLE2, "Réglages" to I.REGLAGE), vm.onglet, Modifier.align(Alignment.BottomCenter).navigationBarsPadding().padding(horizontal = 18.dp, vertical = 14.dp).graphicsLayer { translationY = fiche * 180.dp.toPx() }) { vm.onglet = it }
        }
        Annonce(vm.message.takeIf { !vm.creation }) { vm.message = null }
    }
    if (vm.creation) FeuilleCle(vm)
    BackHandler(vm.ouverte != null) { vm.ouvrir(null) }
    BackHandler(vm.ouverte == null && vm.onglet != 0) { vm.onglet = 0 }
}

@Composable
private fun teinte(e: Etat) = LocalT.current.let { t -> when (e) { Etat.ACTIVE -> t.ok; Etat.DEMO -> if (t === Nuit) Color(0xFF6EA8FF) else Color(0xFF1D55C0); Etat.FINIE -> t.attente; Etat.BLOQUEE -> t.alerte } }

@Composable
fun EcranConnexion(vm: ControleVM) {
    val t = LocalT.current; var email by remember { mutableStateOf(vm.api.dernierCompte ?: "") }; var mdp by remember { mutableStateOf("") }
    Column(Modifier.fillMaxSize().imePadding().verticalScroll(rememberScrollState()).systemBarsPadding().padding(20.dp), Arrangement.spacedBy(18.dp, Alignment.CenterVertically)) {
        Column(Modifier.padding(horizontal = 4.dp), Arrangement.spacedBy(6.dp)) { Titre("MY CAR Contrôle"); T("Vos sociétés, vos clés et vos abonnements.", c = t.doux) }
        Column(Modifier.fillMaxWidth().verre().padding(20.dp), Arrangement.spacedBy(14.dp)) {
            Champ("Email", email, type = KeyboardType.Email) { email = it.trim().take(120) }
            Champ("Mot de passe", mdp, type = KeyboardType.Password, secret = true) { mdp = it.take(72) }
            Bouton(if (vm.occupe) "Un instant" else "Me connecter", Modifier.fillMaxWidth(), actif = email.contains('@') && mdp.isNotEmpty() && !vm.occupe) { vm.connecter(email, mdp) }
        }
    }
}

private fun resume(l: List<Societe>): String {
    val a = l.count { it.etat == Etat.ACTIVE }; val d = l.count { it.etat == Etat.DEMO }; val f = l.size - a - d
    return "$a ${if (a > 1) "abonnées" else "abonnée"}, $d en démo, $f ${if (f > 1) "arrêtées" else "arrêtée"}"
}

@Composable
fun EcranSocietes(vm: ControleVM) {
    val t = LocalT.current; var filtre by remember { mutableIntStateOf(0) }; var q by remember { mutableStateOf("") }; val tout = vm.societes
    val liste = tout?.filter { s -> (filtre == 0 || (filtre == 1 && s.etat == Etat.ACTIVE) || (filtre == 2 && s.etat == Etat.DEMO) || (filtre == 3 && s.etat in listOf(Etat.FINIE, Etat.BLOQUEE))) && (q.isBlank() || listOf(s.nom, s.gerant, s.telephone, s.email, s.code).any { it.contains(q.trim(), true) }) }
    LazyColumn(Modifier.fillMaxSize(), contentPadding = PaddingValues(16.dp, WindowInsets.statusBars.asPaddingValues().calculateTopPadding() + 14.dp, 16.dp, 118.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
        item {
            Column(verticalArrangement = Arrangement.spacedBy(12.dp)) {
                Column(Modifier.padding(horizontal = 4.dp)) {
                    Titre("Mes sociétés")
                    if (tout != null) T(resume(tout), c = t.doux)
                }
                Gouttes(listOf("Toutes", "Abonnées", "Démo", "Arrêtées"), filtre) { filtre = it }
                if ((tout?.size ?: 0) > 4) Champ("Chercher une société", q) { q = it }
            }
        }
        when {
            liste == null -> item { if (vm.horsLigne != null) Vide(vm.horsLigne!!, "La liste se mettra à jour toute seule.") else Box(Modifier.fillMaxWidth().height(130.dp).verre()) }
            tout.isEmpty() -> item { Vide("Aucune société inscrite", "Créez une clé et envoyez-la. La société apparaît ici dès qu'elle active le logiciel.") { Bouton("Créer une clé", Modifier.fillMaxWidth()) { vm.nouvelle = null; vm.creation = true } } }
            liste.isEmpty() -> item { Vide("Aucune société ici", "Changez de filtre pour voir les autres.") }
            else -> items(liste, key = { it.id }) { s ->
                Row(Modifier.animateItem().fillMaxWidth().touche { vm.ouvrir(s) }.verre(26.dp).padding(18.dp), Arrangement.spacedBy(14.dp), Alignment.CenterVertically) {
                    Column(Modifier.weight(1f), Arrangement.spacedBy(3.dp)) { T(s.nom, taille = 18.sp, gras = 800, lignes = 1); T(s.gerant, c = t.doux, lignes = 1); T(s.telephone, c = t.doux, taille = 13.sp); Spacer(Modifier.height(3.dp)); Pastille(s.etat.nom, teinte(s.etat)) }
                    Column(horizontalAlignment = Alignment.CenterHorizontally) { T(if (s.etat == Etat.BLOQUEE) "0" else s.reste.toString(), taille = 34.sp, gras = 800, c = teinte(s.etat)); T(if (s.reste > 1) "jours" else "jour", taille = 12.sp, c = t.doux) }
                }
            }
        }
    }
}

private val PROLONGER = listOf("3 j" to 3, "7 j" to 7, "1 mois" to 30, "3 mois" to 90, "6 mois" to 180, "1 an" to 365)

@Composable
fun EcranSociete(s: Societe, vm: ControleVM) {
    val t = LocalT.current; val ctx = LocalContext.current; var k by remember(s.id) { mutableIntStateOf(2) }; var confirmer by remember { mutableStateOf<Triple<String, String, () -> Unit>?>(null) }
    fun ouvrir(i: Intent) { runCatching { ctx.startActivity(i) }.onFailure { vm.message = "Aucune application pour cette action" } }
    Column(Modifier.fillMaxSize().statusBarsPadding().verticalScroll(rememberScrollState()).navigationBarsPadding().padding(16.dp, 10.dp, 16.dp, 24.dp), Arrangement.spacedBy(14.dp)) {
        Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(14.dp)) { Rond(I.RETOUR, "Retour à la liste") { vm.ouvrir(null) }; Column { T(s.nom, taille = 23.sp, gras = 800, lignes = 1); T(s.gerant, taille = 14.sp, c = t.doux) } }
        Row(Modifier.fillMaxWidth().verre(32.dp).padding(20.dp), Arrangement.spacedBy(20.dp), Alignment.CenterVertically) {
            val c = teinte(s.etat)
            Anneau(if (s.etat == Etat.BLOQUEE) 0f else s.reste / (if (s.demo) 7f else if (s.reste > 180) 365f else if (s.reste > 30) 180f else 30f), 132.dp, c, c) { Column(horizontalAlignment = Alignment.CenterHorizontally) { T(s.reste.toString(), taille = 38.sp, gras = 800); T(if (s.reste > 1) "jours" else "jour", taille = 13.sp, c = t.doux) } }
            Column(verticalArrangement = Arrangement.spacedBy(8.dp)) { Pastille(s.etat.nom, c); T((if (s.etat == Etat.FINIE) "Terminé le " else "Fin le ") + s.fin.court(), gras = 700); T("${s.voitures} voitures, ${s.enCours} louées", taille = 14.sp, c = t.doux); T(s.activite?.let { "Vu ${it.complet()}" } ?: "Jamais ouvert", taille = 14.sp, c = t.doux) }
        }
        Column(Modifier.fillMaxWidth().verre().padding(20.dp), Arrangement.spacedBy(11.dp)) {
            Ligne("Téléphone", s.telephone); Ligne("Email", s.email); Ligne("Code clients", s.code); Ligne("Inscrite le", s.inscrite.court())
            Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) {
                Bouton("Appeler", Modifier.weight(1f), principal = false) { ouvrir(Intent(Intent.ACTION_DIAL, Uri.parse("tel:" + s.telephone))) }
                Bouton("WhatsApp", Modifier.weight(1f), principal = false) { var n = s.telephone.filter(Char::isDigit); if (n.startsWith("00")) n = n.drop(2) else if (n.startsWith("0")) n = "213" + n.drop(1); ouvrir(Intent(Intent.ACTION_VIEW, Uri.parse("https://wa.me/$n"))) }
            }
        }
        Column(Modifier.fillMaxWidth().verre().padding(20.dp), Arrangement.spacedBy(13.dp)) {
            T("Prolonger", taille = 19.sp, gras = 800)
            Gouttes(PROLONGER.take(3).map { it.first }, k) { k = it }; Gouttes(PROLONGER.drop(3).map { it.first }, k - 3) { k = it + 3 }
            Bouton(if (vm.occupe) "Un instant" else "Ajouter ${duree(PROLONGER[k].second)}", Modifier.fillMaxWidth(), actif = !vm.occupe) { vm.prolonger(s, k < 2 && s.demo, PROLONGER[k].second) }
        }
        Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) {
            if (s.etat == Etat.BLOQUEE) Bouton("Débloquer", Modifier.weight(1f), actif = !vm.occupe) { vm.bloquer(s, false) }
            else Bouton("Bloquer", Modifier.weight(1f), principal = false, actif = !vm.occupe) { confirmer = Triple("Bloquer ${s.nom} ?", "Le logiciel se ferme pour cette société, retours compris. Ses données sont gardées.") { vm.bloquer(s, true) } }
            if (s.etat == Etat.ACTIVE || s.etat == Etat.DEMO) Bouton("Arrêter", Modifier.weight(1f), principal = false, actif = !vm.occupe) { confirmer = Triple("Arrêter l'abonnement ?", "${s.nom} ne pourra plus faire de nouvelle location, mais pourra enregistrer les retours.") { vm.arreter(s) } }
        }
        if (vm.mouvements.isNotEmpty()) Column(Modifier.fillMaxWidth().verre().padding(20.dp), Arrangement.spacedBy(11.dp)) {
            T("Historique", taille = 19.sp, gras = 800)
            vm.mouvements.forEach { m -> Ligne(m.le.complet(), if (m.type == "arret") "Arrêté" else "+ ${duree(m.jours)}${if (m.type == "demo") " démo" else ""}${if (m.parCle) ", clé" else ""}") }
        }
    }
    confirmer?.let { (titre, texte, oui) -> AlertDialog({ confirmer = null }, containerColor = t.feuille, title = { T(titre, taille = 20.sp, gras = 800) }, text = { T(texte, c = t.doux) }, confirmButton = { TextButton({ confirmer = null; oui() }) { T("Confirmer", gras = 800, c = t.alerte) } }, dismissButton = { TextButton({ confirmer = null }) { T("Annuler", gras = 800) } }) }
}

private fun texteCle(c: Cle) = "MY CAR : votre clé d'activation\n\n${c.code}\n\n${if (c.demo) "Démo" else "Abonnement"} : ${duree(c.jours)}\n\n1. Ouvrez MY CAR Agence sur votre PC\n2. Cliquez sur « Première utilisation »\n3. Entrez votre numéro de téléphone et cette clé"
private fun partager(ctx: Context, c: Cle) = ctx.startActivity(Intent.createChooser(Intent(Intent.ACTION_SEND).setType("text/plain").putExtra(Intent.EXTRA_TEXT, texteCle(c)), "Envoyer la clé"))
private fun copier(ctx: Context, c: Cle) = ctx.getSystemService(ClipboardManager::class.java).setPrimaryClip(ClipData.newPlainText("Clé MY CAR", c.code))

@Composable
fun EcranCles(vm: ControleVM) {
    val t = LocalT.current; val ctx = LocalContext.current; var filtre by remember { mutableIntStateOf(0) }
    val liste = vm.cles.filter { if (filtre == 0) it.utilisee == null && !it.annulee else it.utilisee != null || it.annulee }
    LazyColumn(Modifier.fillMaxSize(), contentPadding = PaddingValues(16.dp, WindowInsets.statusBars.asPaddingValues().calculateTopPadding() + 14.dp, 16.dp, 118.dp), verticalArrangement = Arrangement.spacedBy(12.dp)) {
        item { Column(verticalArrangement = Arrangement.spacedBy(12.dp)) { Titre("Clés d'activation", Modifier.padding(horizontal = 4.dp)); Bouton("Créer une clé", Modifier.fillMaxWidth()) { vm.nouvelle = null; vm.message = null; vm.creation = true }; Gouttes(listOf("À envoyer", "Utilisées"), filtre) { filtre = it } } }
        if (liste.isEmpty()) item { Vide(if (filtre == 0) "Aucune clé en attente" else "Aucune clé utilisée", if (filtre == 0) "Créez une démo ou un abonnement, puis envoyez la clé à la société." else "Les clés activées par les sociétés s'affichent ici.") }
        items(liste, key = { it.id }) { c ->
            Column(Modifier.animateItem().fillMaxWidth().verre(26.dp).padding(18.dp), Arrangement.spacedBy(9.dp)) {
                Row(verticalAlignment = Alignment.CenterVertically) { T(c.code, Modifier.weight(1f), 16.sp, 800, lignes = 1); Pastille("${if (c.demo) "Démo" else "Abo."} ${duree(c.jours)}", if (c.demo) teinte(Etat.DEMO) else t.ok) }
                T(when { c.annulee -> "Annulée"; c.utilisee != null -> "Activée le ${c.utilisee.complet()} par ${vm.societes?.find { it.id == c.societe }?.nom ?: "une société"}"; else -> "Créée le ${c.creee.complet()}" }, taille = 13.sp, c = t.doux)
                if (c.note.isNotBlank()) T(c.note)
                if (c.utilisee == null && !c.annulee) Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) { Bouton("Envoyer", Modifier.weight(1f)) { partager(ctx, c) }; Bouton("Annuler", Modifier.weight(1f), principal = false, actif = !vm.occupe) { vm.annulerCle(c) } }
            }
        }
    }
}

private val DEMOS = listOf(3, 7, 15); private val ABOS = listOf(30, 90, 180, 365)

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun FeuilleCle(vm: ControleVM) {
    val t = LocalT.current
    ModalBottomSheet({ vm.creation = false; vm.nouvelle = null }, Modifier.statusBarsPadding(), sheetState = rememberModalBottomSheetState(true), containerColor = t.feuille, contentColor = t.encre, shape = RoundedCornerShape(topStart = 36.dp, topEnd = 36.dp)) {
        Column(Modifier.fillMaxWidth().verticalScroll(rememberScrollState()).padding(22.dp, 0.dp, 22.dp, 24.dp)) { FormCle(vm) }
    }
}

@Composable
fun FormCle(vm: ControleVM) {
    val t = LocalT.current; val ctx = LocalContext.current; var type by remember { mutableIntStateOf(0) }; var k by remember { mutableIntStateOf(1) }; var libre by remember { mutableStateOf("") }; var note by remember { mutableStateOf("") }
    AnimatedContent(vm.nouvelle, label = "cle") { c ->
        Column(Modifier.fillMaxWidth(), Arrangement.spacedBy(14.dp)) {
            if (c == null) {
                val durees = if (type == 0) DEMOS else ABOS; val jours = libre.toIntOrNull() ?: durees.getOrElse(k) { durees[0] }
                T("Créer une clé", taille = 23.sp, gras = 800)
                Gouttes(listOf("Démo", "Abonnement"), type) { type = it; k = if (it == 0) 1 else 0; libre = "" }
                Gouttes(durees.map(::duree), if (libre.isEmpty()) k else -1) { k = it; libre = "" }
                Champ("Ou une autre durée, en jours", libre, type = KeyboardType.Number) { x -> libre = x.filter(Char::isDigit).take(4) }
                Champ("Pour qui ? (facultatif, visible par vous seul)", note) { note = it.take(120) }
                Bouton(if (vm.occupe) "Un instant" else "Créer la clé, ${duree(jours)}", Modifier.fillMaxWidth(), actif = !vm.occupe && jours in 1..3660) { vm.message = null; vm.creerCle(type == 0, jours, note) }
                vm.message?.let { T(it, c = t.alerte, gras = 700) }
            } else {
                T("Clé prête", taille = 23.sp, gras = 800); T("${if (c.demo) "Démo" else "Abonnement"} de ${duree(c.jours)}. Les jours commencent quand la société l'active.", c = t.doux)
                Box(Modifier.fillMaxWidth().verre(24.dp).padding(horizontal = 10.dp, vertical = 26.dp), Alignment.Center) { T(c.code.chunked(10).joinToString("\n") { it.trimEnd('-') }, taille = 27.sp, gras = 800, align = TextAlign.Center) }
                Bouton("Envoyer la clé", Modifier.fillMaxWidth()) { partager(ctx, c) }
                Bouton("Copier", Modifier.fillMaxWidth(), principal = false) { copier(ctx, c); vm.creation = false; vm.nouvelle = null; vm.message = "Clé copiée" }
            }
        }
    }
}

@Composable
fun EcranReglages(vm: ControleVM) {
    val t = LocalT.current; val notif = rememberLauncherForActivityResult(ActivityResultContracts.RequestPermission()) { vm.message = if (it) "Notifications activées" else "Notifications refusées dans les réglages du téléphone" }; val ctx = LocalContext.current
    Column(Modifier.fillMaxSize().verticalScroll(rememberScrollState()).statusBarsPadding().padding(16.dp, 14.dp, 16.dp, 118.dp), Arrangement.spacedBy(16.dp)) {
        Titre("Réglages", Modifier.padding(horizontal = 4.dp))
        Column(Modifier.fillMaxWidth().verre().padding(20.dp), Arrangement.spacedBy(12.dp)) {
            T("Notifications", taille = 19.sp, gras = 800); T("Soyez prévenu d'une nouvelle société et des abonnements qui se terminent.", c = t.doux)
            Bouton("Activer les notifications", Modifier.fillMaxWidth()) { Suivi.programmer(ctx); if (android.os.Build.VERSION.SDK_INT >= 33) notif.launch(android.Manifest.permission.POST_NOTIFICATIONS) else vm.message = "Notifications activées" }
        }
        Bouton(if (vm.clair) "Passer en thème sombre" else "Passer en thème clair", Modifier.fillMaxWidth(), principal = false) { vm.changerTheme() }
        Bouton("Me déconnecter", Modifier.fillMaxWidth(), principal = false) { vm.deconnecter() }
    }
}
