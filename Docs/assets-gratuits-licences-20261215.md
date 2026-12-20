# Aubelia Unity — assets gratuits utiles (vérifié 2026-12-15)

Règle Dave appliquée : **si un asset gratuit légal et au niveau existe, on ne le
recrée pas sur mesure.** Mais la règle obligatoire réalisme prime : un pack
low-poly/chibi gratuit reste un **placeholder de test mécanique**, jamais un
asset final Aubelia (personnages adultes, aubergiste ancre, matières réelles).

Projet : Unity 6000.0.23f1, URP 17.0.3 (`Packages/manifest.json`).

## 1. Intégré maintenant (téléchargeable légalement sans compte)

### Poly Haven — CC0 1.0, 0 $
- Licence officielle : https://polyhaven.com/license — « You can use our
  assets for any purpose, including commercial work », aucun crédit requis,
  redistribution permise. Vérifiée à la source le 2026-12-15.
- Intégré dans `Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/`
  (FBX 2K + diffuse/normal GL/roughness/AO/metal JPG 2K, MD5 vérifiés contre
  l'API publique Poly Haven, manifeste `manifest-telechargement.json`) :
  - `wine_barrel_01` — tonneau de vin réaliste (marché/auberge, poussable).
    Source : https://polyhaven.com/a/wine_barrel_01
  - `wooden_crate_01` — caisse en bois réaliste (marché/forge, poussable).
    Source : https://polyhaven.com/a/wooden_crate_01
  - `rock_07` — rocher réaliste (abords/falaises, statique).
    Source : https://polyhaven.com/a/rock_07
- Cartes `*_metal_smooth_2k.png` dérivées techniquement (R = metal,
  A = 1 − roughness) pour URP Lit ; aucun design créé par code.
- Menu Unity **Aubelia > Assets gratuits > Créer prefabs PolyHaven CC0**
  (`Assets/Aubelia/AssetsExternesGratuits/Editor/CreerPrefabsPolyHaven.cs`) :
  crée matériaux URP Lit + prefabs avec collider (MeshCollider convexe pour
  tonneau/caisse + Rigidbody masse plausible ; rocher statique). Il ne touche
  **aucune scène** et aucun placement de Dave : poser les prefabs reste un
  choix de scène, à valider en capture zoom + comparaison références.
- Limites honnêtes : pas encore importé/testé dans Unity réel (VM sans Unity),
  échelle/orientation FBX et rendu matière à vérifier en jeu ; pas de son
  d'impact branché sur ces props (sons bois/pierre réels déjà dans la banque
  audio, voir `Assets/Aubelia/Audio/CREDITS-AUDIO.md`).

### Audio — déjà intégré, ne pas redoubler
Banque réelle déjà en place (Freesound CC0, Kenney CC0, Kevin MacLeod CC BY
4.0 avec crédits) : fontaine, rivière, forge, marché, feu, vent, oiseaux,
grillons, pluie, pas par surface, épée, enclume, UI, musiques. Voir
`Assets/Aubelia/Audio/CREDITS-AUDIO.md`. Aucun pack audio Asset Store ajouté :
il ferait doublon.

## 2. Unity Asset Store gratuit (0,00 USD vérifié) — à ajouter au compte de Dave

**Pourquoi pas intégré ici :** les packages Asset Store sont liés au compte
Unity (Add to My Assets → Package Manager → My Assets → Import). Les miroirs
tiers qui offrent des `.unitypackage` en téléchargement direct ne sont pas une
source légale à utiliser. Dave (ou l'agent sur son PC, Unity ouvert et connecté
à son compte) doit cliquer « Add to My Assets » sur chaque fiche, puis importer
depuis le Package Manager. Prix relevés sur les fiches le 2026-12-15.

**Licence générale :** selon le support Unity, la plupart des assets gratuits
s'utilisent en jeu commercial sans redevance, sauf « Restricted Assets »
(personnel/non commercial seulement) et EULA non standard. Revente/redistribution
de l'asset seul interdite. **Vérifier le champ « License agreement » de chaque
fiche au moment de l'ajout** et le consigner ici.
Source : https://support.unity.com/hc/en-us/articles/205623589-Can-I-use-assets-from-the-Asset-Store-in-my-commercial-game

