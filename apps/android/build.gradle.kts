plugins { id("com.android.application") version "9.3.1" }
android {
    namespace = "org.flightpanel.deck"
    compileSdk = 36
    defaultConfig {
        applicationId = "org.flightpanel.deck"
        minSdk = 26
        targetSdk = 35
        versionCode = 1
        versionName = "0.1.0"
    }
    sourceSets["main"].assets.srcDir("../../licenses")
}
