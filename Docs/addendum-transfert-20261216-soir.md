# Addendum transfert — lots du 16 décembre après-midi (ville vaste incluse)

Préparé le 2026-12-16 après la livraison « ville vaste », sans toucher au PC de Dave.
Complète `plan-integration-transfert-qa-20261216.md` (17 h 19), qui ne connaissait pas les lots de 17 h 53 à 18 h 03.

## Ordre de transfert obligatoire (chronologique, le plus récent gagne)

1. `aubelia-placements-20261216.tgz` — MD5 `ee63f4a8e30122d58d4c0d756ed0f747`
2. `aubelia-eau-animee-20261216.tgz` — MD5 `998cc4c1e79aa0f809edf21df3be1a38`
3. `aubelia-ciel-portails-forteresse-20261216.tgz` — MD5 `a10452003e89c9f03b82beb8972c5ccd`
4. `aubelia-ville-vaste-20261216.tgz` — MD5 `fb9b6950face2d3e287587f6df63c8db` — **toujours en dernier** (ville essentielle : 14 bâtiments fonctionnels, 7 maisons/doublons retirés à la demande de Dave)

## Pourquoi l'ordre compte (vérifié fichier par fichier le 16 décembre)

La ville vaste remplace 7 fichiers des lots précédents avec des versions plus récentes :
`AgrandirVilleT1.cs`, `ConstruirePlaceVilleT1.cs`, `DonneesAncragesT1.cs`,
`AncragesIntegrationT1.cs`, `RegistrePnjT1.cs`, `PontEvenementsT1.cs` (lot placements)
et `CielPortailsForteresseAubelia.cs` (lot ciel/forteresse, recalé sur la ville vaste 84×68 m).
Transférer un lot plus ancien après la ville vaste régresserait la forteresse et les ancrages.
Le lot ciel reste nécessaire pour `ciel_aubelia_panorama.png`, absent de l'archive ville vaste.

Vérification faite : 29 fichiers uniques sur les 4 lots, versions finales identiques à l'arbre local (0 écart).

## Au retour du PC

Suivre le protocole du rapport ville vaste : backup daté, MD5 des sauvegardes (jamais écrasées),
snapshot des placements `Dave*`, transfert dans l'ordre ci-dessus avec MD5 par lot, timestamps forcés,
Assets Refresh, compilation 0 erreur, rebuild T1 (Place → Agrandir → Premier plan pierre →
Végétation → Abords), puis tournée caméra basse multi-angles : place, rues, cours, porte sud
des deux côtés, intérieurs, Abords, cercles de zone, ciel, cascade/rivière animées.
Vérifier en premier le spawn de la sauvegarde de Dave (maisons déplacées).
