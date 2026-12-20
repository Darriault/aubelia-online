# Entrée de ville continue — Aubelia Unity (Dave, 2026-12-17)

## Demande de Dave

- Entrée de ville trop coupée entre ville et Abords.
- Adoucir la transition : continuité du chemin, du décor et du sol,
  sans rupture.
- Enlever le rond au sol entre ville et Abords.
- Chemin continu, aucun téléporteur entre les deux.

## Diagnostic avant correctif

- Ville et Abords sont contigus dans la même scène
  `T1VilleAbords` : porte sud z=-45, terrain Abords z=-60..-150.
- Malgré cette contiguïté,
  `CielPortailsForteresseAubelia` posait un cercle animé et une
  étiquette aux ancrages `portail_abords` et `portail_ville`, puis
  téléportait le joueur porte sud -> z=-64,8 et
  z=-61,5 -> z=-38.
- Audit scène : le téléporteur masquait une butte réelle hors
  murs — l'ancien ruban « Chemin sud hors murs » monte jusqu'à
  y≈5,3 entre la porte (y≈1,18) et la couture z=-60
  (Abords y≈1,05), et un feuillu volumétrique à (2,48 ; -48,85)
  bloque l'axe juste hors porte.
- Un deuxième « Portail retour ville » au nord des Abords ajoutait
  une deuxième porte rapprochée.
- Le déclencheur physique « Seuil porte sud forteresse
  (ville/Abords) » signale déjà la zone quêtes/audio selon le sens
  de traversée : il reste, sans déplacer le joueur.

## Correctif

- `CielPortailsForteresseAubelia` : téléport local ville-Abords
  supprimé ; dans `T1VilleAbords`, les ancrages
  `portail_abords`/`portail_ville` ne reçoivent ni rond, ni
  étiquette, ni arche. Les cercles des vrais changements de scène
  (Abords <-> forêt, etc.) restent.
- `ConstruireAbordsT1` : ne construit plus « Portail retour
  ville » lors d'un futur rebuild ; la porte sud de la forteresse
  est la seule vraie porte entre ville et Abords.
- Nouveau builder additif idempotent
  `ConstruireEntreeVilleContinueT1` (menu Aubelia > T1 > Entrée
  ville continue, méthode batch `ExecuterBatch`) :
  - sous-couche terre/herbe fondue z=-35..-79 traversant la
    couture de terrains z=-60 ;
  - chemin unique même image fondue que les Abords,
    z=-31,5..-81 avec extrémités en alpha décroissant, axe x=0
    dans la ville puis axe en S réel des Abords après z=-60,
    demi-largeur progressive 2,35 m dedans -> 3,9 m dehors ;
  - seuil pavé doux fondu sous la porte, sans disque/rond ;
  - fondus herbe olive des deux côtés de la couture ;
  - couloir aplani dans les TerrainData (plateau 1,15 ->
    Abords 1,05, fondu latéral jusqu'à 10 m, collines de
    bordure gardées), ancien ruban de butte désactivé,
    feuillu d'axe déplacé en bordure ouest, rochers/feuillus
    de bordure réancrés au sol aplani ;
  - « Portail retour ville » désactivé de façon réversible
    (sauf placement `Dave*`) ;
  - garde replacé visible dans l'ouverture (4,0 ; -42,2),
    côté est, hors axe du chemin, sauf placement `Dave*` ;
  - décor vivant en bordures seulement, modèles/textures
    existants : bannières aux tours, charrette, tonneaux,
    caisses, pommes, pile de bois, sac, clôtures basses
    discontinues, haies, buissons olive, fougères, chêne et
    peuplier repères, rochers/galets, pollen. Centre de marche
    dégagé.

## Preuve prévue

- QA `QaEntreeVilleContinue.DemarrerBatch` : marche réelle
  ville z=-36 -> Abords z=-76 -> retour ville z=-37,
  échantillons toutes les 0,2 s, détection de saut, contrôle
  d'absence de rond/étiquettes/deuxième portail, captures aux
  seuils, zone signalée aller/retour.
- `QaPortailsMarche` mis à jour : ville <-> Abords marche au-delà
  du seuil sans attendre de téléport ; Abords <-> forêt reste un
  vrai portail.
- Sauvegarde de Dave en lecture seule pendant la QA, MD5 avant =
  après, backup daté avant transfert, MD5 lot vérifié.

## Résultat Play (2026-12-17, PC de Dave)

- Backup avant transfert :
  `Backups\entree-ville-continue-20261217-093252` (scène +
  8 fichiers présents, 2 absents notés, sauvegarde copiée).
- Lot 10 fichiers, MD5 PC = local 10/10 à chaque itération.
- Compilation Unity : `Tundra build success`, 0 erreur CS finale
  (3 erreurs corrigées en route : méthodes QA non statiques,
  `GetHeight` int, `Mathf.SmoothStep` mal utilisé pour le fondu
  terrain — remplacé par un vrai smoothstep).
- Builder exécuté dans l'éditeur GUI via flag exécuteur :
  terrains couloir aplanis x2, ancien chemin de butte désactivé,
  feuillus d'axe déplacés, deuxième portail désactivé, garde
  replacé, 9 rubans de sol, décor de bordure posé.
- QA marche réelle finale
  `Captures/qa-entree-ville-continue-20261217-101346` :
  **OK aller-retour continu sans saut**, 94 échantillons,
  plus grand pas 0,96 m, y entre 1,06 et 1,29 m (butte
  supprimée), zone aller `zone_abords_sud`, zone retour
  `zone_fontaine`, cercles ville-Abords 0, étiquettes 0,
  deuxième portail actif 0.
- Relecture captures : chemin plat et continu de la rue aux
  Abords, une seule porte vue des Abords, garde visible dans
  l'ouverture, triangles blancs de couture éliminés après
  élargissement du fondu. Bannières et clôtures posées retirées
  après relecture (modèles lus plats/cassés) ; les clôtures
  existantes des Abords guident le chemin.
- Défauts restants nommés : chemin encore assez pâle en
  distance, décor d'accueil discret (charrette/tonneaux en
  bordure peu visibles en caméra basse), garde sombre dans
  l'ombre de la tour. Verdict visuel de Dave requis en Play.
- Sauvegarde intacte : 5 MD5 après = avant, lecture seule
  retirée, `.tmp` de Play retiré. Unity laissé ouvert hors Play
  sur `T5Accueil` (QA rouvre l'accueil à la fin).
