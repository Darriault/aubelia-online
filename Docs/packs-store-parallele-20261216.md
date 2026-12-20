# Packs gratuits Store / CC0 — audit parallèle (2026-12-16)

Audit **lecture seule** du projet local `~/workspace/aubelia-unity-prototype`
(Unity 6000.0.23f1, URP 17.0.3, RTX 3050 visée). Aucun accès PC, aucun code,
aucune scène, aucune sauvegarde touchés. Seul ce rapport est écrit.
Registres sources déjà en place : `Docs/assets-gratuits-licences-20261215.md`,
`Docs/assets-store-gratuits-20261216.md`, `Docs/animations-effets-store-20261216.md`,
`Docs/store-ajout-import-20261216.md`, `Docs/eau-animee-20261216.md`.
Ce rapport les confronte à l'état réel des fichiers locaux.

## 1. Déjà intégré localement (vérifié dans Assets, pas seulement annoncé)

| Domaine | Intégré | Licence | Preuve locale |
|---|---|---|---|
| Props village | Poly Haven `wine_barrel_01`, `wooden_crate_01`, `rock_07` (FBX + PBR 2K, MD5) + menu prefabs physiques | CC0 1.0, 0 $, commercial, aucun crédit requis | `Assets/Aubelia/AssetsExternesGratuits/` (27 Mo) + `LISEZMOI.md` |
| Nature | Poly Haven `fern_02`, `shrub_04` ; Quaternius Stylized Nature MegaKit (CommonTree_1/3, TwistedTree_1, Pine_1, Bush_Common) + Textured Trees (Birch_1), feuilles recolorées olive | CC0 1.0 (LICENSE_Standard.txt / LICENSE.txt dans le projet) | `Assets/Aubelia/PortComplet/Monde/NatureP1/ModelesCC0/` (21 Mo) + `CREDITS.md`, `manifeste.json` |
| Montagnes / grands décors | **Aucun pack montagnes** : les anneaux reposent sur `rock_07` Poly Haven répété à différentes échelles | CC0 | `PortComplet/Monde/GrandsDecors/DonneesGrandsDecors.cs` |
| Personnages | Quaternius Universal Base Characters + Modular Outfits Fantasy (tenues, cheveux), KayKit Adventurers (épée, chope) | CC0 1.0 | `Assets/Aubelia/Personnage3D/Sculpte/LICENCES-CC0.md` (92 Mo) ; zips en cache `Tools/cache-quaternius/` |
| Animations | Quaternius **UAL1 + UAL2** (`UAL1_Standard.fbx`, `UAL2_Standard.fbx`), controller réparé localement (Idle/Walk/Jog/Sprint/Attaque/Sort/Hit/Death/Roll/Nage/Saut) | CC0 | `Personnage3D/Sculpte/Animations/` + `Docs/animations-effets-store-20261216.md` |
| Monstres | Quaternius Animated Monster Pack : Slime, Bat, Skeleton, Dragon (FBX animés, MD5 consignés) | CC0 1.0 | `Assets/Aubelia/Monstres3D/` (2,4 Mo) + `LICENCES-CC0.md` |
| Eau / ripples | **Maison, pas Store** : fontaine (onde 2D 96×96, jets, son), `EauAnimeeAubelia.cs` (cascade UV défilante, gerbe/brume au pied, rivière qui coule, éclaboussures + anneaux au contact personnage/Rigidbody) | Art Aubelia existant | `Assets/Aubelia/Fontaine/Shaders/`, `PortComplet/PhysiqueAudio/EauAnimeeAubelia.cs`, `Docs/eau-animee-20261216.md` |
| Effets / sorts | Strips VFX Aubelia validés + adaptateur `VfxStoreAubelia.cs` prêt à recevoir un prefab Store | Art Aubelia ; adaptateur en attente | `PortComplet/ArtP1VfxSons/` — **`Assets/Resources/AubeliaVfxStore/` n'existe pas encore** : aucun effet Store branché |
| Audio | Freesound CC0 (fontaine, rivière, forge, pas…), Kenney CC0 (UI/impacts), Kevin MacLeod CC BY 4.0 (4 musiques, crédit obligatoire) | CC0 / CC BY 4.0 | `Assets/Aubelia/Audio/CREDITS-AUDIO.md`, crédits en jeu `CreditsAudioT5.cs` |

