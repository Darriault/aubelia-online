# T1 — Physique / objets / éléments / son (ville → Abords)

Lot exclusif `PortComplet/PhysiqueAudio/T1/`. Ne touche pas Monde/Combat/UI/
Quêtes (lecture seulement). Aucun design ni son par code : modèles/images
posés par les scènes, clips réels seulement (62 clips, licences vérifiées).
Unity absent de la VM : aucun Play prétendu, verdict sur le PC de Dave.
Rapport complet : `Docs/port-complet-20261215/t1-physique-son.md`.

## Branchement (builders / autres lots)

1. **Joueur** : ajouter `PousseurObjetsT1` sur le même objet que
   `CharacterController` + `MoteurPhysiquePersonnage` (sinon tonneaux et
   portes sont des murs). Idem PNJ/monstres qui doivent pousser.
   Pas du joueur : déjà joués par `PlayerController` — ne pas ajouter
   `PontReactionsPersonnageAubelia` en double sur le joueur (PNJ/monstres oui).
2. **Tonneaux/caisses** : modèles PolyHaven CC0 existants
   (`wine_barrel_01` 45 kg, `wooden_crate_01` 18 kg) ou modèles de scène,
   puis `CatalogueObjetsPhysiquesT1.AppliquerPreset(go, TypeObjetT1.…)`.
   Props statiques (banc, étal, pile de bois, clôture, rocher) : preset
   statique = collision + friction seulement.
3. **Portes auberge/forge** : battant posé pivot au gond (ou `charniere`
   assignée), `PorteBatimentT1` dessus, `idPorte` = `porte_auberge` /
   `porte_forge`. Touche E (lot interface) appelle
   `Interagir(directionRegard)` ; pousser en marchant marche aussi.
   Verrou nuit/quête : `DefinirVerrou(true)`.
4. **Butin** : prefab/objet visible du lot combat + `ButinAuSolT1`,
   `LancerDepuis(positionMonstre, idItem, qte, or, libelle)`, brancher
   `Accepter` sur l'inventaire (retourner false = plein, le butin reste).
5. **Sols** : `EtiquetteSurfaceT1` sur chaque sol construit (pavé place,
   herbe Abords, terre chemin, bois intérieurs/porches). Eau/feu/boue/
   brume en volume : `ZoneElementaireT1`. Glace : étiquette sur le sol.
6. **Fontaine** : poser `FontaineT1` dans la scène ville (ordre −1000) :
   son réel branché avant l'Awake de `FontaineEau`, vérification loguée.
   Ne pas appeler `InstallEmitters` pour la fontaine (double boucle).
7. **Audio** : un `DirecteurAudioT1` par scène T1, ancres forge/marché/
   feu/rivière assignées aux vraies positions, `DeclencheurZoneAudioT1`
   aux seuils (auberge, forge, sortie sud) ou `DefinirZone` depuis les
   portails du lot Monde. Combat : `BalayageArme/ImpactCible/DegatsRecus`
   (refresh musique combat automatique). Crédits : `CreditsTexte()`.
8. **Éléments niveau 8** : `PreparationElementsT1.AccordagePret(niveau,
   palier, accordage, out raison)` avant forge/porte ; portes existantes
   `PorteElementaireAubelia` inchangées (14 flags Godot).
9. **Validation PC** : menu *Aubelia > Port complet > T1 Valider
   physique-objets-son*, puis GIFs d'acceptation (doc T1 §8).

## Silencieux assumés (jamais synthétisés)

Sorts élémentaires, saut, brûlure, gel, ambiance mines : aucun clip réel
dans les 62. `DirecteurAudioT1.EvenementsSilencieux()` les liste.
Replis réels nommés : pas glace→gravier, boue→terre, gerbe fontaine→pas
d'eau, ramassage→cuir, quête/niveau→confirmation.
