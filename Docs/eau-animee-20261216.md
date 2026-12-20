# Eau animée — cascade, rivière, fontaine, contact (2026-12-16, local)

## Défaut vu par Dave
« J'ai vu un sprite que la chute au bout de la rivière et y'a pas
d'animation. » Confirmé dans le code : la cascade T2 (feuille arrière +
4 rubans d'image iter17, écume dentelle, brume de bassin) et la rivière
(mesh continu + écume de rive) utilisent des matériaux URP Lit
**statiques** — aucun défilement UV, aucune particule au pied. La
fontaine, elle, était déjà vivante (onde 2D 96×96, jets, gerbe, son).

## Correctif local (aucun accès PC, aucun Play prétendu)
Nouveau composant runtime auto-installé, donc **aucun rebuild de scène
requis** pour le premier test sur les scènes déjà construites :

- `Assets/Aubelia/PortComplet/PhysiqueAudio/EauAnimeeAubelia.cs` (+ .meta)
  - Scanner à chaque scène chargée (+ rescan différé pour les
    assembleurs) : repère chute / rivière / ruisseau / écume / brume par
    noms de matériaux et d'objets (`T2_Cascade*`, `T2_EauRiviere`,
    `T1_EauRuisseau`, `T4_EauVillage`, `T4_EauMarais`, écumes…).
    Garde anti-faux-positif : `_eau`/`eau_` seulement (« anneau » et
    « panneau » contiennent « eau » et ne défilent jamais).
  - Clone de matériau par renderer : l'asset partagé et son GUID ne
    sont jamais mutés, vitesses par couche.
  - **Chute** : défilement UV vers le bas, arrière 0,42/s, rubans
    0,72/s (parallaxe), léger balancement latéral.
  - **Pied de chute** : gerbe (260 gouttes/s, gravité réelle, projetée
    vers l'avant) + brume basse, enfants du rideau → la vanne qui
    masque la chute masque aussi les particules.
  - **Rivière/ruisseau** : surface défile dans le sens du courant
    (UV v = longueur), normale ripples défile plus vite et en travers ;
    écume de rive dérive dans le même sens.
  - **Écume/brume de bassin** : dérive lente, pulsation d'opacité.
  - **Contact physique** : personnages (`MoteurPhysiquePersonnage`) et
    Rigidbody suivis dans les `ZoneSurface` d'eau (rivière, gué,
    bassin, marais…) : entrée = gerbe + anneau d'écume selon vitesse
    d'impact réelle, patauge/nage = éclaboussures tous les 0,65 m
    dérivant avec le courant de la zone, sortie en sautant = gerbe.
    Zone fontaine exclue (FontaineEau fait déjà onde + gerbe + son,
    pas de doublon).
  - Images existantes seulement (cascade iter17, écume, goutte/mousse
    fontaine) : aucun design par code, code = animation/pose.

## Recherche Unity Asset Store (autorisée par Dave, gratuit + URP)
Vérifié le 2026-12-16 sur les fiches officielles :

- **ShoreLine: Stylized Water for URP** — **0,00 USD**, Unity 6000.0,
  URP compatible (fiche officielle), vagues Gerstner, écume de contact,
  API Surface Effects (ondulations/sillages dessinables par script).
  Candidat n°1 si on veut une vraie surface simulée rivière/lac.
  https://assetstore.unity.com/packages/package/432064
- **One Click Add Water – Stylized Water Shader** — **0,00 USD**,
  Unity 6000.0.20f1 URP compatible, Shader Graph requis, vagues/écume/
  réfraction. Surface seulement, pas de chute ni d'interaction.
  https://assetstore.unity.com/packages/vfx/shaders/one-click-add-water-stylized-water-shader-305970
- Payants écartés (Dave : gratuit) : WaterSim 29,99 USD (simulation
  interactive complète rivières/cascades), Drop-In Waterfall 19,99 USD,
  Crest 120 USD, Beautiful Water 99,99 USD. Les copies « free download »
  de R.A.M 3 / Stylized Water 3 trouvées hors store sont des
  redistributions non autorisées : **ne pas utiliser**.
- **Licence** : Unity Support confirme que la plupart des assets,
  gratuits inclus, sont utilisables en commercial royalty-free, sauf
  « restricted assets » (personnel seulement) et EULA non standard à
  vérifier sur la fiche + le .txt du package avant import. Aucun asset
  n'a été téléchargé/importé localement : l'ajout au compte de Dave et
  l'import se font dans son Unity (Package Manager → My Assets).
  https://support.unity.com/hc/en-us/articles/205623589-Can-I-use-assets-from-the-Asset-Store-in-my-commercial-game

Décision proposée : tester d'abord le correctif maison (art Aubelia
conservé) ; si Dave veut plus, essayer ShoreLine gratuit sur une scène
copie (rivière/lac), comparer côte à côte, ne remplacer qu'après
verdict Play. La chute reste notre art animé dans tous les cas.

## Transfert + test Play (quand Dave redonne l'ordi)
1. Backup daté du projet PC, MD5 des sauvegardes, lecture seule QA.
2. Transférer le lot `transferts/aubelia-eau-animee-20261216.tgz`
   (2 fichiers : script + .meta), MD5 PC = manifeste, timestamps forcés.
3. Assets Refresh, compilation **0 erreur CS** (Unity absent de la VM :
   non prouvée ici).
4. Play forêt : cascade nord-est en caméra basse — chute qui descend,
   gerbe/brume au pied, vanne fermée = chute + particules masquées ;
   rivière surface/écume qui coulent vers le sud ; gué pataugé =
   éclaboussures + anneaux ; saut dans le bassin = grosse gerbe ;
   tonneau jeté dans la rivière = gerbe dérivant avec le courant.
5. Play ville : fontaine inchangée, pas de double gerbe dans le bassin.
6. Captures noms uniques + zoom pied de chute, comparaison avant/après,
   défauts restants nommés (vitesses à régler au goût de Dave, bord
   haut de chute qui défile, perf particules RTX 3050).

## Limites honnêtes
- Défilement d'image ≠ simulation de fluide : pas de vague qui se
  propage sur la rivière (la fontaine l'a), pas de hauteur d'eau
  dynamique. ShoreLine/WaterSim seraient l'étape suivante si voulu.
- Sens d'écoulement supposé +v (nord→sud en forêt, conforme à la
  construction du mesh) : à confirmer visuellement en Play.
- Aucune compilation Unity ni Play Mode sur la VM.
