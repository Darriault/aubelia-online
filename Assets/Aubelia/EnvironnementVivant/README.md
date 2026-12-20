# Environnement vivant — détails et décors (2026-12-17)

Préparé localement, aucun accès PC en écriture, aucun Play prétendu.
Demande de Dave : des maps vivantes, pas vides ni sans contenu.

## Fichiers

- `Editor/DonneesEnvironnementVivant.cs` — catalogue de modèles réels
  vérifiés (local + inventaire SSH lecture seule des packs Store du PC),
  budgets par profil de carte, exclusions dures.
- `Editor/ConstruireEnvironnementVivant.cs` — builder additif idempotent.
- `Runtime/ScintillementFeuAubelia.cs` — scintillement des lumières de
  feu/lanterne/bougies (flammes = prefabs ParticlePack existants).

## Lancement (parent, sur le PC)

1. Transférer les 3 fichiers `.cs` (Unity génère les `.meta` à l'import),
   laisser compiler sans erreur.
2. Optionnel : menu `Aubelia > Environnement vivant > 4. Valider le
   catalogue modèles` — liste les modèles trouvés/absents sur le PC.
3. Batch : menu `1. Tout poser (batch, sans dialogue)`, ou en code
   `Aubelia.EnvironnementVivant.Editor.ConstruireEnvironnementVivant.ExecuterBatch()`.
   Ouvre chaque scène du catalogue Grands décors (27 : T1 ville+Abords,
   T2 forêt/Falaises/Crypte, T3 Mines x5, T4 18 cartes), pose la couche,
   sauvegarde la scène. Partir d'un état propre (aucune scène modifiée
   non sauvée : le batch ouvre en mode Single).
4. Rapports : `Captures/environnement-vivant-<AAAAMMJJ-HHmm>/bilan.md`
   + `rapport-<scène>.md` (comptes par modèle, rejets d'exclusion,
   modèles absents sautés, tris mesurés, lumières).
5. Ré-exécution : même graine par carte, racine unique remplacée,
   placements `Dave*` préservés, aucun doublon. Retrait : menu 3
   (scène courante) ou supprimer la racine
   « Environnement vivant — détails et décors (additif) ».

## Règles appliquées par construction

- Centres de combat/clairières dégagés : exclusions ancrages
  (monstres 12 m, boss 15 m, portails 8 m, spawns 7 m, PNJ 4 m,
  POI 6 m, fontaine/place 15 m), dispersion seulement en bordure,
  lisière près du décor existant, cours de bâtiments, rives.
- Place à fontaine presque sans végétation : aucune nature dans la
  place, props de cour seulement, exclusion dure 15 m.
- Chemins libres : distance 2,8 m aux sommets des meshes chemin/rue
  + polylignes T4/rue anneau T1 ; refus si le raycast sol touche
  chemin/rue/place/pont/eau.
- Ancrage au sol par raycast terrain/sol réel, pente limitée ;
  sans sol touché, candidat rejeté (jamais hauteur devinée).
- Aucun design par code : modèles CC0 Quaternius/Kenney/PolyHaven,
  NatureP1 olive, prefabs URP Medieval Village/Slavic, particules
  ParticlePack. Échelle uniforme, colliders gros props seulement,
  ombres portées props/rochers/buissons, lumières sans ombre
  plafonnées (2-6/scène). Budgets tris estimés 80k-180k/carte,
  mesurés réels au rapport.
- Intérieurs visitables (6) et T5Accueil non touchés (déjà meublés,
  risque portes). Vanne T2, animations, personnages, sauvegarde intacts.
- Absences inventaire nommées : aucun modèle oiseau/papillon/poisson/
  grenouille/champignon/puits dans le projet ni les packs importés ;
  vie = lucioles/pollen/brume/feux existants.

## Points de tournée photo recommandés (Play)

- Ville : place/fontaine (doit rester dégagée), cour auberge et marché
  (grappes + étal), rue anneau (aucun prop dans la rue), porte sud,
  bordure intérieure forteresse, lanternes de façade le soir.
- Abords : spawn + feu de camp, chemin vers forêt (libre), lisières.
- Forêt : clairière de pack (centre vide), rive rivière (roseaux),
  feu de camp, lucioles sous canopée.
- Falaises : bordures rocheuses, brume au sol, chemin corniche libre.
- Crypte : entrée (bougies/caisses en bordure), arène boss (vide).
- Mines 1-10 : entrée garnie, galeries (props en bordure, passage libre).
- T4 principale (ex. Val de Givre) : place du village, cours, bordures ;
  branche (ex. Lac Miroir) : rives et lisière, centre dégagé.
- Partout : aucun prop flottant/enterré, aucun chemin bouché, FPS
  RTX 3050 en caméra basse (ombres + lumières plafonnées).
