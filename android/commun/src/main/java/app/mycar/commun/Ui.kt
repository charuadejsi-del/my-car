package app.mycar.commun

import android.os.Build
import androidx.compose.animation.AnimatedVisibility
import androidx.compose.animation.animateColorAsState
import androidx.compose.animation.fadeIn
import androidx.compose.animation.fadeOut
import androidx.compose.animation.slideInVertically
import androidx.compose.animation.slideOutVertically
import androidx.compose.animation.core.LinearEasing
import androidx.compose.animation.core.RepeatMode
import androidx.compose.animation.core.animateFloat
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.infiniteRepeatable
import androidx.compose.animation.core.rememberInfiniteTransition
import androidx.compose.animation.core.spring
import androidx.compose.animation.core.tween
import androidx.compose.foundation.Canvas
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.interaction.collectIsPressedAsState
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.foundation.text.KeyboardOptions
import androidx.compose.material3.MaterialTheme
import androidx.compose.material3.Text
import androidx.compose.material3.darkColorScheme
import androidx.compose.material3.lightColorScheme
import kotlinx.coroutines.delay
import androidx.compose.runtime.*
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.draw.drawBehind
import androidx.compose.ui.draw.drawWithContent
import androidx.compose.ui.geometry.CornerRadius
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.*
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.graphics.drawscope.clipPath
import androidx.compose.ui.graphics.drawscope.scale
import androidx.compose.ui.graphics.vector.PathParser
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.selected
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.ExperimentalTextApi
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.Font
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontVariation
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.KeyboardType
import androidx.compose.ui.text.input.PasswordVisualTransformation
import androidx.compose.ui.text.input.VisualTransformation
import androidx.compose.ui.text.style.TextAlign
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import androidx.compose.ui.unit.TextUnit
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.kyant.backdrop.Backdrop
import com.kyant.backdrop.drawBackdrop
import com.kyant.backdrop.effects.blur
import com.kyant.backdrop.effects.lens
import com.kyant.backdrop.effects.vibrancy
import com.kyant.shapes.Capsule

@OptIn(ExperimentalTextApi::class)
val Manrope = FontFamily(listOf(500, 600, 700, 800).map { Font(R.font.manrope, FontWeight(it), variationSettings = FontVariation.Settings(FontVariation.weight(it))) })

class Teintes(val encre: Color, val doux: Color, val v1: Color, val v2: Color, val bord: Color, val fond: Color, val champ: Color, val bouton: Color, val surBouton: Color, val feuille: Color, val ok: Color, val alerte: Color, val attente: Color)
val Nuit = Teintes(Color(0xFFF3F7FF), Color(0xADECF2FF), Color(0x24FFFFFF), Color(0x0DFFFFFF), Color(0x2BFFFFFF), Color(0xFF070C1A), Color(0x18FFFFFF), Color(0xFFF5F8FF), Color(0xFF0A1330), Color(0xFF10182F), Color(0xFF3DDC97), Color(0xFFFF7564), Color(0xFFFFC457))
val Jour = Teintes(Color(0xFF0B1533), Color(0xB30B1533), Color(0xD0FFFFFF), Color(0x8CFFFFFF), Color(0xF2FFFFFF), Color(0xFFDDE5F4), Color(0xC0FFFFFF), Color(0xFF0B1533), Color.White, Color(0xFFEFF3FC), Color(0xFF08744A), Color(0xFFB4230F), Color(0xFF8A5A00))
val LocalT = staticCompositionLocalOf { Nuit }

@Composable
fun T(t: String, m: Modifier = Modifier, taille: TextUnit = 15.sp, gras: Int = 600, c: Color = LocalT.current.encre, align: TextAlign? = null, lignes: Int = Int.MAX_VALUE) =
    Text(t, m, c, fontSize = taille, fontWeight = FontWeight(gras), fontFamily = Manrope, textAlign = align, maxLines = lignes, overflow = TextOverflow.Ellipsis,
        letterSpacing = if (taille.value >= 22) (-0.03f * taille.value).sp else 0.sp, lineHeight = (taille.value * 1.35f).sp)

