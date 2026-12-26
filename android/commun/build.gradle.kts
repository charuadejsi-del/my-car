plugins {
    id("com.android.library")
    id("org.jetbrains.kotlin.plugin.compose")
}

android {
    namespace = "app.mycar.commun"
    compileSdk { version = release(37) { minorApiLevel = 2 } }
    defaultConfig { minSdk = 28 }
    buildFeatures { compose = true }
    compileOptions { sourceCompatibility = JavaVersion.VERSION_17; targetCompatibility = JavaVersion.VERSION_17 }
}

dependencies {
    api(platform("androidx.compose:compose-bom:2026.12.00"))
    api("androidx.compose.foundation:foundation")
    api("androidx.compose.material3:material3")
    api("androidx.activity:activity-compose:1.13.1")
    api("androidx.lifecycle:lifecycle-viewmodel-compose:2.10.0")
    api("androidx.lifecycle:lifecycle-runtime-compose:2.10.0")
    api("androidx.work:work-runtime-ktx:2.11.0")
    api("io.github.kyant0:backdrop:2.0.2")
    implementation("io.github.kyant0:shapes:1.2.1")
}
