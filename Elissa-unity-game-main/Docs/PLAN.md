# Scène d'ouverture « L'arrivée d'Élissa » : plan de réalisation

Unity 6000.6.0f1 · URP · Windows · namespace `Tunisie.Intro` · dossier `Assets/_Project/`

## 1. Décisions d'architecture

| Sujet | Choix | Justification |
|---|---|---|
| Point d'entrée | `IntroBootstrap` construit tout par code | Zéro configuration : scène vide + 1 composant + Play |
| Packages | **Aucun en plus d'URP** (et de l'Input System s'il est déjà actif) | Pas de Cinemachine ni de Splines : leurs API ont changé entre les versions 2→3 ; un `CameraDirector` et une spline Catmull-Rom maison (≈150 lignes) sont plus sûrs. TextMeshPro n'est pas obligatoire (voir §6). |
| Shaders | HLSL écrits à la main : `Tunisie/Ocean`, `Tunisie/Sky`, `Tunisie/Mist` (+ `Tunisie/Map` au Lot 4) | Contrôle total, pas de Shader Graph |
| Objets éclairés par la lanterne | Matériaux **URP/Lit** (sable, rochers, props) | La gestion des lumières additionnelles en Forward+ change de mots-clés selon la version d'URP (`_FORWARD_PLUS` → `_CLUSTER_LIGHT_LOOP`). URP/Lit le gère pour nous. |
| Carte (Lot 4-5) | Shader maison sans lumières : l'éclairage de la lanterne y est un **masque peint** (RenderTexture) | Les zones éclairées « restent allumées » par construction, avec un coût constant |
| Phases | 1 composant `IntroPhaseRunner` par phase, enregistré dans `IntroFlowController` | Modulaire : on ajoute une phase sans toucher aux autres |
| Communication | `IntroEvents` statiques, remis à zéro au lancement du Play | Aucune référence entre scènes |
| Contour | Le CSV est lu en C# (`TextAsset` dans `Resources/Data`) | Conforme à « aucun Python côté Unity » |

### Contradiction résolue dans le cahier des charges

La section ENVIRONNEMENT demande de lire le CSV en C# sans Python. La section ARCHITECTURE parle, elle, d'un script Python qui convertit un GeoJSON. **J'applique la première** : Unity lit `tunisie_contour.csv` tel quel, le valide, construit la spline, triangule le mesh (ear clipping) et calcule la texture de distance (algorithme de Felzenszwalb, en C#). Le Python ne sert que de mon côté :
- `Tools/validate_contour.py` : contrôle croisé (déjà exécuté, résultats en §4) ;
- `Tools/synth_sounds.py` : génère les `.wav` (déjà exécuté, fichiers livrés).

Vous n'avez rien à exécuter. Le papier-indice est dessiné à partir de ce même CSV (aucun GeoJSON n'a été fourni).

## 2. Liste des fichiers (✅ = livré au Lot 1)

