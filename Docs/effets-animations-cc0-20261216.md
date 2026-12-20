# Effets + animations CC0 telechargeables sans compte — 2026-12-16

Suite du lot `animations-effets-store-20261216.md` : ce qui
pouvait etre obtenu **sans compte Unity Store** est telecharge,
verifie et integre localement. Aucun Unity dans la VM, aucun
Play pretendu, aucun design par code (art = textures/clips CC0,
code = placement/duree/emission seulement).

## Telecharge et integre

### 1. Quaternius Universal Animation Library 2 — gratuit CC0
- Source : quaternius.itch.io/universal-animation-library-2,
  version **Standard gratuite** (prix libre a 0, aucun compte),
  18,7 Mo. La version Source complete (130+ clips + .blend,
  14,99 USD) n'est **pas** incluse.
- Contenu reel verifie dans le FBX : **43 clips** (portion
  gratuite), pas 130+. **Aucun arc, baton, dague ni
  incantation** dans la portion gratuite.
- `UAL2_Standard.fbx` (in-place, pas le _RM root-motion) copie
  dans `Personnage3D/Sculpte/Animations/` + licence CC0.
- **Meme rig que UAL1** : noms de modeles/os identiques entre
  les deux FBX (comparaison automatisee), aucun retarget.
- Pipeline existant branche : `ClipUAL()` cherche UAL1 puis
  UAL2 par nom exact ; le menu **Reparer controller
  animations** (controller en place, meme GUID) ajoute :
  - Combo : Attaque (Sword_Attack, inchange) -> Attaque2
    (Sword_Regular_B) -> Attaque3 (Sword_Regular_C), enchaine
    automatiquement si les coups se suivent a moins de 1,4 s
    (`PresentationSculptee.JouerAttaque`).
  - Blocage (Sword_Block), Poing (Melee_Hook, attaque sans
    arme), Lancer (OverhandThrow, geste projectile/dague en
    attendant mieux), ToucheFort (Hit_Knockback).
  - Metiers/objets : Consommer (Consume), Recolte
    (Farm_Harvest), Bucheron (TreeChopping_Loop), Coffre
    (Chest_Open). API `Jouer*()` pretes, appelants gameplay a
    brancher au fil des systemes.
  - Parametres optionnels cote runtime : ancien controller =
    comportement strictement inchange.
- Validateur **Valider animations v2** etendu aux 10 nouveaux
  etats/clips exacts.
- Clips UAL2 gratuits non branches (dans le FBX, dispo plus
  tard) : Sword_Regular_A/Combo, Sword_Heavy_Combo,
  Sword_Dash, Shield_*, Idle_Shield/FoldArms/Lantern/Rail/No,
  Yes, Zombie_*, Slide_*, NinjaJump_*, ClimbUp_1m, LayToIdle,
  Walk_Carry_Loop, Farm_PlantSeed/Watering, Idle_TalkingPhone.

### 2. Kenney Particle Pack 1.1 — CC0
- Source : kenney.nl/assets/particle-pack, zip direct du site
  (aucun compte), 15 Mo, 80 assets, licence CC0 incluse.
- 24 textures transparentes retenues dans
  `PortComplet/ArtP1VfxSons/ParticulesCC0/` (flame, fire,
  magic, light, flare, spark, star, circle, smoke, dirt,
  twirl, slash, trace, symbol, scorch), pixels inchanges.

### 3. Effets Cethiel OpenGameArt — CC0
- Arcane / Water / Fireball (opengameart.org, licence CC0
  affichee sur chaque fiche, aucun compte). Frames assemblees
  en planches par code (alignement seulement) :
  fireball 28 frames 7x4, water 5x1, arcane 7x1. Controle
  visuel fait : orbes dessines nets, fireball horizontal.

### 4. Prefabs VFX dans l'adaptateur existant
- Nouveau menu **Aubelia > Port complet > VFX CC0 Construire
  prefabs** (`VfxCc0Builder`, idempotent) : fabrique
  **44 prefabs** dans `Resources/AubeliaVfxStore/` —
  `Impact_/Projectile_/Aura_/Zone_` x 10 elements (feu, eau,
  terre, vent, nature, ombre, lumiere, glace, foudre, neutre)
  + defaut. Materiaux URP Particles/Unlit additifs sans
  ecriture de profondeur, plafonds de particules RTX 3050.
- Regles Dave respectees par construction : impact bref centre
  torse (pose par l'adaptateur), projectile noyau + trainee
  sur le trajet arme->torse (coeur dessine Cethiel pour
  feu/eau/ombre), aura emise aux pieds montee limitee sous la
  ceinture visage degage, zone = anneau ellipse plat au sol
  (billboards horizontaux, rayon ref 1,6 m) bottes visibles.
- `VfxStoreAubelia.EssayerZone(pointSol, sort, rayon)` ajoutee
  mais **non branchee aux presentateurs** : les strips de zone
  valides restent tant que bottes visibles/back-front n'est
  pas prouve en Play (regle du lot precedent).
- Des que le menu a tourne sur le PC, Impact/Projectile/Aura
  CC0 remplacent les strips pixel via l'adaptateur deja en
  place. Avant le menu : comportement actuel integral.

## Reste du cote compte Store de Dave (inchange)
- Kevin Iglesias Human Spellcasting / Melee FREE : seuls
  candidats arc/baton/dague/incantation dedies (UAL2 gratuit
  ne les contient pas ; UAL1 garde Spell_Simple_*).
- Hovl Magic Effects FREE, Cartoon FX Remaster Free, Eric
  VFX URP, Unity Particle Pack : a comparer en zoom contre la
  base CC0 ci-dessus, adopter seulement ce qui gagne.
- UAL2 Source payant (14,99 USD) si Dave veut les 130+ clips.

## Protocole PC
1. Transfert lot 16, MD5 BAD=0, Assets Refresh, compilation
   0 erreur CS.
2. **Reparer controller animations** puis **Valider
   animations v2** : attendre OK (24 etats).
3. **VFX CC0 Construire prefabs** : attendre 44 prefabs.
4. Play : combo 3 coups enchaines, sort feu/eau/ombre
   (projectile dessine arme->torse, impact torse), aura buff
   aux pieds visage degage, captures noms uniques zoom
   pieds/visage/arme. Comparer strips vs CC0 : si un element
   perd visuellement, supprimer son prefab = retour au strip.
5. Zone CC0 seulement apres verdict Play bottes visibles.

## Limites honnetes
- Aucune compilation Unity ni Play dans la VM ; syntaxe
  verifiee par equilibrage et relecture API, pas par Unity.
- Combo : si un sort en placement front declenche
  `Attacking`, le geste cycle aussi (a confirmer en Play).
- Ellipse de zone 0,78 en profondeur : valeur de depart
  sprite 3/4, a ajuster en camera basse reelle.
- Shader URP Particles/Unlit + mots-cles transparent/additif
  poses par le builder : si un prefab rend en carre noir en
  Play, c'est le premier suspect (noter l'element concerne).
