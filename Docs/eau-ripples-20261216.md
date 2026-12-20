# Eau — ripples de contact (2026-12-16, local, aucun Play prétendu)

## Décision : intégré maison, aucune dépendance compte
ShoreLine / One Click Water (Unity Store) exigent le compte de Dave :
**non tentés**, comme demandé. Alternatives GitHub vérifiées le
2026-12-16 (licence lue dans le repo, fichier `LICENSE` à la racine) :

- **MatrixRex/Uber-Stylized-Water** — MIT, URP, écume d'insertion,
  vagues Gerstner, caustiques. Écarté : README exige **Unity
  6000.0.30+**, le projet est en **6000.0.23** ; c'est un remplacement
  complet de surface (perte de l'art Aubelia rivière/fontaine) et
  l'« insertion foam » n'est pas une API d'ondes de contact.
  https://github.com/MatrixRex/Uber-Stylized-Water
- **daniel-ilett/water-urp** — MIT, mais Unity 2019.3 / URP 7.1.8,
  Shader Graph, aucune interaction. Écarté.
  https://github.com/daniel-ilett/water-urp

Donc : extension de l'existant
`Assets/Aubelia/PortComplet/PhysiqueAudio/EauAnimeeAubelia.cs`
(runtime auto-installé par scène, aucun rebuild, aucun nouvel asset,
images mousse/goutte existantes seulement, GUID/.meta inchangés).

## Ce qui existait déjà (honnête)
Le lot eau animée du jour même avait : défilement cascade/rivière/
écume/brume, gerbe+brume au pied de chute, éclaboussures d'entrée/
patauge/sortie, et **un** anneau d'écume = quad mousse plein qui
grossit (pool 8, rien sous force 0,15, pas de dérive, fontaine
exclue, pas d'onde à l'arrêt ni de sillage distinct en nage).

## Nouveautés
- **Vrais anneaux concentriques** : mesh plat 3 bandes (513 sommets,
  672 triangles), alpha de sommet en cloche par bande (crêtes
  0,95/0,72/0,50), image mousse existante en dentelle par-dessus
  (offset aléatoire par onde), expansion ease-out, fondu
  `(1-t)^1,25` avec attaque douce, dérive avec le courant de la zone
  (×0,55), rotation lente. File de rendu 3010 (après l'eau 3000 :
  jamais enterré). Pool 24, recyclage du plus vieux si plein.
  Ex. pas patauge : Ø 0,65→2,14 m en 1,55 s ; sillage nage 2,7 m/s :
  Ø 0,75→2,56 m en 1,73 s ; saut force 0,8 : Ø 0,84→2,91 m.
- **Sillage** : anneau tous les 0,50 m en patauge, 0,60 m en nage
  (état `Nage`/`SousLEau` du moteur), gouttes de pas/brasse tous les
  0,65 m (brasse plus douce), plaque d'écume tous les 1,9 m.
- **À l'arrêt / ballottement** : onde douce toutes les ~1,6–2,3 s
  sans gouttes ; Rigidbody qui ballotte (tonneau) : 0,85 s, force
  selon vitesse verticale réelle.
- **Entrée au premier contact** : test sur le bas réel du corps
  (pieds, fond du collider du tonneau) au lieu du centre ; zone
  mince tolérée pour les pieds du nageur (−1,15 m d'immersion).
- **Écume dérivante** : plaques mousse plates (pool 20, file 3005),
  emportées par le courant (×0,85), étalement +35 %, fondu sin,
  2,8–4,5 s ; posées aux gros impacts et en sillage.
- **Fontaine** : anneaux de contact ajoutés (entrée, pas, arrêt,
  sortie en sautant), **sans gouttes** (FontaineEau garde onde 2D +
  gerbe + son, aucun doublon), diamètre plafonné à la place libre
  jusqu'à la margelle, jamais sur le piédestal.
- **Pied de cascade** : anneau toutes les 0,65 s là où la chute
  frappe le bassin + plaque d'écume une fois sur deux, dérive vers
  l'aval (−z, T2) ; coupé quand la vanne masque le rideau.
- API publique : `Eclabousser(point, force, courant)` inchangée +
  nouvelle `Ondulation(point, force, courant, plafond)` (anneaux
  seuls, pour sorts/objets futurs).
- Changement de scène : anneaux/plaques de l'ancienne scène éteints.

## Cascade — défilement vérifié dans le code (pas en Play)
`ConstruireForetT2.PoserCascadeEtGrotte` : matériaux
`T2_CascadeArriereIter17` + `T2_CascadeRubanIter17_A..D` (le
classifieur matche « cascade », arrière plus lente), UV v=0 au pied
→ v=1 à la lèvre, offset v croissant = image qui descend.
`T2_EcumeDentelleIter7_*` et `T2_BrumeBassinIter7` matchent
écume/brume ; `T2_EauRiviere` / `T1_EauRuisseau` matchent rivière.
Gerbe/brume au pied déjà là, enfants du rideau (vanne).

## Validation locale
- **Roslyn** (dotnet 8.0.428, csc) : compilation complète du fichier
  contre stubs UnityEngine/Aubelia minimaux → **0 erreur** (1 warning
  du stub). Ça prouve syntaxe + cohérence des appels contre la
  surface API déclarée, **pas** la compilation Unity réelle.
- Aucun Unity sur la VM, aucun accès PC : aucun Play, aucune capture.
- Budgets : ≤24 anneaux + ≤20 plaques plats, gouttes inchangées
  (≤318/impact, pools contact 1400/200 existants), aucun alloc/frame
  nouveau hors listes existantes.

## Transfert + protocole Play (quand Dave redonne l'ordi)
1. Backup daté, MD5 sauvegardes, transférer
   `transferts/aubelia-eau-ripples-20261216.tgz` (script + .meta),
   MD5 PC = `Docs/eau-ripples-20261216-manifeste-md5.txt`.
2. Assets Refresh, compilation **0 erreur CS**, aucun rebuild de scène.
3. **Gué** (forêt, sud) : marcher dedans = anneaux à chaque pas qui
   s'élargissent et s'estompent, gouttes aux bottes, écume qui part
   avec le courant ; s'arrêter = onde douce périodique ; courir =
   sillage plus fort ; sauter dedans = gros anneau + gerbe.
4. **Bassin** (nage) : nager = sillage d'anneaux derrière le torse,
   brasse douce ; nage rapide = anneaux plus grands ; sortir en
   sautant au bord = gerbe + anneau.
5. **Fontaine** (ville) : patauger = anneaux plafonnés avant la
   margelle, **pas** de double gerbe (FontaineEau seule pour les
   gouttes), saut de la margelle = vague 2D + anneau ; tonneau jeté
   dedans = anneau + ballottement.
6. **Tonneau** (rivière) : jeté = gerbe au premier contact du fond,
   anneau dérivant avec le courant, ondes de ballottement en
   flottant, écume qui s'éloigne vers l'aval.
7. **Cascade** : chute qui descend (arrière lente, rubans rapides),
   anneaux + écume au pied dérivant vers le sud, vanne fermée =
   chute, particules **et** anneaux coupés.
8. Captures noms uniques + zoom surface au gué et à la fontaine ;
   défauts à juger : alpha des bandes (si l'alpha de sommet n'est
   pas multiplié par Particles/Unlit, bandes uniformes — le dire),
   taille/fréquence du sillage nage, onde à l'arrêt trop présente ?

## Limites honnêtes vs ShoreLine
- Anneaux posés sur la surface ≠ surface simulée : pas de
  déplacement vertical de la rivière, pas de réfraction/caustiques
  de contact, pas de sillage en V, pas d'écume de rive dynamique.
  ShoreLine (gratuit, compte Dave) reste l'étape « vraie surface »
  si Dave la veut, sur scène copie, verdict Play d'abord.
- La fontaine reste la seule vraie simulation d'onde (grille 96×96).
- Dérive d'écume = courant de zone constant, pas de tourbillons.
- Réglages (diamètres, cadences, alpha) calés au calcul, pas à l'œil :
  premier Play = verdict, ajustement ensuite.
