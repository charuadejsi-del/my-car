package app.mycar.client

import android.net.Uri
import androidx.activity.compose.rememberLauncherForActivityResult
import androidx.activity.result.PickVisualMediaRequest
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.animation.AnimatedContent
import androidx.compose.animation.core.Animatable
import androidx.compose.animation.core.spring
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.pager.HorizontalPager
import androidx.compose.foundation.pager.rememberPagerState
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Brush
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import androidx.core.content.FileProvider
import app.mycar.commun.*
import coil3.compose.AsyncImage
import com.google.mlkit.vision.barcode.common.Barcode
import com.google.mlkit.vision.codescanner.GmsBarcodeScannerOptions
import com.google.mlkit.vision.codescanner.GmsBarcodeScanning
import java.io.File
import java.time.Duration
import java.time.Instant
import java.time.LocalDate
import java.time.ZoneOffset
import java.time.format.DateTimeFormatter
import java.time.format.ResolverStyle
import kotlin.math.ceil

private val BAS = 118.dp

/** Photo de la voiture, ou son dessin tant que l'agence n'en a pas ajouté. */
@Composable
fun VueVoiture(photo: String?, forme: String, couleur: String, nom: String, m: Modifier = Modifier, hauteurPhoto: androidx.compose.ui.unit.Dp = 180.dp) {
    if (photo != null) AsyncImage(Api.photo(photo), nom, m.fillMaxWidth().height(hauteurPhoto).clip(RoundedCornerShape(22.dp)), contentScale = ContentScale.Crop)
    else DessinVoiture(forme, couleur, m.fillMaxWidth())
}

