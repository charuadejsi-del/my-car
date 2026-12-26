package app.mycar.commun

import java.time.Instant
import java.time.LocalDate
import java.time.ZoneId
import java.time.format.DateTimeFormatter
import java.util.Locale

val ZONE: ZoneId get() = ZoneId.systemDefault()
private val COURT = DateTimeFormatter.ofPattern("EEE d MMM", Locale.FRANCE)
private val HEURE = DateTimeFormatter.ofPattern("HH:mm")
fun LocalDate.court(): String = COURT.format(this)
fun Instant.court(): String = COURT.format(atZone(ZONE))
fun Instant.complet(): String = court() + ", " + HEURE.format(atZone(ZONE))
fun Int.da(): String = "%,d".format(Locale.US, this).replace(',', '\u00A0') + "\u00A0DA"
fun joursTxt(n: Int) = if (n > 1) "$n jours" else "$n jour"
