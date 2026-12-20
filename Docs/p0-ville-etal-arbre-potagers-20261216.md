# P0 ville — étal/arbre/potagers, décor-contre-décor — 2026-12-16

Correctif local du P0-4 de `Docs/animations-ville-parallele-20261216.md`
(étal ouest exactement sous un arbre, arbre/panneau/haies dans les
potagers clôturés, cluster nord-ouest dans une haie), dans le cadre
validé par Dave : ville intermédiaire au sol doux gardée, décoration/
végétation simple vivante, place à fontaine presque sans végétation
et espace de marche dégagé. **Local seulement** : aucun SSH, aucun
transfert, aucun Play, aucune scène/sauvegarde touchée, aucun asset
CC0/monstre/store touché, animations/combat, `PontEvenementsT2.cs`
et `QaPortailsMarche.cs` intacts. Aucun design par code : seuls des
éléments existants (modèles CC0 volumétriques P1, étals/panneaux/
clusters existants) sont repositionnés, aucun élément ajouté/retiré.

Audit géométrique reproductible :
`Docs/p0-ville-etal-arbre-potagers-20261216-audit.py` (relit le plan
décor actuel dans le builder, compare à l'état avant, mêmes seuils
que le validateur C# ; sortie 0 = 0 violation). Résultat mesuré
localement le 2026-12-16 : **11 violations avant, 0 après** — les
7 du P0-4 plus 4 découvertes au même calcul (ci-dessous, marquées
« découvert »). Positions monde, fontaine du plan (-4,5 ; 3).

## Déplacements (avant -> après, monde)

| Élément | Avant | Après | Déplacé | Raison / dégagement après |
|---|---|---|---|---|
| Arbre ouest | (-46 ; 2) | (-49 ; -3) | 5,83 m | Était à 0,00 m de l'étal ouest (tronc dans le comptoir/auvent). Après : étal 5,83 m, panneau ouest 5,00 m, haie (-49 ;-8) 5,00 m, anneau 10,79 m, bâtiment 13,89 m, norme mur 0,861 |
| Arbre potager sud | (12 ; -40) | (-18 ; -38) | 30,07 m | Dans la clôture du potager sud (10 ;-38). Aucun emplacement sûr dans la bande sud entre anneau et mur (recherche sur grille : mur au sud, anneau au nord, haies/potagers voisins) : relocalisé dans le vide de bordure sud-ouest. Après : bâtiment (armurerie) 7,21 m, allée 7,21 m, anneau 13,09 m, arbre voisin 8,25 m, norme mur 0,911 |
| Panneau sud | (7 ; -38) | (4,5 ; -35) | 3,91 m | Dans la clôture du potager sud, sur l'axe des rangées. Après : hors emprise (dx -5,5), axe rue porte sud 4,25 m (bord de rue, hors chaussée), anneau 5,39 m, garde porte sud ~6,8 m |
| Arbre potager nord | (-8 ; 44) | (-12 ; 48) | 5,66 m | Dans l'emprise du potager nord (-4 ;42). Après : dx -8 / dz 6 du centre, arbre voisin 5,66 m, bâtiment 17,20 m, norme mur 0,808 |
| Haie potager est | (46 ; 12) | (50 ; 14) | 4,47 m | Dans la clôture du potager est (44 ;14). Après : adossée côté mur, dx 6 du centre (1,8 m de la clôture est), arbres 8,25/8,49 m, norme mur 0,938 |
| Haie potager nord-ouest | (-34 ; 40) | (-34 ; 45) | 5,00 m | Dans la clôture du potager nord-ouest (-36 ;38). Après : derrière la clôture nord (dz 7), arbre (-30 ;42) 5,00 m, norme mur 0,928 |
| Haie cluster nord-ouest | (-44 ; 36) | (-45 ; 33) | 3,16 m | À 2,00 m du cluster nord-ouest (-44 ;38), tonneaux/pile de bois dans la haie. Après : cluster 5,10 m, bâtiment (musée) 8,06 m, norme mur 0,916 |
| Arbre des Mines (découvert) | (30 ; 40) | (31 ; 45) | 5,10 m | À 0,20 m du panneau de l'entrée des Mines (30,2 ;40) — même défaut que l'étal ouest, non listé au P0-4. Après : panneau 5,06 m, entrée des Mines 5,83 m, norme mur 0,939 |
| Panneau est (découvert) | (40 ; -18) | (39 ; -19) | 1,41 m | À 2,83 m de l'arbre (42 ;-16), planche sous la canopée. Après : arbre 4,24 m, haie (36 ;-22) 4,24 m, anneau 5,70 m |
| Étal nord (découvert) | (2 ; 40) | (3,5 ; 40) | 1,50 m | Centre hors potager nord mais tonneau ouest (offset -2,1 m) à l'intérieur de la clôture est (x 0,2). Après : tonneau à x ~1,4, auvent dégagé de 1,45 m, anneau 7,29 m |
| Cluster sud-est (découvert) | (34 ; -28) | (35,5 ; -27) | 1,80 m | À 2,83 m de l'arbre (32 ;-30), pile de bois contre le tronc. Après : arbre 4,61 m, haie (36 ;-22) 5,02 m, anneau 7,27 m, norme mur 0,936 |

Aucun déplacement ne bloque rues/anneau/allées/porches/portails/
place : dégagements minimaux mesurés après (script ci-dessus,
anneau Chaikin x3, radiales + rue porte sud + rues de place en
Bézier, allées répliquées de l'algorithme du builder) — bâtiment
≥ 7,21 m, anneau ≥ 5,39 m, allée ≥ 7,21 m, axe de rue ≥ 4,25 m,
portail ≥ 5,83 m, fontaine ≥ 37,85 m (place intacte, presque sans
végétation). Tous les centres restent dans l'enceinte (norme mur
≤ 0,939 pour les déplacés).

## Distances après (minima par paire, seuils du validateur)

Arbre/arbre 5,66 (≥5,0), arbre/haie 5,00 (≥4,0), arbre/étal 5,83
(≥5,0), arbre/panneau 4,24 (≥3,5), arbre/cluster 4,47 (≥4,0),
haie/haie 12,17 (≥4,0), haie/étal 4,47 (≥3,5), haie/panneau 4,24
(≥3,0), haie/cluster 5,02 (≥4,0), étal/étal 54,09 (≥8,0),
étal/panneau 8,06 (≥4,0), étal/cluster 7,21 (≥5,0),
panneau/panneau 38,03 (≥8,0), panneau/cluster 8,60 (≥4,0),
cluster/cluster 17,24 (≥8,0). Emprise potagers : aucun élément du
plan dans le rectangle ±4,2 m + marge d'emprise (arbre 1,0, haie
0,7, panneau 0,8, étal/cluster 2,6 m — emprises réelles : auvent
3,7 m et tonneau/caisse d'étal à ±2,1 m, buisson de cluster à
+2,25 m, haie ~2,6 m de long, planche de panneau 1,5 m).