/** La lumière de l'écran suit la peinture de la voiture ; les teintes neutres reçoivent un bleu. */
fun ambiance(hex: String): Color {
    val c = runCatching { android.graphics.Color.parseColor(hex) }.getOrDefault(0xFF2F7BFF.toInt())
    val h = FloatArray(3); android.graphics.Color.colorToHSV(c, h)
    if (h[1] < 0.28f) return listOf(Color(0xFF4E8DFF), Color(0xFF22C7B8), Color(0xFF7C78FF))[Math.floorMod(c, 3)]
    return Color.hsv(h[0], maxOf(h[1], 0.75f), 1f)
}

@Composable
fun Ambiance(couleur: Color, m: Modifier = Modifier) {
    val fond = LocalT.current.fond
    val c by animateColorAsState(couleur, tween(1100), label = "ambiance")
    // Lue uniquement au dessin : aucune recomposition pendant le mouvement.
    val d = rememberInfiniteTransition(label = "derive").animateFloat(0f, 1f, infiniteRepeatable(tween(16000, easing = LinearEasing), RepeatMode.Reverse), label = "d")
    Canvas(m.fillMaxSize()) {
        drawRect(fond)
        fun lueur(x: Float, y: Float, r: Float, a: Float) = drawCircle(Brush.radialGradient(0f to c.copy(alpha = a), 0.55f to c.copy(alpha = a * .38f), 1f to c.copy(alpha = 0f), center = Offset(x, y), radius = r), r, Offset(x, y))
        val v = d.value
        lueur(size.width * (.18f + .2f * v), size.height * (.10f - .03f * v), size.width * .95f, .60f)
        lueur(size.width * (.88f - .22f * v), size.height * (.72f + .07f * v), size.width * 1.0f, .40f)
    }
}

@Composable
fun Modifier.verre(rayon: Dp = 28.dp): Modifier {
    val t = LocalT.current; val f = RoundedCornerShape(rayon)
    return clip(f).background(Brush.linearGradient(0f to t.v1, .5f to t.v2, .7f to t.v2, 1f to t.v1))
        .border(1.dp, Brush.verticalGradient(listOf(t.bord.copy(alpha = minOf(1f, t.bord.alpha * 2f)), t.bord.copy(alpha = t.bord.alpha * .7f))), f)
}

/** Vrai verre (flou, puis réfraction à partir d'Android 13) pour les éléments qui flottent au-dessus du contenu. */
@Composable
fun Modifier.verreFlottant(fond: Backdrop): Modifier {
    val t = LocalT.current; val sombre = t === Nuit
    val voile = if (Build.VERSION.SDK_INT >= 31) (if (sombre) Color(0x59101A36) else Color(0x80FFFFFF)) else t.feuille.copy(alpha = .94f)
    return drawBackdrop(fond, { Capsule() }, { vibrancy(); blur(8f.dp.toPx()); lens(18f.dp.toPx(), 28f.dp.toPx()) }, onDrawSurface = { drawRect(voile) })
}

/** Le contenu qui défile s'efface avant l'heure et la batterie : rien ne se mélange avec la barre du téléphone. */
@Composable
fun Modifier.sousBarreEtat(): Modifier {
    val haut = WindowInsets.statusBars.getTop(LocalDensity.current)
    if (haut == 0) return this
    return graphicsLayer { compositingStrategy = CompositingStrategy.Offscreen }.drawWithContent {
        drawContent(); val h = haut + 14.dp.toPx()
        drawRect(Brush.verticalGradient(0f to Color.Transparent, haut / h to Color.Transparent, 1f to Color.Black, endY = h), size = Size(size.width, h), blendMode = BlendMode.DstIn)
    }
}

@Composable
fun Modifier.touche(actif: Boolean = true, role: Role = Role.Button, action: () -> Unit): Modifier {
    val i = remember { MutableInteractionSource() }; val p by i.collectIsPressedAsState()
    val e by animateFloatAsState(if (p) .94f else 1f, spring(.45f, 700f), label = "appui")
    return graphicsLayer { scaleX = e; scaleY = e }.clickable(i, null, actif, role = role, onClick = action)
}

