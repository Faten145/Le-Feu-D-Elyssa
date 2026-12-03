# Lot 1 : mer, ciel, brouillard, lumière, plage, caméra

## Installation (5 lignes)

1. Fermez Unity. Copiez le dossier `_Project` du zip dans le dossier `Assets/` du projet. Si le projet n'est pas en URP, ajoutez `"com.unity.render-pipelines.universal": "17.6.0"` dans `Packages/manifest.json`.
2. Ouvrez Unity et attendez la compilation. L'URP Asset est créé et assigné automatiquement (sinon : *Tools > Tunisie > Configurer URP*). La console ne doit afficher aucune erreur rouge.
3. Créez une scène vide (*File > New Scene > Empty*), puis un GameObject vide auquel vous ajoutez le composant **IntroBootstrap**.
4. Lancez **Play** : la phase A (40 s, trois plans de caméra) se joue, puis les phases pas encore livrées sont sautées jusqu'à `SceneComplete`.
5. Optionnel : *Tools > Tunisie > Créer et enregistrer la scène d'intro* crée `Assets/_Project/Scenes/Intro_Tunisie.unity` et l'ajoute au build.

## Checklist de test

- [ ] Aucune erreur dans la console au lancement. Les messages `[Intro] Phase : Arrivee` puis `[Intro] Événement : SceneComplete` apparaissent au bout d'environ 41 s.
- [ ] Ciel : dégradé doré et orangé vers un mauve en haut, nuages mauves aux bords dorés, disque solaire bas à gauche, avec bloom.
- [ ] Mer : vagues qui bougent, chemin de lumière doré vers le soleil, eau bleu nuit et vert sombre, écume au bord, pas de « trou » à l'horizon.
- [ ] Le raccord mer/ciel à l'horizon est fondu (brouillard teinté du ciel).
- [ ] Plage : sable désaturé, bande mouillée plus sombre au bord, rochers à gauche et à droite, falaise sombre à droite dans la brume.
- [ ] Brume : nappes lentes au-dessus de l'eau, lumineuses côté soleil, sans coupure nette au contact de l'eau.
- [ ] Caméra : léger tremblé, puis fondus fluides vers le travelling au ras de l'eau, puis retour sur la plage.
- [ ] Son : mer et vent en boucle, sans clic audible.
- [ ] Overlay en haut à gauche : phase et FPS. **F1** le masque, **F2** accélère ×4, **1** relance la phase A.
- [ ] FPS ≥ 60 dans la fenêtre Game en 1080p (le chiffre doit être vert).
- [ ] Réglage en direct : pendant le Play, modifiez *IntroBootstrap > Settings > Sky > Sun Elevation* ou *Ocean > Waves* et constatez l'effet immédiat.

## Problèmes probables et causes

| Symptôme | Cause probable | Correction |
|---|---|---|
| Tout est rose | Projet non URP, ou shader non compilé | Vérifiez *Project Settings > Graphics* (URP Asset) et la console des shaders (sélectionnez `TunisieOcean.shader`). |
| `[Intro] Aucun Render Pipeline actif` | Pas d'URP Asset assigné | Assignez l'URP Asset dans *Graphics* **et** dans *Quality*. |
| Pas de bloom ni d'étalonnage | Post-processing désactivé dans le Renderer, ou HDR désactivé | URP Asset : *HDR* coché. Renderer Data : *Post-processing* coché. |
| Écran trop sombre ou trop clair | Écran et réglages différents des miens | *Settings > Post > Post Exposure*, *Sky > Sky Intensity*, *Sky > Sun Shader Intensity*. |
| Brouillard absent **en build** uniquement | Variantes de brouillard retirées du build | Utilisez la scène créée par le menu Tools, ou réglez *Graphics > Shader Stripping > Fog Modes = Custom* avec *Exponential* coché. |
| Mer ou ciel absents **en build** uniquement | Shaders non inclus | Vérifiez que les champs *Shaders* de IntroBootstrap sont remplis, puis enregistrez la scène. |
| Erreur avec `Keyboard`/`InputSystem` | *Active Input Handling* sur Input System sans le package installé | Installez *Input System*, ou passez en *Old*. |
| La plage scintille au loin | Filtrage anisotrope réglé bas | *Quality > Anisotropic Textures = Per Texture*. |
| Petite coupure dans la boucle audio | Compression Vorbis | Sélectionnez le `.wav` et réglez *Compression Format = PCM*. |

À me renvoyer : la console (erreurs et avertissements) et 2 ou 3 captures (plan 1, plan 2, et la scène avec l'overlay FPS visible).
