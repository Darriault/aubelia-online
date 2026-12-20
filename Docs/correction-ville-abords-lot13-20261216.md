# Correction ville + Abords — lot 13, 2026-12-16 (local seulement)

Suite à la tournée Play du lot 12 (planches
`Captures/correction-ville-abords-20261216/planche-ville-intermediaire-12-20261216-1443.jpg`
et `...-tous-points-20261216-1444.jpg`, relues). Demande de Dave :
sol comme avant moins intense, maisons intermédiaires essentielles
(centres 16,1-21,8 m — **plan non rebougé**). Aucun accès PC/SSH,
aucun Play prétendu, placements `Dave*` intacts (builders qui
régénèrent leurs propres racines). Aucun design par code : images
et modèles existants seulement, fondu/recoloration/pose.

Planche de contrôle des textures :
`Captures/correction-ville-abords-20261216/planche-textures-lot13-20261216.jpg`
(avant/après relus : mélange doux et pavés doux nettement moins
contrastés, eau lisible sans turquoise, herbe variée olive).

## Constat mesuré (cause du défaut ville)

Le lot 12 avait adouci la **teinte** des pavés, mais le contraste
est dans le **dessin image** : écart-type de luminance
`paves_place_reference` 0,168, `melange_paves_terre_reference`
0,141 (p10 0,21 / p90 0,57), contre `terre_battue_v7` 0,034.
D'où « gros pavés très contrastés presque partout » en Play malgré
la teinte douce. Les anneaux de place, eux, étaient OK : inchangés.

## Ville — terre douce, bord discret, pierre aux seuils

Images dérivées par fondu/recoloration des existantes
(`TexturesSolReference/`, cartes normale/occlusion adoucies) :

- `melange_paves_terre_doux_20261216` : mélange 40 % + terre 60 %,
  contraste compressé ×0,78, désaturé — écart-type 0,047,
  p10 0,32 / p90 0,44.
- `terre_battue_douce_20261216` : chemin beige des Abords validé
  en Play au lot 12, cartes terre v7 adoucies.
- `paves_place_doux_20261216` : pavés contraste ×0,58, ombres
  relevées — écart-type 0,096. **Seuils/porches seulement.**

Pose (largeurs contenues, avant → après) :

- **Anneau** : fondu demi 6,2/4,8 → 5,4/4,2 m ; bord pierre
  discret mélange doux demi 2,55 m ; cœur terre battue douce
  demi 2,12 m ; usure mélange fondue α0,30 demi 1,35 m au centre.
  Plus aucun pavé plein en anneau.
- **Radiales** : fondu 9,4 → 8,2 m, bord discret 6,2 m, cœur
  terre 5,3 m, usure fondue 3,4 m (avant pavés pleins 5,2 m).
- **Rues de place** : largeurs 3,8-4,8 → 3,5-4,4 m, même
  empilement bord discret / cœur terre / usure ; chemin hors
  murs en terre douce seule ; transitions place α0,38/0,22/0,10
  → 0,30/0,18/0,08 en mélange doux.
- **Cours 2e anneau** : cœur terre douce 0,68×rayon, bord discret
  en anneau 0,68-0,88×, fondu 0,88-1,12×, **seuil pavés doux**
  disque r=1,9 m devant chaque porche. Seuils aussi devant les
  5 porches du 1er rang (mairie/auberge/taverne/maison/marché).
- **Allées** : fondu 4,6 m, bord discret 3,2 m, cœur terre 2,5 m.
- **Base** : mélange terre/herbe douce inchangé, zones tonales
  alphas encore abaissés (herbe 0,52→0,44, terre 0,58→0,50).
- Normale/occlusion des sols doux abaissées (0,35/0,35 et
  0,30/0,30, paramètres optionnels nouveaux de
  `PaletteOliveT1.MateriauSolReference/MateriauFonduSol`, défauts
  inchangés pour les autres appelants).
- Surfaces physiques recalées sur les nouveaux noms : Pavé =
  anneaux de place + seuils + bords discrets ; Terre = cœurs
  terre douce, cours/allées terre, nappe, potagers, hors murs ;
  fondus alpha sans collider.

## Abords — ruisseau visible, rochers, herbe variée

- **Cause de l'eau invisible, mesurée dans le code** : berge et
  lit étaient au tri transparent par défaut (-20), donc dessinés
  **après** l'eau (-30) ; le lit, opaque au centre (α255),
  couvrait la surface. Tri explicite corrigé : berge -32 <
  lit -31 < eau -30 (files de tri matériau 2998/2999/3000
  inchangées).
- **Eau** : image dérivée `eau_ruisseau_claire_20261216` (même
  dessin `eau_riviere_iter7`, gamma relevé — centre avant
  RGB ~37/45/38 quasi noir — teinte bleu-vert contenue, alpha de
  rive élargi ×1,75), largeur au pont 3,0 → 3,5 m (tablier
  4,25 m), hauteur +0,055 → +0,085 m sur terrain lissé, plate en
  travers. Nom d'objet « Eau du ruisseau… » et matériau
  `T1_EauRuisseau` conservés : `EauAnimeeAubelia` classe et fait
  toujours défiler image + normale, contact physique et gué
  inchangés, aucun collider d'eau comme avant.