@Composable
fun Bouton(texte: String, m: Modifier = Modifier, principal: Boolean = true, actif: Boolean = true, fond: Color? = null, action: () -> Unit) {
    val t = LocalT.current
    Box(m.heightIn(min = 54.dp).touche(actif, action = action).clip(CircleShape).background(fond ?: if (principal) t.bouton.copy(alpha = if (actif) 1f else .45f) else t.champ)
        .then(if (principal) Modifier else Modifier.border(1.dp, t.bord, CircleShape)).padding(horizontal = 22.dp, vertical = 14.dp), Alignment.Center) {
        T(texte, taille = 16.sp, gras = 700, c = if (principal) t.surBouton else t.encre, align = TextAlign.Center)
    }
}

@Composable
fun Rond(trace: String, description: String, m: Modifier = Modifier, action: () -> Unit) {
    val t = LocalT.current
    Box(m.size(48.dp).touche(action = action).clip(CircleShape).background(t.champ).border(1.dp, t.bord, CircleShape).semantics { contentDescription = description }, Alignment.Center) { Icone(trace, 22.dp, t.encre) }
}

object I {
    const val AUTO = "M3 17v-5l2-5h14l2 5v5zM3 12h18M6 17v2M18 17v2M7 14.5h1M16 14.5h1"
    const val CLE = "M10 12a3.5 3.5 0 1 1-7 0 3.5 3.5 0 0 1 7 0zM10 12h11v4M17 12v3"
    const val CLIENT = "M16 8a4 4 0 1 1-8 0 4 4 0 0 1 8 0zM4 21c1-5 4-6 8-6s7 1 8 6"
    const val RETOUR = "M15 5l-7 7 7 7"; const val OK = "M5 13l4 4L19 7"; const val CAL = "M4 5h16v15H4zM4 10h16M9 3v4M15 3v4"
    const val SOLEIL = "M16 12a4 4 0 1 1-8 0 4 4 0 0 1 8 0zM12 2v2M12 20v2M2 12h2M20 12h2M5 5l1.5 1.5M17.5 17.5L19 19M19 5l-1.5 1.5M6.5 17.5L5 19"
    const val PLUS = "M12 5v14M5 12h14"; const val CLE2 = "M14 10a4 4 0 1 1-8 0 4 4 0 0 1 8 0zM13 13l7 7M17 17l2-2"
    const val SOCIETE = "M4 20V6l8-3 8 3v14zM9 20v-5h6v5M8 9h1M12 9h1M16 9h1M8 12h1M12 12h1M16 12h1"; const val REGLAGE = "M4 7h10M18 7h2M4 17h2M10 17h10M18 7a2 2 0 1 1-4 0 2 2 0 0 1 4 0zM10 17a2 2 0 1 1-4 0 2 2 0 0 1 4 0z"
    const val QR = "M4 4h6v6H4zM14 4h6v6h-6zM4 14h6v6H4zM14 14h2v2h-2zM18 18h2v2h-2zM18 14h2M14 18v2"
    const val PHOTO = "M4 8h4l2-3h4l2 3h4v11H4zM15.5 13a3.5 3.5 0 1 1-7 0 3.5 3.5 0 0 1 7 0z"
}

@Composable
fun Icone(trace: String, taille: Dp, c: Color, ep: Float = 1.9f) {
    val p = remember(trace) { PathParser().parsePathString(trace).toPath() }
    Canvas(Modifier.size(taille)) { scale(size.width / 24f, Offset.Zero) { drawPath(p, c, style = Stroke(ep, cap = StrokeCap.Round, join = StrokeJoin.Round)) } }
}

/** Sélection « goutte » : le bord qui avance est rapide, l'autre le rattrape en rebondissant. */
@Composable
fun Modifier.goutte(n: Int, choix: Int, c: Color, marge: Dp = 4.dp): Modifier {
    var avant by remember { mutableIntStateOf(choix) }; var versDroite by remember { mutableStateOf(true) }
    if (choix != avant) { versDroite = choix > avant; avant = choix }
    val vif = spring<Float>(.82f, 620f); val lent = spring<Float>(.66f, 210f)
    val g = animateFloatAsState(choix.toFloat(), if (versDroite) lent else vif, label = "g")
    val d = animateFloatAsState(choix + 1f, if (versDroite) vif else lent, label = "d")
    return drawBehind {
        if (choix >= 0) {
            val w = size.width / n; val m = marge.toPx(); val x1 = (g.value * w + m).coerceAtLeast(m); val x2 = (d.value * w - m).coerceAtMost(size.width - m)
            drawRoundRect(c, Offset(x1, m), Size((x2 - x1).coerceAtLeast(0f), size.height - 2 * m), CornerRadius(size.height / 2))
        }
    }
}

