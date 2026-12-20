# Port complet — Physique / Éléments / Son (15 déc. 2026)

Couche d'intégration par-dessus l'existant, **nouveaux fichiers seulement**.
Rien ici ne touche `CameraRig.cs`, `ReglagesAubelia.cs`, la sauvegarde,
les placements de Dave, ni aucun fichier des autres lots. Aucun design par
code (les visuels sont posés par les scènes), aucun son généré par code
(clips réels seulement). Rapport complet :
`Docs/port-complet-20261215/physique-elements-son.md`.

## Fichiers

| Fichier | Rôle |
|---|---|
| `ElementsAccordagesAubelia.cs` | Éléments, accordages (braise/rosée/brume/pierre), définitions des 4 portes (textes Godot mot pour mot), catalogue des 14 portes avec flags exacts |
| `RegistreFlagsPhysiqueAudio.cs` | Persistance des flags injectable (sauvegarde = autre lot), instantané exportable, événement `FlagChange` = point de sauvegarde immédiat comme Godot |
| `PorteElementaireAubelia.cs` | Porte 3D : états fermée/en ouverture/ouverte, 6 étapes visuelles posées par la scène, colliders, surfaces activées/désactivées, gates multi-éléments (ex. 2 terre + 2 feu, porteurs distincts) |
| `MarqueurPasBoisAubelia.cs` | `SurfacesIntegrationAubelia` : surface physique → pas réel, bois compris ; marqueur de sol bois (écart `TypeSurface` sans Bois, nommé) |
| `PontReactionsPersonnageAubelia.cs` | Joueur/monstre/PNJ : pas réels par surface et distance, glisse glace, atterrissage, entrée/sortie d'eau, instantané d'état HUD/IA |
| `ReactionPhysiqueObjetAubelia.cs` | Objets Rigidbody : Archimède, courant, vent, traînée, ignition/extinction, glace glissante, impacts sonores réels selon impulsion |
| `CarteEvenementsAudioAubelia.cs` | Registre des 62 clips réels (licence/auteur/source, crédits CC BY), événements par zone/action/surface, correspondance des 38 sons Godot + 2 ambiances, `Verifier()` |
| `RemplacementAudioSynthetiseAubelia.cs` | Plan de remplacement + rebranchement fontaine sur `amb_fontaine`/`pas_eau` avant son `Awake` |
| `BandeSonCinematiqueReelleAubelia.cs` | Piste AAC générée du mp4 coupée, bande-son 100 % clips réels, repères réglables |
| `Editor/ValiderPhysiqueAudioAubelia.cs` | Menu *Aubelia > Port complet > Valider physique/elements/son* |

## Branchement (lots scène/monde/joueur/sauvegarde)

1. **Sauvegarde** : avant de construire les scènes, remplacer
   `RegistreFlagsPhysiqueAudio.Courant` par un adaptateur sur la vraie
   sauvegarde, ou écouter `FlagChange` et sauvegarder immédiatement
   (Godot : `SaveManager.save_game()` à l'ouverture). Sans branchement,
   le registre de session oublie tout au redémarrage — voulu, pas un save.
2. **Portes** : poser `PorteElementaireAubelia`, `type` + `flag` du
   catalogue (14 entrées), 6 étapes visuelles en art réel, colliders
   d'obstacle/mur, listes activer/désactiver (pont de glace
   `SurfaceAuSol.Glace`, zone d'eau à couper, pierre runique…). Touche E :
   `Interagir(idJoueur, accordage, debloque, palierLame)`. Toasts via
   l'événement `Message`, poches/sorties via `Ouverte`.
3. **Personnages** : `PontReactionsPersonnageAubelia` sur monstres/PNJ.
   Pas en double sur le joueur tant que `PlayerController` joue ses pas.
4. **Objets** : `ReactionPhysiqueObjetAubelia` sur caisses/tonneaux/
   rochers/butin avec Rigidbody ; masse et matériaux physiques (normal/
   glace) réglés dans l'inspecteur par la scène.
5. **Fontaine** : poser `RemplacementAudioSynthetiseAubelia` dans la scène
   (ordre −1000) ; la boucle et les éclaboussures deviennent réelles.
6. **Cinématique** : poser `BandeSonCinematiqueReelleAubelia` dans la
   scène d'accueil ; régler les repères après visionnage sur le PC.

## Manquants assumés (silence plutôt que synthèse)

Sons de sorts élémentaires, arc, mines/caverne, saut, brûlure, gel,
vraie gerbe d'éclaboussure, pas boue/sable/neige/glace dédiés : aucun
clip réel dans les 62. La carte les marque `ManquantAEnregistrer` ou
`RepliReel` — banque réelle à enregistrer/licencier, jamais de synthèse.
