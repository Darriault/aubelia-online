# Aubelia Unity — RÈGLE OBLIGATOIRE : réalisme complet, chaque élément

**Statut : règle de projet non négociable, consignée le 2026-12-15 à la demande de Dave.**
**Portée : tout le jeu Aubelia sous Unity, sans exception de zone, de système ou d’asset.**

> Le jeu complet, chaque élément, chaque objet et chaque personnage doivent viser le
> réalisme : physique et réactions crédibles, style, palette et design cohérents,
> images réelles et sons réels. Qualité et logique avant rapidité.

Cette règle prime sur les habitudes de prototype. Un élément « temporaire » peut servir
à tester une mécanique, mais il ne peut jamais être présenté comme terminé, validé ou
livrable. Toute exception exige un accord explicite de Dave, limité et daté.

## 1. Un seul jeu complet, pas une collection de démos

- Ville, champs, forêt, falaises, mines, crypte, intérieurs, quêtes, combat, classes,
  équipement, forge, inventaire, économie, PNJ, monstres, interface et audio forment
  **un seul jeu jouable et intégré**.
- Aucun système n’est « fini » s’il ne fonctionne que dans une scène de démonstration,
  avec des données d’exemple, des cibles simulées ou des raccourcis de test.
- Chaque quête doit pointer vers de vrais personnages, objets et monstres présents
  dans le monde. Chaque récompense doit entrer dans le vrai inventaire/économie.
- Les zones doivent être reliées par de vrais trajets, portes, entrées/sorties et
  intérieurs visitables lorsque le design les prévoit.

## 2. Réalisme visuel de chaque objet et personnage

- **Personnages adultes et crédibles** : proportions, visage, mains, cheveux, vêtements,
  armures, armes et accessoires au niveau des références validées par Dave. L’aubergiste
  reste l’ancre de style; joueur, PNJ et monstres appartiennent au même monde visuel.
- **Objets et bâtiments volumétriques** : maisons, auberge, taverne, mairie, marché,
  fontaine, arbres, bancs, lampadaires, clôtures, charrettes, tonneaux, rochers et props
  ont une vraie profondeur lisible sous l’angle de caméra. Une image plate sur un quad,
  même avec cartes PBR, n’est pas l’état final d’un bâtiment ou d’un gros prop.
- **Matériaux réels** : bois, pierre, plâtre, ardoise, cuir, lin, métal, peau, feuillage,
  eau et terre se lisent comme leur matière, avec textures haute qualité, normales,
  rugosité, occlusion et reflets cohérents. Pas d’upscale mou au zoom.
- **Aucun design final par code** : le code intègre, place, anime et simule; il ne remplace
  pas l’art. Primitives Unity, cubes/sphères colorés, quads plats, initiales à la place
  d’icônes, portraits-lettres, mannequins low-poly et textures unies sont des placeholders.
- Les particules et effets peuvent être pilotés par code, mais leur apparence finale repose
  sur des textures/matériaux travaillés et sur une logique physique visible.

## 3. Style, palette et design verrouillés

- Un seul langage visuel Aubelia dans tout le jeu : ne pas mélanger accidentellement
  pixel art, rendu réaliste, low-poly de code et interface générique.
- Palette monde : lumière chaude, herbe vert-jaune saturée mais naturelle, chemins beige
  clair, matières chaudes, brume/vignettage légers, bloom réservé surtout aux sorts.
- Palette interface : obsidienne et or aux couleurs Aubelia, contraste doux — crème sur
  charbon chaud brun, or adouci, contours bruns translucides fins; jamais noir dur sur
  blanc dur ni l’inverse.
- Kits d’équipement cohérents : une famille de matière/design par kit, deux tons, un accent,
  couleur de base exacte verrouillée sur chaque pièce. Aucun mélange de textures/couleurs
  qui « ne va pas ensemble ».
- Caméra et lisibilité validées : FOV 20°, inclinaison 43°, petit personnage adulte dans un
  grand espace lisible, décor surtout en bordures, centre de combat dégagé. Ne pas rouvrir
  ces correctifs sans verdict de Dave.

## 4. Images réelles et traçables

- Chaque visuel final provient d’une image/modèle travaillé au niveau des références :
  concept, texture, modèle 3D, sprite animé, icône, portrait ou effet.
- Résolution suffisante pour le zoom réel en jeu; netteté vérifiée en capture rapprochée,
  pas seulement en planche éloignée.
- Provenance conservée : source, génération/retouche, découpe, cartes PBR, licence si asset
  externe, et version intégrée. Le code peut découper, détourer, aligner, ancrer et dériver
  des cartes techniques; il ne doit pas inventer le design final.