@Composable
fun Gouttes(options: List<String>, choix: Int, m: Modifier = Modifier, action: (Int) -> Unit) {
    val t = LocalT.current
    Row(m.height(50.dp).clip(CircleShape).background(t.champ).border(1.dp, t.bord, CircleShape).goutte(options.size, choix, t.bouton)) {
        options.forEachIndexed { i, o ->
            val c by animateColorAsState(if (i == choix) t.surBouton else t.encre, tween(260), label = "c")
            Box(Modifier.weight(1f).fillMaxHeight().clickable(null, null, role = Role.Tab) { action(i) }.semantics { selected = i == choix }, Alignment.Center) { T(o, taille = 14.sp, gras = 700, c = c, lignes = 1) }
        }
    }
}

@Composable
fun Champ(label: String, valeur: String, m: Modifier = Modifier, type: KeyboardType = KeyboardType.Text, secret: Boolean = false, erreur: Boolean = false, change: (String) -> Unit) {
    val t = LocalT.current
    Column(m, Arrangement.spacedBy(6.dp)) {
        T(label, taille = 13.sp, c = t.doux)
        BasicTextField(valeur, change, Modifier.fillMaxWidth().semantics { contentDescription = label }, singleLine = true, cursorBrush = SolidColor(t.encre),
            textStyle = TextStyle(t.encre, 16.sp, FontWeight(600), fontFamily = Manrope), keyboardOptions = KeyboardOptions(keyboardType = type),
            visualTransformation = if (secret) PasswordVisualTransformation() else VisualTransformation.None,
            decorationBox = { champ -> Box(Modifier.height(50.dp).clip(RoundedCornerShape(16.dp)).background(t.champ).border(1.dp, if (erreur) t.alerte else t.bord, RoundedCornerShape(16.dp)).padding(horizontal = 16.dp), Alignment.CenterStart) { champ() } })
    }
}

@Composable
fun Ligne(a: String, b: String) = Row(Modifier.fillMaxWidth(), Arrangement.spacedBy(12.dp)) { T(a, Modifier.weight(1f), c = LocalT.current.doux); T(b, gras = 700) }

@Composable
fun Pastille(texte: String, c: Color) = Row(Modifier.clip(CircleShape).background(LocalT.current.champ).padding(horizontal = 13.dp, vertical = 6.dp), Arrangement.spacedBy(7.dp), Alignment.CenterVertically) {
    Box(Modifier.size(8.dp).clip(CircleShape).background(c)); T(texte, taille = 13.sp, gras = 700, c = c)
}

@Composable
fun Plaque(texte: String) = Box(Modifier.clip(RoundedCornerShape(7.dp)).background(Color.White).border(2.dp, Color(0xFF0A1330), RoundedCornerShape(7.dp)).padding(horizontal = 9.dp, vertical = 2.dp)) {
    Text(texte, color = Color(0xFF0A1330), fontSize = 13.sp, fontWeight = FontWeight(800), fontFamily = Manrope, letterSpacing = .8.sp)
}

@Composable
fun Anneau(part: Float, taille: Dp, c1: Color, c2: Color, contenu: @Composable () -> Unit) {
    val p by animateFloatAsState(part.coerceIn(0.02f, 1f), spring(.8f, 60f), label = "anneau"); val piste = LocalT.current.champ
    Box(Modifier.size(taille).drawBehind {
        val e = 15.dp.toPx(); val o = Offset(e / 2, e / 2); val s = Size(size.width - e, size.height - e)
        drawArc(piste, 0f, 360f, false, o, s, style = Stroke(e))
        drawArc(Brush.linearGradient(listOf(c1, c2)), -90f, 360 * p, false, o, s, style = Stroke(e, cap = StrokeCap.Round))
    }, Alignment.Center) { contenu() }
}