## Fichiers modifiés

1. `Assets/Aubelia/PortComplet/Monde/T1/Editor/AgrandirVilleT1.cs`
   — plan décor extrait en tableaux statiques source unique
   (`EtalsBordure`, `PanneauxBordure`, `ArbresCourRelatif`,
   `HaiesBordureRelatif`, `PotagersRelatif`, `ClustersBordure`)
   utilisés par le builder (mêmes poses, mêmes graines/espèces :
   seuls les 11 déplacements ci-dessus changent), et nouveau
   validateur `ValiderDecorContreDecor()` (+ menu
   `Aubelia/T1/4b. Valider décor-contre-décor ville`) : distances
   minimales arbre/haie/étal/panneau/cluster (panneau des Mines
   inclus), emprise clôturée des potagers ±4,2 m + marges, norme
   mur < 0,97, fontaine > 12 m, et compte en scène des touches
   « decoration simple » actives (attendu 33/33, noms inactifs
   journalisés). Erreurs en `LogError` nommées avec positions.
2. `Assets/Aubelia/PortComplet/Monde/T1/Editor/ConstruireT1VilleAbords.cs`
   — le validateur T1 (`ValiderAncrages`, donc
   `QaBatchSoir.ValiderT1`) appelle aussi
   `ValiderDecorContreDecor()` ; après le nettoyage nature/
   bâtiments du rebuild, journal du compte de touches décoration
   simple actives (attendu 33/33) et nom + position de chaque
   élément de nature retiré (plus de désactivation silencieuse).
