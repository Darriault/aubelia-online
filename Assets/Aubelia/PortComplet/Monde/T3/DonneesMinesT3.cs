// Aubelia Online — T3 Monde, Mines étages 1-50 (2026-12-15, local seulement).
//
// Source unique des données Mines. Géographie et valeurs reprises de Godot
// (source de vérité) : scripts/mines.gd (tranches de 10, palier sûr x5 avec
// ascenseur surface, énigme 3 leviers Pioche/Cristal/Flamme à l'étage x7,
// galeries de cristaux x8-x9, ascenseurs x9, boss-gate x10 obligatoire,
// échelle haut nord-ouest / bas sud-est, graine 20261207 + étage*131,
// packs regroupés centres espacés, couloirs et abords d'échelles dégagés)
// et scripts/game_data.gd (MINES_TRANCHES : boss/niveaux/PV/dégâts/XP/or,
// paliers minerai fer -> acier noir -> argent lunaire -> orichalque ->
// adamantite -> coeur de montagne, cristal éclat -> brume -> azur -> royal
// -> astral -> coeur d'étoile). Aucun PNJ Mines côté Godot : les ancrages
// PNJ des paliers sûrs sont RÉSERVÉS (à confirmer par le lot quêtes).
//
// Amélioration assumée vs Godot (11-50 = même plan répété là-bas) : chaque
// position dans la tranche a un archétype de plan différent (entrée en L,
// serpent, croix, anneau de veines, palier sûr, deux boucles, énigme,
// diagonale de cristaux, profondes à ascenseur central, arène boss), et
// chaque étage transforme son archétype (rotation quart de tour, miroir,
// échelle croissante avec la profondeur, jitter seedé des salles) : aucun
// rectangle répété, salles rondes reliées par de larges couloirs (7-9 m),
// centres de combat dégagés, décor en bordures (règle RO3).
//
// Une scène séparée PAR TRANCHE (10 étages empilés en y, -14 m par étage,
// sans plafond pour la caméra basse, comme la Crypte T2). Les transitions
// entre étages/tranches et Crypte -> Mines sont des hooks
// (TransitionEtageT3, chargement automatique faux par défaut).
// Aucun design ici : des données. Le validateur
// T3/Outils/valider_mines_t3.py rejoue exactement cette génération
// (même LCG, mêmes transformations) hors moteur.
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T3
{
    public struct SalleMines
    {
        public float X, Z, R;
        public SalleMines(float x, float z, float r) { X = x; Z = z; R = r; }
    }

    // Couloir large entre deux salles (indices dans ArchetypeEtage.Salles) :
    // les extrémités suivent les salles jitterées, jamais de couloir orphelin.
    public struct CouloirMines
    {
        public int A, B;
        public float Largeur;
        public CouloirMines(int a, int b, float largeur)
        { A = a; B = b; Largeur = largeur; }
    }

    public sealed class ArchetypeEtage
    {
        public string Nom;
        public SalleMines[] Salles;
        public CouloirMines[] Couloirs;
        public int IndexSpawn;     // arrivée depuis l'étage du dessus
        public int IndexDescente;  // échelle/portail vers l'étage du dessous
        public int[] IndexPacks;   // salles de packs (centres dégagés)
        public bool MassifCentral; // anneau de veines : roche au centre
    }

    public struct AncrageT3
    {
        public string Nom;
        public int Etage;
        public TypeAncrage Type;
        public Vector3 Position; // locale à l'étage (y = sol de l'étage)
        public float YawDeg;
        public string Note;
        // Portail seulement ("" sinon).
        public string ZoneCible;  // "mines" ou "crypte"
        public string SpawnCible;
        public string Gate; // "", "boss:mines_10", "enigme:leviers_e7", "palier:mines"
        public int EtageCible; // 0 = hors Mines

        public AncrageT3(string nom, int etage, TypeAncrage type,
                         float x, float z, string note, float yaw = 0f,
                         string zoneCible = "", string spawnCible = "",
                         string gate = "", int etageCible = 0)
        {
            Nom = nom; Etage = etage; Type = type;
            Position = new Vector3(x, 0f, z); YawDeg = yaw; Note = note;
            ZoneCible = zoneCible; SpawnCible = spawnCible;
            Gate = gate; EtageCible = etageCible;
        }
    }

    public sealed class TrancheMines
    {
        public int Debut, Fin;
        public string Nom;
        public string Boss;
        public int BossNiveau, BossPv, BossDegats, BossXp, BossOr;
        public int PalierMineraiBoss;  // game_data ore_tier
        public int PalierCristalBoss;  // game_data crystal_tier
        public int PalierSur;          // x5
        public int Ascenseur;          // x9
    }

    public sealed class EtageGenere
    {
        public int Etage;
        public int Position;      // 1..10 dans la tranche
        public int TrancheIndex;  // 0..4
        public string Nom;
        public string Identite;
        public SalleMines[] Salles;
        public CouloirMines[] Couloirs;
        public AncrageT3[] Ancrages;
        public int PalierMinerai;
        public int PalierCristal;
        public int NiveauCible;
        public bool MassifCentral;
        public float DemiLargeur;  // emprise (murs de bordure du builder)
        public float DemiProfondeur;
    }

    public static class DonneesMinesT3
    {
        // Scènes séparées par tranche (builders Aubelia > T3).
        public static readonly string[] ScenesTranches =
        {
            "Assets/Scenes/PortComplet/T3Mines1_10.unity",
            "Assets/Scenes/PortComplet/T3Mines11_20.unity",
            "Assets/Scenes/PortComplet/T3Mines21_30.unity",
            "Assets/Scenes/PortComplet/T3Mines31_40.unity",
            "Assets/Scenes/PortComplet/T3Mines41_50.unity",
        };
        public const string SceneCrypte = "Assets/Scenes/PortComplet/T2Crypte.unity";
        // Décalage vertical entre étages d'une même scène-tranche.
        public const float PasVertical = -14f;

        public static string NomScenePourEtage(int etage)
        {
            int t = TrancheIndexPourEtage(etage);
            string chemin = ScenesTranches[t];
            int debut = chemin.LastIndexOf('/') + 1;
            return chemin.Substring(debut, chemin.Length - debut - ".unity".Length);
        }

        public static int TrancheIndexPourEtage(int etage)
        { return Mathf.Clamp((etage - 1) / 10, 0, 4); }

        public static int PositionDansTranche(int etage)
        { return (etage - 1) % 10 + 1; }

        // game_data.gd MINES_TRANCHES, valeurs exactes.
        public static readonly TrancheMines[] Tranches =
        {
            new TrancheMines { Debut = 1, Fin = 10, Nom = "Galeries d'entrée",
                Boss = "Gardien des profondeurs", BossNiveau = 15, BossPv = 3400,
                BossDegats = 11, BossXp = 450, BossOr = 60,
                PalierMineraiBoss = 4, PalierCristalBoss = 4,
                PalierSur = 5, Ascenseur = 9 },
            new TrancheMines { Debut = 11, Fin = 20, Nom = "Galeries d'adamantite",
                Boss = "Seigneur d'adamantite", BossNiveau = 25, BossPv = 6500,
                BossDegats = 17, BossXp = 1100, BossOr = 180,
                PalierMineraiBoss = 5, PalierCristalBoss = 5,
                PalierSur = 15, Ascenseur = 19 },
            new TrancheMines { Debut = 21, Fin = 30, Nom = "Coeur de montagne",
                Boss = "Titan du coeur de montagne", BossNiveau = 35, BossPv = 10500,
                BossDegats = 24, BossXp = 2200, BossOr = 380,
                PalierMineraiBoss = 6, PalierCristalBoss = 5,
                PalierSur = 25, Ascenseur = 29 },
            new TrancheMines { Debut = 31, Fin = 40, Nom = "Veines d'obsidienne",
                Boss = "Veilleur d'obsidienne", BossNiveau = 44, BossPv = 15500,
                BossDegats = 32, BossXp = 3800, BossOr = 700,
                PalierMineraiBoss = 6, PalierCristalBoss = 6,
                PalierSur = 35, Ascenseur = 39 },
            new TrancheMines { Debut = 41, Fin = 50, Nom = "Profondeurs royales",
                Boss = "Roi des profondeurs", BossNiveau = 52, BossPv = 22000,
                BossDegats = 42, BossXp = 6500, BossOr = 1400,
                PalierMineraiBoss = 6, PalierCristalBoss = 6,
                PalierSur = 45, Ascenseur = 49 },
        };

        // game_data.gd UPGRADE_MATERIALS (paliers 1..6).
        public static readonly string[] Minerais =
            { "minerai_fer", "minerai_acier_noir", "minerai_argent_lunaire",
              "minerai_orichalque", "minerai_adamantite", "coeur_montagne" };
        public static readonly string[] MineraisAffichage =
            { "fer", "acier noir", "argent lunaire", "orichalque",
              "adamantite", "coeur de montagne" };
        public static readonly string[] Cristaux =
            { "eclat_cristal", "cristal_brume", "cristal_azur",
              "cristal_royal", "cristal_astral", "coeur_etoile" };

        // Filons par profondeur (mines.gd FLOOR_PICKUPS, généralisé) :
        // positions 1-5 = palier boss -3, 6-7 = -2, 8-9 = -1, 10 = palier
        // boss. Tranche 1 : fer (4), acier noir (6-7), argent lunaire (8-9),
        // orichalque (10), exactement Godot. Adamantite pleine tranche 21-30
        // et coeur de montagne 31-50 comme UPGRADE_MATERIAL_SOURCES.
        public static int PalierPourPosition(int palierBoss, int position)
        {
            int decalage = position >= 10 ? 0 : position >= 8 ? 1
                         : position >= 6 ? 2 : 3;
            return Mathf.Clamp(palierBoss - decalage, 1, 6);
        }

        static SalleMines S(float x, float z, float r)
        { return new SalleMines(x, z, r); }
        static CouloirMines C(int a, int b, float largeur)
        { return new CouloirMines(a, b, largeur); }

        // Archétypes par position 1..10 (plans de base ~84 x 56 m, salles
        // rondes r 8-17, couloirs 7-9 m : jamais coincé, caméra basse).
        public static readonly ArchetypeEtage[] Archetypes =
        {
            // 1 — Entrée en L + alcôves (spawn NO, descente SE, Godot).
            new ArchetypeEtage { Nom = "Entrée en L",
                Salles = new[] { S(-32,-15,11), S(-7,-17,10), S(15,-9,11),
                                 S(31,9,12), S(-30,14,9), S(8,16,10) },
                Couloirs = new[] { C(0,1,8), C(1,2,8), C(2,3,8), C(0,4,7),
                                   C(2,5,7), C(5,3,7) },
                IndexSpawn = 0, IndexDescente = 3, IndexPacks = new[] { 1, 2, 5 } },
            // 2 — Tunnel serpent en S.
            new ArchetypeEtage { Nom = "Tunnel serpent",
                Salles = new[] { S(-34,17,10), S(-13,18,9), S(7,8,10),
                                 S(24,-8,10), S(35,-19,9), S(-20,-14,9),
                                 S(12,-20,9) },
                Couloirs = new[] { C(0,1,8), C(1,2,8), C(2,3,8), C(3,4,8),
                                   C(1,5,7), C(5,6,7), C(2,6,7) },
                IndexSpawn = 0, IndexDescente = 4, IndexPacks = new[] { 1, 2, 3 } },
            // 3 — Croix : centre + 4 bras, packs aux bras (Godot étage 3).
            new ArchetypeEtage { Nom = "Croix des galeries",
                Salles = new[] { S(-32,0,11), S(0,0,13), S(0,21,10),
                                 S(0,-21,10), S(32,0,11), S(-32,18,8),
                                 S(32,-18,8) },
                Couloirs = new[] { C(0,1,9), C(1,4,9), C(1,2,8), C(1,3,8),
                                   C(0,5,7), C(4,6,7) },
                IndexSpawn = 0, IndexDescente = 4, IndexPacks = new[] { 1, 2, 3 } },
            // 4 — Anneau de veines autour d'un massif central (filons).
            new ArchetypeEtage { Nom = "Anneau de veines", MassifCentral = true,
                Salles = new[] { S(-30,-15,10), S(0,-21,10), S(30,-15,10),
                                 S(30,15,10), S(0,21,10), S(-30,15,10) },
                Couloirs = new[] { C(0,1,8), C(1,2,8), C(2,3,8), C(3,4,8),
                                   C(4,5,8), C(5,0,8) },
                IndexSpawn = 0, IndexDescente = 5,
                IndexPacks = new[] { 1, 2, 3, 4 } },
            // 5 — Palier sûr : grande salle chaude, aucun pack, ascenseur.
            new ArchetypeEtage { Nom = "Palier sûr",
                Salles = new[] { S(-30,0,10), S(0,0,16), S(30,0,10),
                                 S(0,21,9), S(-16,-19,8), S(16,-19,8) },
                Couloirs = new[] { C(0,1,9), C(1,2,9), C(1,3,7), C(1,4,7),
                                   C(1,5,7) },
                IndexSpawn = 0, IndexDescente = 2, IndexPacks = new int[0] },
            // 6 — Deux boucles (grille 2 x 3, chauves-souris partout).
            new ArchetypeEtage { Nom = "Deux boucles",
                Salles = new[] { S(-32,-16,10), S(0,-18,10), S(32,-16,10),
                                 S(-32,16,10), S(0,18,10), S(32,16,10) },
                Couloirs = new[] { C(0,1,8), C(1,2,8), C(3,4,8), C(4,5,8),
                                   C(0,3,8), C(1,4,7), C(2,5,8) },
                IndexSpawn = 0, IndexDescente = 5,
                IndexPacks = new[] { 1, 2, 3, 4 } },
            // 7 — Énigme des 3 leviers (Pioche/Cristal/Flamme, tablette).
            new ArchetypeEtage { Nom = "Énigme des leviers",
                Salles = new[] { S(0,-20,12), S(-27,17,8), S(0,22,8),
                                 S(27,17,8), S(0,2,11), S(33,-14,9),
                                 S(-33,-14,9), S(-14,-2,8) },
                Couloirs = new[] { C(0,4,9), C(4,1,7), C(4,2,7), C(4,3,7),
                                   C(4,5,8), C(0,6,7), C(6,7,7), C(7,4,7) },
                IndexSpawn = 0, IndexDescente = 5, IndexPacks = new[] { 6, 7 } },
            // 8 — Diagonale de cristaux (slimes de cristal, mousse).
            new ArchetypeEtage { Nom = "Diagonale de cristaux",
                Salles = new[] { S(-34,-18,10), S(-18,-9,10), S(0,3,11),
                                 S(18,13,10), S(34,20,9), S(-24,14,8),
                                 S(24,-16,8) },
                Couloirs = new[] { C(0,1,8), C(1,2,8), C(2,3,8), C(3,4,8),
                                   C(2,5,7), C(2,6,7), C(5,3,7) },
                IndexSpawn = 0, IndexDescente = 4, IndexPacks = new[] { 1, 2, 3 } },
            // 9 — Galeries profondes, ascenseur au centre (Godot).
            new ArchetypeEtage { Nom = "Profondes à ascenseur central",
                Salles = new[] { S(-32,-16,10), S(0,0,12), S(32,-16,10),
                                 S(-32,16,10), S(32,16,10), S(0,-22,9),
                                 S(0,22,9) },
                Couloirs = new[] { C(0,1,8), C(1,2,8), C(1,3,8), C(1,4,8),
                                   C(1,5,7), C(1,6,7), C(5,2,7), C(6,3,7) },
                IndexSpawn = 0, IndexDescente = 4,
                IndexPacks = new[] { 2, 3, 5, 6 } },
            // 10 — Arène boss : vestibule, arène dégagée, descente gardée.
            new ArchetypeEtage { Nom = "Arène du boss",
                Salles = new[] { S(0,-23,9), S(0,4,17), S(-31,-18,8),
                                 S(31,-18,8), S(0,24,8) },
                Couloirs = new[] { C(0,1,9), C(0,2,7), C(0,3,7), C(1,4,8) },
                IndexSpawn = 0, IndexDescente = 4, IndexPacks = new int[0] },
        };

        // LCG maison (rejoué à l'identique par le validateur Python) :
        // graine Godot 20261207 + étage * 131.
        struct Lcg
        {
            uint _etat;
            public Lcg(int etage) { _etat = 20261207u + (uint)etage * 131u; }
            public float Suivant()
            {
                _etat = _etat * 1664525u + 1013904223u;
                return (_etat >> 8) / 16777216f;
            }
        }

        static readonly string[] NomsPosition =
            { "", "Entrée", "Tunnel", "Galeries", "Veines", "Palier sûr",
              "Galeries profondes", "Étage énigme", "Galeries de cristaux",
              "Galeries profondes", "Salle du boss" };

        /// <summary>Génère un étage complet (plan transformé + ancrages),
        /// déterministe : même étage = même plan, sur le PC comme ici.</summary>
        public static EtageGenere GenererEtage(int etage)
        {
            etage = Mathf.Clamp(etage, 1, 50);
            int trancheIndex = TrancheIndexPourEtage(etage);
            int position = PositionDansTranche(etage);
            var tranche = Tranches[trancheIndex];
            var arch = Archetypes[position - 1];
            var rng = new Lcg(etage);

            // Transformation anti-répétition : échelle croissante avec la
            // profondeur, miroir un étage sur deux, rotation quart de tour.
            float echelle = 1f + trancheIndex * 0.05f
                            + (position == 10 ? 0.08f : 0f);
            bool miroir = etage % 2 == 0;
            int rotations = (trancheIndex + position) % 4;

            var salles = new SalleMines[arch.Salles.Length];
            for (int i = 0; i < salles.Length; i++)
            {
                float x = arch.Salles[i].X * echelle;
                float z = arch.Salles[i].Z * echelle;
                if (miroir) x = -x;
                for (int k = 0; k < rotations; k++)
                { float t = x; x = -z; z = t; }
                // Jitter seedé (ordre fixe dx, dz, dr : miroir Python).
                x += (rng.Suivant() - 0.5f) * 3f;
                z += (rng.Suivant() - 0.5f) * 3f;
                float r = arch.Salles[i].R * echelle
                          + (rng.Suivant() - 0.5f) * 1.6f;
                salles[i] = new SalleMines(x, z, r);
            }

            float demiL = 0f, demiP = 0f;
            foreach (var s in salles)
            {
                demiL = Mathf.Max(demiL, Mathf.Abs(s.X) + s.R);
                demiP = Mathf.Max(demiP, Mathf.Abs(s.Z) + s.R);
            }

            int palierMinerai = PalierPourPosition(tranche.PalierMineraiBoss, position);
            int palierCristal = PalierPourPosition(tranche.PalierCristalBoss, position);
            int niveau = Mathf.RoundToInt(Mathf.Lerp(
                tranche.BossNiveau - 6f, tranche.BossNiveau,
                (position - 1) / 9f));

            var e = new EtageGenere
            {
                Etage = etage, Position = position, TrancheIndex = trancheIndex,
                Nom = position == 10
                    ? "Salle du boss — " + tranche.Boss
                    : NomsPosition[position] + " (étage " + etage + ")",
                Salles = salles, Couloirs = arch.Couloirs,
                PalierMinerai = palierMinerai, PalierCristal = palierCristal,
                NiveauCible = niveau, MassifCentral = arch.MassifCentral,
                DemiLargeur = demiL + 3f, DemiProfondeur = demiP + 3f,
            };
            e.Identite = Identite(e, tranche);
            e.Ancrages = GenererAncrages(e, arch, tranche);
            return e;
        }

        static string Identite(EtageGenere e, TrancheMines tranche)
        {
            if (e.Position == 10)
                return tranche.Boss + " garde la descente vers l'étage "
                       + (e.Etage + 1) + " — braseros, filons de "
                       + MineraisAffichage[e.PalierMinerai - 1];
            if (e.Position == 5) return "repos, soins et ascenseur vers la surface";
            if (e.Position == 7)
                return "trois leviers : Pioche, Cristal, Flamme (tablette au nord)";
            if (e.Position == 8 || e.Position == 9)
                return "cristaux et mousse, " + MineraisAffichage[e.PalierMinerai - 1]
                       + " et éclats à ramasser";
            return "tranche " + tranche.Debut + "-" + tranche.Fin + ", filons de "
                   + MineraisAffichage[e.PalierMinerai - 1] + ", boss à l'étage "
                   + tranche.Fin;
        }

        static string FamillePack(EtageGenere e, int indexPack)
        {
            // Familles Godot tranche 1 ; en profondeur, variantes au lot
            // combat (ancrage + niveau cible seulement ici).
            string famille;
            if (e.Position == 8 || e.Position == 9) famille = "slime_cristal";
            else if (e.Position == 2 || e.Position == 6)
                famille = indexPack % 2 == 0 ? "chauve_souris" : "rat";
            else famille = indexPack % 2 == 0 ? "rat" : "slime_poussiere";
            return famille + (e.TrancheIndex > 0
                ? " (variante profonde, lot combat)" : "");
        }

        static AncrageT3[] GenererAncrages(EtageGenere e, ArchetypeEtage arch,
                                           TrancheMines tranche)
        {
            var liste = new List<AncrageT3>();
            int etage = e.Etage;
            var salleSpawn = e.Salles[arch.IndexSpawn];
            var salleBas = e.Salles[arch.IndexDescente];

            // Arrivée depuis le dessus. L'étage 1 garde le nom visé par le
            // portail Mines de la Crypte T2 / le registre (spawn_etage_1).
            liste.Add(new AncrageT3(
                etage == 1 ? "spawn_etage_1" : "spawn_haut_e" + etage,
                etage, TypeAncrage.SpawnJoueur,
                salleSpawn.X, salleSpawn.Z - salleSpawn.R * 0.3f,
                etage == 1 ? "entrée des Mines depuis la porte de la Crypte T2"
                           : "arrivée par l'échelle depuis l'étage " + (etage - 1),
                0f));
            // Arrivée depuis le dessous (remontée).
            liste.Add(new AncrageT3("spawn_bas_e" + etage, etage,
                TypeAncrage.SpawnJoueur, salleBas.X,
                salleBas.Z + salleBas.R * 0.3f,
                "arrivée en remontant depuis l'étage " + (etage + 1), 180f));

            // Portail haut : retour Crypte à l'étage 1, sinon étage du dessus.
            if (etage == 1)
                liste.Add(new AncrageT3("portail_crypte", etage,
                    TypeAncrage.Portail, salleSpawn.X - 3f,
                    salleSpawn.Z - salleSpawn.R * 0.55f,
                    "porte de pierre vers la Crypte de brume (T2)", 180f,
                    "crypte", "spawn_gate", "", 0));
            else
                liste.Add(new AncrageT3("portail_haut_e" + etage, etage,
                    TypeAncrage.Portail, salleSpawn.X - 3f,
                    salleSpawn.Z - salleSpawn.R * 0.55f,
                    "échelle de remontée vers l'étage " + (etage - 1), 180f,
                    "mines", "spawn_bas_e" + (etage - 1), "", etage - 1));

            // Portail bas : boss-gate x10, énigme x7, fin du monde à 50.
            if (etage < 50)
            {
                string gate = e.Position == 10 ? "boss:mines_" + etage
                            : e.Position == 7 ? "enigme:leviers_e" + etage : "";
                liste.Add(new AncrageT3("portail_bas_e" + etage, etage,
                    TypeAncrage.Portail, salleBas.X + 3f,
                    salleBas.Z + salleBas.R * 0.55f,
                    e.Position == 10
                        ? "descente verrouillée tant que " + tranche.Boss + " vit"
                        : e.Position == 7
                            ? "passage bloqué par le rocher de l'énigme des leviers"
                            : "échelle de descente vers l'étage " + (etage + 1),
                    0f, "mines", "spawn_haut_e" + (etage + 1), gate, etage + 1));
            }
            else
                liste.Add(new AncrageT3("poi_coeur_profondeurs", etage,
                    TypeAncrage.PointInteret, salleBas.X, salleBas.Z,
                    "fond des Mines : coeur des profondeurs, retour par " +
                    "l'ascenseur du palier 45", 0f));

            // Packs (centres de salles dégagés, espacés >= 18 m vérifiés).
            for (int i = 0; i < arch.IndexPacks.Length; i++)
            {
                var s = e.Salles[arch.IndexPacks[i]];
                liste.Add(new AncrageT3(
                    "monstres_e" + etage + "_pack" + (i + 1), etage,
                    TypeAncrage.Monstre, s.X, s.Z,
                    FamillePack(e, i) + " niv. ~" + e.NiveauCible +
                    ", clairière de salle dégagée r=" + s.R.ToString("0") + " m"));
            }

            // Boss de tranche, seul dans son arène (aucun autre pack).
            if (e.Position == 10)
            {
                var arene = e.Salles[1];
                liste.Add(new AncrageT3("boss_e" + etage, etage,
                    TypeAncrage.Boss, arene.X, arene.Z + arene.R * 0.45f,
                    tranche.Boss + " niv. " + tranche.BossNiveau + ", PV "
                    + tranche.BossPv + ", dégâts " + tranche.BossDegats
                    + " (game_data MINES_TRANCHES) ; gate de la tranche "
                    + tranche.Debut + "-" + tranche.Fin, 180f));
            }

            // Filons de minerai au bord des salles de packs/alcôves (jamais
            // au centre de combat) ; palier selon la profondeur.
            int nbFilons = e.Position == 5 ? 1 : e.Position >= 8 ? 4 : 3;
            for (int i = 0; i < nbFilons; i++)
            {
                int idx = (i * 2 + 1) % e.Salles.Length;
                var s = e.Salles[idx];
                float angle = i * 2.4f + etage * 0.7f;
                liste.Add(new AncrageT3(
                    "poi_filon_" + Minerais[e.PalierMinerai - 1] + "_e" + etage
                    + "_" + (i + 1), etage, TypeAncrage.PointInteret,
                    s.X + Mathf.Cos(angle) * s.R * 0.62f,
                    s.Z + Mathf.Sin(angle) * s.R * 0.62f,
                    "filon de " + MineraisAffichage[e.PalierMinerai - 1]
                    + " (palier " + e.PalierMinerai + ") à ramasser, bord de salle"));
            }
            // Cristaux x8-x10.
            if (e.Position >= 8)
                for (int i = 0; i < 2; i++)
                {
                    var s = e.Salles[(i * 3 + 2) % e.Salles.Length];
                    liste.Add(new AncrageT3(
                        "poi_" + Cristaux[e.PalierCristal - 1] + "_e" + etage
                        + "_" + (i + 1), etage, TypeAncrage.PointInteret,
                        s.X - s.R * 0.5f, s.Z + s.R * 0.4f,
                        Cristaux[e.PalierCristal - 1] + " (palier "
                        + e.PalierCristal + ") près des cristaux"));
                }

            // Palier sûr x5 : feu, PNJ réservés, ascenseur surface.
            if (e.Position == 5)
            {
                var centre = e.Salles[1];
                liste.Add(new AncrageT3("poi_feu_palier_e" + etage, etage,
                    TypeAncrage.PointInteret, centre.X, centre.Z,
                    "feu de camp du palier sûr (repos/soins, son amb_feu réel)"));
                liste.Add(new AncrageT3("pnj_mineur_palier_e" + etage, etage,
                    TypeAncrage.Pnj, centre.X - 6f, centre.Z + 4f,
                    "RÉSERVÉ : mineur du palier (aucun PNJ Mines Godot, " +
                    "à confirmer lot quêtes)", 90f));
                liste.Add(new AncrageT3("pnj_forgeron_palier_e" + etage, etage,
                    TypeAncrage.Pnj, centre.X + 6f, centre.Z + 4f,
                    "RÉSERVÉ : forgeron itinérant (forge +10 / accordages, " +
                    "à confirmer lot quêtes)", 270f));
                liste.Add(new AncrageT3("portail_ascenseur_e" + etage, etage,
                    TypeAncrage.Portail, e.Salles[3].X, e.Salles[3].Z,
                    "ascenseur du palier sûr : surface et paliers débloqués",
                    180f, "mines", "spawn_haut_e" + etage, "palier:mines", etage));
            }
            // Ascenseur x9 au centre (Godot ELEVATOR_TILE).
            if (e.Position == 9)
            {
                var centre = e.Salles[1];
                liste.Add(new AncrageT3("portail_ascenseur_e" + etage, etage,
                    TypeAncrage.Portail, centre.X, centre.Z,
                    "ascenseur central : paliers sûrs débloqués et surface",
                    180f, "mines", "spawn_haut_e" + tranche.PalierSur,
                    "palier:mines", tranche.PalierSur));
            }
            // Énigme x7 : 3 leviers + tablette (ordre Pioche/Cristal/Flamme).
            if (e.Position == 7)
            {
                string[] leviers = { "pioche", "cristal", "flamme" };
                for (int i = 0; i < 3; i++)
                {
                    var s = e.Salles[1 + i];
                    liste.Add(new AncrageT3(
                        "poi_levier_" + leviers[i] + "_e" + etage, etage,
                        TypeAncrage.PointInteret, s.X, s.Z,
                        "levier " + leviers[i] + " (ordre " + (i + 1)
                        + "/3 gravé sur la tablette)"));
                }
                var centre = e.Salles[4];
                liste.Add(new AncrageT3("poi_tablette_e" + etage, etage,
                    TypeAncrage.PointInteret, centre.X, centre.Z + 5f,
                    "tablette : Pioche, Cristal, Flamme"));
            }
            // Coffre aux étages croix/cristaux (POI, butin au lot quêtes).
            if (e.Position == 3 || e.Position == 8)
            {
                var s = e.Salles[e.Salles.Length - 1];
                liste.Add(new AncrageT3("poi_coffre_e" + etage, etage,
                    TypeAncrage.PointInteret, s.X, s.Z,
                    "coffre d'alcôve (butin au lot quêtes/économie)"));
            }
            // Guide réservé à l'entrée (transition Crypte -> Mines lisible).
            if (etage == 1)
                liste.Add(new AncrageT3("pnj_guide_mines_e1", etage,
                    TypeAncrage.Pnj, salleSpawn.X + 5f, salleSpawn.Z + 2f,
                    "RÉSERVÉ : guide des Mines près de la porte Crypte " +
                    "(aucun PNJ Mines Godot, à confirmer lot quêtes)", 200f));

            return liste.ToArray();
        }

        public static EtageGenere[] GenererTranche(int trancheIndex)
        {
            var etages = new EtageGenere[10];
            for (int i = 0; i < 10; i++)
                etages[i] = GenererEtage(Tranches[trancheIndex].Debut + i);
            return etages;
        }

        public static bool ExisteAncrage(int etage, string nom)
        {
            foreach (var a in GenererEtage(etage).Ancrages)
                if (a.Nom == nom) return true;
            return false;
        }
    }
}
