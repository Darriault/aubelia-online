# Assets gratuits Unity Store / CC0 — montagnes, props, effets, eau, monstres (2026-12-16)

Préparé localement, aucun accès au PC de Dave, aucun téléchargement fait.
Projet cible : Unity 6000.0.23f1, URP, RTX 3050. Tout asset exigeant Unity 6000.3+ est marqué RISQUE/EXCLU.

## Licence — règle générale
- Unity Asset Store EULA standard : usage commercial royalty-free dans le jeu, modification permise,
  interdiction de redistribuer/revendre les assets seuls. Exceptions : « restricted assets »
  (personnel seulement) et EULA non standard — vérifier la fiche + le license.txt du package avant import.
  Source : https://support.unity.com/hc/en-us/articles/205623589-Can-I-use-assets-from-the-Asset-Store-in-my-commercial-game
- CC0 (Quaternius) : domaine public, commercial OK, attribution non requise (on crédite quand même).
- Sites « free download » pirates (unityunreal, 3dcghub, devassetlibrary…) : EXCLUS, jamais utilisés.
  Les packs payants vus là (R.A.M 3, Stylized Water 3, Synty POLYGON, FANTASTIC, SUNTAIL) ne sont PAS gratuits.

## EAU (priorité Dave : cascade animée, rivière, fontaine qui réagit au contact)
1. **ShoreLine: Stylized Water for URP** — GRATUIT, Unity 6 (testé 6000.0/6.3/6.6), URP.
   Profondeur, écume de rive, vagues Gerstner, caustiques, API Surface Effects (ripples/wakes dessinables
   par script = réaction au contact joueur/fontaine), height query CPU (flottabilité). Aucun tiers.
   https://assetstore.unity.com/packages/package/432064
   → Candidat n°1 pour rivière/lac/fontaine. Cascade : combiner avec mesh de chute + écume particules.
2. **One Click Add Water - Stylized Water Shader** — GRATUIT, 6000.0.20f1 URP, Shader Graph requis.
   Vagues dynamiques, écume, réfraction, profondeur. https://assetstore.unity.com/packages/vfx/shaders/one-click-add-water-stylized-water-shader-305970
   → Repli simple si ShoreLine trop lourd.
3. **Procedural Water Shader** — GRATUIT, URP compatible, Gerstner + écume d'intersection, sans textures.
   https://assetstore.unity.com/packages/vfx/shaders/procedural-water-shader-353486
4. **FFT Ocean for URP** — gratuit temporaire seulement (promo 2 semaines, régulier 9,99 $), compute shaders,
   pas de physique. À réclamer vite si Dave veut un océan plus tard, sinon ignorer.
   https://assetstore.unity.com/packages/vfx/shaders/fft-ocean-for-urp-435182?&aid=1011l37TN
- Aucun pack gratuit Asset Store ne fait une vraie simulation fluide cascade+contact clé en main :
  la cascade animée = shader d'eau sur mesh de chute (UV flow) + particules d'écume + ripples API au pied.
  C'est le plan d'intégration, pas un achat.

## MONTAGNES / ROCHERS / FALAISES (verticalité Farever)
1. **Rocks and Terrains Pack - Low Poly** — GRATUIT, URP compatible, 400+ prefabs, 20 montagnes,
   versions LOD (LOD00/01/02) et neige, une seule texture. https://assetstore.unity.com/packages/3d/environments/rocks-and-terrains-pack-low-poly-281733?aid=1011lGbg&pubref=am
   → Candidat n°1 anneaux de montagnes autour des maps (remplace la répétition rock_07).
2. **Free Low Poly Nature Forest** (Pure Poly) — GRATUIT, Unity 6000.2 URP, 34 assets dont 2 montagnes,
   rochers, terrain démo 250x250. https://assetstore.unity.com/packages/slug/205742
3. **Stylized Nature Environment Pack - Low Poly** — GRATUIT, URP, 18 modèles arbres/rochers/falaises
   modulaires, atlas unique, pivots à la base. https://assetstore.unity.com/packages/3d/environments/stylized-nature-environment-pack-low-poly-3d-assets-428248?&aid=1011l37TN