// ---- Dessin de la voiture, utilisé tant que l'agence n'a pas ajouté de photo
private class Forme(corps: String, vitres: List<String>) {
    val corps = PathParser().parsePathString(corps + "L548.4 198A54 54 0 1 0 441.6 198L203.4 198A54 54 0 1 0 96.6 198Z").toPath()
    val vitres = vitres.map { PathParser().parsePathString(it).toPath() }
}
private val FORMES by lazy {
    mapOf(
        "citadine" to Forme("M38 196C30 184 29 160 44 150C62 137 112 127 174 120C214 86 250 62 300 56C360 47 450 47 508 56C536 66 562 96 578 119C598 126 606 140 607 160C608 179 606 190 598 198",
            listOf("M194 117C228 90 260 71 302 66L330 65L330 115Z", "M342 64C400 60 460 61 502 67C522 76 542 96 554 113L342 115Z")),
        "berline" to Forme("M38 196C30 184 29 160 44 150C62 137 112 127 174 120C214 88 250 64 300 58C330 55 366 54 396 57C436 63 476 90 502 112C540 116 574 118 586 121C606 128 611 144 610 164C610 182 606 192 598 198",
            listOf("M194 117C228 91 260 72 302 67L330 66L330 115Z", "M342 66L392 67C422 72 454 92 478 112L342 115Z")),
        "suv" to Forme("M38 196C30 184 29 152 46 138C68 124 116 115 168 108C200 76 230 45 276 39C338 32 456 33 522 40C552 46 574 80 586 108C603 116 609 132 608 158C608 180 606 190 598 198",
            listOf("M188 105C216 80 242 55 280 50L324 49L324 103Z", "M336 49L436 50L436 103L336 103Z", "M448 50L508 52C530 60 548 82 560 102L448 103Z")))
}
private fun chemin(s: String) = PathParser().parsePathString(s).toPath()
private val SEUIL by lazy { chemin("M206 184L439 184L442 198L203 198Z") }
private val REFLET by lazy { chemin("M50 147C170 131 430 126 600 146") }
private val JOINTS by lazy { chemin("M336 119C338 145 336 170 332 184M452 119C458 140 452 160 438 172M206 122C196 146 200 170 210 184") }
private val PHARE by lazy { chemin("M42 151C58 144 80 141 98 142C92 152 84 156 72 157C60 158 50 160 41 163Z") }
private val FEU by lazy { chemin("M586 127C600 134 606 148 606 162L584 156C582 144 582 134 586 127Z") }
private val RETRO by lazy { chemin("M172 105h24c7 0 11 6 11 14l-33 1c-8 0-10-15-2-15z") }

@Composable
fun DessinVoiture(forme: String, couleur: String, m: Modifier = Modifier) {
    val f = FORMES[forme] ?: FORMES.getValue("citadine")
    val p = Color(runCatching { android.graphics.Color.parseColor(couleur) }.getOrDefault(0xFF2463D1.toInt()))
    Canvas(m.aspectRatio(640 / 250f)) {
        scale(size.width / 640f, Offset.Zero) {
            drawOval(Color.Black.copy(alpha = .42f), Offset(24f, 227f), Size(592f, 18f))
            drawPath(f.corps, Brush.verticalGradient(0f to lerp(p, Color.White, .42f), .45f to p, .62f to lerp(p, Color.Black, .12f), 1f to lerp(p, Color.Black, .5f), startY = 40f, endY = 200f))
            clipPath(f.corps) {
                drawRect(Color.Black.copy(alpha = .2f), Offset(20f, 172f), Size(600f, 34f))
                drawPath(REFLET, Color.White.copy(alpha = .55f), style = Stroke(5f, cap = StrokeCap.Round))
            }
            val verre = Brush.linearGradient(0f to Color(0xFF6F8BA8), .35f to Color(0xFF1B2A3C), .6f to Color(0xFF0B121C), .78f to Color(0xFF2D4258), 1f to Color(0xFF0E1622), start = Offset(200f, 50f), end = Offset(540f, 130f))
            f.vitres.forEach { drawPath(it, verre); drawPath(it, Color(0xFF05080D), style = Stroke(4f, join = StrokeJoin.Round)) }
            drawPath(SEUIL, Color(0xBF0A0D12)); drawPath(JOINTS, Color.Black.copy(alpha = .32f), style = Stroke(1.6f)); drawPath(RETRO, lerp(p, Color.Black, .2f))
            for (x in listOf(292f, 410f)) drawLine(lerp(p, Color.White, .6f), Offset(x, 134f), Offset(x + 24, 134f), 5f, StrokeCap.Round)
            drawPath(PHARE, Color(0xFFFFF6D0)); drawPath(FEU, Color(0xFFFF3B30))
            for (x in listOf(150f, 495f)) {
                val o = Offset(x, 190f); val jante = Brush.linearGradient(listOf(Color.White, Color(0xFF8F9AA8), Color(0xFFE4E9EF)), Offset(x - 32, 158f), Offset(x + 32, 222f))
                drawCircle(Color(0xFF0A0D12), 47f, o); drawCircle(Color(0xFF1A2029), 33f, o)
                for (k in 0 until 5) { val a = Math.toRadians(k * 72.0 - 90); drawLine(jante, o, Offset(x + 29 * Math.cos(a).toFloat(), 190 + 29 * Math.sin(a).toFloat()), 9f, StrokeCap.Round) }
                drawCircle(jante, 32f, o, style = Stroke(5f)); drawCircle(Color(0xFFE8EDF3), 9f, o); drawCircle(Color(0xFF5A6572), 4f, o)
            }
        }
    }
}

