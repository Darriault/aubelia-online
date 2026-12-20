# T3 — Physique / son Mines (lot exclusif)

`Assets/Aubelia/PortComplet/PhysiqueAudio/T3/` — 12 scripts + validateur
éditeur. Rapport complet : `Docs/port-complet-20261215/t3-physique-son.md`.

- **Étages** : `EtagesMinesT3` (5 tranches de 10, boss-gates
  10/20/30/40/50, matériaux forge exacts, descente logique).
- **Physique** : `EboulisMinesT3`, `WagonnetRailsT3` (pente/frein/
  déraillement réels), `AscenseurPhysiqueMinesT3` (profil, grilles, sécurité),
  `PorteBossGateT3` (flag boss, ouverture lourde), 
  `ZonesElementairesMinesT3` (lave 18 PV/s, glace glissante, brume
  T2 réutilisée, vapeur eau-sur-lave), `RecolteFilonT3` (éclats
  Rigidbody, repousse lente).
- **Catalogues** : `CatalogueSurfacesT3` + `EtiquetteSurfaceT3`
  (roche/rails métal/lave/glace…), `CatalogueObjetsPhysiquesT3`
  (15 presets), `BudgetsPerfT3` (par étage, RTX 3050).
- **Son réel seulement** : `DirecteurAudioT3` sur les 62 clips
  existants (enclume/forge/feu/impacts réels, boss Clash Defiant) ;
  nappe mines, pioche métal, roulement wagonnet, chaîne ascenseur,
  cristal = silencieux nommés (`SilencieuxT3()`), jamais synthétisés.
- Aucun visuel généré par code : galeries, rails, wagonnets, grilles,
  filons = art/modèles de scène posés par les lots Monde/Art.
- Unity absent de la VM : aucun Play/compilation prétendus. Menu PC :
  *Aubelia > Port complet > T3 Valider physique-son mines*.