/** Première ouverture : le client entre le code de son agence ou scanne son QR. */
@Composable
fun EcranAgence(vm: AppVM) {
    val t = LocalT.current; val ctx = LocalContext.current; var code by remember { mutableStateOf("") }
    Column(Modifier.fillMaxSize().imePadding().verticalScroll(rememberScrollState()).systemBarsPadding().padding(20.dp), Arrangement.spacedBy(18.dp, Alignment.CenterVertically)) {
        DessinVoiture("citadine", "#2463D1", Modifier.fillMaxWidth().padding(horizontal = 20.dp))
        Column(Modifier.padding(horizontal = 4.dp), Arrangement.spacedBy(6.dp)) { Titre("Votre agence"); T("Entrez le code donné par votre agence de location, ou scannez son QR.", c = t.doux) }
        Column(Modifier.fillMaxWidth().verre().padding(20.dp), Arrangement.spacedBy(14.dp)) {
            Champ("Code de l'agence, 6 caractères", code) { code = it.uppercase().filter(Char::isLetterOrDigit).take(6) }
            Bouton(if (vm.occupe) "Un instant" else "Voir les voitures", Modifier.fillMaxWidth(), actif = code.length == 6 && !vm.occupe) { vm.choisirAgence(code) }
            Bouton("Scanner le QR", Modifier.fillMaxWidth(), principal = false, actif = !vm.occupe) {
                GmsBarcodeScanning.getClient(ctx, GmsBarcodeScannerOptions.Builder().setBarcodeFormats(Barcode.FORMAT_QR_CODE).build()).startScan()
                    .addOnSuccessListener { b -> b.rawValue?.takeIf { it.startsWith("MYCAR:") }?.let(vm::choisirAgence) ?: run { vm.message = "Ce QR n'est pas celui d'une agence MY CAR" } }
                    .addOnFailureListener { vm.message = "Scan impossible, entrez le code à la main" }
            }
        }
    }
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun EcranExplorer(vm: AppVM) {
    val t = LocalT.current; val durees = listOf(1, 3, 4, 7); var calendrier by remember { mutableStateOf(false) }
    val visibles = vm.voitures?.filter { it.libre || (it.prochaine != null && it.prochaine > vm.debut && it.prochaine < vm.fin) }?.sortedBy { !it.libre }
    LazyColumn(Modifier.fillMaxSize(), contentPadding = PaddingValues(16.dp, WindowInsets.statusBars.asPaddingValues().calculateTopPadding() + 14.dp, 16.dp, BAS), verticalArrangement = Arrangement.spacedBy(14.dp)) {
        item {
            Column(verticalArrangement = Arrangement.spacedBy(12.dp)) {
                Column(Modifier.padding(horizontal = 4.dp)) {
                    T(vm.agence?.nom ?: "", c = t.doux, gras = 700, lignes = 1)
                    Titre("Voitures libres")
                }
                Row(Modifier.fillMaxWidth().touche { calendrier = true }.verre(25.dp).padding(horizontal = 18.dp, vertical = 14.dp), Arrangement.spacedBy(12.dp), Alignment.CenterVertically) {
                    Icone(I.CAL, 22.dp, t.encre)
                    T("${vm.depart.court()} au ${vm.depart.plusDays(vm.jours.toLong()).court()}", Modifier.weight(1f), gras = 700, lignes = 1)
                    T(joursTxt(vm.jours), c = t.doux, gras = 700)
                }
                Gouttes(durees.map(::joursTxt), durees.indexOf(vm.jours)) { vm.choisirDates(vm.depart, durees[it]) }
            }
        }
        when {
            visibles == null && vm.horsLigne != null -> item { Vide(vm.horsLigne!!, "Vérifiez votre connexion. La liste se mettra à jour toute seule.") }
            visibles == null -> items(3) { Box(Modifier.fillMaxWidth().height(216.dp).verre()) }
            visibles.isEmpty() -> item { Vide("Aucune voiture libre à ces dates", "Essayez une autre date de départ ou une durée plus courte.") }
            else -> items(visibles, key = { it.id }) { v -> Carte(v, vm, Modifier.animateItem()) }
        }
    }
    if (calendrier) {
        val min = LocalDate.now()
        val s = rememberDateRangePickerState(
            initialSelectedStartDateMillis = vm.depart.atStartOfDay(ZoneOffset.UTC).toInstant().toEpochMilli(),
            initialSelectedEndDateMillis = vm.depart.plusDays(vm.jours.toLong()).atStartOfDay(ZoneOffset.UTC).toInstant().toEpochMilli(),
            selectableDates = object : SelectableDates { override fun isSelectableDate(utcTimeMillis: Long) = !Instant.ofEpochMilli(utcTimeMillis).atZone(ZoneOffset.UTC).toLocalDate().isBefore(min) })
        DatePickerDialog({ calendrier = false }, {
            TextButton({
                val a = s.selectedStartDateMillis; val b = s.selectedEndDateMillis
                if (a != null && b != null && b > a) {
                    calendrier = false
                    vm.choisirDates(Instant.ofEpochMilli(a).atZone(ZoneOffset.UTC).toLocalDate(), ((b - a) / 86400000L).toInt())
                }
            }) { T("Voir les voitures", gras = 800) }
        }, dismissButton = { TextButton({ calendrier = false }) { T("Annuler") } }) {
            DateRangePicker(s, Modifier.weight(1f), title = { T("Départ et retour", Modifier.padding(24.dp, 20.dp, 24.dp, 0.dp), gras = 700) }, showModeToggle = false)
        }
    }
}

@Composable
private fun Carte(v: Voiture, vm: AppVM, m: Modifier) {
    val t = LocalT.current; val lum = remember(v.couleur) { ambiance(v.couleur) }
    Column(m.fillMaxWidth().graphicsLayer { alpha = if (v.libre) 1f else .5f }.touche(v.libre) { vm.ouverte = v }.verre().drawBehind {
        val c = Offset(size.width / 2, size.height * .5f); drawCircle(Brush.radialGradient(listOf(lum.copy(alpha = .42f), lum.copy(alpha = 0f)), c, size.width * .52f), size.width * .52f, c)
    }.padding(bottom = 16.dp)) {
        Box {
            VueVoiture(v.photos.firstOrNull(), v.forme, v.couleur, v.nom, if (v.photos.isEmpty()) Modifier.padding(16.dp, 14.dp, 16.dp, 0.dp) else Modifier.padding(8.dp))
            if (v.nouvelle) Box(Modifier.padding(18.dp).clip(RoundedCornerShape(99.dp)).background(t.bouton).padding(horizontal = 12.dp, vertical = 4.dp)) { T("Nouvelle", taille = 12.sp, gras = 800, c = t.surBouton) }
        }
        Row(Modifier.padding(20.dp, 10.dp, 20.dp, 0.dp), Arrangement.spacedBy(10.dp), Alignment.Bottom) {
            Column(Modifier.weight(1f)) {
                T(v.nom, taille = 20.sp, gras = 800, lignes = 1)
                T(if (v.libre) "${v.total.da()} pour ${joursTxt(v.jours)}" else "Réservée à partir du ${v.prochaine!!.court()}", taille = 13.sp, gras = 700, c = t.doux)
            }
            Column(horizontalAlignment = Alignment.End) { T(v.prixJour.da(), taille = 21.sp, gras = 800, lignes = 1); T("par jour", taille = 12.sp, c = t.doux) }
        }
    }
}

@Composable
fun EcranFiche(v: Voiture, vm: AppVM) {
    val t = LocalT.current
    Column(Modifier.fillMaxSize().statusBarsPadding().navigationBarsPadding().padding(16.dp, 10.dp, 16.dp, 16.dp)) {
        Row(verticalAlignment = Alignment.CenterVertically, horizontalArrangement = Arrangement.spacedBy(14.dp)) {
            Rond(I.RETOUR, "Retour à la liste") { vm.ouverte = null }
            Column { T(v.nom, taille = 23.sp, gras = 800, lignes = 1); T(v.details, taille = 13.sp, c = t.doux) }
        }
        Column(Modifier.weight(1f).verticalScroll(rememberScrollState()).padding(vertical = 14.dp), Arrangement.spacedBy(16.dp)) {
            if (v.photos.isEmpty()) DessinVoiture(v.forme, v.couleur, Modifier.fillMaxWidth().padding(vertical = 14.dp))
            else {
                val p = rememberPagerState { v.photos.size }
                HorizontalPager(p, pageSpacing = 10.dp) { VueVoiture(v.photos[it], v.forme, v.couleur, "${v.nom}, photo ${it + 1}", hauteurPhoto = 250.dp) }
                if (v.photos.size > 1) Row(Modifier.fillMaxWidth(), Arrangement.spacedBy(6.dp, Alignment.CenterHorizontally)) { repeat(v.photos.size) { Box(Modifier.size(if (it == p.currentPage) 20.dp else 7.dp, 7.dp).clip(RoundedCornerShape(9.dp)).background(if (it == p.currentPage) t.encre else t.doux.copy(alpha = .4f))) } }
            }
            Row(horizontalArrangement = Arrangement.spacedBy(8.dp)) { Pastille("Libre", t.ok); Pastille("${v.places} places", t.encre); Pastille(v.boite, t.encre) }
            Column(Modifier.fillMaxWidth().verre().padding(20.dp), Arrangement.spacedBy(13.dp)) {
                Ligne("Départ", vm.debut.complet()); Ligne("Retour", vm.fin.complet()); Ligne("Prix par jour", v.prixJour.da())
                if (v.caution > 0) Ligne("Caution, rendue au retour", v.caution.da())
                HorizontalDivider(color = t.bord)
                Row(verticalAlignment = Alignment.CenterVertically) { T("Total, ${joursTxt(v.jours)}", Modifier.weight(1f), gras = 700); T(v.total.da(), taille = 29.sp, gras = 800) }
            }
            T("Le paiement se fait à l'agence.", c = t.doux, taille = 13.sp)
        }
        Bouton("Réserver cette voiture", Modifier.fillMaxWidth(), actif = v.libre) { vm.feuille = true }
    }
}

@OptIn(ExperimentalMaterial3Api::class)
@Composable
fun FeuilleDemande(vm: AppVM) {
    val t = LocalT.current
    ModalBottomSheet({ vm.fermerFeuille() }, Modifier.statusBarsPadding(), sheetState = rememberModalBottomSheetState(true), containerColor = t.feuille, contentColor = t.encre, shape = RoundedCornerShape(topStart = 36.dp, topEnd = 36.dp)) {
        AnimatedContent(if (vm.envoyee) 2 else if (vm.connecte) 1 else 0, label = "etape") { etape ->
            Column(Modifier.fillMaxWidth().verticalScroll(rememberScrollState()).padding(22.dp, 0.dp, 22.dp, 24.dp), Arrangement.spacedBy(14.dp)) {
                when (etape) {
                    0 -> { T("Votre compte", taille = 23.sp, gras = 800); FormCompte(vm) }
                    1 -> {
                        T("Vos informations", taille = 23.sp, gras = 800)
                        T("Vous les remplissez une seule fois.", c = t.doux)
                        FormProfil(vm, "Envoyer ma demande") { vm.envoyerDemande() }
                    }
                    else -> Succes(vm)
                }
                vm.message?.let { T(it, c = t.alerte, gras = 700) }
            }
        }
    }
}

@Composable
private fun Succes(vm: AppVM) = Column(Modifier.fillMaxWidth().padding(vertical = 26.dp), Arrangement.spacedBy(16.dp), Alignment.CenterHorizontally) {
    val e = remember { Animatable(.3f) }; LaunchedEffect(Unit) { e.animateTo(1f, spring(.42f, 260f)) }
    Box(Modifier.size(130.dp).graphicsLayer { scaleX = e.value; scaleY = e.value }.clip(RoundedCornerShape(46, 54, 48, 52)).background(Brush.linearGradient(listOf(Color(0xFF6CF0B8), Color(0xFF1FBF85)))), Alignment.Center) { Icone(I.OK, 62.dp, Color(0xFF04241A), 3f) }
    T("Demande envoyée", taille = 26.sp, gras = 800)
    T("L'agence vous répond avant de réserver la voiture. Suivez la réponse dans « Ma location ».", align = TextAlign.Center, c = LocalT.current.doux)
    val notif = rememberLauncherForActivityResult(ActivityResultContracts.RequestPermission()) { vm.fermerFeuille() }
    Bouton("Me prévenir de la réponse", Modifier.fillMaxWidth()) { if (android.os.Build.VERSION.SDK_INT >= 33) notif.launch(android.Manifest.permission.POST_NOTIFICATIONS) else vm.fermerFeuille() }
}

@Composable
fun FormCompte(vm: AppVM) {
    // Un client déjà venu sur ce téléphone retrouve « Me connecter » avec son numéro.
    var mode by remember { mutableIntStateOf(if (vm.numero != null) 1 else 0) }; var nom by remember { mutableStateOf("") }; var tel by remember { mutableStateOf(vm.numero ?: "") }; var mdp by remember { mutableStateOf("") }
    LaunchedEffect(vm.compteExiste) { if (vm.compteExiste) { mode = 1; mdp = ""; vm.compteExiste = false } }
    Gouttes(listOf("Créer un compte", "Me connecter"), mode) { mode = it; vm.message = null }
    if (mode == 1) T(if (vm.numero != null) "Vos informations sont gardées. Entrez seulement votre mot de passe." else "Entrez le numéro et le mot de passe de votre compte. Vos informations reviennent toutes seules.", c = LocalT.current.doux)
    if (mode == 0) Champ("Nom et prénom", nom) { nom = it.take(80) }
    Champ("Numéro de téléphone", tel, type = KeyboardType.Phone) { tel = it.take(20) }
    Champ(if (mode == 0) "Mot de passe, 8 caractères au moins" else "Mot de passe", mdp, type = KeyboardType.Password, secret = true) { mdp = it.take(72) }
    val pret = tel.count(Char::isDigit) >= 9 && mdp.length >= 8 && (mode == 1 || nom.isNotBlank())
    Bouton(if (vm.occupe) "Un instant" else if (mode == 0) "Créer mon compte" else "Me connecter", Modifier.fillMaxWidth(), actif = pret && !vm.occupe) { vm.message = null; if (mode == 0) vm.inscrire(nom.trim(), tel, mdp) else vm.connecter(tel, mdp) }
}

private val JMA = DateTimeFormatter.ofPattern("dd/MM/uuuu").withResolverStyle(ResolverStyle.STRICT)

@Composable
private fun ChampDate(label: String, valeur: LocalDate?, m: Modifier, change: (LocalDate?) -> Unit) {
    var s by remember(valeur != null) { mutableStateOf(valeur?.let(JMA::format) ?: "") }
    val lue = runCatching { LocalDate.parse(s, JMA) }.getOrNull()?.takeIf { it.isBefore(LocalDate.now()) && it.year > 1900 }
    Champ(label, s, m, KeyboardType.Number, erreur = s.length == 10 && lue == null) { x ->
        val c = x.filter(Char::isDigit).take(8)
        s = if (x.length < s.length) x else buildString { c.forEachIndexed { i, k -> append(k); if ((i == 1 || i == 3)) append('/') } }
        change(runCatching { LocalDate.parse(s, JMA) }.getOrNull()?.takeIf { it.isBefore(LocalDate.now()) && it.year > 1900 })
    }
}

@Composable
fun FormProfil(vm: AppVM, texte: String, action: () -> Unit) {
    if (!vm.profilCharge) {
        T(vm.profilErreur ?: "Chargement de vos informations", c = LocalT.current.doux)
        if (vm.profilErreur != null) Bouton(if (vm.occupe) "Un instant" else "Réessayer", Modifier.fillMaxWidth(), actif = !vm.occupe) { vm.rechargerProfil() } else repeat(3) { Box(Modifier.fillMaxWidth().height(50.dp).clip(RoundedCornerShape(16.dp)).background(LocalT.current.champ)) }
        return
    }
    val p = vm.profil
    Champ("Nom et prénom", p.nom) { vm.profil = p.copy(nom = it.take(80)) }
    Champ("Numéro de téléphone", p.telephone, type = KeyboardType.Phone) { vm.profil = p.copy(telephone = it.take(20)) }
    Row(horizontalArrangement = Arrangement.spacedBy(12.dp)) {
        key(vm.profilCharge) {
            ChampDate("Né(e) le, JJ/MM/AAAA", p.naissance, Modifier.weight(1f)) { vm.profil = vm.profil.copy(naissance = it) }
            ChampDate("Permis délivré le", p.permisLe, Modifier.weight(1f)) { vm.profil = vm.profil.copy(permisLe = it) }
        }
    }
    Champ("Numéro du permis de conduire", p.permis) { vm.profil = p.copy(permis = it.take(40)) }
    Champ("Adresse", p.adresse) { vm.profil = p.copy(adresse = it.take(160)) }
    Row(horizontalArrangement = Arrangement.spacedBy(10.dp)) {
        listOf("Permis, recto" to p.permisRecto, "Permis, verso" to p.permisVerso, "Carte d'identité" to p.piece).forEachIndexed { i, (l, c) -> Piece(l, c != null, Modifier.weight(1f)) { vm.ajouterDocument(i, it) } }
    }
    Bouton(if (vm.occupe) "Envoi en cours" else texte, Modifier.fillMaxWidth(), actif = p.complet && !vm.occupe) { vm.message = null; action() }
}

@Composable
private fun Piece(label: String, ajoutee: Boolean, m: Modifier, choisie: (Uri) -> Unit) {
    val t = LocalT.current; val ctx = LocalContext.current; var choix by remember { mutableStateOf(false) }; var vue by remember { mutableStateOf<Uri?>(null) }
    val fichier = remember { File(ctx.cacheDir, "photos").apply { mkdirs() }.let { File(it, "${label.hashCode()}.jpg") } }
    val sortie = remember { runCatching { FileProvider.getUriForFile(ctx, "app.mycar.client.fichiers", fichier) }.getOrDefault(Uri.EMPTY) }
    val photo = rememberLauncherForActivityResult(ActivityResultContracts.TakePicture()) { if (it) { vue = Uri.fromFile(fichier); choisie(sortie) } }
    val galerie = rememberLauncherForActivityResult(ActivityResultContracts.PickVisualMedia()) { u -> if (u != null) { vue = u; choisie(u) } }
    Box(m.height(84.dp).touche { choix = true }.clip(RoundedCornerShape(18.dp)).background(t.champ).border(1.dp, if (ajoutee) t.ok else t.bord, RoundedCornerShape(18.dp)), Alignment.Center) {
        if (vue != null) AsyncImage(vue, null, Modifier.fillMaxSize(), contentScale = ContentScale.Crop, alpha = .45f)
        Column(horizontalAlignment = Alignment.CenterHorizontally, verticalArrangement = Arrangement.spacedBy(4.dp)) { Icone(if (ajoutee) I.OK else I.PHOTO, 22.dp, if (ajoutee) t.ok else t.encre); T(label, taille = 12.sp, gras = 700, align = TextAlign.Center) }
    }
    if (choix) AlertDialog({ choix = false }, containerColor = t.feuille, title = { T(label, taille = 20.sp, gras = 800) }, text = { T("Prenez une photo nette, tout le document doit être visible.", c = t.doux) },
        confirmButton = { TextButton({ choix = false; photo.launch(sortie) }) { T("Prendre une photo", gras = 800) } },
        dismissButton = { TextButton({ choix = false; galerie.launch(PickVisualMediaRequest(ActivityResultContracts.PickVisualMedia.ImageOnly)) }) { T("Choisir une image", gras = 800) } })
}

@Composable
fun EcranLocation(vm: AppVM) {
    val t = LocalT.current
    Column(Modifier.fillMaxSize().verticalScroll(rememberScrollState()).statusBarsPadding().padding(16.dp, 14.dp, 16.dp, BAS), Arrangement.spacedBy(16.dp)) {
        Titre("Ma location", Modifier.padding(horizontal = 4.dp))
        if (!vm.connecte) Vide("Connectez-vous pour suivre votre location", "Vous verrez la date de retour et pourrez renouveler.") { Bouton("Me connecter", Modifier.fillMaxWidth()) { vm.onglet = 2 } }
        else {
            if (vm.locations.isEmpty()) Vide("Aucune location en cours", "Choisissez une voiture libre et envoyez votre demande à l'agence.") { Bouton("Voir les voitures", Modifier.fillMaxWidth()) { vm.onglet = 0 } }
            vm.locations.forEach { CarteLocation(it, vm) }
            if (vm.demandes.isNotEmpty()) {
                T("Mes demandes", Modifier.padding(4.dp, 6.dp, 4.dp, 0.dp), 19.sp, 800)
                vm.demandes.take(8).forEach { d ->
                    Column(Modifier.fillMaxWidth().verre(24.dp).padding(18.dp), Arrangement.spacedBy(8.dp)) {
                        Row(verticalAlignment = Alignment.CenterVertically) {
                            T(if (d.renouvellement) "Renouvellement, ${d.voiture}" else d.voiture, Modifier.weight(1f), 16.sp, 800)
                            when (d.statut) { "en_attente" -> Pastille("En attente", t.attente); "acceptee" -> Pastille("Acceptée", t.ok); "refusee" -> Pastille("Refusée", t.alerte); else -> Pastille("Annulée", t.doux) }
                        }
                        T("${d.debut.court()} au ${d.fin.court()}, ${d.total.da()}", c = t.doux)
                        if (d.reponse.isNotBlank()) T(d.reponse)
                        if (d.statut == "en_attente") Bouton("Annuler ma demande", Modifier.fillMaxWidth(), principal = false, actif = !vm.occupe) { vm.annuler(d) }
                    }
                }
            }
        }
    }
}

@Composable
private fun CarteLocation(l: MaLocation, vm: AppVM) {
    val t = LocalT.current; val choix = listOf(1, 2, 3, 5, 7); var k by remember(l.id, l.fin) { mutableIntStateOf(1) }
    val maintenant by produceState(Instant.now()) { while (true) { kotlinx.coroutines.delay(30_000); value = Instant.now() } }
    val cible = if (l.enCours) l.fin else l.debut
    val reste = Duration.between(maintenant, cible); val duree = Duration.between(l.debut, l.fin).toMinutes().coerceAtLeast(1)
    val part = if (l.enCours) reste.toMinutes().toFloat() / duree else 1f
    val (nb, unite) = when { reste.isNegative -> "0" to "heure"; reste.toHours() >= 24 -> ceil(reste.toMinutes() / 1440.0).toInt().let { it.toString() to if (it > 1) "jours" else "jour" }; reste.toHours() >= 1 -> reste.toHours().let { it.toString() to if (it > 1) "heures" else "heure" }; else -> reste.toMinutes().toString() to "minutes" }
    Column(Modifier.fillMaxWidth().verre(32.dp).padding(20.dp), Arrangement.spacedBy(12.dp), Alignment.CenterHorizontally) {
        Row(Modifier.fillMaxWidth(), Arrangement.SpaceBetween, Alignment.CenterVertically) { T("${l.marque} ${l.modele}", taille = 19.sp, gras = 800); Plaque(l.immatriculation) }
        Anneau(part, 196.dp, if (reste.toHours() < 24) Color(0xFFFF7564) else Color(0xFFFFD166), Color(0xFFFF4636)) {
            Column(horizontalAlignment = Alignment.CenterHorizontally) { T(if (reste.isNegative && l.enCours) "En retard" else if (l.enCours) "Il reste" else "Départ dans", taille = 13.sp, gras = 700, c = t.doux); T(nb, taille = 58.sp, gras = 800); T(unite, taille = 16.sp, gras = 700) }
        }
        VueVoiture(l.photos.firstOrNull(), l.forme, l.couleur, l.modele, if (l.photos.isEmpty()) Modifier.padding(horizontal = 62.dp) else Modifier, 150.dp)
        if (!l.enCours) T("Départ ${l.debut.complet()}", gras = 700)
        T("Retour ${l.fin.complet()}", gras = 700)
        if (l.total > l.paye) T("Reste à payer à l'agence : ${(l.total - l.paye).da()}", c = t.doux)
    }
    Column(Modifier.fillMaxWidth().verre().padding(20.dp), Arrangement.spacedBy(12.dp)) {
        T("Renouveler la location", taille = 19.sp, gras = 800)
        if (l.renouvellementEnAttente) T("Votre demande de renouvellement attend la réponse de l'agence.", c = t.attente, gras = 700)
        else {
            Gouttes(choix.map { "$it j" }, k) { k = it }
            val n = choix[k]; val f = l.fin.plus(Duration.ofDays(n.toLong())); val ok = l.prochaine == null || l.prochaine >= f
            T(if (ok) "La voiture est libre pour ces jours" else "Déjà réservée à partir du ${l.prochaine!!.court()}", gras = 700, c = if (ok) t.ok else t.alerte)
            Ligne("Nouveau retour", f.complet())
            Row(verticalAlignment = Alignment.CenterVertically) { T("À payer en plus", Modifier.weight(1f), c = t.doux); T(if (ok) (n * l.prixJour).da() else "Impossible", taille = 26.sp, gras = 800) }
            Bouton(if (ok) "Demander le renouvellement" else "Choisissez moins de jours", Modifier.fillMaxWidth(), actif = ok && !vm.occupe) { vm.renouveler(l, n) }
        }
    }
}

@Composable
fun EcranProfil(vm: AppVM) {
    var quitter by remember { mutableStateOf(false) }
    Column(Modifier.fillMaxSize().imePadding().verticalScroll(rememberScrollState()).statusBarsPadding().padding(16.dp, 14.dp, 16.dp, BAS), Arrangement.spacedBy(16.dp)) {
        Row(Modifier.fillMaxWidth().padding(horizontal = 4.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) { Titre("Mon profil"); Rond(I.SOLEIL, "Changer le thème clair ou sombre") { vm.changerTheme() } }
        Column(Modifier.fillMaxWidth().verre().padding(20.dp), Arrangement.spacedBy(14.dp)) {
            if (vm.connecte) FormProfil(vm, "Enregistrer") { vm.enregistrerProfil() } else key(vm.numero) { FormCompte(vm) }
        }
        vm.agence?.let { a ->
            Column(Modifier.fillMaxWidth().verre().padding(20.dp), Arrangement.spacedBy(12.dp)) {
                T("Mon agence", taille = 19.sp, gras = 800); Ligne(a.nom, a.code)
                val ctx = LocalContext.current
                Bouton("Appeler l'agence", Modifier.fillMaxWidth(), principal = false) { runCatching { ctx.startActivity(android.content.Intent(android.content.Intent.ACTION_DIAL, Uri.parse("tel:" + a.telephone))) } }
                Bouton("Changer d'agence", Modifier.fillMaxWidth(), principal = false) { vm.changerAgence() }
            }
        }
        if (vm.connecte) {
            vm.numero?.let { T("Vous vous connectez avec le $it", Modifier.fillMaxWidth(), align = TextAlign.Center, c = LocalT.current.doux, taille = 13.sp) }
            Bouton("Me déconnecter", Modifier.fillMaxWidth(), principal = false) { quitter = true }
        }
        if (quitter) AlertDialog({ quitter = false }, containerColor = LocalT.current.feuille, title = { T("Se déconnecter ?", taille = 20.sp, gras = 800) },
            text = { T("Vos informations restent gardées. Pour les retrouver, reconnectez-vous avec ${vm.numero?.let { n -> "le $n" } ?: "le même numéro"} et votre mot de passe.", c = LocalT.current.doux) },
            confirmButton = { TextButton({ quitter = false; vm.deconnecter() }) { T("Me déconnecter", gras = 800, c = LocalT.current.alerte) } }, dismissButton = { TextButton({ quitter = false }) { T("Rester", gras = 800) } })
    }
}
