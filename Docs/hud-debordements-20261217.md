# HUD / barre de sorts / boussole / prompt — débordements (2026-12-17)

Capture Dave 19 h 05 : labels HUD serrés, noms de sorts sous la
barre d'action, prompt « Récolter… » coupé par l'inventaire,
boussole. Structure comparée au Godot (`scripts/hud.gd` : badge
rond + nom + PV/XP, barre de compétences 5 cases carrées bas-centre,
recharges chiffrées, prompt écran) — le port Unity garde cette
structure (portrait anneau peint, badge, jauges étiquetées,
attaque | sorts 1-5 | essence R, cases `item_slot` peintes Flyff,
badge touche, coût SP). Fenêtre sorts Flyff (`FenetreCompetencesT2`)
hors périmètre de ce lot, non touchée ; inventaire/forge/menus non
touchés (conflit direct seulement : prompt masqué quand une fenêtre
système est ouverte, toast QuestHud dégagé par le haut de barre à
158 px).

## Causes et correctifs

- `UiFactory.Label` laissait `verticalOverflow=Overflow` : tout
  label HUD passe par `Contenir` (wrap ou une ligne, troncature,
  taille auto bornée, interligne 0,92). (Le filet global Truncate
  + `UiFactory.Contenir` vient du lot menus parallèle, même fichier
  partagé, conservé.)
- Barre d'action : zone nom 84×30 px pour 2 lignes à 14 px
  (~34 px) → 2e ligne sous le panneau. Barre rehaussée (haut
  158), cases remontées, zone nom 84×38, taille auto 10–14 :
  nom le plus long du catalogue (27 car.) en 2 lignes max dans
  le panneau, sans toucher le voisin (pas 86 px).
- Cadre héros : endurance/XP plus basses (16/12 px) que leur
  texte (15 px). Cadre 160→168 px, jauges 26/22/18/14,
  polices étiquette/chiffres proportionnées, une ligne bornée.
- Cible : nom/sous/chiffres une ligne bornée (avant : « (100 %) »
  wrappait sous la barre, vu en zoom QA) ; essence « Lumière »
  contenue dans sa case.
- Boussole : cardinaux ±328 px sur la rose/ornements, ▼ dans le
  bandeau sur le cardinal visé. Course bornée ±252 (bord 280,
  rose à 294), `RectMask2D` sur le bandeau, ▼ au-dessus du
  bandeau, cardinaux jamais repliés.
- Prompts T1–T4 : fond clampé (2,6/4,2 u) plus étroit que le
  texte. `UiFactory.PromptContenu` : lignes bornées aux espaces,
  fond dimensionné sur la plus longue ligne et le nombre de
  lignes. Fenêtre système ouverte → prompt masqué net et touche
  E inactive (jamais coupé en deux par l'inventaire), cache
  0,15 s sur `realtimeSinceStartup`.

## Preuves Play PC

- Tournée 1 (19 h 17, scène réelle T4 Val de Givre, sauvegarde
  lecture seule) : HUD réel, pire cas forcé (nom/classe longs,
  5 noms de sorts les plus longs, essence Lumière, cible géant
  48 200 PV), prompt récolte réel « Récolter (minerai) — Val de
  Givre [E] » contenu en 2 lignes dans son fond. Zooms relus :
  noms de sorts 2 lignes dans le panneau, boussole contenue,
  jauges lisibles. Défauts vus et corrigés ensuite : chiffres
  cible wrappés, essence hors case.
- Tournée 2 (19 h 21) : version une-ligne compilée et jouée
  (capture HUD réel), mais captures 02–05 perdues par
  `ScreenCapture` async en éditeur et prompt QA masqué par le
  cache d'horloge (corrigé : `realtimeSinceStartup`, capture
  synchrone dans le script QA temporaire).
- Tournée 3 impossible : après arrêt de l'éditeur, Unity refuse
  de relancer depuis SSH/tâche planifiée (« No valid Unity Editor
  license found », entitlement `com.unity.editor.ui` absent hors
  session interactive de Dave ; batchmode idem headless). Dave
  doit rouvrir Unity lui-même ; le trigger QA a été retiré.

Captures : `Captures/qa-hud-debordements-20261217-191747/`
(01, 02, 05 + zooms HUD/cible, boussole, barre) et
`...-192137/01-hud-reel.png`, aussi sur le PC.

## Fichiers transférés (MD5 local = PC vérifiés)

- `Assets/Aubelia/UI/T1/HudCombatT1.cs` 26da918a22c3e51f32db444917907b1f
- `Assets/Aubelia/UI/Scripts/AubeliaPalette.cs` a52f93fab0e5c0894c840dff8d495c28
  (partagé avec le lot menus parallèle : ses correctifs globaux
  Truncate/Contenir/boutons sont inclus, non écrasés)
- `Assets/Aubelia/PortComplet/IntegrationT1/PointInteractionT1.cs` a5d266fcf88871887b5a8c3c50496d07
- `Assets/Aubelia/PortComplet/IntegrationT2/PointInteractionT2.cs` def9ccadb8213683d8b5d91d8a8df01a
- `Assets/Aubelia/PortComplet/IntegrationT3/PointInteractionT3.cs` 1797fbb322f768ea085cc4a034c0a242
- `Assets/Aubelia/PortComplet/IntegrationT4/PointInteractionT4.cs` e37310cdb808c1ffbd65ec478c1e1b99

## Sauvegarde et nettoyage

13/13 MD5 identiques avant/après, lecture seule retirée, `.tmp`
de Play supprimé, script QA temporaire et trigger retirés du PC,
aucune scène/placement Dave* touché. Unity fermé (licence à
réactiver par Dave en rouvrant l'éditeur).

## Restants nommés

- Vérification Play finale de la version une-ligne + cache
  horloge (cible/essence/prompt inventaire) dès que Dave rouvre
  Unity : ouvrir l'inventaire près d'un prompt récolte (doit
  disparaître net, revenir à la fermeture), cibler un monstre.
- Nom de sort le plus long lisible mais petit (best-fit ~10 px
  référence 1920×1080) : inhérent à 2 lignes dans la case Flyff.
- Fenêtre sorts Flyff `FenetreCompetencesT2` : autre lot.
