# Aubelia Unity — direction artistique nature réaliste peinte (2026-12-15)

Prototype séparé, **ne touche pas au projet Godot**. Demande de Dave : réalisme
nature/environnement/personnage dans Unity, en **gardant le style dessiné et la
palette de couleur originale Aubelia**. Réponse : la nature monte en matière et
en volume, le personnage dessiné ne bouge pas.

## Direction artistique (règles verrouillées)
- **Réaliste mais peint** : matière riche (écorce noueuse, grappes de feuilles,
  brins d'herbe, fleurs, ornières, mousse), coups de pinceau visibles, contours
  dessinés doux. Jamais photoréaliste, jamais pixel art, jamais chibi.
- **Palette originale Aubelia** (`AubeliaPalette.cs`, planche dans Captures) :
  obsidienne `#2A2233` et charbon chaud `#2E2620` dans les ombres, crème
  `#F3E5C3` et or doux `#D9B45B`/`#B98A2F` dans les lumières, soleil
  `#FFE3B3`, herbe lumière `#A8C256` / ombre `#4A6B2F`, chemin `#D8B98A`.
  Contraste doux : aucun noir dur, aucun blanc dur (règle Dave du 15 déc.).
- **Personnage inchangé** : sprite dessiné original adulte 1,8 m
  (`Textures/joueur_dos.png`) + aubergiste ancre de style, même échelle,
  debout plantés au sol, billboard yaw seulement. L'image cible générée avait
  un personnage trop chibi (~3 têtes) : **rejeté comme référence personnage**,
  gardée seulement pour la nature/lumière.
- **Composition RO3** : clairière vaste 72×72 m, centre et chemin dégagés pour
  combattre/kiter, arbres et décor en bordures, chemin de terre organique large,
  limites naturelles (arbres) plutôt que murs. Caméra FOV 20° / 43° inchangée.

## Assets (aucun design par code)
Générés en image dans `Assets/Aubelia/NaturePeinte/Sources/` (planche nature,
sol d'herbe, sol de chemin, image cible clairière), découpés/recolorés par
`Tools/preparer_nature_peinte.py` (découpe, détourage, fondu de tuile
répétable, recalage palette — intégration seulement) :
- `NaturePeinte/Textures/` : `chene_peint`, `pin_parasol_peint`,
  `peuplier_peint`, `arbre_fruitier`, `buisson_fleuri`, `souche_champignons`,
  `parterre_fleuri_1..3` (décalques au sol), `sol_herbe_peinte` et
  `sol_chemin_peint` (1024², répétables, preuves de tuile 3×3 dans Captures).
- Modèles : arbres en **3 plans croisés** de la même image (volume lu en 3/4,
  colliders capsule), buissons/fruitiers/souches en billboard vertical,
  parterres plats au sol, chemin en ruban de segments courbes.
- `VentNature` : balancement doux ancré au sol (pivot à la base, ±0,6°),
  aucune déformation de l'art, personnage non touché.

## Lumière URP
Soleil or/crème fin d'après-midi (ombres douces, force 0,72 = ombres charbon,
pas noires), ambiante trilight palette (ciel crème / crème / charbon), brume
crème-verte légère, post : Bloom léger (seuil 1,1), Vignette charbon douce,
Color Adjustments voile crème/or + saturation douce, ACES, SMAA, HDR, MSAA 4x,
ombres 4096/4 cascades (asset URP ville réutilisé s'il existe).

## Ouvrir (PC de Dave, Unity 6000 LTS)
1. Unity Hub → Add → `aubelia-unity-prototype`.
2. Menu **Aubelia > Construire la clairière nature peinte (URP)** →
   scène `Assets/Scenes/ClairiereNature.unity`.
3. Play : **WASD** marcher, **F9** capture PNG dans `Captures/`.

## Captures / comparaison (`Captures/nature-peinte-20261215/`)
Unity n'est pas sur la VM : prévisualisation fidèle du cadrage/placements
(`Tools/apercu_nature_peinte.py`, mêmes images) en attendant la vraie capture
F9 sur le PC. `comparaison-nature-peinte-20261215.png` : place actuelle vs
cible nature peinte vs intégration (personnage original gardé). Aussi :
planche découpée sur charbon, preuves de tuile herbe/chemin, palette verrouillée.

## Défauts restants nommés
- Image cible : personnage trop chibi (rejeté, voir plus haut) ; la nature et
  la lumière or sont le niveau visé, pas encore atteint par les seuls assets.
- Prévisualisation : bord d'horizon visible, chemin trop droit, disques de
  parterres lisibles au premier plan, même chêne répété — la brume, les plans
  croisés et les ombres URP adouciront en jeu, à valider sur capture F9.
- Pas encore de rochers/fougères séparés ni de variantes d'arbres (1 chêne,
  1 pin, 1 peuplier) : prochaine planche si Dave valide la direction.
- Répétition de tuile herbe visible de loin (fleurs) : tuile à 11 répétitions
  sur 72 m, à ajuster après test en jeu.
