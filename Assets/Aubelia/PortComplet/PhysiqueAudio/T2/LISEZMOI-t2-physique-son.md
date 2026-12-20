# T2 Physique/Éléments/Son — branchement (forêt / falaises / crypte)

Lot local, en attente du verdict T1 de Dave en jeu. Aucun transfert PC,
aucun Play prétendu (Unity absent de la VM). Rapport complet :
`Docs/port-complet-20261215/t2-physique-son.md`.

## À poser en scène (lots Monde/Art, visuels en images/modèles)

1. **Forêt/rivière** : `RiviereForetT2` + segments (gué/calme/courant
   fort/rapides) ancrés sur le plan d'eau ; `pontGlace` = art de glace
   avec `EtiquetteSurfaceT2.PontGlace` ; étiquettes sols
   (`EtiquetteSurfaceT2`), objets (`CatalogueObjetsPhysiquesT2.
   AppliquerPreset`), portes via `GatesElementairesT2.ConfigurerPorte`
   + 6 étapes visuelles existantes (frames Godot/planches peintes).
2. **Falaises** : `FalaisesT2` couloirs de vent sur les rebords/ponts,
   rochers d'éboulis Rigidbody (preset) tenus cinématiques, éboulis
   (surface), échelles/pont de corde étiquetés.
3. **Crypte** : `ZoneBrumeT2` (visuels de brume de scène),
   `ToileCrypteT2` (visuels entière/déchirée), `BraisesCrypteT2`
   (visuels flammes), dalles étiquetées, urnes/couvercle/grille preset.
4. **Son** : `DirecteurAudioT2` + ancres rivière/feu/vent,
   `DeclencheurZoneAudioT2` aux seuils, `MeteoT2` branché (sentiers,
   braises extérieures, toiles, brume matinale). Banque existante
   62 clips réels seulement ; silencieux nommés dans
   `DirecteurAudioT2.SilencieuxT2()`.
5. **Validation PC** : menu *Aubelia > Port complet > T2 Valider
   physique-elements-son*, puis GIF par gate (monstre/personnage
   visible, noms uniques) et verdict de Dave avant tout transfert.
