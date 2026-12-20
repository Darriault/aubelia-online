# Volet personnage / combat (prototype Unity Aubelia)

> **Règle obligatoire (Dave, 2026-12-15)** : voir `../../../Docs/REGLE-OBLIGATOIRE-realisme-complet.md` — jeu complet, chaque élément/objet/personnage : réalisme, physique/réactions, style/palette/design cohérents, images réelles, sons réels. Aucun placeholder présenté comme terminé. Écarts actuels : `../../../Docs/audit-prototype-ecarts-plan-correction-20261215.md`.


Perimetre (coordination inter-volets, ne pas ecraser):
- `Assets/Aubelia/Personnage/` : scripts + sprites (Resources/AubeliaPerso)
- `Assets/Scenes/CombatPrototype.unity` : scene autonome de ce volet
- Aucune modification: scene ville, ProjectSettings, Packages, UI/Audio.

## Contenu
- Joueur = modele homme-1 existant (ancre aubergiste/tavernier, jamais regenere):
  idle + marche vraie 8 frames + attaque epee (anticipation/frappe/recuperation),
  4 directions (face/dos/profil-est/profil-ouest). Sprites normalises par code
  uniquement pour l'ancrage: canvas 256, pieds baseline commune, pivot bas-centre.
- Aubergiste PNJ temoin (meme style, idle 4 directions).
- Monstres: slime de seve + gobelin ramasseur (marche/attaque 4 directions),
  IA poursuite/attaque, barre PV + nom (fondu distance), mort/respawn.
- Camera FOV 20 deg, inclinaison 43 deg (correctif valide), billboard yaw seul:
  sprites debout a la verticale plantes dans le sol, ombre de contact douce.
- Sorts, placement selon regles de Dave (2026-12-14):
  1. Frappe franche (cible): impact centre torse du monstre.
  2. Enduction de braise (cible): projectile parti de l'arme -> torse, impact sur le monstre.
  3. Pluie de fleches (zone): disque plat au sol au point souris, telegraphe, effet vertical, residu.
  4. Petit soin (self): centre bas du corps, visage lisible.
  Incantation: nom du sort au-dessus de la tete + anneau plat aux pieds, bottes visibles.
  Degats: chiffres creme/dore critique/vert soin, contraste doux (jamais noir sur blanc dur).
- Controles: WASD/fleches, Tab cible, Espace/clic attaque de base, touches 1-4 sorts.

## Integration ville (volet ville)
Reutiliser `PlayerController` + `DirectionalSpriteAnimator` (Init("joueur",1.8))
sur un GameObject vide; camera `CameraRig` FOV 20/43 deg. Les monstres:
`DirectionalSpriteAnimator.Init("slime"|"gobelin", hauteur)` + `MonsterController.Init(...)`.

## Validation
Pas de binaire Unity sur la VM: GIF/captures generes par compositing des memes
sprites ancres (Captures/personnage-20261215). A valider en jeu sur le PC de Dave:
ouvrir CombatPrototype.unity, Play.
