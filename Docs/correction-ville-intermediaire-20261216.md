# Correction ville intermédiaire + sol moins intense — 2026-12-16 (lot 12, local seulement)

Demande de Dave : « sol comme avant moins intense, ville maisons
trop loin rapprocher intermédiaire essentiel ». Préparé localement
par-dessus le lot 11 (cours-jardins 17 zones + Abords corrigés,
transféré PC, rebuild en cours au moment de l'écriture). Aucun
accès PC/SSH, aucun Play prétendu, Abords non touchés (seule la
porte sud ville bouge, avant leur terrain), placements `Dave*`
intacts (les builders régénèrent leurs propres racines).

Schéma plan relu : `Docs/correction-ville-intermediaire-20261216-schema.png`
(forteresse, anneau corridor, radiales, rues de place, 14 bâtiments
avec porches, Mines, porte sud — aucun bâtiment traversé).

## Avant / après (mesuré hors moteur sur le plan)

| | Avant (ville vaste) | Après (intermédiaire) |
|---|---|---|
| Bâtiments essentiels | 14 | 14 (mêmes, mêmes quartiers) |
| Centres voisins min / médiane / max | 19,5 / 23,7 / 35,5 m | **16,1 / 17,4 / 21,8 m** |
| Forteresse | centre (-4,5 ; 14), rayons 84×68 | centre (-2 ; 7), rayons **56×52** |
| Porte sud | z = -53,9 | **z = -45** (Abords z=-60, écart 15 m) |
| Entrée des Mines | (38 ; 66), norme enceinte ~0,93 | (26 ; 42), norme 0,84, dedans |
| Anneau | ellipse 54×46, pavés demi 4,4 m | ruban corridor, pavés demi **2,2 m** |
| Radiales | 8, pavés 7,2 m de large | 5 recalées, pavés 5,2 m |
| Rues de place | pavés pleins 4,4-5,6 m | mélange pavés/terre 3,8-4,8 m |
| Cours 2e anneau | rayon 6-9,5 m, noyau 0,82 | rayon 5,2-7,6 m, noyau 0,72 |
| Zones tonales sol | 17, herbe alpha 0,92, rayons 9-15 m | 17 recalées, alpha 0,52 max, rayons 6,5-8 m |

Voisins après, par bâtiment : mairie 21,8 ; auberge 17,0 ;
taverne 19,8 ; maison 16,3 ; marché 19,7 ; musée 16,8 ;
bibliothèque 16,8 ; cartographe 17,3 ; boulangerie 19,8 ;
forge 16,1 ; cuir 17,5 ; scierie 16,1 ; armurerie 17,5 ;
écuries 19,7. Tous dans la cible « voisins ~14-16, plupart
16-22 » (aucun sous 16, aucun voisin au-delà de 21,8).
Norme enceinte max des bâtiments : 0,90 (scierie), marge
centre-mur ≥ ~5 m partout.

## Anneau : pourquoi plus une ellipse

Mesure sur l'ancien plan : l'anneau elliptique 54×46 passait à
0,7 m du centre des écuries, 2,1 m de la bibliothèque, 2,4 m du
marché, 2,6 m du cartographe — la chaussée traversait ces
bâtiments. À espacement intermédiaire, aucune ellipse ne peut
enfiler les corridors entre bâtiments (recherche exhaustive
centre/rayons : meilleur anneau elliptique à 4,0 m d'un centre).
La rue en anneau devient un **ruban continu fermé par points de
corridor** (18 points au plan, milieux des passages entre
bâtiments), lissé Chaikin sans dépassement (`RubanContinu`
existant, aucun design par code : pose seulement).

Vérifié par calcul (rectangles réels des bâtiments, porches
inclus, yaws réels) : axe de l'anneau à ≥ 6,1 m de tout centre,
≥ 2,3 m de tout porche/mur (pavés demi 2,2 m : aucun bâtiment
traversé ; le bord mélange demi 3,0 m touche au plus le pied des
murs comme une cour). Radiales : ≥ 2,0 m de tout porche/mur.
Rues de place : ≥ 7,4 m des autres bâtiments. Allées anneau :
segment à ≥ 10,1 m des autres centres. Portails devant les
porches (mêmes offsets qu'en ville vaste), spawns retour 2,8 m
devant, hors trigger. Cercle de zone constant : ancrage
`portail_abords` = porte sud du plan, runtime inchangé dans son
principe (seuil d'ouverture du rempart rendu relatif à la porte,
il était en dur à z<-48).

Radiales nord-ouest et nord-est retirées : redondantes avec
anneau + allées, et tout tracé traversait l'auberge / la
taverne. Doublon rue porte sud d'`AgrandirVilleT1` retiré (la
rue de place porte l'axe sud). Il reste 5 radiales recalées
(nord-mines, ouest-savoir, est-marché, sud-ouest-artisans,
sud-est-écuries) + rues de place + anneau + allées.

## Sol comme avant, moins intense

- Base entre bâtiments : mélange terre/herbe existant, teinte
  adoucie rapprochée de la terre battue. Pierre seulement
  place / anneau / radiales / cours / allées.
- Pavés en teinte douce ville nouvelle (`TeintePavesVille`
  gris-beige chaud) ; `TeintePaves` partagée inchangée (pierre
  des Abords non touchée). Variantes chaude/froide resserrées.
- Rues de place en mélange pavés/terre (comme avant) au lieu de
  pavés pleins ; anneau sans liseré clair contrasté, largeurs
  réduites partout (voir tableau), fondus alpha abaissés.
- Zones tonales du lot 11 recalées et adoucies : alphas presque
  divisés par deux, rayons réduits, cours intérieures en terre
  battue douce plutôt qu'en herbe. Aucune grande zone jardin
  intense, aucune nappe minérale.
- Place fontaine presque sans végétation (inchangé), chemins et
  espace de marche dégagés, bancs sobres en bordure extérieure
  de l'anneau (échantillonnés tous les ~28 m d'arc, sautés près
  des bâtiments et dans la rue sud : nord, nord-est, est,
  sud-est), décor en bordures (arbres/haies/potagers/clusters/
  étals/panneaux recalés, vérifiés hors routes et bâtiments).
- Surfaces physiques réelles recalées sur les vrais noms
  d'objets : place anneaux + pavés/cours/allées = Pavé, nappe
  cour-jardin + rues mélange + potagers + chemin hors murs =
  Terre, fondus alpha sans collider. Avant, les préfixes
  cherchés (« Place pavée », « Sol pierre ville vaste ») ne
  matchaient plus aucun objet depuis le lot 11.
- Minimap : rayon ville 92 -> 62 m (enceinte 56×52), fond ville
  en herbe teintée terreuse douce au lieu de l'aplat pavé.

## Fichiers modifiés (local seulement)

Plan et builders ville :
- `Assets/Aubelia/PortComplet/Monde/T1/PlanVilleVasteT1.cs` (réécrit : plan intermédiaire, points d'anneau corridor)
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/AgrandirVilleT1.cs` (anneau ruban Chaikin, 5 radiales, cours/allées réduites, bancs/lampadaires d'anneau, décor recalé)
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/ConstruirePlaceVilleT1.cs` (rues mélange recalées, transition adoucie, clusters recalés, porte sud)
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/ConstruirePremierPlanSolT1.cs` (17 zones recalées/adoucies ; nom de racine et menu conservés pour le rebuild)
- `Assets/Aubelia/PortComplet/Monde/T1/Editor/PaletteOliveT1.cs` (teinte pavés ville douce, teintes jardin adoucies)

Dépendants recalés :
- `Assets/Aubelia/PortComplet/Monde/CielPortailsForteresseAubelia.cs` (seuil ouverture/tours relatif à la porte du plan ; enceinte lue du plan)
- `Assets/Aubelia/PortComplet/IntegrationT1/Editor/TourneeQaT1.cs` (enseignes recalculées devant les façades, 04i marché 1er rang remplace l'ancien marché-est retiré, rues/porte/anneau recalés)
- `Assets/Aubelia/PortComplet/IntegrationT1/Editor/ConstruireSceneT1Complete.cs` (surfaces physiques par vrais noms)
- `Assets/Aubelia/PortComplet/IntegrationT1/PontEvenementsT1.cs` + `Assets/Aubelia/UI/T1/MinimapT1.cs` + `Assets/Aubelia/UI/Scripts/CarteAubeliaCommune.cs` (minimap rayon/fond)
- `Assets/Aubelia/PortComplet/Monde/T1/DonneesAncragesT1.cs`, `Assets/Aubelia/PortComplet/Monde/RegistreZonesAubelia.cs` (notes ; positions lues du plan)
- `Assets/Aubelia/PortComplet/Monde/GrandsDecors/DonneesGrandsDecors.cs`, `Assets/Aubelia/Corepunk3D/Editor/ConstruireNatureCorepunk.cs`, `Assets/Aubelia/Corepunk3D/Editor/ConstruireBatimentsCorepunk.cs`, `Assets/Aubelia/PortComplet/Gameplay/T1Combat/RegistrePnjT1.cs` (commentaires ; enceinte/terrain/1er rang/PNJ lus du plan, aucun chiffre en dur à changer)

Vérifiés sans changement nécessaire (lisent le plan) :
`AncragesIntegrationT1.cs` (porte auberge/taverne = portails du
plan), registre PNJ, grands décors (anneau montagneux hors
enceinte du plan), nature (semis exclus dans l'enceinte du plan,
plateau fondu sur la norme forteresse, terrain inchangé donc
lisière plus large), bâtiments 1er rang.

## Vérification locale (pas de Play)

- Géométrie calculée hors moteur : voisins, normes enceinte,
  distances axe/rectangles porches inclus pour anneau, radiales,
  rues de place, allées ; décor hors routes/bâtiments ; schéma
  plan relu visuellement.
- Équilibres accolades/parenthèses/crochets vérifiés sur les
  fichiers modifiés ; signatures relues contre `OutilsPoseT1`
  (`RubanContinu`, `Chemin`, `DisqueIrregulier`). Pas de
  compilateur C#/Unity dans la VM : compilation et verdict
  visuel au prochain rebuild/Play sur le PC de Dave, après le
  lot 11 en cours. Ordre suggéré : transférer ce lot par-dessus
  le lot 11, rebuild T1 complet, tournée QA (points recalés),
  comparaison place/anneau contre la référence de Dave.
- Limites nommées : le bord mélange de l'anneau et les pavés des
  radiales touchent au plus le pied des murs/porches en frontage
  (jamais un centre, jamais à travers un mur) ; la rue nord
  passe devant taverne/boulangerie en frontage ; terrain ville
  inchangé (lisière forestière plus large autour de la
  forteresse réduite, sentier extérieur en croisement au sud de
  la porte).