- **Pierres de berge** : boîtes `mur_pierre` (dalles
  rectangulaires sombres en capture) remplacées par le modèle
  rocher PolyHaven CC0 existant, enfoncé de 0,28×taille,
  tailles 0,55-1,15 m, rotations libres, absences 38 %, hors
  tablier (|x-2| ≥ 3,6) et hors chemin (≥ 4,6 m de l'axe).
- **Herbe** : textures dérivées `herbe_abords_variee_20261216`
  (fine + plaques mélange terre/herbe fondues) et
  `herbe_abords_claire_variee_20261216`, tuiles terrain 13/19 →
  11/17 m non multiples, normale 0,18/0,15 → 0,15/0,12, splat
  claire renforcée à trois échelles (poids max ~1,25+0,55+0,7),
  teinte claire chaude distincte. Olive douce, jamais lime,
  aucun motif miroir, centre dégagé et chemin beige inchangés.

## QA tournée — enseignes recadrées

Tournée lot 12 : point musée caméra dans le toit de l'auberge
(joueur à 2,8 m de la façade, caméra 13,1 m derrière lui dans
l'emprise auberge), enseignes peu visibles (joueur à ~4 m,
façade coupée en haut de cadre). Points 04c-04m recalculés hors
moteur : joueur à **6,5 m** de l'enseigne/portail, angle ≤ 35°
de la normale de façade (panneau 1,08 m lisible, pas de profil),
segment caméra (preset basse 15 m / 29°) à ≥ 6,2 m de tout
centre de bâtiment voisin, caméra dans l'enceinte. Musée :
joueur (-32,0 ; 18,4), caméra ≈ (-27,1 ; 6,3), dégagement
segment 9,7 m. Aucun ancrage déplacé, seuls les points QA.

## Fichiers modifiés/créés (local seulement)

Code :
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/PaletteOliveT1.cs`
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/AgrandirVilleT1.cs`
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/ConstruirePlaceVilleT1.cs`
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/ConstruirePremierPlanSolT1.cs`
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/ConstruireAbordsT1.cs`
- `Assets/Aubelia/PortComplet/IntegrationT1/Editor/TourneeQaT1.cs`
- `Assets/Aubelia/PortComplet/IntegrationT1/Editor/ConstruireSceneT1Complete.cs`
  (surfaces physiques seulement)

Images dérivées (fondu/recoloration d'existantes) :
- `Assets/Aubelia/PortComplet/Monde/T1/TexturesSolReference/melange_paves_terre_doux_20261216.png`
  + `_Normal/_MetalSmooth/_Occlusion`
- `Assets/Aubelia/PortComplet/Monde/T1/TexturesSolReference/terre_battue_douce_20261216.png`
  + `_Normal/_MetalSmooth/_Occlusion`
- `Assets/Aubelia/PortComplet/Monde/T1/TexturesSolReference/paves_place_doux_20261216.png`
  + `_Normal/_MetalSmooth/_Occlusion`
- `Assets/Aubelia/PortComplet/Monde/T1/TexturesOlive/eau_ruisseau_claire_20261216.png`
- `Assets/Aubelia/PortComplet/Monde/T1/TexturesOlive/herbe_abords_variee_20261216.png`
- `Assets/Aubelia/PortComplet/Monde/T1/TexturesOlive/herbe_abords_claire_variee_20261216.png`

Contrôle + rapport :
- `Captures/correction-ville-abords-20261216/planche-textures-lot13-20261216.jpg`
- `Docs/correction-ville-abords-lot13-20261216.md` (ce rapport)

Plan non touché : `PlanVilleVasteT1.cs` (centres 16,1-21,8 m),
anneaux de place, chemin des Abords, pont/collisions, ancrages.

## Vérification locale (pas de Play)

- Équilibres accolades/parenthèses/crochets des 7 fichiers ;
  signatures relues (`RubanContinu` plat/tri, `Chemin`,
  `DisqueIrregulier`, `AnneauIrregulier`, `ModeleExistant`) ;
  références textures vérifiées sur disque (base + 3 cartes) ;
  aucun appel restant à `paves_place_reference` /
  `melange_paves_terre_reference` dans les builders ville.
- Statistiques d'images mesurées (voir ci-dessus) et planche
  avant/après relue visuellement.
- Géométrie QA calculée hors moteur (distances joueur/enseigne,
  dégagements caméra). Pas de compilateur C#/Unity dans la VM :
  compilation et verdict visuel au rebuild/Play sur le PC de Dave.
- Risques nommés : usure fondue centrale α0,30 à juger en Play
  (si trop présente, α0,20) ; eau éclaircie à juger sous le pont
  en caméra basse (si trop claire, teinte 0,88) ; splat claire
  renforcée à juger (si plaques trop franches, poids 1,25→0,9) ;
  seuils r=1,9 m devant porches à vérifier visuellement contre
  les marches. Ordre suggéré : transfert du lot, rebuild T1
  complet, tournée QA (points enseignes recadrés, 18-pont),
  comparaison place/anneau/rues contre la référence de Dave.
