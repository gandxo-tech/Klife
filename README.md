# Klife Run

Runner sans fin pour Android, écrit en **Kotlin natif** — aucun Unity, aucune licence,
aucun compte à créer. Le rendu est fait en Canvas 2D, la boucle de jeu tourne dans un
`SurfaceView`.

## Le jeu

Une capsule fonce sur une route de nuit divisée en trois couloirs.

- **Glisser à gauche / à droite** : changer de couloir.
- **Glisser vers le haut** ou **taper** : sauter.
- Les caisses basses (orange) se sautent, les blocs hauts (rouge) s'esquivent.
- La vitesse et la cadence des obstacles augmentent avec le temps.
- Score au temps survécu ; le meilleur score est conservé sur l'appareil (`SharedPreferences`).
- Game Over : toucher l'écran pour rejouer.

## Compiler

Prérequis : **JDK 17** et le **SDK Android** (plateforme 34 + build-tools 34.0.0).
Le plus simple reste d'installer **Android Studio**, qui fournit les deux.

```bash
# avec Android Studio : ouvrir le dossier, puis Run
# en ligne de commande :
export JAVA_HOME=/chemin/vers/jdk-17
export ANDROID_HOME=/chemin/vers/Android/Sdk
echo "sdk.dir=$ANDROID_HOME" > local.properties

./gradlew assembleDebug
```

L'APK sort dans `app/build/outputs/apk/debug/app-debug.apk`.

Installation sur un téléphone branché en USB (débogage activé) :

```bash
adb install -r app/build/outputs/apk/debug/app-debug.apk
```

## Compilation automatique (GitHub Actions)

`.github/workflows/android.yml` compile l'APK à chaque push sur `main` (ou manuellement
via **Actions > Android build > Run workflow**). Le runner installe le JDK 17 et le SDK
Android, puis publie l'artefact **KlifeRun-android**.

Aucun secret ni licence n'est nécessaire : la chaîne Android est entièrement libre.

## Structure

```
app/build.gradle.kts                        configuration du module (SDK 24 → 34)
app/src/main/AndroidManifest.xml            activité plein écran, orientation portrait
app/src/main/kotlin/com/klife/run/
    MainActivity.kt                         point d'entrée, pause/reprise
    GameView.kt                             boucle de jeu, physique, rendu, entrées tactiles
.github/workflows/android.yml              build CI
gradle/wrapper/                            wrapper Gradle 8.9
```

## Réglages utiles

Tout est regroupé en haut de `GameView.kt` :

| Variable | Effet |
|---|---|
| `gravity`, `jumpSpeed` | hauteur et durée du saut |
| `speed` (départ) et `elapsed * 6f` | vitesse initiale et accélération |
| `spawnInterval` | intervalle entre deux obstacles |
| `Math.random() < 0.35` | proportion d'obstacles hauts |
