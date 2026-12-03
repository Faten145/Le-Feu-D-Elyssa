# Lot 2 : bateau, Élissa, transmission, inventaire

## Installation (5 lignes)

1. Fermez Unity. **Remplacez** le dossier `Assets/_Project` du projet par le dossier `_Project` du zip. Les fichiers du Lot 1 ont été mis à jour.
2. Ouvrez Unity et attendez la compilation : la console ne doit afficher aucune erreur rouge. Le package *uGUI* (`com.unity.ugui`) doit être présent ; il est déjà ajouté au manifest.
3. Appuyez sur **Play** : `IntroBootstrap` est créé automatiquement si la scène n'en contient pas.
4. Laissez-vous guider. Pendant la transmission, un **anneau lumineux** apparaît en bas de l'écran : appuyez sur **Espace** (ou Entrée, ou le bouton Sud de la manette) pour prendre l'objet. Sans action de votre part, l'enfant le prend tout seul au bout de 3,5 s.
5. Touche **2** : sauter directement à la transmission. Touche **1** : revenir à l'arrivée.

## Ce qui a été ajouté

| Élément | Fichier(s) |
|---|---|
| Lecture du CSV, validation (polygone simple, sens, points par partie) | `Geo/ContourLoader.cs`, `ContourData.cs`, `PolygonUtil.cs` |
| Bateau phénicien (coque paramétrique, proue en tête de cheval, voile pourpre animée, avirons) | `Characters/BoatBuilder.cs` |
| Flottaison réelle (même fonction de vagues que le shader) | `Characters/BoatController.cs` |
| Élissa et l'enfant (silhouettes, marche, gestes, saut, fondu) | `Characters/FigureBuilder.cs`, `FigureAnimator.cs` |
| Shader des personnages : contre-jour, liseré, lanterne, fondu tramé, ombres | `Shaders/TunisieFigure.shader` |
| Lanterne (flamme HDR, Point Light, balancement) | `Gameplay/LanternLight.cs` |
| Peau roulée, papier roulé | `Gameplay/HeldItem.cs` |
| États de la scène (pour les sauts de phase) | `Gameplay/StoryCast.cs` |
| Détails de la plage (palmiers, figuier de Barbarie, amphores, filet, barque, colonne, maisons blanches à porte bleue, jasmin) | `Procedural/PropFactory.cs`, `Shapes.cs`, `ModelSlot.cs` |
| Sous-titres FR/EN/AR, inventaire, papier-indice, invite | `UI/*.cs` |
| Phases A et B complètes | `Phases/ArrivalPhase.cs`, `Phases/TransmissionPhase.cs` |

## Remplacer un modèle plus tard (slots)

Sélectionnez `IntroBootstrap`, dépliez **Settings**, puis :
- **Props** : *Palm Prefab*, *Amphora Prefab*, etc. Un prefab glissé ici remplace le modèle procédural.
- **Boat** : *Model Override*. Le pivot doit être à la ligne de flottaison, la proue vers +Z. Un enfant nommé `ProwAnchor` indique où se tient Élissa.
- **Cast** : *Elissa Model*, *Child Model*, *Lantern Model*. Le pivot doit être au sol, le regard vers +Z. Des enfants nommés `HandL`, `HandR` et `Belt` servent d'attaches.

## Sous-titres arabes

- Dans *Settings > Ui > Language*, choisissez **Arabic**.
- Sans police fournie, Unity utilise les polices de Windows (Arial ou Segoe UI couvrent l'arabe).
- Pour un rendu fiable, glissez une police **Amiri** ou **Noto Naskh Arabic** (TTF) dans *Arabic Font*.
- La mise en forme (lettres liées, droite à gauche) est faite par `ArabicShaper.cs`. Les diacritiques, comme la shadda de « تبّع », sont retirés car ils s'affichent mal sans moteur de mise en forme.

## Checklist de test

- [ ] La console affiche 3 lignes `[Intro] Contour partie …` avec « polygone simple ✓ » (324, 23 et 15 points). L'overlay F1 affiche le même résumé.
- [ ] Le bateau sort de la brume avec sa voile rayée en contre-jour. Il tangue et roule sur les vagues, sans flotter au-dessus de l'eau ni s'y enfoncer.
- [ ] Élissa est visible debout à l'avant, lanterne allumée dans une main, peau roulée dans l'autre.
- [ ] À l'arrêt : `BoatArrived`, transition fluide de la caméra vers Élissa, saut dans l'eau, marche vers le sable.
- [ ] La plage montre la barque colorée, le filet, les amphores, les palmiers, la colonne, le figuier de Barbarie et le jasmin. Les maisons blanches sont au loin sur le promontoire.
- [ ] Transmission : la lanterne passe de main en main (petit flash), puis vient la peau, puis le papier.
- [ ] Le papier s'ouvre en plein écran (contour en pointillés + flamme, sans texte) pendant 3 s, puis vole vers l'inventaire.
- [ ] Le sous-titre « Suis la lumière, ya weldi. » s'affiche, puis Élissa s'éloigne et disparaît.
- [ ] `ItemsGiven` apparaît dans la console, puis les phases suivantes sont sautées jusqu'à `SceneComplete`.
- [ ] Les touches 1 et 2 relancent proprement chaque phase, y compris en plein milieu d'une phase.
- [ ] FPS ≥ 60.

## Problèmes probables

| Symptôme | Cause | Correction |
|---|---|---|
| Personnages ou bateau roses | Shader `Tunisie/Figure` non compilé, ou champ *Shaders > Figure* vide | Sélectionnez `TunisieFigure.shader` et lisez les erreurs. Retirez puis remettez `IntroBootstrap` pour remplir le champ. |
| Erreur sur `UnityEngine.UI` | Package uGUI absent | *Window > Package Manager > Unity Registry > uGUI* |
| Aucune ombre des personnages | Ombres désactivées dans l'URP Asset | Cochez *Main Light > Cast Shadows* et réglez *Shadow Distance* ≥ 40. |
| Sous-titre arabe en carrés | Police sans le bloc *Arabic Presentation Forms-B* | Assignez Amiri ou Noto Naskh Arabic. |
| Petit à-coup au lancement (~0,3 s) | Dessin du papier et des textures au démarrage | Normal, une seule fois au lancement. |