| Priorité | Asset | Prix | Usage Aubelia | Lien |
|---|---|---|---|---|
| **Eau (recommandé)** | ShoreLine: Stylized Water for URP | 0,00 USD | Eau URP Unity 6 (6000.0+, testé 6000.0/6000.3/6000.6) : profondeur, écume de rive, caustiques, réfraction. Candidat rivière/lac ; fontaine garde son shader dédié. Style stylisé : à comparer aux références avant adoption finale. | https://assetstore.unity.com/packages/vfx/shaders/shoreline-stylized-water-for-urp-mobile-desktop-432064 |
| Eau (alt.) | Stylized Tropical Water – Free (URP) | 0,00 USD | Eau turquoise + écume, vérifié Unity 6000.3/URP 17.3 ; tropical, moins Aubelia. | https://assetstore.unity.com/packages/vfx/shaders/stylized-tropical-water-free-urp-433534 |
| **Animations** | MC Sample – MoCap Central | 0,00 USD | 120+ animations mocap gratuites (échantillon) ; personnage de démo non inclus. Retarget Humanoid à tester sur le rig final. | https://assetstore.unity.com/packages/package/291284 |
| Animations | RPG Character Mecanim Animation Pack FREE | Gratuit (fiche) | Base RPG Mecanim classique ; qualité/âge à vérifier en jeu. | https://assetstore.unity.com/packages/3d/animations/rpg-character-mecanim-animation-pack-free-65284/reviews |
| Environnement (test) | Low Poly Fantasy Village Environment (OccaSoftware) | 0,00 USD | 60+ prefabs village URP — **placeholder low-poly seulement**, contraire au réalisme final. Utile pour tester layout/collisions, pas pour livrer. | https://assetstore.unity.com/packages/3d/environments/fantasy/low-poly-fantasy-village-environment-286054 |
| Environnement (test) | Stylized Worlds Free Sampler – Meadow Village | 0,00 USD | Échantillon Unity 6 URP : 29 modèles, 3 bâtiments visitables, scène 200 m. Stylisé, pas final Aubelia ; bon test d'échelle/espace. | https://assetstore.unity.com/packages/package/424090 |
| Environnement (test) | Free Low Poly Nature Forest | 0,00 USD | 34 assets nature, toutes pipelines. Placeholder seulement. | https://assetstore.unity.com/packages/slug/205742 |
| Nature | Low Poly Environment – Nature Free (Polytope) | 0,00 USD | Végétation + pont bois, shader eau (pas WebGL). Placeholder/stylisé. | https://assetstore.unity.com/packages/slug/187052 |
| Audio (optionnel) | Music For Your RPG | 0,00 USD | 28 pistes RPG — seulement si un trou musical précis apparaît ; banque actuelle prioritaire. | https://assetstore.unity.com/packages/audio/music/music-for-your-rpg-307295 |
| Audio (optionnel) | Fantasy Tavern Music Pack | Gratuit (fiche) | 5 boucles taverne médiévales ; doublon possible avec l'auberge actuelle. | https://assetstore.unity.com/packages/audio/music/fantasy-tavern-music-pack-201168 |

## 3. Sources gratuites hors Asset Store (légales, utiles)

| Source | Licence / prix | Usage Aubelia | Lien |
|---|---|---|---|
| **Poly Haven** (modèles/textures/HDRI) | CC0, 0 $ | **Première source réaliste** : props, rochers, textures PBR, HDRI ciel. Déjà utilisée ci-dessus. | https://polyhaven.com/license |
| **ambientCG** (matériaux PBR) | CC0 1.0, 0 $ | Pierre, bois, pavés, terre HQ pour sols/murs ; choisir NormalGL pour Unity. | https://docs.ambientcg.com/license/ |
| **Mixamo** (Adobe) | Gratuit avec Adobe ID, royalty-free commercial (jeux vidéo nommés) ; redistribution des fichiers bruts interdite, pas d'entraînement IA | **Animations humaines** : auto-rig bipède + bibliothèque (marche, attaque, récolte…). Compte Adobe de Dave requis, donc pas intégré ici. | https://helpx.adobe.com/creative-cloud/faq/mixamo-faq.html |
| KayKit Adventurers + Character Animations | CC0, gratuit (tiers payants optionnels 7,95 $/11,95 $) | 5 personnages riggés/animés + 161 clips — **low-poly, placeholder/test seulement**, jamais personnages finaux Aubelia. | https://kaylousberg.itch.io/kaykit-adventurers |
| Quaternius (nature/personnages) | CC0 ou Quaternius Asset License selon pack — vérifier chaque fiche ; gratuit | Nature stylisée/personnages animés en test ; ne pas redistribuer les modèles seuls sous QAL. | https://quaternius.itch.io/stylized-nature-megakit |
| Kenney (Nature/Fantasy Town/audio) | CC0, 0 $ | Props low-poly de test + audio déjà utilisé. | https://kenney.nl/assets/nature-kit |

## 4. Ce qu'il ne faut PAS faire

- Télécharger des `.unitypackage` depuis des miroirs non officiels (sites de
  « free download » d'assets Asset Store) : provenance/licence non légales,
  même si l'asset est gratuit sur le Store.
- Présenter KayKit/Kenney/Quaternius/low-poly Asset Store comme art final :
  ils violent la règle réalisme + ancre aubergiste. Test mécanique oui,
  livraison non.
- Recréer sur mesure tonneau/caisse/rocher/textures PBR/animations humaines
  génériques : Poly Haven/ambientCG/Mixamo/MC Sample couvrent ces besoins
  gratuitement et légalement. Le sur-mesure reste pour l'identité Aubelia :
  personnages (aubergiste/héros), bâtiments signature, kits d'équipement,
  icônes, sorts.