/** Barre d'onglets en verre, posée au-dessus du contenu. */
@Composable
fun BarreOnglets(fond: Backdrop, onglets: List<Pair<String, String>>, choix: Int, m: Modifier = Modifier, action: (Int) -> Unit) {
    val t = LocalT.current
    Row(m.fillMaxWidth().height(70.dp).verreFlottant(fond).goutte(onglets.size, choix, t.encre.copy(alpha = .16f), 6.dp)) {
        onglets.forEachIndexed { k, (nom, icone) ->
            Column(Modifier.weight(1f).fillMaxHeight().touche(role = Role.Tab) { action(k) }.semantics { selected = choix == k }, Arrangement.Center, Alignment.CenterHorizontally) { Icone(icone, 23.dp, t.encre); T(nom, taille = 11.sp, gras = 800) }
        }
    }
}

/** Couleurs Material (calendrier, dialogues, feuilles) alignées sur le thème. */
@Composable
fun MyCarTheme(clair: Boolean, contenu: @Composable () -> Unit) {
    val t = if (clair) Jour else Nuit
    val c = if (clair) lightColorScheme(primary = Color(0xFF1D55C0), surface = t.feuille, surfaceContainerHigh = t.feuille, onSurface = t.encre, primaryContainer = Color(0xFFCFE0FF), onPrimaryContainer = t.encre)
    else darkColorScheme(primary = Color(0xFF8AB6FF), surface = t.feuille, surfaceContainerHigh = t.feuille, onSurface = t.encre, primaryContainer = Color(0xFF274B8F), onPrimaryContainer = t.encre)
    MaterialTheme(c) { CompositionLocalProvider(LocalT provides t, content = contenu) }
}

/** Message bref en haut de l'écran. */
@Composable
fun BoxScope.Annonce(message: String?, fini: () -> Unit) {
    val t = LocalT.current
    AnimatedVisibility(message != null, Modifier.align(Alignment.TopCenter).statusBarsPadding().padding(12.dp), enter = slideInVertically(spring(.6f, 380f)) { -it * 2 } + fadeIn(), exit = slideOutVertically { -it * 2 } + fadeOut()) {
        var texte by remember { mutableStateOf("") }; message?.let { texte = it }
        Box(Modifier.clip(CircleShape).background(t.bouton).padding(horizontal = 22.dp, vertical = 14.dp)) { T(texte, gras = 700, c = t.surBouton) }
    }
    LaunchedEffect(message) { if (message != null) { delay(4500); fini() } }
}

@Composable
fun Vide(titre: String, aide: String, action: (@Composable () -> Unit)? = null) = Column(Modifier.fillMaxWidth().verre().padding(26.dp), Arrangement.spacedBy(8.dp)) {
    T(titre, taille = 19.sp, gras = 800); T(aide, c = LocalT.current.doux); action?.let { Spacer(Modifier.height(8.dp)); it() }
}

@Composable
fun Titre(t: String, m: Modifier = Modifier) = T(t, m, 31.sp, 800)
