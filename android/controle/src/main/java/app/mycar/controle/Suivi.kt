package app.mycar.controle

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
import java.util.concurrent.TimeUnit

class ControleApp : Application() {
    override fun onCreate() {
        super.onCreate()
        getSystemService(NotificationManager::class.java).createNotificationChannel(NotificationChannel("societes", "Sociétés", NotificationManager.IMPORTANCE_HIGH))
    }
}

/** Prévient le propriétaire : nouvelle société, abonnement bientôt fini, abonnement terminé. */
class Suivi(ctx: Context, p: WorkerParameters) : CoroutineWorker(ctx, p) {
    override suspend fun doWork(): Result {
        val api = Api(applicationContext); if (!api.connecte) return Result.success()
        val vus = applicationContext.getSharedPreferences("suivi", Context.MODE_PRIVATE)
        fun une(cle: String, titre: String, texte: String) { if (!vus.contains(cle)) { notifier(cle.hashCode(), titre, texte); vus.edit().putBoolean(cle, true).apply() } }
        try {
            for (s in api.societes()) {
                une("n" + s.id, "Nouvelle société : ${s.nom}", "${s.gerant}, ${s.telephone}. ${if (s.demo) "Démo" else "Abonnement"}, ${joursTxt(s.reste)}.")
                if (s.etat == Etat.FINIE) une("f" + s.id + s.fin, "Abonnement terminé : ${s.nom}", "Appelez ${s.gerant} au ${s.telephone} pour le renouveler.")
                else if (s.etat != Etat.BLOQUEE && s.reste <= (if (s.demo) 1 else 5)) une("b" + s.id + s.fin, "${s.nom} : plus que ${joursTxt(s.reste)}", "Fin le ${s.fin.complet()}. Téléphone : ${s.telephone}")
            }
        } catch (e: ApiErreur) { return Result.retry() }
        return Result.success()
    }
    private fun notifier(id: Int, titre: String, texte: String) {
        val c = applicationContext
        if (Build.VERSION.SDK_INT >= 33 && c.checkSelfPermission(Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED) return
        val ouvrir = PendingIntent.getActivity(c, 0, Intent(c, MainActivity::class.java), PendingIntent.FLAG_IMMUTABLE)
        c.getSystemService(NotificationManager::class.java).notify(id, NotificationCompat.Builder(c, "societes").setSmallIcon(R.drawable.icone_auto).setContentTitle(titre).setContentText(texte).setStyle(NotificationCompat.BigTextStyle().bigText(texte)).setContentIntent(ouvrir).setAutoCancel(true).build())
    }
    companion object {
        fun programmer(ctx: Context) {
            WorkManager.getInstance(ctx).enqueueUniquePeriodicWork("suivi", ExistingPeriodicWorkPolicy.KEEP, PeriodicWorkRequestBuilder<Suivi>(15, TimeUnit.MINUTES).setConstraints(Constraints.Builder().setRequiredNetworkType(NetworkType.CONNECTED).build()).build())
        }
    }
}