3. `Docs/p0-ville-etal-arbre-potagers-20261216.md` (ce rapport),
   `Docs/p0-ville-etal-arbre-potagers-20261216-audit.py` (audit
   géométrique reproductible),
   `Docs/p0-ville-etal-arbre-potagers-20261216-md5.txt` (MD5 des
   fichiers modifiés, chemins relatifs).

MD5 avant édition (contrôle agents parallèles, fichiers relus) :
`AgrandirVilleT1.cs` a2b2f16f20222ab484627693bbb4bab4,
`ConstruireT1VilleAbords.cs` 4aec46a54336dd3397e0beda481d504b.

## Protocole rebuild / tournée Play (PC de Dave, quand il redonne la machine)

1. Backup daté + MD5 sauvegarde avant, lecture seule pendant QA,
   détection placements `Dave*` comme d'habitude ; transférer les
   2 fichiers C# du lot (liste MD5 jointe, BAD 0), timestamps forcés,
   compilation batchmode 0 erreur CS.
2. Rebuild T1 complète (`ConstruireSceneT1Complete.Construire`,
   qui repose aussi les racines T2/T3/T4/T5 — ne pas rebuild T1
   seul, cf. `Docs/portails-vegetation-20261216.md`). Lire dans le
   journal : retraits nature nommés éventuels et « Touches
   décoration simple après nettoyage : 33/33 actives ».
3. Validateurs T1 (`QaBatchSoir.ValiderT1`) : exiger 0 erreur,
   dont la ligne `[T1/Décor] Validation décor-contre-décor :
   0 erreur(s), touches décoration simple 33/33 actives`.
   Sur l'ancienne scène non rebuildée, le validateur doit au
   contraire signaler les touches à 0/33 : c'est le signe que le
   rebuild n'a pas eu lieu, pas un défaut du lot.
4. Tournée Play multi-angles caméra basse + un plan large, captures
   noms uniques, zoom bottes/décor, comparaison référence place :
   place à fontaine (presque sans végétation, couloir bancs),
   étal ouest et arbre reculé, les 5 potagers (clôtures, ouvertures
   sud libres, buissons de coin), cluster nord-ouest, entrée des
   Mines et son panneau, étal nord, panneau sud en bord de rue
   porte sud, 3 cours du 2e rang. Marcher dans chaque potager par
   l'ouverture sud et autour de l'étal ouest : aucun tronc/tonneau
   dans le passage.
5. Clôture : MD5 sauvegarde après = avant, lecture seule et `.tmp`
   retirés. Défauts restants nommés dans le rapport de tournée.

## Risques / limites

- Aucune compilation ni Play dans la VM (Unity absent) : syntaxe
  vérifiée par relecture et équilibrage des accolades, API
  (`FindObjectsByType` + `FindObjectsInactive.Include`) déjà
  utilisées dans le projet ; le verdict reste le rebuild + Play PC.
- Géométrie mesurée sur les positions du plan (fontaine du plan
  (-4,5 ; 3)) : si la fontaine de scène ou des placements `Dave*`
  diffèrent, les arbres/haies/potagers relatifs suivent la fontaine
  de scène dans le builder alors que le validateur contrôle le
  plan — un écart de fontaine déplacerait les relatifs en bloc,
  sans créer d'intersection décor-contre-décor entre eux, mais
  pourrait rapprocher un élément d'un bâtiment/rue. À confirmer à
  la tournée.
- Le compte 33/33 peut échouer au premier rebuild si le nettoyage
  nature/bâtiments retire une touche de cour contre un AABB de
  bâtiment tourné : c'est voulu (retrait maintenant nommé avec
  position), le correctif serait alors de reculer cette touche
  précise, pas de baisser le seuil.
- Haie est (50 ;14) et arbre des Mines (31 ;45) sont les plus
  proches du mur (normes 0,938/0,939, ~3 m de marge) : vérifier en
  Play que la canopée/haie ne traverse pas visuellement
  l'enceinte runtime.
- L'arbre sud relocalisé (-18 ;-38) est à 7,21 m du centre de
  l'armurerie, dans le bord de sa cour-jardin (détails de cour côté
  façade nord, mesurés hors de portée) : vérifier en zoom qu'il ne
  coiffe pas le toit en caméra basse.
- Hors périmètre, non touchés : répétition des kits de cour,
  décoration du 1er rang, colliders des buissons, gammes de
  mobilier place/anneau (finition ville de l'audit animations),
  animations/combat et portails (lots parallèles).
