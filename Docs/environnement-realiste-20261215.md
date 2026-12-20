# Aubelia Unity — environnement, bâtiments, monstres réalistes (2026-12-15)

> Règle obligatoire : `Docs/REGLE-OBLIGATOIRE-realisme-complet.md`. Ce volet
> livre la gamme d'images réalistes + PBR + scène URP ; les quads/billboards
> sont une étape d'intégration, pas l'état final (vrais volumes à venir).

## Principe (règle de Dave)
Aucun design par code. Tout le visuel vient d'images générées au niveau des
références (Ragnarok/RO3 : village vaste, maisons espacées, cours, chemins
larges devant chaque porte, centre dégagé). Le code ne fait que découper,
détourer, dériver les cartes PBR, poser, éclairer et intégrer.

## Assets livrés (`Assets/Aubelia/TexturesRealistes/`)
4 planches sources dans `Sources/`, découpées par `Tools/decoupe_et_pbr.py` :
- **Bâtiments** : maison à colombages, auberge, taverne, mairie (tour d'horloge),
  marché, fontaine — pierre/colombage/ardoise bleue cohérents, fenêtres chaudes.
- **Arbres/props** : chêne, pin parasol, peuplier, banc sobre (sans volutes,
  rien dessus), lampadaire, tonneaux+caisses+sacs, clôture, buisson fleuri,
  charrette de citrouilles.
- **Monstres** : slime translucide, gobelin, lapin cornu, loup sylvestre,
  araignée mousse, golem de pierre fleuri.
- **9 tuiles PBR 1024²** (`Materiaux/`) : pavés, herbe, chemin de terre,
  mur de pierre, colombage, ardoise, planches, tuiles terre cuite, roche mousse.
- Chaque asset + tuile a ses cartes dérivées : `_Normal`, `_Roughness`,
  `_Occlusion`, `_MetalSmooth` (packé URP Lit : R=métal, A=smoothness).
  Manifeste : `TexturesRealistes/manifeste.json`.

## Intégration Unity
Menu **Aubelia > Construire la place realiste (URP PBR)**
(`Assets/Aubelia/Editor/ConstruireVilleRealiste.cs`) → scène
`Assets/Scenes/PlaceRealiste.unity` :
- URP : ombres douces 4096, 4 cascades, HDR, MSAA x4, ACES, bloom léger,
  vignettage, brume, soleil chaud + remplissage ciel, lampadaires allumés
  (point lights), reflection probe + light probes.
- Sols PBR tuilés : prairie, place pavée en disque (rayon 14 m), chemins de
  terre reliés à chaque porte + chemin des champs à l'est.
- Bâtiments fixes orientés vers la place (colliders), arbres en quads croisés
  (volume sous tous les angles), props/monstres en billboard vertical planté
  au sol (jamais penchés/déformés), monstres des champs avec idle ancré au sol
  (`MonstreAubelia`, squash pour le slime).
- Caméra validée FOV 20° / 43°, distance 30 m, joueur adulte 1,8 m.
  Play = WASD, F9 = capture PNG dans `Captures/` (nom unique anti-cache).
- Batchmode : `Unity -batchmode -quit -projectPath . -executeMethod ConstruireVilleRealiste.Construire`

## Aperçus (`Captures/environnement-20261215/`)
Pas d'Unity sur la machine de travail : ce sont des **aperçus composites**
(projection caméra réelle sur les mêmes positions que le constructeur,
`Tools/apercu_place_realiste.py`), pas des captures Unity.
- `apercu-place-realiste-large-…` : cadrage large de validation du village.
- `apercu-place-realiste-gameplay-…` : cadrage exact du constructeur
  (FOV 20°, 30 m) — la fontaine est hors champ, joueur ≈ 9 % de la hauteur.
- `monstres-champs-unity-…` : les 6 monstres en situation.
- `comparaison-godot-unity-…` : Godot actuel (capture réelle) vs Unity.

## Défauts restants / décisions pour Dave
1. **Pas de vrais modèles 3D** : assets images réalistes en quads/billboards
   (2,5D). De dos ou en rotation caméra libre, un bâtiment reste une image.
   Vrais meshes = étape Blender/asset store, à décider.
2. **FOV 20° trop serré en 3D** : l'aperçu gameplay le prouve (fontaine hors
   champ). Tester FOV 32–38° dans Unity ; non appliqué, verdict à Dave
   (le 20° reste la règle Godot validée).
3. Joueur/PNJ encore en sprites pixel (style ≠ environnement réaliste) :
   régénérer joueur + aubergiste dans la même gamme, modèle fixe.
4. Bâtiments ~520–620 px de large : nets à distance gameplay, mous en zoom.
   Régénérer en planches 1 bâtiment/image si Dave valide la direction.
5. Poids : ~70 Mo de textures (sources incluses) — compression Crunch à
   l'import avant tout transfert.
6. Aucune capture Unity réelle tant que le projet n'est pas ouvert dans
   Unity (PC de Dave) : menu ci-dessus, Play, F9.
