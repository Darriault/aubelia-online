# Physique des personnages — Aubelia Unity (15 déc. 2026)

Vraie physique pour tous les personnages (joueur, PNJ, monstres) :
vélocité intégrée sur capsule `CharacterController`, plus aucun
`transform.position +=` pour le joueur.

## Fichiers (`Assets/Aubelia/Physique/Scripts/`)
- `MoteurPhysiquePersonnage.cs` — le moteur : gravité, saut, course,
  nage, pentes/glissades, vent, impulsions (recul...), dégâts de chute.
  Le contrôleur (joueur ou IA) donne seulement une intention :
  `DefinirIntention(direction, courir, saut, monter, descendre)`.
- `Surfaces.cs` — types de sol + propriétés (friction, vitesse max,
  enfoncement, dégâts). `SurfaceAuSol` se pose sur tout sol solide.
- `ZoneSurface.cs` — volumes d'effet : eau (niveau + courant), feu/lave,
  vent. Création rapide : `ZoneSurface.Creer(...)`.
- `Endurance.cs` — stamina : course/saut/nage rapide, régénération,
  état épuisé (reprise à 30 %).
- `EffetsElementaires.cs` — brûlure persistante, lave qui fait bondir,
  froid de la glace, mouillé, noyade, particules (éclaboussures,
  poussière, givre, flammes). Dégâts via événement `Degats`.
- `PhysiqueBootstrap.cs` — terrain d'essai de la scène
  `Assets/Scenes/PhysiquePrototype.unity` (blocs de test étiquetés,
  pas l'art final).

## Contrôles joueur
WASD/flèches marcher · **Shift courir** (endurance) · **Espace sauter**
(remonter en nageant, sortir de l'eau près du bord) · **C plonger** ·
clic/F attaque de base · 1-4 sorts · Tab cible.
(Espace n'est plus l'attaque : c'est le saut, comme dans tout jeu 3D.)

## Ressenti (chiffres vérifiés par simulation)
- Saut 1,33 m, 0,62 s d'air, coyote + buffer 0,12 s, saut variable,
  chute plus lourde que la montée, dégâts de chute dès ~3 m.
- Marche 4,2 m/s, course 6,8 m/s (~6 s d'endurance), nage 2,7 / 3,9.
- **Glace** : friction 3,5 m/s² → lancé en course, ~6,6 m de glisse
  avant l'arrêt, virages très larges, élan conservé en l'air.
- **Boue** ×0,45 et bottes enfoncées, saut réduit ; sable ×0,62 ;
  neige ×0,70 ; terre ×0,95 ; pierre/herbe réponse franche.
- **Eau** : patauger < 0,95 m, nager au-delà (flottabilité, traînée,
  courant), oxygène ~11 s sous l'eau, éteint le feu.
- **Feu** 6 PV/s + brûlure 3 s après la sortie (4 PV/s) ;
  **lave** 18 PV/s + bond réflexe hors de la lave.
- **Vent** : poussée au sol, dérive forte en l'air (saut + vent ≈ +3 m).
- Pentes jusqu'à 45°, glissade si plus raide, marches de 0,38 m.
- La physique continue pendant sorts/attaques : on glisse sur la glace
  en incantant. Le gobelin a le même moteur (il glisse, brûle, nage).

## Animations
Cadence de pas proportionnelle à la vitesse réelle, inclinaison course/
glisse/saut, pose de saut montée vs chute, nage inclinée + flottaison +
éclaboussures, ombre de contact qui rétrécit en l'air. Aucun art régénéré :
sprites existants (ancre aubergiste) inchangés.

## Validation
Pas de binaire Unity sur la VM : GIF/captures par simulation Python
intégrant les mêmes équations (`Tools/sim_physique_gif.py`,
`Captures/physique-20261215/`). À valider en jeu sur le PC de Dave :
ouvrir `PhysiquePrototype.unity`, Play. La scène combat existante
gagne aussi saut/course (sol physique ajouté), rien d'autre de changé.