```
Assets/_Project/
  Resources/Data/tunisie_contour.csv                ✅ (votre fichier, inchangé)
  Resources/Audio/sea_loop, wind_loop, wood_creak,
                  heartbeat, flame_ignite, flame_loop.wav   ✅
  Shaders/Include/TunisieCommon.hlsl                ✅ globales, bruit, ciel partagé
  Shaders/Include/TunisieWaves.hlsl                 ✅ Gerstner (miroir de WaveFunction.cs)
  Shaders/TunisieOcean.shader                       ✅
  Shaders/TunisieSky.shader                         ✅
  Shaders/TunisieMist.shader                        ✅
  Shaders/TunisieMap.shader                         Lot 4 (sol sombre, pointillés, masque lumière, propagation)
  Shaders/TunisieGlowUnlit.shader                   Lot 3 (lanière lumineuse)
  Scripts/Core/IntroBootstrap.cs                    ✅
  Scripts/Core/IntroSettings.cs                     ✅ tous les réglages exposés
  Scripts/Core/IntroEvents.cs                       ✅
  Scripts/Core/IntroPhase.cs                        ✅ enum + IntroPhaseRunner
  Scripts/Core/IntroContext.cs                      ✅
  Scripts/Core/IntroFlowController.cs               ✅ machine à états + sauts debug
  Scripts/Core/InputBridge.cs                       ✅ #if ENABLE_INPUT_SYSTEM
  Scripts/Core/DebugOverlay.cs                      ✅
  Scripts/Core/ShaderSet.cs, ColorUtil.cs           ✅
  Scripts/Camera/CameraDirector.cs                  ✅ Cut/BlendTo, plans Static/LookAt/Dolly/Follow
  Scripts/Environment/WaveFunction.cs               ✅
  Scripts/Environment/OceanSurface.cs               ✅
  Scripts/Environment/SkyAndLighting.cs             ✅
  Scripts/Environment/PostFxController.cs           ✅
  Scripts/Environment/BeachBuilder.cs               ✅
  Scripts/Environment/MistLayers.cs                 ✅
  Scripts/Procedural/ProceduralTextures.cs          ✅
  Scripts/Procedural/MeshUtil.cs                    ✅
  Scripts/Audio/AmbientAudio.cs                     ✅
  Scripts/Phases/ArrivalPhase.cs                    ✅ (version Lot 1, remplacée au Lot 2)
  Scripts/Editor/TunisieMenu.cs                     ✅ Tools > Tunisie
  -- Lot 2 --
  Scripts/Geo/ContourData.cs, ContourLoader.cs      lecture CSV, validation, projection
  Scripts/Geo/PolygonUtil.cs                        aire, sens, auto-intersection, point-dans-polygone, ear clipping
  Scripts/Procedural/PropFactory.cs                 palmier, figuier de Barbarie, amphore, filet, barque, colonne, maison, jasmin
  Scripts/Procedural/ModelSlot.cs                   remplacement par un vrai modèle importé
  Scripts/Characters/BoatBuilder.cs, BoatController.cs   coque paramétrique, flottaison
  Scripts/Characters/FigureBuilder.cs, FigureAnimator.cs Élissa et l'enfant
  Scripts/Gameplay/LanternLight.cs                  flamme vacillante, Point Light
  Scripts/UI/UiRoot.cs, SubtitleUI.cs, InventoryUI.cs, PaperHintUI.cs, ArabicShaper.cs
  Scripts/Phases/ArrivalPhase.cs (complète), TransmissionPhase.cs
  -- Lot 3 --
  Scripts/Gameplay/RibbonMesh.cs                    ruban sur une liste de points
  Scripts/Gameplay/HideCutter.cs                    découpe en spirale (simple + interactive)
  Scripts/Phases/CutPhase.cs
  -- Lot 4 --
  Scripts/Geo/Spline.cs                             Catmull-Rom centripète, abscisse curviligne
  Scripts/Geo/DistanceField.cs                      texture de distance au contour
  Scripts/Map/MapBuilder.cs, MapReveal.cs           sol sombre, pointillés, masque d'éclairage
  Scripts/Gameplay/OutlineTracer.cs                 déplacement aimanté sur la ligne
  Scripts/Phases/TracePhase.cs
  -- Lot 5 --
  Resources/Data/details_regions.json               positions (lon/lat de lieux réels)
  Scripts/Map/SandFillReveal.cs, DetailSpawner.cs
  Scripts/Phases/ZoomOutPhase.cs, FillPhase.cs
```

**Remarque.** Le cahier des charges écrit « HidCutter » : je l'ai compris comme *HideCutter* (découpe de la peau, *hide* en anglais). Dites-moi si c'est autre chose.

## 3. Ordre de construction

1. **Lot 1**, environnement : globales de lumière → ciel → mer → plage → brume → post-traitement → caméra → flux et debug.
2. **Lot 2**, récit : contour (car le papier-indice en dépend) → PropFactory → bateau et flottaison → silhouettes → caméra bateau puis Élissa → UI (sous-titres, inventaire, papier).
3. **Lot 3** : RibbonMesh (réutilisé par le Lot 4) → découpe simple → découpe interactive.
4. **Lot 4** : spline → mesh de la carte → texture de distance → shader de carte → traceur aimanté → révélation.
5. **Lot 5** : zoom arrière → sable → détails → finitions, profilage, build.

## 4. Données vérifiées (Python, de mon côté)

| Partie | Points | Sens | Aire | Périmètre | Auto-intersections |
|---|---|---|---|---|---|
| 0 Tunisie continentale | 324 | antihoraire | 155 869 km² | 2 538 km | 0 |
| 1 Djerba | 23 | antihoraire | 492 km² | 110 km | 0 |
| 2 Kerkennah | 15 | antihoraire | 116 km² | 62 km | 0 |

- Le point 0 (10,347°E, 36,880°N) se trouve au nord de Carthage : **le tracé part bien de Carthage** sans réindexation.
- Les 11 lieux prévus pour la phase E sont **dans** le polygone : Carthage, Béja, Aïn Draham, Cap Bon, Sahel, Sfax, Kairouan, Tozeur, Djerba (partie 1), Douz, Tataouine. Le C# refera la vérification au chargement.

