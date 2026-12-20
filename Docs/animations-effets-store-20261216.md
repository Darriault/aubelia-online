# Animations personnages + effets/sorts Store gratuits — 2026-12-16

Préparé localement, sans ouvrir Unity sur le PC de Dave et sans prétendre
de Play Mode. Unity 6000.0.23f1 / URP / RTX 3050 visés.

## Cause des animations « pas très bien »

1. Le controller local ne contenait que **Idle / Marche / Attaque**.
   Nage et saut existaient dans le code du builder, mais pas dans
   l'asset tant que le menu n'était pas relancé sur le PC.
2. `Vitesse` était normalisée (1,0 à 4,2 m/s) et **Walk_Loop était
   accéléré jusqu'à 1,6×** en course : pas frénétiques, pieds qui
   glissent, aucun vrai Jog/Sprint.
3. L'AnyState Attaque gardait `canTransitionToSelf=1` : risque de
   redémarrage du clip tant que le trigger/état se répète.
4. Tous les sorts jouaient le coup d'épée générique. Aucun clip
   d'incantation, lancer de sort, touché, mort, roulade,
   atterrissage ou nage à l'arrêt, malgré leur présence dans le
   FBX Quaternius UAL1 CC0 déjà en projet.
5. Joueur en `CullUpdateTransforms` : risque de gel visuel si les
   bounds skinned sortent du frustum en caméra basse.

## Correctif local prêt à transférer

- Controller réparé **en place, même GUID** (les 73 prefabs PNJ/
  classes du PC continuent de le référencer) par le menu
  **Aubelia > Personnages sculptes > Réparer controller animations**.
  Aucune régénération de personnages requise.
- États/clips UAL1 CC0 déjà présents, aucun design par code :
  Idle_Loop, Walk_Loop, Jog_Fwd_Loop, Sprint_Loop, Sword_Attack,
  Spell_Simple_Idle_Loop, Spell_Simple_Shoot, Hit_Chest, Death01,
  Roll, Swim_Idle_Loop, Swim_Fwd_Loop, Jump_Loop, Jump_Land.
- `Vitesse` = **m/s réels**. Bandes avec hystérésis : Marche
  >0,35, Course/Jog >2,9, Sprint >5,6. Le déplacement normal du
  moteur (4,2 m/s) lit donc en Jog, Shift (6,8 m/s) en Sprint,
  PNJ lents en Walk. Cadence Animator proche de 1 par bande.
- AnyState priorisés et sans auto-relance : Mort, Touché, Esquive,
  Sort, Attaque, Incantation, Nage, Atterrissage, Saut.
- Runtime branché : incantation pendant la vraie durée du sort,
  geste de sort pour cible/zone/self, geste d'arme seulement en
  placement front, roulade sur dash, touché sur dégâts reçus,
  mort avant réapparition, atterrissage après vraie chute,
  nage idle/mouvement selon vitesse.
- Joueur/joueuse en `AlwaysAnimate`; PNJ en culling économique.
- Validateur éditeur : **Aubelia > Personnages sculptes >
  Valider animations v2** (états, clips exacts, paramètres,
  AnyState, prefabs Resources).
- Repli sprite intégral conservé si prefab/controller invalide.

## Oui, les animations du Unity Store sont utilisables — avec une condition

Les clips Store Humanoid se retargetent via un **Avatar Humanoid**.
Les personnages Aubelia actuels sont sur le rig Quaternius avec
Avatar non assigné dans les prefabs locaux : un clip Store ne se
branchera donc pas tel quel sans configurer/vérifier le mapping
Humanoid du modèle et du clip, puis comparer en zoom. La base
Quaternius UAL1/UAL2 CC0 reste supérieure pour nous : même rig,
zéro retarget, licence CC0, root-motion et in-place.

Packs gratuits vérifiés 0,00 USD le 2026-12-16, à ajouter par Dave
à son compte en vérifiant l'absence du label Restricted :

### Animations
1. Human Spellcasting Animations FREE — Kevin Iglesias, 90 fichiers,
   enter/casting idle/exit, 5 attaques magiques, hit, run 8 dirs.
   Fiche 6000.0.59f2 (patch plus récent que 6000.0.23 : import FBX
   à tester en copie). https://assetstore.unity.com/packages/3d/animations/human-spellcasting-animations-free-326043
2. Human Melee Animations FREE — Kevin Iglesias, 94 fichiers,
   1 main/2 mains/armes longues/bouclier, Avatar Masks haut/bas.
   https://assetstore.unity.com/packages/3d/animations/human-melee-animations-free-165785