- Comparaison côte à côte obligatoire avec les références de Dave (Ragnarok/RO3, Drakantos,
  image de style, aubergiste ancre) avant livraison visuelle.

## 5. Sons réels, pas de placeholders synthétisés

- Ambiances, pas, impacts, armes, sorts, eau, feu, vent, animaux, foule/marché, forge,
  interface et réactions des personnages utilisent de **vrais enregistrements** ou des
  bibliothèques sonores sous licence, avec provenance et licence consignées.
- Aucun clip synthétisé/placeholder dans une livraison présentée comme terminée.
- Son spatial cohérent : distance, occlusion, direction, réverbération des intérieurs,
  variations pour éviter les boucles reconnaissables, transitions jour/nuit et météo.
- Chaque action importante a son retour sonore : pas selon la surface, éclaboussures,
  glissade sur glace, boue, chute, coup touché/manqué, blocage, soin, ouverture de porte,
  objet ramassé/posé, forge, achat/vente, quête acceptée/terminée.

## 6. Physique et réactions pour tout ce qui existe

### Personnages, PNJ et monstres
- Même base physique crédible pour joueur, PNJ et monstres : gravité, vélocité, accélération,
  friction, pentes, marches, collisions, saut/chute, endurance, nage/plongée, courant, vent,
  recul et impulsions.
- Réactions visibles et logiques : coup reçu, critique, mort, glissade, brûlure, gel, mouillé,
  boue/neige qui enfonce, éclaboussures, poussière, atterrissage, sortie d’eau.
- Animation synchronisée avec la physique : pieds au sol, bottes visibles, pas accordés à la
  vitesse, arme tenue correctement, impact centré sur le torse de la cible, aucun membre
  enterré, flottant ou déformé par l’angle du sol.
- PNJ vivants : présence, orientation, dialogue, routines/réactions simples; jamais une statue
  sans collision ni réaction dans le jeu final.

### Objets et décor
- Chaque objet déclare son comportement : statique ancré, collision seulement, poussable,
  ramassable, cassable, flottant, inflammable, mouillable, ouvrant/fermant.
- Masse, inertie, friction et rebond plausibles quand l’objet bouge. Un tonneau, une caisse,
  une charrette ou une porte ne doivent pas se comporter comme du carton sans poids.
- Arbres et végétation : volume, ombre de contact, réaction au vent et au passage; herbe et
  buissons ne sont pas des cartes figées sans vie dans l’état final.
- Eau/fontaine/rivière : surface, courant, éclaboussures, niveau, son et interaction avec les
  corps/objets. Feu/lave/glace/boue/vent modifient réellement déplacement, état et apparence.

### Sorts et combat
- Placement strict déjà validé par Dave : effet d’arme sur le lanceur, impact du sort centré
  sur le torse du monstre; zone = disque/ellipse plate au sol au point visé; buff/soin centré
  sans cacher le visage; projectile parti de l’arme; nom d’incantation et télégraphe lisibles.
- Dégâts, recul, états élémentaires, sons et particules concordent avec la cible réellement
  touchée. Ce n’est pas le lanceur qui reçoit l’effet offensif.

## 7. Porte d’acceptation — aucun élément livré sans preuve

Chaque élément ajouté ou modifié doit avoir une fiche de conformité, même courte :

1. **Visuel** : source image/modèle, palette, échelle réelle, capture zoom + capture en jeu.
2. **Volume/matière** : profondeur, textures/cartes, ombre de contact, aucun flottement.
3. **Physique** : collider, masse/comportement, surfaces, interactions eau/feu/vent/etc.
4. **Réaction** : animation/états quand on le touche, l’attaque, l’ouvre, le pousse ou le traverse.
5. **Audio** : vrai son associé, spatialisation, variations, licence/provenance.
6. **Intégration** : présent dans la vraie scène/système, pas seulement une démo.
7. **Validation** : comparaison aux références, relecture comme Dave, défauts restants nommés.

Si une case manque, l’élément est **en cours**, pas terminé. Les placeholders doivent être
nommés comme bloqueurs dans les rapports, jamais cachés derrière « ça fonctionne ».

## 8. Ordre de travail imposé par la règle

1. Intégrer d’abord une tranche verticale complète et conforme (ville/fontaine → champs →
   combat → quête → inventaire → retour) plutôt que multiplier les démos isolées.
2. Remplacer les placeholders par catégorie : personnages, bâtiments/props volumétriques,
   icônes/portraits, sons réels, puis réactions physiques des objets.
3. Étendre zone par zone seulement quand la tranche précédente passe la porte d’acceptation.
4. Vérifier dans Unity réel sur le PC de Dave : captures/vidéos/GIFs du jeu, pas seulement des
   prévisualisations ou des mesures de code.
