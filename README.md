# Klife Run

Petit jeu mobile Android (Unity 2022.3, C#) : un runner sans fin sur trois couloirs.

Le joueur fonce sur une route de nuit. Des caisses basses se sautent, des blocs hauts
s'obstinent et doivent être évités en changeant de couloir. La vitesse et la fréquence des
obstacles augmentent avec le temps ; le score monte tant que vous êtes en vie, et le meilleur
score est conservé sur l'appareil.

## Commandes

| Action | Mobile | Clavier (éditeur Unity) |
| --- | --- | --- |
| Couloir gauche | glisser à gauche | `←` / `A` / `Q` |
| Couloir droit | glisser à droite | `→` / `D` |
| Sauter | glisser vers le haut ou appuyer | `Espace` / `↑` / `Z` / `W` |

## Structure

```
Assets/
  Scenes/Game.unity      Scène unique : un seul GameObject (GameBootstrap)
  Scripts/
    GameBootstrap.cs     Construit la scène au démarrage (caméra, route, joueur, HUD)
    PlayerController.cs  Couloirs, saut, gestes tactiles, collisions
    GameManager.cs       Score, meilleur score, fin de partie, redémarrage
    ObstacleSpawner.cs   Apparition des obstacles et difficulté croissante
    Obstacle.cs          Défilement et test de collision par boîtes
    RoadStripes.cs       Pointillés défilants (sensation de vitesse)
```

Tout l'univers est généré par code au lancement : aucun prefab, aucun asset binaire à gérer.
La scène ne contient qu'un objet portant `GameBootstrap`, ce qui la rend lisible en diff Git.

## Ouvrir le projet

1. Installer **Unity 2022.3.40f1** via Unity Hub (module *Android Build Support* coché).
2. Ouvrir le dossier du dépôt comme projet Unity.
3. Ouvrir `Assets/Scenes/Game.unity`, puis **Play**.

## Compiler l'APK

### En local

`File > Build Settings > Android > Build`. La scène `Game` est déjà enregistrée dans les
scènes de build.

### Sur GitHub Actions

Le workflow `.github/workflows/android.yml` construit l'APK avec
[GameCI](https://game.ci) et le publie en artefact (`KlifeRun-android`), sur `push` vers
`main` ou manuellement via **Actions > Android build > Run workflow**.

Unity exige une licence pour construire en CI. C'est la seule étape manuelle, à faire une fois.

### Obtenir la licence (Unity Personal, gratuite)

> La licence est gratuite si l'activité rapporte moins de 200 000 $ par an. Il faut simplement
> un compte Unity (<https://id.unity.com>) — c'est le même identifiant que dans Unity Hub.
> La page <https://license.unity3d.com/manual> **n'accepte plus les licences Personal** :
> la méthode actuelle passe par Unity Hub.

1. Installer **Unity Hub** (<https://unity.com/download>) et se connecter avec le compte Unity.
2. Unity Hub > **Preferences / Settings > Licenses > Add** > *Get a free personal license*.
3. Récupérer le fichier de licence que le Hub vient d'écrire :
   - Windows : `C:\ProgramData\Unity\Unity_lic.ulf`
   - macOS : `/Library/Application Support/Unity/Unity_lic.ulf`
   - Linux : `~/.local/share/unity3d/Unity/Unity_lic.ulf`
4. Dans le dépôt : **Settings > Secrets and variables > Actions**, créer
   - `UNITY_LICENSE` : tout le contenu XML du fichier `.ulf`,
   - `UNITY_EMAIL` : l'adresse e-mail du compte Unity,
   - `UNITY_PASSWORD` : son mot de passe.
5. Relancer **Actions > Android build > Re-run** ; l'APK apparaît dans les artefacts du run.

Si le compte se connecte via Google/Apple/Facebook, définir d'abord un mot de passe sur
<https://id.unity.com>. La double authentification (2FA) peut bloquer la réactivation
automatique en CI : la désactiver, ou utiliser un compte Unity dédié.

Le workflow `Unity activation` reste disponible comme secours : il génère le fichier `.alf`
utilisable sur l'ancien portail d'activation manuelle, si votre compte y a encore accès.

Pour une licence Pro, remplacer `UNITY_LICENSE` par les secrets `UNITY_EMAIL`,
`UNITY_PASSWORD` et `UNITY_SERIAL`.

### Sans licence CI : compiler en local

Unity Hub installe l'éditeur 2022.3.40f1 gratuitement. `File > Build Settings > Android > Build`
suffit, sans aucun secret à configurer.

## Personnaliser

- Couleurs, lumière et brouillard : `GameBootstrap.BuildLighting` / `BuildWorld`.
- Vitesse, cadence et difficulté : champs publics de `ObstacleSpawner` (`speed`,
  `startInterval`, `minInterval`, `speedGain`).
- Saut et sensibilité des gestes : champs publics de `PlayerController` (`jumpForce`,
  `laneDistance`, `laneChangeSpeed`) et constante `SwipeThreshold`.