3. Human Basic Motions FREE — Kevin Iglesias, 118 fichiers,
   surtout redondant avec UAL. https://assetstore.unity.com/packages/3d/animations/basic-motions-free-154271
4. RPG_Animations_Pack_FREE — DoubleL, 2022.3, échelle/arc/
   dialogue PNJ, root motion + variantes in-place, T-Pose requise,
   ne pas importer le dossier Unreal ni la démo.
   https://assetstore.unity.com/packages/3d/animations/rpg-animations-pack-free-288783
5. FREE - 32 RPG Animations — Blink, 2019.4, magic/casting/bow/
   buff/block/stun/death/gathering/mining; licence à confirmer
   textuellement sur la fiche avant ajout.
   https://assetstore.unity.com/packages/3d/animations/free-32-rpg-animations-215058

Écartés : versions complètes payantes Kevin/DoubleL, Real Spells
Demo (exige Unity 6000.3), sites pirates « free download ».

### Effets / sorts URP
1. Magic Effects FREE — Hovl, cercles/auras/hits/portails/AoE/
   explosions/boucliers. Fiches 2021/2022 URP : shaders à valider
   sous Unity 6. https://assetstore.unity.com/packages/vfx/particles/spells/magic-effects-free-247933?aid=1101liE5D
2. Cartoon FX Remaster Free — Jean Moreno, Built-in+URP, annonce
   compatibilité URP Unity 6; style cartoon à comparer à Aubelia.
   https://assetstore.unity.com/packages/vfx/particles/cartoon-fx-remaster-free-109565
3. Free Game VFX Collection (URP) — Eric VFX, 10 prefabs magie,
   URP seulement, fiche 2022.3. https://assetstore.unity.com/packages/vfx/particles/free-game-vfx-collection-urp-345212
4. Particle Pack — Unity Technologies, seul avec ligne explicite
   6000.0.0f1 URP; gros pack, import sélectif seulement.
   https://assetstore.unity.com/packages/p/particle-pack-127325

Licence Store : usage commercial royalty-free intégré au jeu,
pas de redistribution des assets seuls; vérifier EULA/restricted
et license.txt à l'import. CC0 Quaternius reste plus libre.

## Adaptateur VFX prêt

`VfxStoreAubelia` branche progressivement un prefab Store choisi
sans casser les strips validés. Déposer une copie sous
`Assets/Resources/AubeliaVfxStore/` avec un de ces noms :
`Impact_<slug|element|defaut>`, `Aura_<slug|element|defaut>`,
`Projectile_<slug|element|defaut>`.
Absent = strips actuels. Présent = impact centré torse, aura basse
visage dégagé, projectile sur le même trajet arme→torse.
Colliders désactivés, lumières bornées sans ombres, durée bornée.
Zones au sol volontairement non remplacées tant que bottes
visibles/back-front n'est pas prouvé en Play.

## Protocole PC / Play quand Dave redonne l'ordinateur

1. Backup daté + MD5 sauvegardes, lecture seule pendant QA.
2. Transfert du lot, MD5 BAD=0, timestamps forcés, Assets Refresh.
3. Compilation 0 erreur CS.
4. Menu **Réparer controller animations**, puis **Valider
   animations v2** : attendre OK.
5. Play ville/Abords/forêt : idle, marche lente PNJ, déplacement
   normal Jog, Shift Sprint, arrêt net, attaque de base, sort
   avec incantation puis lancer, dash Roll, dégâts reçus Hit,
   saut/atterrissage, nage arrêt/mouvement, bascule sculptés/
   sprites. Captures noms uniques, zoom pieds/visage/arme.
6. Seulement ensuite importer les packs Store **un à la fois en
   copie** : Spellcasting, Melee, Hovl, Cartoon FX. Comparer
   chaque clip/effet contre UAL/strip Aubelia en zoom; adopter
   seulement ce qui gagne visuellement.
7. Revérifier MD5 sauvegarde avant de retirer la lecture seule.

## Limites honnêtes

- Aucune compilation Unity ni Play dans la VM.
- Cadences Walk/Jog/Sprint calées sur les vitesses moteur, à
  confirmer visuellement : si les pieds glissent encore, ajuster
  les références 1,7 / 4,1 / 6,6 m/s, pas les clips.
- Arc/bâton/dague : toujours pas d'animations d'arme dédiées dans
  UAL1; Kevin Melee/DoubleL/Blink sont les candidats Store.
- Mort joueur : la réapparition actuelle est immédiate, le clip
  Death01 ne sera visible que si un délai de mort est décidé.
- Aucun pack Store téléchargé/importé : ajout au compte par Dave.
