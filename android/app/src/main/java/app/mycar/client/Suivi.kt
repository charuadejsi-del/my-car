package app.mycar.client

import android.Manifest
import android.app.Application
import android.app.NotificationChannel
import android.app.NotificationManager
import android.app.PendingIntent
import android.content.Context
import android.content.Intent
import android.content.pm.PackageManager
import android.os.Build
import androidx.core.app.NotificationCompat
import androidx.work.Constraints
import androidx.work.CoroutineWorker
import androidx.work.ExistingPeriodicWorkPolicy
import androidx.work.NetworkType
import androidx.work.PeriodicWorkRequestBuilder
import androidx.work.WorkManager
import androidx.work.WorkerParameters
import app.mycar.commun.*
import java.time.Duration
import java.time.Instant
import java.util.concurrent.TimeUnit

class MyCarApp : Application() {
    override fun onCreate() {
        super.onCreate()
        getSystemService(NotificationManager::class.java).createNotificationChannel(
            NotificationChannel("locations", "Mes locations", NotificationManager.IMPORTANCE_HIGH))
    }
}

/** Vérifie régulièrement les réponses de l'agence et prévient la veille de la fin de location. */
class Suivi(ctx: Context, p: WorkerParameters) : CoroutineWorker(ctx, p) {
    override suspend fun doWork(): Result {
        val api = Api(applicationContext)
        if (!api.connecte || api.agence == null) return Result.success()
        val vus = applicationContext.getSharedPreferences("suivi", Context.MODE_PRIVATE)
        try {
            for (d in api.demandes(emptyMap())) if (d.traitee && d.statut != "annulee" && !vus.contains(d.id)) {
                val quoi = if (d.renouvellement) "renouvellement" else "réservation"
                notifier(d.id.hashCode(), if (d.statut == "acceptee") "Votre $quoi est acceptée" else "Votre $quoi est refusée",
                    if (d.statut == "acceptee") "Du ${d.debut.court()} au ${d.fin.court()}" else d.reponse.ifBlank { "Contactez l'agence pour en savoir plus" })
                vus.edit().putBoolean(d.id, true).apply()
            }
            for (l in api.locations()) {
                val reste = Duration.between(Instant.now(), l.fin); val cle = l.id + l.fin
                if (l.enCours && !reste.isNegative && reste.toHours() < 24 && !vus.contains(cle)) {
                    notifier(cle.hashCode(), "Votre location se termine bientôt", "${l.marque} ${l.modele} : retour ${l.fin.complet()}. Vous pouvez la renouveler.")
                    vus.edit().putBoolean(cle, true).apply()
                }
            }
        } catch (e: ApiErreur) { return Result.retry() }
        return Result.success()
    }

    private fun notifier(id: Int, titre: String, texte: String) {
        val c = applicationContext
        if (Build.VERSION.SDK_INT >= 33 && c.checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED) return
        val ouvrir = PendingIntent.getActivity(c, 0, Intent(c, MainActivity::class.java), PendingIntent.FLAG_IMMUTABLE)
        c.getSystemService(NotificationManager::class.java).notify(id, NotificationCompat.Builder(c, "locations").setSmallIcon(R.drawable.icone_auto)
            .setContentTitle(titre).setContentText(texte).setStyle(NotificationCompat.BigTextStyle().bigText(texte)).setContentIntent(ouvrir).setAutoCancel(true).build())
    }

    companion object {
        fun programmer(ctx: Context) {
            WorkManager.getInstance(ctx).enqueueUniquePeriodicWork("suivi", ExistingPeriodicWorkPolicy.KEEP,
                PeriodicWorkRequestBuilder<Suivi>(15, TimeUnit.MINUTES).setConstraints(Constraints.Builder().setRequiredNetworkType(NetworkType.CONNECTED).build()).build())
        }
    }
}
