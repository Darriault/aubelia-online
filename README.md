# Aubelia Online

**Aubelia Online** est un MMORPG fantasy en développement, inspiré des
classiques du genre : une ville vivante, des champs à explorer, des grottes,
des classes qui évoluent, des quêtes et des combats de zone. Le projet est
développé au Québec, en français d'abord.

*Aubelia Online is a fantasy MMORPG in development, inspired by genre
classics: a living town, fields to explore, caves, evolving classes, quests
and area-of-effect combat. Developed in Québec, French first.*

## État du projet / Project status

- Moteur : **Unity** (voir `ProjectSettings/ProjectVersion.txt`).
- Boucle de jeu : ville → champs → grottes, classes de base puis
  spécialisations, monde élémentaire, éveil au niveau 50.
- 45 quêtes, interface inspirée des MMORPG classiques, équipement visible,
  forge, intérieurs visitables.
- En développement actif; ce dépôt est un instantané de travail, pas une
  version jouable publique.

## Ouvrir le projet / Opening the project

1. Installer Unity Hub et la version d'Unity indiquée dans
   `ProjectSettings/ProjectVersion.txt`.
2. Ouvrir le dossier racine du dépôt comme projet Unity.
3. Les scènes de prototype sont dans `Assets/Scenes/`.

## Assets tiers et licences / Third-party assets

Ce dépôt contient le code et les données du jeu. Certains assets tiers
gratuits utilisés localement ne sont **pas** redistribués ici lorsque leur
licence ne le permet pas (par exemple des packs Unity Asset Store liés au
compte du développeur) : ils doivent être réimportés localement depuis leur
source officielle. Les assets libres inclus (CC0 / CC BY) gardent leurs
fichiers de licence et crédits à côté d'eux, notamment :

- Poly Haven, Quaternius, Kenney — CC0 (voir les fichiers `LICENCE*`).
- Musique de Kevin MacLeod — CC BY 4.0 (voir
  `Assets/Aubelia/Audio/CREDITS-AUDIO.md`).
- Ambiances Freesound — CC0 (crédits dans le même fichier).

Les gros binaires (modèles, textures, audio, vidéo) sont suivis avec
Git LFS (voir `.gitattributes`) dans le dépôt complet; l'instantané initial
publié via l'API GitHub contient le code source, les données et la
documentation.

## Licence

Code et contenu originaux d'Aubelia Online : tous droits réservés, sauf
mention contraire. Les assets tiers restent sous leurs licences respectives.
