# Monstres/boss sculptés 3D — préparation locale (2026-12-16)

Chantier **local seulement** (aucun PC de Dave, aucun transfert fait).
Objectif : même style sculpté que joueur/PNJ, intégration progressive,
repli sprite automatique, aucun gameplay touché.

## Inventaire (Godot → Unity)
- 19 dossiers monstres/boss dans
  `Assets/Aubelia/Personnage/Resources/AubeliaPerso/` (art Godot porté) :
  slime, slime_seve, slime_poussiere, slime_cristal, lapin_des_pres,
  gobelin, gobelin_ramasseur, loup_berges, araignee_canopees,
  araignee_mere, chauve_souris, rat_galeries, scarabee_champs,
  loutre_vase, dryade_corrompue, veilleur_brume, gardien_profondeurs,
  geant_broyeur, maitre_brume. Chacun : idle/marche/attaque 4 directions
  (32 frames, gobelin/slime 24, maitre_brume 20 sans attaque),
  **aucun sprite de mort** (mort actuelle = retrecissement).
- Définitions T1/T2 : hauteurs réelles en code (slime 0,85 m, lapin
  0,62, gobelin 1,35, loup 0,95, dryade 1,9, araignée-mère 2,2,
  veilleur 2,6…). T3-T5 : boss mines tous les 10 étages, boss
  élémentaires (Gardien du Cœur, Mammouth de la Crevasse, Cœur de
  Fournaise, Gardien de la Tombe, Septième Gardien) — art de boss
  encore réutilisé/générique, signature Aubelia à faire.
- Avant ce lot : **aucun modèle 3D de monstre** dans le projet.

## Fait localement
- `Assets/Aubelia/Monstres3D/Modeles/` : Slime/Bat/Skeleton/Dragon FBX
  animés CC0 Quaternius + licence (voir `LICENCES-CC0.md`, MD5 et clips
  vérifiés dans les fichiers).
- `manifeste-monstres3d.json` : 16 familles, hauteur cible, rôle,
  modèle/source, clips, état (3 à construire, 1 proxy, 7 candidats CC0,
  5 art Aubelia). Validé par `Tools/monstres3d/valider_manifeste.py`
  (OK le 2026-12-16 : dossiers sprite, FBX et clips présents).
- `Scripts/PresentationMonstreSculpte.cs` : bascule progressive miroir
  de `PresentationSculptee` — prefab `Resources/AubeliaMonstres/
  Monstre_<famille>` valide → 3D affiché, sprite masqué, ombre/nom/
  barre/ancres intacts ; sinon repli sprite journalisé. Pilote
  Vitesse/Attaque depuis le sprite, `JouerMort()`/`Reinitialiser()`
  pour le clip de mort, flash de dégâts reporté, vol (`HauteurVol`),
  nage/enfoncement, échelle uniforme sur bounds (hauteur du manifeste).
  Respecte le réglage Paramètres « personnages sculptés ».
- `Editor/MonstresSculptesBuilder.cs` : menus
  *Aubelia > Monstres sculptes > Construire prefabs (FBX locaux)* et
  *Valider prefabs presents*. Crée controllers (Idle/Marche/Attaque/
  Mort) + prefabs pour slime (+3 variantes), chauve_souris,
  veilleur_brume (proxy squelette), gardien_profondeurs (proxy dragon).
  Ne touche aucune scène.
- Cache KayKit Skeletons CC0 (GLB) dans `Tools/cache-monstres3d/`,
  hors Assets, licence vérifiée.

## Prêt pour transfert (quand Dave donne le signal)
1. Transférer `Assets/Aubelia/Monstres3D/` + `Tools/monstres3d/`
   (+ ce doc). Aucun fichier existant modifié par ce lot.
2. Dans Unity : menu Construire prefabs, puis Valider.
3. Brancher `PresentationMonstreSculpte` sur les monstres T1-T5
   (AddComponent + `Configurer(famille, hauteur)` au spawn, comme
   JoueurT1/PnjT1 pour les PNJ) et appeler `JouerMort()` à la mort —
   **pas fait ici** : touche au gameplay, à faire en tranche séparée
   avec preuve Play.
4. Tournée QA multi-angles + zoom, comparaison références/Ragnarok,
   calibration yaw (0/180 selon FBX), échelles, recolorations
   variantes slime, avant tout verdict.

## Manques / défauts nommés
- Pas de Unity sur la VM : scripts/manifestes validés statiquement
  seulement, **aucun rendu ni Play prouvé**. Compilation C# non
  vérifiée par compilateur (revue manuelle contre les API existantes).
- Familles sans modèle : lapin, gobelin, loup, araignées, rat, géant
  (candidats CC0 Quaternius à télécharger manuellement, licence à
  re-vérifier dans chaque zip) ; scarabée, loutre, dryade, maître de
  brume, boss élémentaires = art Aubelia signature (image de référence
  puis modélisation, aucun design par code).
- KayKit Skeletons en GLB : conversion FBX ou package glTFast requis.
- Matériaux FBX d'origine (couleurs Quaternius) : recoloration palette
  Aubelia + comparaison côte à côte à faire avant livraison visuelle.
- Mort 3D branchée seulement via `JouerMort()` : les monstres T1-T5 ne
  l'appellent pas encore (repli = comportement sprite actuel).