4. **Inferno World Free - Low Poly** — GRATUIT, URP/HDRP/Built-in, fichiers 6000+, 76 assets lave/montagnes/
   rochers. → Terres de braise / Fournaise. https://www.gameassetdeals.com/asset/328402/inferno-world-free-low-poly-3d-models
- Recoloration olive/gris-bleuté Aubelia obligatoire avant pose (jamais lime), sud bas pour caméra basse,
  centres de combat et place dégagés (règles Dave inchangées).

## PROPS / VILLAGE
1. **Free Medieval Village Pack Vol.1** — GRATUIT, URP Fully Supported (6000.4 fiche, import pipeline package),
   35 maisons extérieures + props rustiques (charrettes, bancs). https://assetstore.unity.com/packages/package/374316
   → Silhouettes dédiées bibliothèque/boulangerie/etc. au lieu de maisons renommées. RISQUE version : tester import.
2. **Slavic Medieval Village Free** — GRATUIT, 220+ assets low-poly, matériaux URP inclus (créé 2021.3,
   conversion requise). https://assetstore.unity.com/packages/3d/environments/fantasy/free-fantasy-medieval-houses-and-props-pack-167010
3. **Stylized Low Poly Village & Nature** — GRATUIT, URP seulement, testé Unity 6.3 LTS → RISQUE sur 6000.0.23,
   à essayer en dernier. https://assetstore.unity.com/packages/3d/environments/stylized-low-poly-village-nature-428444?&aid=1011l37TN

## EFFETS / VFX
1. **Particle Pack** (Unity Technologies) — GRATUIT, Starter Assets, base feu/fumée/étincelles.
2. **Magic Effects FREE** (Hovl Studio) — GRATUIT, sorts fantasy.
3. **Cartoon FX Remaster Free** — GRATUIT, impacts/explosions stylisés.
4. **Free Fire VFX - URP** (Vefects) — GRATUIT, URP. → Braise/forge/braseros.
5. **Free Game VFX - Magic Circle (URP)** — GRATUIT, URP 2022.3+. → Anneaux d'incantation/télégraphes doux.
   https://assetstore.unity.com/packages/vfx/particles/free-game-vfx-magic-circle-urp-344984
6. **[Free Asset] Fan Spin Effect: Wind Particles** — GRATUIT, URP, VFX Graph requis. → Vent/brume.
   https://assetstore.unity.com/packages/vfx/free-asset-fan-spin-effect-wind-particles-278758
- Règles sorts Dave inchangées : impact centré torse monstre, départ à l'arme, sol en ellipse plate,
  bottes visibles. Les VFX du Store sont des ingrédients à recadrer, pas posés tels quels.

## MONSTRES
- Asset Store gratuit 3D animé de qualité : quasi rien (le gratuit est 2D/pixel ou payant déguisé).
  Les bundles monstres corrects sont payants (99 $, 50 $, 79,99 $) — hors mandat gratuit.
1. **Quaternius Ultimate Monsters** — CC0, 50 monstres entièrement animés, FBX/OBJ/Blend/glTF.
   → Familles manquantes (gobelin, loup, araignée, squelette, dragon…) dans le même pipeline que nos
   personnages sculptés CC0. Recoloration Aubelia + échelle corps seul comme la passe totale.
2. **Quaternius Cute Animated Monsters** — CC0, 21 monstres texturés FBX/glTF. → Slimes/petits monstres Abords.
3. **Quaternius Animated Monster Pack** — CC0, 4 monstres (déjà base slime/chauve-souris/squelette/dragon en projet).
- Exclu : Fantasy Creatures itch.io CC0 (exige Unity 6000.3, animations générées par code, style top-down).

## Étapes sur le PC de Dave (quand il redonne l'ordinateur)
1. Dave ajoute les packs gratuits à son compte Asset Store (liens ci-dessus, bouton Add to My Assets) —
   l'ajout au compte ne peut pas se faire depuis la VM.
2. Import un pack à la fois via Package Manager > My Assets, backup daté avant, jamais d'écrasement
   des .meta GUID existants, scènes de Dave jamais remplacées.
3. Vérifier license.txt de chaque package, noter au registre crédits.
4. Recolorer/échelle/LOD, tournée Play multi-angles zoom, comparaison références, défauts nommés.
5. Ordre recommandé : ShoreLine eau → Rocks and Terrains montagnes → Quaternius monstres →
   Medieval Village props → VFX sorts.
