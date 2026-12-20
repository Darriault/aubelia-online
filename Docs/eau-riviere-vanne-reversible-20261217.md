# Eau rivière invisible — diagnostic et correctif (2026-12-17, tâche B)

Travail local + transfert fichiers SSH seulement. Aucun contrôle
écran/GUI/Unity sur le PC de Dave, aucun Play, sauvegarde jamais
touchée (ni lue ni écrite par ce lot).

## Cause prouvée

La surface ShoreLine n'est pas cassée : scène PC `T2Foret.unity`
inspectée en lecture seule — « Surface ShoreLine rivière (niveau
vanne) » active, renderer actif, layer 0, transform y = 0,32 enfant
du groupe « Rivière (eau, niveau vanne) », matériau
`ShoreLine_CoursEauAubelia` (_DepthDistance 0,35, shallow alpha
0,88, deep alpha 0,96), feature ShoreLine présente et active dans
`CorepunkRenderer.asset` (buffer 512/48 m), eau maison masquée
(renderer désactivé, repli menu 25 intact). Capture tournée v8 du
16 déc. soir (vanne normale en QA) : rivière bien visible au gué et
sous le pont.

Le vrai bug : **la vanne était à sens unique**. La sauvegarde de
Dave a la vanne détournée (lit sec correct), mais aucun moyen de la
remettre normale :
1. `PontEvenementsT2.InteragirVanne` refusait si déjà détournée
   (« déjà tournée ») ;
2. `VanneRiviereT2.DemanderDetournement` ne savait que détourner ;
3. `SurDetournement(false)` était un no-op : même en forçant le
   visuel, les zones physiques `RiviereT2_*` restaient coupées et
   la zone boue `LitBoueT2` permanente ;
4. le flag dérivé `riviere_detournee` (secret_chute terminée)
   réinjecté au chargement aurait re-détourné après un retour.

Donc pour Dave : rivière invisible pour toujours, pas un problème
de niveau/matériau.

## Chiffres (builder + scène PC)