**Aucun pack Unity Asset Store n'est intégré localement** : aucun code ShoreLine,
aucun dossier VFX Store, `Packages/manifest.json` sans glTFast (voir défauts).
C'est normal et légal : les packages Store sont liés au compte Unity de Dave.

## 2. Exige le compte de Dave (ajout + import, prix 0,00 USD vérifiés 15-16 déc.)

Procédure unique : fiche officielle → vérifier prix 0,00 $ **et absence du label
« Restricted »** (personnel/non-commercial) → « Add to My Assets » → Unity de Dave,
Package Manager > My Assets → import **sélectif, un pack à la fois**, backup daté
avant, jamais les scènes démo, vérifier `license.txt`, consigner au registre.
Licence Store standard : commercial royalty-free dans le jeu, modification permise,
redistribution/revente de l'asset seul interdite
(https://support.unity.com/hc/en-us/articles/205623589-Can-I-use-assets-from-the-Asset-Store-in-my-commercial-game).
**Jamais** de `.unitypackage` de miroir tiers (« free download ») : provenance illégale,
même pour un asset gratuit sur le Store.

| Priorité | Pack | Usage Aubelia | Risque / condition |
|---|---|---|---|
| Eau ripples | **ShoreLine: Stylized Water for URP** — https://assetstore.unity.com/packages/package/432064 | Rivière/lac : profondeur, écume de rive, caustiques, API Surface Effects (ripples/wakes au contact), height query flottabilité. Unity 6000.0/URP | Style stylisé à comparer aux références ; tester sur scène copie, fontaine et cascade gardent l'art Aubelia |
| Eau repli | One Click Add Water — https://assetstore.unity.com/packages/vfx/shaders/one-click-add-water-stylized-water-shader-305970 | Surface simple 6000.0.20f1 URP | Shader Graph requis ; pas d'interaction |
| Montagnes | **Rocks and Terrains Pack - Low Poly** (400+ prefabs, 20 montagnes, LOD, neige) — https://assetstore.unity.com/packages/3d/environments/rocks-and-terrains-pack-low-poly-281733 | Anneaux autour des maps, remplace la répétition `rock_07` | Low-poly : recoloration gris-bleuté/olive obligatoire, sud bas caméra basse, centres dégagés |
| Village | Free Medieval Village Pack Vol.1 (35 maisons + props) — https://assetstore.unity.com/packages/package/374316 | Silhouettes dédiées bibliothèque/boulangerie au lieu de maisons renommées | **RISQUE version** : fiche 6000.4 vs projet 6000.0.23, import à tester en copie |
| Village repli | Slavic Medieval Village Free (220+ assets) — https://assetstore.unity.com/packages/3d/environments/fantasy/free-fantasy-medieval-houses-and-props-pack-167010 | Props rustiques | Créé 2021.3 : conversion URP requise, low-poly |
| Animations | Human Spellcasting FREE (Kevin Iglesias) — https://assetstore.unity.com/packages/3d/animations/human-spellcasting-animations-free-326043 ; Human Melee FREE — https://assetstore.unity.com/packages/3d/animations/human-melee-animations-free-165785 ; RPG_Animations_Pack_FREE — https://assetstore.unity.com/packages/3d/animations/rpg-animations-pack-free-288783 | Incantation, mêlée 1M/2M/bouclier, récolte/dialogue PNJ | **Avatar Humanoid à mapper** (rig Quaternius actuel sans Avatar assigné) ; fiche Spellcasting 6000.0.59 > 6000.0.23, tester en copie. UAL CC0 reste la base |
| Effets | Magic Effects FREE (Hovl) — https://assetstore.unity.com/packages/vfx/particles/spells/magic-effects-free-247933 ; Cartoon FX Remaster Free — https://assetstore.unity.com/packages/vfx/particles/cartoon-fx-remaster-free-109565 ; Particle Pack (Unity) — https://assetstore.unity.com/packages/p/particle-pack-127325 ; Free Game VFX Magic Circle URP — https://assetstore.unity.com/packages/vfx/particles/free-game-vfx-magic-circle-urp-344984 | Ingrédients sorts via adaptateur `AubeliaVfxStore` | Fiches 2021/2022 URP : shaders à valider sous Unity 6 ; style cartoon à comparer ; import sélectif (Particle Pack gros) |
| Compte Adobe | Mixamo | Animations humaines auto-rig, royalty-free commercial | Adobe ID de Dave ; redistribution des fichiers bruts interdite ; redondant avec UAL sauf trou précis |

Écartés à juste titre dans les registres : FFT Ocean (gratuit promo temporaire,
régulier 9,99 $), packs exigeant 6000.3+ (Real Spells Demo, Stylized Low Poly
Village testé 6.3, Fantasy Creatures itch), payants déguisés (R.A.M 3, Stylized
Water 3, Synty), villages/nature low-poly comme art final (placeholder test seulement).

## 3. Alternatives téléchargeables sans compte (CC0, légales)

- **Montagnes/falaises réalistes — Poly Haven** (https://polyhaven.com/license,
  CC0, API publique, FBX + PBR) : modèles type *rock face / mountainside /
  coastal cliff* directement sur polyhaven.com (jamais les miroirs). Plus proche
  du réalisme Aubelia que le low-poly Store, mais meshes lourds (dizaines de
  milliers de tris, textures 2K+) : LOD + plafond texture 1024/2048 obligatoires
  pour la RTX 3050, sinon l'anneau de montagnes coûte plus cher que le village.
- **Sols/murs HQ — ambientCG** (https://docs.ambientcg.com/license/, CC0 1.0,
  sans compte) : pierre, pavés, bois, terre. Choisir **NormalGL** pour Unity,
  roughness inversée en smoothness alpha du metallic URP. **Listé depuis le
  15 déc. mais toujours non intégré** (aucune trace dans Assets) : c'est le
  candidat direct pour la plainte « textures de sol pas belles / haute qualité ».
- **Monstres — Quaternius Ultimate Monsters** (50 monstres animés FBX/OBJ/Blend/glTF,
  CC0, https://quaternius.com/packs/ultimatemonsters.html) + Cute Animated Monsters
  (21, slimes Abords) + Easy Enemy Pack (araignée/rat/grenouille/serpent/guêpe,
  CC0 annoncé) + Ultimate Animated Animals (loup/lapin). Téléchargement manuel
  itch.io/quaternius.com (pas de lien scriptable propre) ; vérifier le `.txt` de
  licence de chaque zip. **Piège QAL** : les packs Quaternius récents (Bestiary,
  Fantasy Races) sont sous Quaternius Asset License (commercial OK, redistribution
  interdite), pas CC0 — ne pas mélanger sans le noter au registre.
- **KayKit** (CC0, GitHub/itch) : Skeletons déjà en cache, Forest Nature évalué et
  écarté (style blob/bonbon), Adventurers déjà utilisé (épée/chope).
- **Kenney** (CC0) : audio déjà intégré ; Nature/Fantasy Town trop jouet pour l'art final.
- **Eau** : aucune alternative CC0 clé en main ne bat le maison actuel + ShoreLine ;
  la cascade reste art Aubelia animé (UV + particules) dans tous les cas.

## 4. Plan d'intégration sans casser le style Aubelia

Ordre recommandé (un pack à la fois, verdict Play de Dave entre chaque) :

1. **Eau** : d'abord valider `EauAnimeeAubelia` en Play (cascade/rivière/contact).
   ShoreLine seulement ensuite, sur scène copie rivière/lac, comparaison côte à
   côte références ; fontaine et chute inchangées. Ripples API branchés sur le
   même contact physique existant, pas de double gerbe.
2. **Montagnes** : Rocks and Terrains (Store) *ou* falaises Poly Haven CC0 —
   décider après capture comparative ; recoloration gris-bleuté/olive (jamais
   lime), LOD, sud bas, anneaux en bordure, centres de combat/place/portails
   dégagés, place presque sans végétation (règle Dave inchangée).
3. **Monstres** : Ultimate Monsters CC0 par familles manquantes seulement
   (gobelin, loup, araignée, squelette), recoloration Aubelia, échelle corps
   seul, repli sprite conservé ; dragon/squelette actuels = proxys, pas boss finaux.
4. **Village** : props/silhouettes dédiées seulement, recoloration palette
   Aubelia, enseignes et placements de Dave intacts, espacement juste milieu
   (ni serré ni « trop loin », correction 16 déc.), sol moins minéral que la
   nappe pierre rejetée ; ambientCG CC0 pour les sols HQ avant tout pack village.
5. **Animations** : UAL CC0 d'abord (déjà branché) ; clips Store seulement s'ils
   gagnent en zoom contre UAL (arc/bâton/dague, incantation), après mapping
   Avatar Humanoid prouvé sur un personnage test.
6. **Effets** : via `VfxStoreAubelia` (`Resources/AubeliaVfxStore/Impact_*`,
   `Aura_*`, `Projectile_*`) ; règles sorts Dave inchangées — impact centré
   torse monstre, départ à l'arme, ellipse plate au sol bottes visibles, visage
   dégagé ; zones au sol non remplacées tant que back/front n'est pas prouvé en Play.
7. **Chaque import** : backup daté + MD5 sauvegardes (lecture seule QA), import
   sélectif sans scènes démo, `license.txt` vérifié et consigné, aucun GUID
   existant écrasé, compilation 0 erreur, tournée Play multi-angles zoom,
   comparaison références (Ragnarok/RO3/Corepunk/aubergiste), défauts nommés,
   noms de captures uniques anti-cache.

## 5. Défauts et écarts trouvés

1. **KayKit Skeletons bloqué en cache** (`Tools/cache-monstres3d/kaykit-skeletons/`,
   GLB) : `Packages/manifest.json` sans glTFast, donc non importable tel quel.
   Décider : conversion GLB→FBX (Blender) ou ajout `com.unity.cloud.gltfast`.
2. **Crédits en jeu incomplets** : `FenetreParametresCreditsT5.cs` cite Quaternius,
   Poly Haven, Kenney — **pas KayKit** (épée/chope intégrées). CC0 donc pas une
   faute légale, mais incohérence de registre à corriger au prochain lot crédits.
3. **ambientCG promis, jamais intégré** : la source CC0 sols HQ la plus directe
   n'a aucun fichier local ; les textures réalistes locales viennent d'atlas générés.
4. **Montagnes = un seul rocher répété** : `rock_07` à toutes les échelles pour
   les grands décors ; répétition visible à prévoir en Play, d'où priorité pack
   montagnes ou falaises Poly Haven.
5. **Monstres : 4 modèles seulement** (slime/chauve-souris/squelette/dragon) pour
   tout le bestiaire ; familles manquantes entières, dragon/squelette proxys.
6. **Aucun effet Store branché** : adaptateur prêt mais `Resources/AubeliaVfxStore/`
   absent — ne pas annoncer d'effets Store tant que Dave n'a pas ajouté/importé.
7. **Risques version non résolus** : Medieval Village fiche 6000.4, Spellcasting
   6000.0.59, Hovl/Cartoon FX fiches 2021/2022 — tous à tester en copie sur
   6000.0.23 avant adoption ; licence Blink « 32 RPG Animations » encore à
   confirmer textuellement.
8. **Audio Freesound en aperçus HQ** (MP3 ~128-192 kbps), pas les WAV originaux :
   re-téléchargement 1:1 avec compte Freesound gratuit prévu pour la finale.
9. **Doublon de manifeste Poly Haven** : deux `manifest-telechargement.json`
   (AssetsExternesGratuits et NatureP1) — garder les deux registres synchronisés
   ou fusionner au prochain lot, sinon divergence silencieuse.
10. **Rien de tout ceci n'est prouvé en Play** : Unity absent de la VM ; échelles
    FBX, matières, cadences d'animation et perf RTX 3050 restent à valider sur
    le PC de Dave. Ne jamais présenter ce rapport comme un rendu validé.
