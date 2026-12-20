# Transfert soir 2026-12-16 — lots, rebuild, tournée Play

Dave a laissé l'ordinateur à 13 h 41 EST. Unity était ouvert frais (13 h 41),
aucune modification de scène depuis, aucun objet `Dave*` dans les scènes.

## Backup avant tout

- `Backups\soir-lots-20261216-20261216-134316` sur le PC : 38 scènes,
  135 fichiers des lots présents avant (30 absents avant, listés au journal),
  copie des sauvegardes.
- Sauvegardes MD5 avant = après, lecture seule pendant la QA puis retirée,
  `.tmp` de Play retiré : personnage-1 `19ab4150…`, .bak `f540001c…`,
  t2 `e7f43491…`, t2.bak `8efe33dd…`, flags `357f99ea…`. Aucun SUPPRIMER
  n'avait été fait par Dave (personnage 1 intact, 2704 octets).

## Lots transférés dans l'ordre figé (MD5 BAD 0 chaque lot)

Packagés depuis l'arbre local actuel (plus récent que les manifestes :
la ville avait modifié 3 fichiers de la passe totale, la passe 7 fichiers
sécurité — transférer les archives figées aurait régressé).

1. `01-securite` 23/23 — suppression 2 temps, bon emplacement, verrou.
2. `02-placements` 14/14 — PNJ/décors recalculés.
3. `03-eau` 2/2 — cascade/rivière animées, contact physique.
4. `04-ciel-forteresse` 2/2 — ciel panorama Resources, cercles animés,
   arches, enceinte.
5. `05-ville-essentielle` 19/19 — 14 bâtiments, routes pierre, forteresse
   84×68 m recalée. Toujours avant la passe totale.
6. `06-passe-totale` 122/122 — 114 fichiers du manifeste unifié + 8
   dépendances interface/cartes référencées par la passe
   (QuestHud, InventoryFlyffWindow, TrackerQuetesAubelia,
   CarteAubeliaCommune, MinimapT1, FenetreForgeBoutique,
   FenetresInterfaceAubelia, NomJoueurAubelia) sans lesquelles la
   compilation cassait.

Correctifs après compilation/tournée (mini-lots MD5 vérifiés) :
- `07-correctif-compile` 3/3 : `PanelDeep`/`Gold` non qualifiés dans
  UiFactory (AubeliaPalette.cs), `Object` ambigu (AccessibiliteT5.cs),
  outil QA batchmode `QaBatchSoir.cs` (nouveau, editor-only).
- `08-qa-validateurs` 1/1, `09-ciel-grands-decors` 1/1 (panorama recomposé
  copié au chemin attendu par le builder grands décors),
  `10-capture-batch` 3/3 (capture RenderTexture en batchmode, ScreenCapture
  n'y écrit rien — prouvé par la première tournée, 34 PNG non confirmés).

## Compilation et rebuilds (batchmode, Unity 6000.0.23f1)

- Compilation : 5 erreurs réelles au premier passage, corrigées localement,
  puis **Tundra build success, 0 erreur CS**.
- Rebuild T1 complète : ville essentielle 14 bâtiments très espacés, rue en
  anneau + 8 radiales pavées, sol pierre (terre aux potagers seulement),
  Abords centre dégagé, scène sauvée. 3 textures PBR optionnelles de la
  place signalées manquantes (préexistant).
- Validateurs T1 : ancrages 53, **0 erreur** ; intégration **0 erreur** ;
  registre 31 zones **0 erreur**.
- Rebuild jeu complet T1-T5 : base T4→T1, grands décors 27 scènes
  (rochers x168-261/scène extérieure, terrasses, corniches, alcôves,
  coffres), 6 intérieurs, accueil, **BuildSettings 34 scènes**.
  Ciel builder absent au rebuild (corrigé après par le lot 09 ; le ciel
  runtime Resources pose le skybox en Play).
- Validateur T5 : **OK**, 8 évolutions × 2 voies, 78 clips réels,
  34 scènes.

## Tournées Play réelles (batchmode, caméra basse 29°/15 m)

- Ville/Abords : **34/34 points, 34 PNG** dans
  `Captures\tournee-qa-20261216-140546` sur le PC, aucune exception.
  Planche relue en zoom localement :
  `Captures/soir-20261216/planche-soir-ville-essentielle-20261216-1410.jpg`.
- Entrée intérieurs : **6/6 entrée+sortie par marche réelle** (taverne,
  musée, mairie, maison, forge, auberge), 18 captures, AudioListener
  unique partout. Défaut mineur : `amb_marche` joue dedans auberge/taverne.
- Captures batchmode = rendu caméra sans HUD overlay (défaut nommé) ;
  le HUD/minimap restent à juger par Dave en Play GUI.

## Défauts visuels nommés (captures relues comme Dave)

- Ville très minérale et uniforme : pavés partout, tuile répétée visible,
  coutures de plaques au sol, ville vaste mais vide entre les bâtiments,
  banc isolé au milieu de la rue en anneau, étal vide sans denrées.
- Porte sud : forteresse et cercle animé lisibles, étiquette « Abords »,
  mais garde presque invisible derrière le battant, mur très sombre côté
  ombre, herbe lime aux pieds du mur.
- Abords : chemin de terre orange en plaque à bords zigzag nets, ruisseau
  turquoise en dalles rectangulaires, herbe à motif répété en miroir,
  gobelins verts saturés. Centre dégagé et maîtres bien placés, noms
  lisibles.
- Place : conforme à la référence (anneaux, fontaine, bancs sobres, étals
  en bordure, presque pas de végétation), PNJ sculptés entiers, bottes au
  sol ; jets de fontaine bleu clair un peu cartoon, débris de briques
  éparpillés.
- Ciel non visible dans les cadrages tournée (pitch bas, brume horizon) ;
  à juger en marche réelle caméra basse.

## État laissé

Unity GUI rouvert dans la session de Dave sur le projet (dernière scène
batchmode = T1VilleAbords ; ouvrir `T5Accueil` puis Play pour le flux
complet). Sauvegarde intacte et déverrouillée. Verdict visuel de Dave
requis avant de déclarer la ville propre.