- Niveau surface : 0,32 m (inchangé, déjà juste). Lit carvé −0,95 m
  (profondeur centre 1,27 m), gué z=−14 lit 0,02 m (profondeur
  0,30 m, patauge bottes), bassin cascade z>28 lit 0,10 m
  (0,22 m), tablier pont y = 1,30 m (0,98 m au-dessus de l'eau).
  Berges : pente du lit entre 3,1 et 7,6 m de l'axe.
- Détournée : offset groupe −1,17 m, surface à −0,85 m, groupe
  inactif à t ≥ 0,98, cascade masquée à t ≥ 0,5, cristal révélé
  t > 0,6 (seuils inchangés, vérifiés par simulation).
- Matériau rivière avant → après : _DepthDistance 0,35 → 0,35,
  alpha shallow/deep 0,88/0,96 → inchangés (prouvés visibles),
  écume de rive adoucie : _IntersectionFoamWidth 0,35 → 0,18,
  _FoamColor alpha 0,85 → 0,55, _ShoreWaveWidth 0,20 → 0,12,
  _ShoreWaveRange 0,8 → 0,55 (bande blanche dure en capture v8).
- Matériau marais avant → après : shallow (0,40/0,52/0,40, a 0,60)
  → (0,32/0,44/0,34, a 0,72), deep (0,13/0,20/0,13) →
  (0,10/0,18/0,11), _DepthDistance 2,5 → 0,8, _EdgeFade
  0,15 → 0,10, même écume adoucie que la rivière (turquoise/menthe
  saturé en capture v8).
- Bornes mesh ShoreLine T2 : AABB centre (33,0/0/−3,94), extents
  (8,55/0/41,54) — épaisseur Y nulle. Épaissies à ±0,35 m en Y au
  runtime (VanneRiviereT2) et dans le builder (ré-intégrations) :
  vagues Gerstner déplacées dans le shader + caméra basse rasante
  ne peuvent plus culler la surface. Aucun effet visuel.
- Shader ShoreLine `Cull Back` : sens des triangles du clone
  vérifié par le calcul du builder (rangées z décroissant,
  colonnes ouest→est, normale +Y) — face visible d'en haut, ce
  n'était pas la cause.

## Correctif

- `VanneRiviereT2` : `DemanderBasculer()` réversible (ancien nom
  gardé en alias), repli eau maison automatique si la surface
  ShoreLine est absente/masquée/sans matériau/shader non supporté
  quand la vanne est normale (jamais zéro eau, pas de doublon si
  ShoreLine présente), bornes Y épaissies.
- `PontEvenementsT2` : interaction = bascule ; flags séparés —
  `riviere_detournee` = accomplissement secret_chute, jamais
  effacé ; `vanne_detournee` + `vanne_position_connue` = position
  physique relue au chargement. Ancienne sauvegarde sans le nouveau
  flag : `riviere_detournee` fait foi (état de Dave préservé, aucun
  reset). `ParlerPnj` seulement au détournement. Zones physiques
  restaurées au retour (segment gelé porte glace respecté), boue
  coupée/réactivée selon l'état.
- Builder ShoreLine (menu 24) : valeurs par défaut alignées sur le
  PC prouvé (rivière 0,35/0,88/0,96, marais olive, écume douce) —
  une récréation de matériau ne régressera plus à 2,5/0,55 ; bornes
  Y épaissies à la pose. Matériaux existants toujours jamais écrasés
  par le menu.
- Ripples contact inchangés : ils suivent les zones `RiviereT2_*`
  et la WaterSurface, donc ils reviennent avec l'eau.

## Transfert (2026-12-17 10 h 55)

Backup PC avant écrasement :
`Backups\eau-riviere-b-20261217-105511` (5 fichiers, chemins
miroir). MD5 local = PC vérifiés 5/5, timestamps forcés :

| Fichier | MD5 après |
|---|---|
| Assets/Aubelia/PortComplet/Monde/T2/VanneRiviereT2.cs | 85efe8f4f14993ebb7ce19b840e44c2f |
| Assets/Aubelia/PortComplet/IntegrationT2/PontEvenementsT2.cs | 0a48179c9bef8e538bb4f1cc38a1aa5c |
| Assets/Aubelia/StorePacks/Editor/StoreShoreLineVraiesMapsAubelia.cs | c79a6389d0d9f747108a78db1f7c5956 |
| Assets/Aubelia/StorePacks/MateriauxAubelia/ShoreLine_CoursEauAubelia.mat | b75a24f94b285a33242b93524c5dd6c0 |
| Assets/Aubelia/StorePacks/MateriauxAubelia/ShoreLine_MaraisAubelia.mat | 57d9b6e7bba5258eb75dc8c6041799ec |

Vérifications hors moteur : équilibre syntaxique des 3 scripts,
appels croisés vérifiés (DemanderBasculer, flags, segments/gel),
simulation logique des états de flags (ancienne sauvegarde
détournée → retour normale → rechargement normale, quête intacte ;
nouveau joueur ; seuils t). Unity absent de la VM : compilation et
Play NON prouvés ici.

## Test Dave (en Play, sur son PC)

1. Ouvrir le projet, laisser compiler (0 erreur CS attendue),
   lancer le jeu, charger son personnage (vanne détournée, lit sec
   au départ : c'est son état actuel, normal).
2. Forêt, écluse z=30, plateforme rive ouest (poi_vanne
   29,9/28,2) : E « Tourner la vanne » → manoeuvre 3,5 s, volant
   tourne, surface remonte à 0,32, cascade repart, cristal
   disparaît, rocher revient devant la grotte.
3. Gué (z=−14, pierres) : patauger, bottes dans 0,30 m d'eau,
   ripples de pas, courant sud faible ; pont (z=8) : surface
   continue sous le tablier, écume de rive douce (plus de bande
   blanche dure) ; cascade/bassin : chute animée + écume bassin.
4. Re-tourner la vanne : lit sec praticable (boue lente), cristal
   révélé, grotte rouverte — puis remettre normale et quitter/
   recharger : la position choisie doit persister, la quête
   secret_chute rester terminée.
5. Marais de brume : eau olive douce, plus turquoise.

## Défauts restants nommés

- Zones physiques basculées à la fin de la manoeuvre (3,5 s), pas
  pendant : on ne nage pas dans une rivière à moitié remontée,
  voulu, mais à juger en Play.
- Collider du rocher grotte réactivé à t < 0,5 pendant le retour :
  si Dave est dans la grotte au moment de remettre la vanne
  normale (impossible seul, vanne à l'écluse), aucun risque réel.
- Lit sec : flaques résiduelles seulement dans le canal de
  dérivation, pas dans le lit principal (boue + cristal lisibles).
- Écume/marais adoucis non vus en Play : valeurs prudentes, verdict
  Dave en capture zoom berges/pieds.
- Compilation Unity non prouvée (VM sans Unity) : si erreur CS,
  elle sera dans VanneRiviereT2/PontEvenementsT2, backup ci-dessus
  pour revenir en arrière.