## 5. Risques techniques et solutions de secours

| Risque | Probabilité | Solution / secours |
|---|---|---|
| API qui changent dans Unity 6.6 (que je ne peux pas tester) | moyenne | J'utilise des API stables depuis 2022 LTS. J'évite `FindObjectsByType` (son paramètre de tri est en cours de dépréciation) et `GetInstanceID`. Vous me collez l'erreur et je corrige. |
| Shaders retirés du build (Shader.Find) | élevée sans précaution | `ShaderSet` sérialisé dans la scène (rempli dans l'éditeur). En secours : *Always Included Shaders*. |
| Variantes de brouillard retirées du build | moyenne | Le menu Tools active le brouillard dans la scène enregistrée. En secours : *Graphics > Fog Modes = Custom* avec *Exponential* coché. |
| Forward+ et lumières ponctuelles sur les shaders maison | moyenne | La lanterne n'éclaire que des matériaux URP/Lit. Sur la carte, la lumière est un masque peint. |
| Arabe dans TextMeshPro ou uGUI | certaine | Mise en forme arabe maison (formes de présentation + RTL), voir §6. |
| Triangulation de 324 points | faible | Ear clipping O(n²) + vérification. En secours : triangulation en éventail depuis un point intérieur, plus mesh de contour. |
| 60 FPS | faible | Mer opaque, une seule lumière ombrée, brume ≤ 100 particules, pas de transparence plein écran. Overlay FPS. |
| Boucles audio avec un clic | faible | Fondu enchaîné à la synthèse. Import en *PCM* ou *Vorbis* conseillé. |

## 6. Sous-titres arabes (proposition)

- **Solution retenue (fiable, sans dépendance)** : un `ArabicShaper.cs` maison convertit le texte en *formes de présentation arabes* (glyphes initiale, médiane, finale, isolée, ligatures lam-alif), puis inverse l'ordre pour l'affichage de droite à gauche. Le texte s'affiche dans uGUI `Text` ou TextMeshPro, sans plugin.
- **À fournir** : une police **TTF qui couvre le bloc *Arabic Presentation Forms-B* (U+FE70–FEFF)**, par exemple **Amiri** ou **Noto Naskh Arabic** (licence OFL, gratuites), à placer dans `Assets/_Project/Resources/Fonts/`. Il me faut aussi **la phrase validée par un locuteur**. Proposition en dialecte tunisien : « تبّع الضوء يا ولدي ».
- Alternative à évaluer : l'*Advanced Text Generator* de UI Toolkit, qui fait la mise en forme arabe nativement dans les versions récentes d'Unity 6. Je ne suis pas certain de son état exact en 6000.6, donc je ne le prends pas comme solution principale.

## 7. Hypothèses (modifiables)

1. Unité : 1 unité = 1 m sur la plage. La carte des phases D et E est à l'échelle 1 unité = 4 km, ce qui donne une carte d'environ 95 × 200 unités. La vitesse du tracé est calculée pour **50 s** de tour complet.
2. Projection : `x_m`/`y_m` (UTM 32N) recentrés. Le nord est en +Z sur la carte.
3. Le joueur fait le tour de la **partie 0** seulement. Djerba et Kerkennah s'allument pendant la propagation (Lot 4).
4. Contrôles : ZQSD/WASD/flèches/stick + **un seul bouton** (Espace/Entrée/bouton Sud/clic). La découpe simple = maintenir le bouton.
5. Sens du tracé : antihoraire, comme dans le CSV (Carthage → Bizerte → frontière ouest → sud → côte est → Carthage).
6. Aucun asmdef (tout est dans Assembly-CSharp) : URP et Input System sont référencés automatiquement.
7. Projet déjà en URP (template *Universal 3D*), espace couleur Linear, HDR activé dans l'URP Asset.
8. Pas de musique. Les sons sont synthétisés et chacun a un slot de remplacement.
9. Les sous-titres FR/EN sont affichés avec uGUI `Text` et la police intégrée `LegacyRuntime.ttf` : rien à importer. TextMeshPro reste possible en option.

## 8. Questions bloquantes (pour les lots 2 et suivants, pas pour le Lot 1)

1. **Arabe** : pouvez-vous fournir la police (Amiri ou Noto Naskh Arabic, TTF) et valider la phrase « تبّع الضوء يا ولدي » ?
2. **« HidCutter »** : s'agit-il bien de la découpe de la peau (*HideCutter*) ?
3. **Active Input Handling** dans *Project Settings > Player* : *Input System*, *Old* ou *Both* ? Le code gère les trois. Je demande seulement pour savoir quoi tester en priorité.
