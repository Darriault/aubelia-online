// Aubelia Online — T4 Monde élémentaire : builders des 18 cartes
// (6 principales + 12 branches), chacune en SCÈNE SÉPARÉE
// Assets/Scenes/PortComplet/T4<Nom>.unity. Layouts, réseaux de
// chemins, villages, packs et gates repris des LAYOUTS uniques
// Godot (DonneesMondeT4) : aucune carte n'est un copier-coller.
// Villages espacés (place dégagée, auberge/forge Corepunk
// volumétriques, cours tonneaux/caisses), centres de combat
// dégagés (règle RO3), décor en bordures, caméra basse de
// validation, physique élémentaire réelle (glace qui glisse,
// lave qui brûle, marais qui ralentit, vent de corniche).
// Visuel : patchs de sol dédiés découpés des sols Godot pour les
// 6 principales ; sols peints dédiés Art P1 pour les 12 branches
// (TexturesDediees/SolsBranches/) ; maisons élémentaires = volumes
// Corepunk retexturés mur/toit dédiés par élément
// (TexturesDediees/MaisonsElementaires/, designs 3/4 en panneau
// des camps). Arbres/buissons : vrais modeles 3D CC0 via
// NatureVolumetriqueP1.Poser (P0-1 audit tournee nuit 2026-12-15,
// fini les quads croises sur les 18 cartes).
// Unity absent de la VM : jamais exécuté ici,
// verdict Play sur le PC de Dave après T1/T2/T3.
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aubelia.Physique;
using Aubelia.PortComplet.Monde.T1.Editor;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.NatureP1.Editor;

namespace Aubelia.PortComplet.Monde.T4.Editor
{
    public static class ConstruireMondeT4
    {
        // ---- Menus : 18 cartes + tout + validation ----
        [MenuItem("Aubelia/T4/Monde/01. Val de Givre — Givreval (niv. 20)")]
        public static void MenuHiver() { ConstruireScene("hiver"); }
        [MenuItem("Aubelia/T4/Monde/02. Forêt profonde — Racinebasse (niv. 24)")]
        public static void MenuForetProfonde() { ConstruireScene("foret_profonde"); }
        [MenuItem("Aubelia/T4/Monde/03. Terres de braise — Cendrefour (niv. 28)")]
        public static void MenuBraise() { ConstruireScene("braise"); }
        [MenuItem("Aubelia/T4/Monde/04. Marais de brume — Voilebas (niv. 32)")]
        public static void MenuBrume() { ConstruireScene("brume"); }
        [MenuItem("Aubelia/T4/Monde/05. Hautes-Pierres — Taillebasse (niv. 36)")]
        public static void MenuPierre() { ConstruireScene("pierre"); }
        [MenuItem("Aubelia/T4/Monde/06. Cœur élémentaire — Seuil du Cœur (niv. 40, Gardien 46)")]
        public static void MenuCoeur() { ConstruireScene("coeur"); }
        [MenuItem("Aubelia/T4/Monde/07. Branche Lac Miroir (niv. 22, farm)")]
        public static void MenuLacMiroir() { ConstruireScene("lac_miroir"); }
        [MenuItem("Aubelia/T4/Monde/08. Branche Crevasse de Givre (niv. 24, boss)")]
        public static void MenuCrevasse() { ConstruireScene("crevasse_givre"); }
        [MenuItem("Aubelia/T4/Monde/09. Branche Clairière de Sève (niv. 26, farm)")]
        public static void MenuClairiere() { ConstruireScene("clairiere_seve"); }
        [MenuItem("Aubelia/T4/Monde/10. Branche Nid des Racines (niv. 28, puzzle ronces)")]
        public static void MenuNid() { ConstruireScene("nid_racines"); }
        [MenuItem("Aubelia/T4/Monde/11. Branche Champs de Cendre (niv. 30, farm)")]
        public static void MenuChamps() { ConstruireScene("champs_cendre"); }
        [MenuItem("Aubelia/T4/Monde/12. Branche Fournaise Ancienne (niv. 32, boss)")]
        public static void MenuFournaise() { ConstruireScene("fournaise_ancienne"); }
        [MenuItem("Aubelia/T4/Monde/13. Branche Tourbières du Voile (niv. 34, farm)")]
        public static void MenuTourbieres() { ConstruireScene("tourbieres_voile"); }
        [MenuItem("Aubelia/T4/Monde/14. Branche Voile Perdu (niv. 36, puzzle brume)")]
        public static void MenuVoilePerdu() { ConstruireScene("voile_perdu"); }
        [MenuItem("Aubelia/T4/Monde/15. Branche Carrière d'Adamantite (niv. 38, farm)")]
        public static void MenuCarriere() { ConstruireScene("carriere_adamantite"); }
        [MenuItem("Aubelia/T4/Monde/16. Branche Tombe du Tailleur (niv. 40, donjon)")]
        public static void MenuTombe() { ConstruireScene("tombe_tailleur"); }
        [MenuItem("Aubelia/T4/Monde/17. Branche Jardins d'Aurore (niv. 42, farm)")]
        public static void MenuJardins() { ConstruireScene("jardins_aurore"); }
        [MenuItem("Aubelia/T4/Monde/18. Branche Sanctuaire des Sept (niv. 44, donjon)")]
        public static void MenuSanctuaire() { ConstruireScene("sanctuaire_sept"); }

        [MenuItem("Aubelia/T4/Monde/19. Construire les 18 cartes T4 (scènes séparées)")]
        public static void MenuTout()
        {
            foreach (var carte in DonneesMondeT4.Toutes)
                ConstruireScene(carte.Id);
            Debug.Log("[T4] 18 cartes élémentaires construites en scènes " +
                      "séparées. Transitions/gates en hooks jusqu'à l'intégration T4.");
        }

        [MenuItem("Aubelia/T4/Monde/20. Valider graphe + ancrages T4")]
        public static void MenuValider()
        {
            int erreurs = ValiderGraphe() + ValiderEspacement() + ValiderSceneCourante();
            Debug.Log("[T4] Validation monde élémentaire : " + erreurs +
                      " erreur(s). Contrôle éditeur seulement, pas un Play Mode.");
        }

        public static void ConstruireScene(string id)
        {
            var carte = DonneesMondeT4.ParId(id);
            if (carte == null) { Debug.LogError("[T4] Carte inconnue : " + id); return; }
            if (!OutilsPoseT1.GardeRebuildScene(
                    DonneesMondeT4.DossierScenes + carte.Scene + ".unity")) return;
            var scene = EditorSceneManager.NewScene(
                NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConstruireContenu(carte);
            string chemin = DonneesMondeT4.DossierScenes + carte.Scene + ".unity";
            System.IO.Directory.CreateDirectory(
                System.IO.Path.GetDirectoryName(chemin));
            EditorSceneManager.SaveScene(scene, chemin);
            AssetDatabase.SaveAssets();
            Debug.Log("[T4] " + carte.Nom + " (" + carte.Village + ", niv. " +
                      carte.Niveau + ") sauvée : " + chemin +
                      " — juger en Play caméra basse : village espacé, " +
                      "chemins, centre dégagé, gate " +
                      (string.IsNullOrEmpty(carte.GateKind) ? "—" : carte.GateKind) + ".");
        }

        // Relief analytique propre à chaque élément (terrain et
        // placements partagent la fonction : rien ne flotte).
        sealed class Relief
        {
            public ZoneElementaireMondeT4 Carte;
            float _amplitude, _bord, _graine;
            bool _terrasses;
            float _hauteurPlaza;
            readonly List<Vector3> _clairieres = new List<Vector3>();

            public Relief(ZoneElementaireMondeT4 carte)
            {
                Carte = carte;
                _graine = carte.Id.GetHashCode() % 97;
                switch (carte.Element)
                {
                    case "eau": _amplitude = 1.1f; _bord = 4.5f; break;      // val enneigé doux
                    case "nature": _amplitude = 2.2f; _bord = 6f; break;     // vallon forestier
                    case "feu": _amplitude = 1.6f; _bord = 8f; break;        // canyon de braise
                    case "ombre": _amplitude = 0.55f; _bord = 2.5f; break;   // îlets de marais plats
                    case "terre": _amplitude = 2.6f; _bord = 7f; _terrasses = true; break;
                    default: _amplitude = 1.0f; _bord = 5f; break;           // cœur : anneau plat
                }
                foreach (var a in carte.Ancrages)
                    if (a.Type == TypeAncrage.Monstre)
                        _clairieres.Add(new Vector3(a.Position.x, a.Position.z, 12f));
                    else if (a.Type == TypeAncrage.Boss)
                        _clairieres.Add(new Vector3(a.Position.x, a.Position.z, 15f));
                _hauteurPlaza = Base(carte.PlazaCentre.x, carte.PlazaCentre.y);
            }

            float Base(float x, float z)
            {
                float h = 1.3f
                    + Mathf.PerlinNoise(x * 0.018f + _graine, z * 0.018f + _graine * 2f) * _amplitude
                    + Mathf.PerlinNoise(x * 0.07f, z * 0.07f + _graine) * 0.25f;
                if (_terrasses)
                    h = Mathf.Lerp(h, Mathf.Round(h / 1.9f) * 1.9f + 0.4f, 0.55f);
                float bord = Mathf.Max(
                    OutilsPoseT4.Lisse(Carte.Largeur * 0.40f, Carte.Largeur * 0.5f, Mathf.Abs(x)),
                    OutilsPoseT4.Lisse(Carte.Profondeur * 0.38f, Carte.Profondeur * 0.5f, Mathf.Abs(z)));
                // Couloirs de sortie exemptés du bord relevé.
                float couloir = float.MaxValue;
                foreach (var a in Carte.Ancrages)
                    if (a.Type == TypeAncrage.Portail)
                        couloir = Mathf.Min(couloir, Vector2.Distance(
                            new Vector2(x, z), new Vector2(a.Position.x, a.Position.z)));
                h += bord * OutilsPoseT4.Lisse(7f, 18f, couloir) * _bord;
                // Clairères/plaza près du bord sud exemptées aussi
                // (tournée volet C : élites Champs/Fournaise/Carrière
                // à ~16 m du bord, bord relevé de ~8 m = caméra basse
                // dans la colline, écran gris). Le tablier prolonge
                // un sol bas lisible derrière le joueur.
                float foyer = Vector2.Distance(new Vector2(x, z),
                                               Carte.PlazaCentre);
                foreach (var c in _clairieres)
                    foyer = Mathf.Min(foyer, Vector2.Distance(
                        new Vector2(x, z), new Vector2(c.x, c.y)));
                float sansBord = 1.3f
                    + Mathf.PerlinNoise(x * 0.018f + _graine,
                                        z * 0.018f + _graine * 2f) * _amplitude
                    + Mathf.PerlinNoise(x * 0.07f,
                                        z * 0.07f + _graine) * 0.25f;
                h = Mathf.Lerp(sansBord, h,
                               OutilsPoseT4.Lisse(16f, 30f, foyer));
                return h;
            }

            public float Hauteur(float x, float z)
            {
                float h = Base(x, z);
                // Place du village plate (maisons espacées, cours).
                float dPlaza = Mathf.Max(
                    Mathf.Abs(x - Carte.PlazaCentre.x) - Carte.PlazaTaille.x * 0.5f,
                    Mathf.Abs(z - Carte.PlazaCentre.y) - Carte.PlazaTaille.y * 0.5f);
                h = Mathf.Lerp(_hauteurPlaza, h, OutilsPoseT4.Lisse(0f, 10f, dPlaza));
                // Couloir des chemins aplani sur le relief local.
                float dChemin = OutilsPoseT4.DistanceChemins(Carte, x, z);
                h = Mathf.Lerp(Base(x, z) * 0.35f + 1.1f, h,
                               OutilsPoseT4.Lisse(3.6f, 10f, dChemin));
                // Clairères de combat plates, centre dégagé.
                foreach (var c in _clairieres)
                {
                    float d = Vector2.Distance(new Vector2(x, z), new Vector2(c.x, c.y));
                    if (d < c.z + 8f)
                        h = Mathf.Lerp(Base(c.x, c.y), h,
                                       OutilsPoseT4.Lisse(c.z * 0.75f, c.z + 7f, d));
                }
                return Mathf.Clamp(h, 0.2f, 20f);
            }
        }

        public static GameObject ConstruireContenu(ZoneElementaireMondeT4 carte)
        {
            var relief = new Relief(carte);
            OutilsPoseT4.FonctionHauteurLocale hauteur = relief.Hauteur;
            var racine = OutilsPoseT1.RacineFraiche(null,
                "T4 — " + carte.Nom + " / " + carte.Village + " (niv. " + carte.Niveau + ")");
            Transform parent = racine.transform;
            var rng = new System.Random(20261215 + carte.Niveau * 131);
            var compteurs = new Dictionary<string, int>();

            // --- Terrain : sol dédié (patch Godot principales, image
            // peinte Art P1 branches) + roche + terre + secondaire.
            var texPatch = PaletteT4.Charger(carte.SolPatch);
            var texRoche = PaletteT4.Charger(
                PaletteT4.TexturesRealistes + "Materiaux/roche_mousse.png");
            var normaleRoche = PaletteT4.Charger(
                PaletteT4.TexturesRealistes + "Materiaux/roche_mousse_Normal.png");
            var texChemin = PaletteT4.Charger(
                PaletteT4.TexturesRealistes + "Materiaux/chemin_terre.png");
            var normaleChemin = PaletteT4.Charger(
                PaletteT4.TexturesRealistes + "Materiaux/chemin_terre_Normal.png");
            string secondaire = carte.Element == "nature" || carte.Element == "ombre"
                ? "Assets/Aubelia/NaturePeinte/Textures/sol_herbe_peinte.png"
                : carte.Element == "eau"
                    ? PaletteT4.TexturesRealistes + "Materiaux/ardoise_bleue.png"
                    : PaletteT4.TexturesRealistes + "Materiaux/paves_place.png";
            var texSecondaire = PaletteT4.Charger(secondaire);

            OutilsPoseT4.ConstruireTerrain(parent,
                "Sol " + carte.Nom + (carte.Branche
                    ? " — sol dédié image peinte Art P1 (tuilable)"
                    : " — patch découpé du sol Godot dédié"),
                // Tablier +28 m par côté (tournée volet C : élites/
                // plazas à ~16 m du bord sud, caméra basse dans le
                // vide gris hors terrain). Même relief/splat prolongés,
                // bord relevé en plateau, aucun ancrage déplacé.
                carte.Largeur + 56f, carte.Profondeur + 56f, 22f, hauteur,
                (x, z, poids) =>
                {
                    // Passe sols nuit 2026-12-16 (planche 0237 : plaques
                    // aux bords nets/zigzag) : transitions très étalées
                    // (Lisse 0,38-0,92 au lieu de 0,55-0,85), motifs
                    // plus grands (fréquences baissées), poids plafonnés
                    // bas — le sol dominant naturel porte la carte, la
                    // terre/secondaire ne font que fondre, jamais des
                    // plaques angulaires contrastées.
                    float pente = Mathf.Abs(hauteur(x + 1.6f, z) - hauteur(x - 1.6f, z)) / 3.2f
                                + Mathf.Abs(hauteur(x, z + 1.6f) - hauteur(x, z - 1.6f)) / 3.2f;
                    poids[0] = 1f;
                    poids[1] = OutilsPoseT4.Lisse(0.30f, 1.05f, pente) * 1.8f;
                    // Branches : fondu secondaire/terre un peu renforcé
                    // pour casser la répétition du motif peint, sans
                    // revenir aux plaques (ancien facteur 1,45 trop fort).
                    float casseMotif = carte.Branche ? 1.2f : 1f;
                    poids[2] = OutilsPoseT4.Lisse(0.38f, 0.92f,
                        Mathf.PerlinNoise(x * 0.022f + 21f, z * 0.022f)) * 0.45f * casseMotif;
                    poids[3] = OutilsPoseT4.Lisse(0.38f, 0.92f,
                        Mathf.PerlinNoise(x * 0.026f + 90f, z * 0.026f)) * 0.5f * casseMotif;
                },
                new[]
                {
                    // Tuiles élargies (motif moins petit/répété) et
                    // exposition par élément : neige adoucie, Cœur
                    // désaturé (voir PaletteT4 + recolorations image).
                    PaletteT4.CoucheTerrain("T4_" + carte.Id + "_sol", texPatch,
                        normaleChemin, carte.Branche ? 14f : 19f,
                        PaletteT4.TeinteSolElement(carte.Element)),
                    PaletteT4.CoucheTerrain("T4_" + carte.Id + "_roche", texRoche,
                        normaleRoche, 10f, PaletteT4.TeinteRoche),
                    PaletteT4.CoucheTerrain("T4_" + carte.Id + "_terre", texChemin,
                        normaleChemin, 9f, new Color(0.62f, 0.57f, 0.50f)),
                    PaletteT4.CoucheTerrain("T4_" + carte.Id + "_secondaire",
                        texSecondaire, normaleChemin, 13f,
                        PaletteT4.TeinteSecondaireElement(carte.Element)),
                },
                "TerrainT4_" + carte.Id, "T4_terrain_" + carte.Id);

            var matChemin = PaletteT4.MateriauPbr(
                "T4_CheminTerre_" + carte.Element, "chemin_terre",
                "Materiaux/", PaletteT4.TeinteCheminElement(carte.Element),
                false, Vector2.one);
            var matCheminBord = PaletteT4.MateriauPbr(
                "T4_CheminBord_" + carte.Element, "chemin_terre",
                "Materiaux/", PaletteT4.TeinteCheminBordElement(carte.Element),
                false, Vector2.one);
            var matPierre = PaletteT4.MateriauPbr("T4_MurPierre", "mur_pierre",
                "Materiaux/", PaletteT4.TeintePierre, false, Vector2.one);
            var matPlanches = PaletteT4.MateriauPbr("T4_PlanchesChene", "planches_chene",
                "Materiaux/", PaletteT4.TeinteBois, false, Vector2.one);
            var matBoisSombre = PaletteT4.MateriauPbr("T4_BoisSombre", "planches_chene",
                "Materiaux/", PaletteT4.TeinteBoisSombre, false, Vector2.one);
            var matPaves = PaletteT4.MateriauPbr("T4_PavesPlace", "paves_place",
                "Materiaux/", PaletteT4.TeintePaves, false, Vector2.one);
            var matBraises = PaletteT4.MateriauTeinte("T4_Braises",
                PaletteT4.TeinteBraises, 0.2f, new Color(1.15f, 0.42f, 0.16f));

            // --- Réseau de chemins propre à la carte (polylignes Godot).
            // Largeur 5,8 -> 4,2 m (bord fondu +2,6 m) : le ruban large
            // quasi blanc dominait la carte (lavande au Cœur) ; même
            // filtre que T1 (3,2 m ville) / T3 (2,4 m mines), adapté
            // monde ouvert lisible en miniature.
            for (int i = 0; i < carte.Chemins.Length; i++)
                OutilsPoseT4.CheminsPolyligne(parent,
                    "Chemin " + carte.Id + " réseau " + (i + 1), carte.Chemins[i],
                    3.6f, matChemin, matCheminBord, hauteur, carte.Niveau + i * 3.1f);
            compteurs["réseaux de chemins"] = carte.Chemins.Length;

            PoserVillage(parent, carte, hauteur, matPaves, matPierre, matPlanches,
                         matBoisSombre, matBraises, matChemin, matCheminBord,
                         rng, compteurs);
            PoserPhysiqueElementaire(parent, carte, hauteur, matBraises,
                                     matCheminBord, compteurs);
            PoserDecor(parent, carte, hauteur, rng, compteurs);

            // --- Portails piliers + gate d'accordage.
            foreach (var a in carte.Ancrages)
                if (a.Type == TypeAncrage.Portail)
                    OutilsPoseT4.PortailPiliers(parent, "Portail " + a.Nom,
                        AuSol(hauteur, a.Position.x, a.Position.z), a.YawDeg,
                        matPierre, matPlanches);
            if (!string.IsNullOrEmpty(carte.GateKind))
            {
                OutilsPoseT4.PoserGate(parent, carte,
                    AuSol(hauteur, carte.GatePos.x, carte.GatePos.y), hauteur);
                compteurs["gate accordage " + carte.GateKind] = 1;
            }

            // --- Ancrages (PNJ/monstres/boss/portails/récolte).
            var ancrages = new GameObject("Ancrages " + carte.Nom + " T4");
            ancrages.transform.SetParent(parent, false);
            foreach (var a in carte.Ancrages)
                OutilsPoseT4.PoserAncrage(ancrages.transform, a,
                    hauteur(a.Position.x, a.Position.z));

            // Densités baissées (nuit 2026-12-16) : l'ombre à 0,011
            // x2,4 (météo Brume T2) noyait Voilebas ; la brume doit
            // adoucir les bordures, pas voiler la place.
            float densite = carte.Element == "ombre" ? 0.0075f
                : carte.Element == "feu" ? 0.0045f : 0.0042f;
            var meteo = carte.Element == "ombre" ? MeteoZoneT2.Brume
                : carte.Element == "terre" || carte.Element == "eau"
                    ? MeteoZoneT2.Vent : MeteoZoneT2.Clair;
            OutilsPoseT4.SoleilEtAmbiance(parent, carte, densite, meteo);

            // Caméra basse de validation face au village, décalée en
            // diagonale sud-est et reculée : l'ancien axe plein sud
            // rentrait dans la maison sud de Racinebasse (planche
            // 0237). Le couloir sud est aussi dégagé des maisons/arbres.
            Vector3 camPos = new Vector3(carte.PlazaCentre.x + 7f,
                hauteur(carte.PlazaCentre.x, carte.PlazaCentre.y) + 15f,
                carte.PlazaCentre.y - 34f);
            float yawCam = Mathf.Atan2(carte.PlazaCentre.x - camPos.x,
                                       carte.PlazaCentre.y - camPos.z)
                           * Mathf.Rad2Deg;
            OutilsPoseT4.CameraValidation(parent, camPos, yawCam);

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            var bilan = new List<string>();
            foreach (var kv in compteurs) bilan.Add(kv.Key + " x" + kv.Value);
            Debug.Log("[T4] " + carte.Nom + " construit : " +
                      string.Join(", ", bilan.ToArray()) + ", " +
                      carte.Ancrages.Length + " ancrages, sol " +
                      (carte.Branche ? "dédié image peinte Art P1" :
                       "dédié (patch Godot)") + ".");
            return racine;
        }

        static Vector3 AuSol(OutilsPoseT4.FonctionHauteurLocale hauteur,
                             float x, float z, float enfoncement = 0f)
        { return new Vector3(x, hauteur(x, z) - enfoncement, z); }

        static float YawVers(Vector2 de, Vector2 vers)
        {
            Vector2 d = vers - de;
            return Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + 180f; // façade -Z local
        }

        // Village/camp espacé : place pavée dégagée, auberge landmark,
        // forge (accordage), bâtiment second, maisons avec cours.
        static void PoserVillage(Transform parent, ZoneElementaireMondeT4 carte,
                                 OutilsPoseT4.FonctionHauteurLocale hauteur,
                                 Material matPaves, Material matPierre,
                                 Material matPlanches, Material matBoisSombre,
                                 Material matBraises, Material matChemin,
                                 Material matCheminBord, System.Random rng,
                                 Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Village " + carte.Village +
                                        " (espacé, cours, centre dégagé)");
            groupe.transform.SetParent(parent, false);
            OutilsPoseT1.FonctionHauteur sol = (x, z) => hauteur(x, z);
            // Place façon référence fontaine/Corepunk + T1 validée
            // (nuit 2026-12-16, planche 0237 : tapis de petits pavés
            // Ø ~25 m, tuile 3,4 m = pierres de 0,24 m). Pavés serrés
            // au centre seulement (rayon ~8,6 m, tuile 8,5 m = dalles
            // ~0,6 m), couronne de terre battue courte, large fondu
            // terre sombre, puis sol naturel dominant. Place ouverte,
            // presque sans végétation, espace de marche dégagé.
            float rayonPlace = Mathf.Clamp(
                Mathf.Min(carte.PlazaTaille.x, carte.PlazaTaille.y) * 0.30f,
                7.8f, 9.2f);
            float grainePlace = carte.Niveau * 1.37f;
            OutilsPoseT1.DisqueIrregulier(groupe.transform,
                "Place de " + carte.Village + " (pavés centre, dalles larges)",
                carte.PlazaCentre, rayonPlace, matPaves, 8.5f, 0.05f, sol,
                grainePlace);
            OutilsPoseT1.AnneauIrregulier(groupe.transform,
                "Couronne terre battue de place (transition)",
                carte.PlazaCentre, rayonPlace - 0.4f, rayonPlace + 3.2f,
                matChemin, 5.5f, 0.04f, sol, grainePlace + 2.1f);
            OutilsPoseT1.AnneauIrregulier(groupe.transform,
                "Fondu de place vers sol naturel (terre sombre)",
                carte.PlazaCentre, rayonPlace + 2.8f, rayonPlace + 6.2f,
                matCheminBord, 6.5f, 0.03f, sol, grainePlace + 4.3f);

            // Maisons élémentaires Art P1 : volumes Corepunk existants
            // retexturés mur/toit dédiés de l'élément (même kit partout,
            // planches/vitres chaudes/pavés gardés).
            var matMur = PaletteT4.MateriauImageTuilable(
                "T4_Mur_" + carte.Element,
                PaletteT4.CheminMaison(carte.Element, "mur"));
            var matToit = PaletteT4.MateriauImageTuilable(
                "T4_Toit_" + carte.Element,
                PaletteT4.CheminMaison(carte.Element, "toit"));
            int piecesRetexturees = 0;
            var auberge = ConstruireBatimentsCorepunk.ConstruireAuberge(groupe.transform,
                AuSol(hauteur, carte.Landmark.x, carte.Landmark.y, 0.15f),
                YawVers(carte.Landmark, carte.PlazaCentre));
            auberge.name += " — maison élémentaire " + carte.Element + " (Art P1)";
            piecesRetexturees += PaletteT4.AppliquerMaisonElementaire(
                auberge, matMur, matToit);
            var forge = ConstruireBatimentsCorepunk.ConstruireMarche(groupe.transform,
                AuSol(hauteur, carte.BatimentForge.x, carte.BatimentForge.y, 0.15f),
                YawVers(carte.BatimentForge, carte.PlazaCentre),
                ConstruireBatimentsCorepunk.VarianteMarche.Forge);
            forge.name += " — forge élémentaire " + carte.Element + " (Art P1)";
            piecesRetexturees += PaletteT4.AppliquerMaisonElementaire(
                forge, matMur, matToit);
            compteurs["auberge+forge élémentaires " + carte.Element] = 2;
            // Brasero de forge (accordage) devant le marché-forge.
            Vector2 devantForge = Vector2.Lerp(carte.BatimentForge, carte.PlazaCentre, 0.22f);
            OutilsPoseT4.Brasero(groupe.transform, "Brasero forge accordage " + carte.Village,
                AuSol(hauteur, devantForge.x, devantForge.y), matPierre, matBraises);
            OutilsPoseT1.Boite(groupe.transform, "Enclume forge (pierre sombre)",
                AuSol(hauteur, devantForge.x + 1.6f, devantForge.y) + Vector3.up * 0.45f,
                new Vector3(1.1f, 0.9f, 0.6f), matPierre);

            // Bâtiment second Godot : fontaine / panneau / brasero.
            Vector3 posSecond = AuSol(hauteur, carte.BatimentSecond.x, carte.BatimentSecond.y);
            if (carte.SecondType == "fontaine")
            {
                // Bassin bas lisible (nuit 2026-12-16 : l'ancien
                // cylindre plein r2,1 h0,9 cachait l'eau posée dessous
                // et lisait en disque de pierre surélevé, planche
                // 0237). Base pierre basse, fond sombre, eau visible
                // par-dessus, anneau pavés au sol en transition.
                OutilsPoseT1.AnneauIrregulier(groupe.transform,
                    "Anneau pavés au sol autour fontaine (transition)",
                    carte.BatimentSecond, 1.9f, 3.6f, matPaves, 8.5f,
                    0.055f, sol, grainePlace + 6.7f);
                OutilsPoseT1.Cylindre(groupe.transform, "Base fontaine village (pierre basse)",
                    posSecond + Vector3.up * 0.21f, 2.05f, 0.42f, matPierre);
                var matFondBassin = PaletteT4.MateriauTeinte("T4_FondBassin",
                    new Color(0.36f, 0.50f, 0.57f), 0.7f);
                OutilsPoseT1.Disque(groupe.transform, "Fond bassin fontaine (bleu doux)",
                    carte.BatimentSecond, 1.78f, matFondBassin, 3f,
                    hauteur(carte.BatimentSecond.x, carte.BatimentSecond.y) + 0.44f,
                    (x, z) => 0f);
                var matEau = PaletteT4.MateriauTransparent("T4_EauVillage",
                    PaletteT4.Charger("Assets/Aubelia/Fontaine/Textures/eau_normal.png"),
                    new Color(0.58f, 0.74f, 0.84f, 0.68f), 0.85f, new Vector2(2f, 2f));
                OutilsPoseT1.Disque(groupe.transform, "Eau fontaine village (transparente, visible)",
                    carte.BatimentSecond, 1.78f, matEau, 2f,
                    hauteur(carte.BatimentSecond.x, carte.BatimentSecond.y) + 0.50f,
                    (x, z) => 0f);
                OutilsPoseT4.ZonePhysique(groupe.transform,
                    "Zone eau fontaine village (patauge physique)",
                    TypeSurface.EauPeuProfonde, posSecond + Vector3.up * 0.5f,
                    new Vector3(3.9f, 1.2f, 3.9f),
                    hauteur(carte.BatimentSecond.x, carte.BatimentSecond.y) + 0.50f);
            }
            else if (carte.SecondType == "brasero")
            {
                OutilsPoseT4.Brasero(groupe.transform, "Grand brasero de " + carte.Village,
                    posSecond, matPierre, matBraises, 11f);
            }
            else // panneau : art village Godot (principale) ou design
                 // maison élémentaire Art P1 (camp de branche, jamais vierge)
            {
                bool principale = !string.IsNullOrEmpty(carte.ImageVillage);
                Texture2D image = PaletteT4.Charger(principale
                    ? carte.ImageVillage
                    : PaletteT4.CheminMaison(carte.Element, "maison"));
                OutilsPoseT4.PanneauImage(groupe.transform,
                    "Panneau " + carte.Village + (principale
                        ? " (art village Godot)"
                        : " (design maison élémentaire Art P1)"),
                    // Face sud (approche joueur/caméra) : dos bois
                    // géant au centre plaza dans la tournée volet C.
                    posSecond, YawVers(carte.BatimentSecond, carte.PlazaCentre) + 180f,
                    image, matPlanches, matBoisSombre);
            }
            // Panneau art village aussi aux fontaines/braseros (principales).
            if (!string.IsNullOrEmpty(carte.ImageVillage) && carte.SecondType != "panneau")
            {
                // Panneau en bordure sud-est de la couronne de terre,
                // hors du centre pavé et hors de l'axe caméra sud.
                Vector2 posPanneau = carte.PlazaCentre
                    + new Vector2(rayonPlace + 2.2f, -rayonPlace * 0.55f);
                OutilsPoseT4.PanneauImage(groupe.transform,
                    "Panneau " + carte.Village + " (art village Godot)",
                    AuSol(hauteur, posPanneau.x, posPanneau.y), 180f,
                    PaletteT4.Charger(carte.ImageVillage), matPlanches, matBoisSombre);
            }

            // Maisons espacées autour de la place (si pas de chevauchement).
            var occupes = new List<Vector2> { carte.Landmark, carte.BatimentForge, carte.BatimentSecond };
            int maisons = 0;
            for (int i = 0; i < 10 && maisons < 3; i++)
            {
                float angle = i / 10f * Mathf.PI * 2f + 0.5f;
                Vector2 p = carte.PlazaCentre + new Vector2(
                    Mathf.Cos(angle) * carte.PlazaTaille.x * 0.52f,
                    Mathf.Sin(angle) * carte.PlazaTaille.y * 0.52f);
                // Couloir caméra sud dégagé (nuit 2026-12-16 : caméra
                // dans la maison sud à Racinebasse, planche 0237) et
                // jamais une maison dans un chemin.
                if (p.y < carte.PlazaCentre.y - 4f
                    && Mathf.Abs(p.x - carte.PlazaCentre.x) < 13f) continue;
                if (OutilsPoseT4.DistanceChemins(carte, p.x, p.y) < 10f) continue;
                bool libre = true;
                foreach (var o in occupes)
                    if (Vector2.Distance(p, o) < 15f) libre = false;
                if (!libre) continue;
                occupes.Add(p);
                var maison = ConstruireBatimentsCorepunk.ConstruireMaison(
                    groupe.transform, AuSol(hauteur, p.x, p.y, 0.15f),
                    YawVers(p, carte.PlazaCentre));
                maison.name += " — maison élémentaire " + carte.Element + " (Art P1)";
                piecesRetexturees += PaletteT4.AppliquerMaisonElementaire(
                    maison, matMur, matToit);
                maisons++;
                // Cour : tonneaux + caisses modèles existants, banc sobre.
                Vector2 cour = Vector2.Lerp(p, carte.PlazaCentre, 0.18f);
                OutilsPoseT1.ModeleExistant(groupe.transform, "Tonneau de cour (PolyHaven)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wine_barrel_01/wine_barrel_01_2k.fbx",
                    AuSol(hauteur, cour.x + 2.2f, cour.y, 0.05f), 0.95f,
                    OutilsPoseT4.Alea(rng, 0f, 360f), null);
                OutilsPoseT1.ModeleExistant(groupe.transform, "Caisse de cour (PolyHaven)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/wooden_crate_01/wooden_crate_01_2k.fbx",
                    AuSol(hauteur, cour.x - 2.2f, cour.y + 0.6f, 0.05f), 0.85f,
                    OutilsPoseT4.Alea(rng, 0f, 360f), null);
                OutilsPoseT1.Boite(groupe.transform, "Banc sobre (bois simple)",
                    AuSol(hauteur, cour.x, cour.y - 1.8f) + Vector3.up * 0.45f,
                    new Vector3(1.9f, 0.12f, 0.5f), matPlanches,
                    YawVers(p, carte.PlazaCentre));
            }
            compteurs["maisons élémentaires espacées + cours"] = maisons;
            compteurs["pièces retexturées mur/toit " + carte.Element] =
                piecesRetexturees;
        }

        // Physique élémentaire à grande échelle, en bord de clairière
        // (jamais au centre du combat, bottes visibles, logique réelle).
        static void PoserPhysiqueElementaire(Transform parent, ZoneElementaireMondeT4 carte,
                                             OutilsPoseT4.FonctionHauteurLocale hauteur,
                                             Material matBraises,
                                             Material matCheminBord,
                                             Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Physique élémentaire " + carte.Element);
            groupe.transform.SetParent(parent, false);
            OutilsPoseT1.FonctionHauteur sol = (x, z) => hauteur(x, z);
            // Point d'appui : élite ou boss, décalé vers le centre carte.
            Vector2 appui = Vector2.zero;
            foreach (var a in carte.Ancrages)
                if (a.Nom == "monstres_elite" || a.Type == TypeAncrage.Boss)
                    appui = new Vector2(a.Position.x, a.Position.z);
            Vector2 centre = Vector2.Lerp(appui, Vector2.zero, 0.45f);

            switch (carte.Element)
            {
                case "eau": // lac/crevasse gelés : ça glisse pour de vrai
                {
                    // Glace adoucie + anneau de berge fondu (nuit
                    // 2026-12-16 : Lac Miroir élite = ellipse blanche
                    // dure quasi vide, planche 0237). Teinte bleu-gris
                    // sombre, alpha baissé, bord irrégulier.
                    OutilsPoseT1.AnneauIrregulier(groupe.transform,
                        "Berge de glace (terre sombre fondue)",
                        centre, 11.8f, 15.5f, matCheminBord, 6.5f, 0.035f,
                        sol, carte.Niveau * 2.9f);
                    var matGlace = PaletteT4.MateriauTransparent("T4_GlaceSol",
                        PaletteT4.Charger(PaletteT4.TexturesRealistes + "Materiaux/ardoise_bleue.png"),
                        new Color(0.58f, 0.72f, 0.84f, 0.55f), 0.92f, new Vector2(3f, 3f));
                    OutilsPoseT1.DisqueIrregulier(groupe.transform, "Surface gelée (glace lisse adoucie)",
                        centre, 12.5f, matGlace, 4f, 0.06f, sol,
                        carte.Niveau * 2.9f, 0.09f);
                    OutilsPoseT4.ZonePhysique(groupe.transform,
                        "Zone glace (glisse physique)", TypeSurface.Glace,
                        new Vector3(centre.x, hauteur(centre.x, centre.y) + 1f, centre.y),
                        new Vector3(25f, 2.5f, 25f));
                    compteurs["glace physique"] = 1;
                    break;
                }
                case "feu": // coulée de lave en bord de clairière : ça brûle
                {
                    OutilsPoseT1.AnneauIrregulier(groupe.transform,
                        "Bord de coulée (terre sombre fondue)",
                        centre, 9.0f, 12.5f, matCheminBord, 6.5f, 0.035f,
                        sol, carte.Niveau * 3.1f);
                    OutilsPoseT1.DisqueIrregulier(groupe.transform, "Coulée de lave (braises émissives)",
                        centre, 9.5f, matBraises, 3f, 0.07f, sol,
                        carte.Niveau * 3.1f, 0.10f);
                    OutilsPoseT4.ZonePhysique(groupe.transform,
                        "Zone lave (brûle physique)", TypeSurface.Lave,
                        new Vector3(centre.x, hauteur(centre.x, centre.y) + 0.8f, centre.y),
                        new Vector3(19f, 2f, 19f));
                    compteurs["lave physique"] = 1;
                    break;
                }
                case "ombre": // marais : eau peu profonde + boue lente
                {
                    OutilsPoseT1.AnneauIrregulier(groupe.transform,
                        "Berge de marais (terre sombre fondue)",
                        centre, 13.2f, 17f, matCheminBord, 6.5f, 0.035f,
                        sol, carte.Niveau * 2.3f);
                    var matEau = PaletteT4.MateriauTransparent("T4_EauMarais",
                        PaletteT4.Charger("Assets/Aubelia/Fontaine/Textures/eau_normal.png"),
                        new Color(0.40f, 0.56f, 0.60f, 0.45f), 0.8f, new Vector2(3f, 3f));
                    OutilsPoseT1.DisqueIrregulier(groupe.transform, "Marais (eau transparente, bottes visibles)",
                        centre, 14f, matEau, 4f, 0.10f, sol,
                        carte.Niveau * 2.3f, 0.09f);
                    OutilsPoseT4.ZonePhysique(groupe.transform,
                        "Zone marais (eau peu profonde)", TypeSurface.EauPeuProfonde,
                        new Vector3(centre.x, hauteur(centre.x, centre.y) + 0.9f, centre.y),
                        new Vector3(28f, 2f, 28f),
                        hauteur(centre.x, centre.y) + 0.18f);
                    OutilsPoseT4.ZonePhysique(groupe.transform,
                        "Zone boue de tourbière (ralentit)", TypeSurface.Boue,
                        new Vector3(centre.x + 18f, hauteur(centre.x + 18f, centre.y) + 0.9f, centre.y),
                        new Vector3(18f, 2f, 18f));
                    compteurs["marais+boue physiques"] = 2;
                    break;
                }
                case "nature": // sous-bois boueux + vent de canopée léger
                {
                    OutilsPoseT4.ZonePhysique(groupe.transform,
                        "Zone boue de sous-bois (ralentit)", TypeSurface.Boue,
                        new Vector3(centre.x, hauteur(centre.x, centre.y) + 0.9f, centre.y),
                        new Vector3(24f, 2f, 24f));
                    OutilsPoseT4.ZonePhysique(groupe.transform,
                        "Zone vent de canopée (pousse doucement)", TypeSurface.Herbe,
                        new Vector3(0f, 8f, 0f),
                        new Vector3(carte.Largeur * 0.7f, 14f, carte.Profondeur * 0.7f),
                        0f, Vector3.zero, new Vector3(0.55f, 0f, 0.25f));
                    compteurs["boue+vent physiques"] = 2;
                    break;
                }
                case "terre": // vent de corniche des Hautes-Pierres
                {
                    OutilsPoseT4.ZonePhysique(groupe.transform,
                        "Zone vent de corniche (pousse ouest)", TypeSurface.Pierre,
                        new Vector3(centre.x, hauteur(centre.x, centre.y) + 6f, centre.y),
                        new Vector3(46f, 14f, 46f),
                        0f, Vector3.zero, new Vector3(-1.1f, 0f, 0.3f));
                    compteurs["vent physique"] = 1;
                    break;
                }
                default: // lumière : anneau runique d'arène (centre dégagé)
                {
                    // Polish maps 2026-12-16 : l'anneau dit "émissif"
                    // n'avait aucune émission et les stèles étaient
                    // des dalles lavande unies (planche t4c iter4).
                    // Anneau : émission douce réelle ; stèles :
                    // image rocher PolyHaven existante teintée
                    // cristal, comme les cristaux de la Crypte.
                    var matCristal = PaletteT4.MateriauTeinte("T4_CristalCoeur",
                        PaletteT4.TeinteCristal, 0.35f,
                        new Color(0.16f, 0.14f, 0.26f));
                    var matStele = PaletteT4.MateriauImage("T4_SteleCoeur",
                        PaletteT4.Charger(
                            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                        new Color(0.60f, 0.58f, 0.72f), false);
                    Vector2 arene = appui;
                    OutilsPoseT1.Anneau(groupe.transform, "Anneau runique du Cœur (cristal émissif)",
                        arene, 13.4f, 14.4f, matCristal, 3f, 0.08f, sol);
                    for (int i = 0; i < 7; i++)
                    {
                        float angle = i / 7f * Mathf.PI * 2f;
                        float x = arene.x + Mathf.Cos(angle) * 15.5f;
                        float z = arene.y + Mathf.Sin(angle) * 15.5f;
                        OutilsPoseT1.Boite(groupe.transform, "Stèle des Sept (cristal)",
                            AuSol(hauteur, x, z) + Vector3.up * 1.5f,
                            new Vector3(0.8f, 3f, 0.5f), matStele,
                            -angle * Mathf.Rad2Deg);
                    }
                    compteurs["anneau runique + stèles"] = 7;
                    break;
                }
            }
        }

        // Décor en bordures seulement (modèles 3D CC0),
        // clairières/chemins/place/portails exclus : centre libre.
        static void PoserDecor(Transform parent, ZoneElementaireMondeT4 carte,
                               OutilsPoseT4.FonctionHauteurLocale hauteur,
                               System.Random rng, Dictionary<string, int> compteurs)
        {
            var groupe = new GameObject("Décor bordures " + carte.Nom +
                                        " (arbres 3D CC0, rochers PolyHaven)");
            groupe.transform.SetParent(parent, false);

            // Especes 3D CC0 par element (audit P0-1) : eau ->
            // Conifere, feu -> Parasol automne explicite, ombre ->
            // Peuplier/Chene, terre -> Parasol/Peuplier, lumiere ->
            // Chene/Parasol, nature -> Chene/Peuplier. La deuxieme
            // espece est posee 1 arbre sur 3 (ancien rythme des
            // textures croisees, positions/hauteurs inchangees).
            // L'ancienne souche-champignons geante du feu (texture
            // arbre2 a hauteur d'arbre) disparait : parasol automne.
            EspeceNatureP1 especeArbre, especeArbre2;
            bool automneArbres = carte.Element == "feu";
            switch (carte.Element)
            {
                case "eau":
                    especeArbre = EspeceNatureP1.Conifere;
                    especeArbre2 = EspeceNatureP1.Conifere; break;
                case "feu":
                    especeArbre = EspeceNatureP1.Parasol;
                    especeArbre2 = EspeceNatureP1.Parasol; break;
                case "ombre":
                    especeArbre = EspeceNatureP1.Peuplier;
                    especeArbre2 = EspeceNatureP1.Chene; break;
                case "terre":
                    especeArbre = EspeceNatureP1.Parasol;
                    especeArbre2 = EspeceNatureP1.Peuplier; break;
                case "lumiere":
                    especeArbre = EspeceNatureP1.Chene;
                    especeArbre2 = EspeceNatureP1.Parasol; break;
                default: // nature
                    especeArbre = EspeceNatureP1.Chene;
                    especeArbre2 = EspeceNatureP1.Peuplier; break;
            }
            var matRocher = PaletteT4.MateriauImage("T4_Rocher_" + carte.Id,
                PaletteT4.Charger("Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_diff_2k.jpg"),
                carte.Element == "lumiere" ? PaletteT4.TeinteCristal : PaletteT4.TeinteRoche, false);

            var exclusions = new List<Vector3>();
            // Foyers caméra (place/élite/boss) : le couloir sud reste
            // libre de tout arbre/rocher haut, la caméra basse regarde
            // depuis le sud (arbre géant qui cachait le joueur au Val
            // de Givre élite, planche 0237).
            var foyers = new List<Vector2> { carte.PlazaCentre };
            foreach (var a in carte.Ancrages)
            {
                float r = a.Type == TypeAncrage.Boss ? 20f
                    : a.Type == TypeAncrage.Monstre ? 17f
                    : a.Type == TypeAncrage.Portail ? 10f : 6f;
                exclusions.Add(new Vector3(a.Position.x, a.Position.z, r));
                if (a.Nom == "monstres_elite" || a.Type == TypeAncrage.Boss)
                    foyers.Add(new Vector2(a.Position.x, a.Position.z));
            }
            exclusions.Add(new Vector3(carte.PlazaCentre.x, carte.PlazaCentre.y,
                Mathf.Max(carte.PlazaTaille.x, carte.PlazaTaille.y) * 0.62f));
            if (!string.IsNullOrEmpty(carte.GateKind))
                exclusions.Add(new Vector3(carte.GatePos.x, carte.GatePos.y, 10f));

            var pris = new List<Vector2>();
            int arbres = 0, essais = 0;
            while (arbres < 74 && essais++ < 9000)
            {
                float x = OutilsPoseT4.Alea(rng, -carte.Largeur / 2f + 3f, carte.Largeur / 2f - 3f);
                float z = OutilsPoseT4.Alea(rng, -carte.Profondeur / 2f + 3f, carte.Profondeur / 2f - 3f);
                // Densité en bordures, centre dégagé (règle RO3).
                float bord = Mathf.Max(Mathf.Abs(x) / (carte.Largeur / 2f),
                                       Mathf.Abs(z) / (carte.Profondeur / 2f));
                if (rng.NextDouble() > 0.25 + bord * 0.75) continue;
                if (OutilsPoseT4.DistanceChemins(carte, x, z) < 8.5f) continue;
                if (!OutilsPoseT4.HorsExclusions(x, z, exclusions)) continue;
                if (DansCouloirCameraSud(x, z, foyers, 26f, 7f)) continue;
                bool tropPres = false;
                foreach (var p in pris)
                    if (Vector2.Distance(p, new Vector2(x, z)) < 6f) tropPres = true;
                if (tropPres) continue;
                pris.Add(new Vector2(x, z));
                bool second = arbres % 3 == 2;
                // Hauteurs plafonnées près des foyers : un arbre de
                // 11,5 m à 17 m d'une clairière remplit l'écran.
                float hauteurArbre = OutilsPoseT4.Alea(rng, 6.8f, 10.2f);
                foreach (var f in foyers)
                    if (Vector2.Distance(new Vector2(x, z), f) < 26f)
                        hauteurArbre = Mathf.Min(hauteurArbre, 8.2f);
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Arbre " + carte.Element + " bordure (modele 3D CC0)",
                    AuSol(hauteur, x, z, 0.15f), hauteurArbre,
                    second ? especeArbre2 : especeArbre,
                    OutilsPoseT4.Alea(rng, 0f, 180f), 0.45f,
                    carte.Niveau * 131 + arbres * 7, automneArbres);
                arbres++;
            }
            compteurs["arbres bordures"] = arbres;

            int buissons = 0; essais = 0;
            while (buissons < 20 && essais++ < 4000)
            {
                float x = OutilsPoseT4.Alea(rng, -carte.Largeur / 2f + 4f, carte.Largeur / 2f - 4f);
                float z = OutilsPoseT4.Alea(rng, -carte.Profondeur / 2f + 4f, carte.Profondeur / 2f - 4f);
                if (OutilsPoseT4.DistanceChemins(carte, x, z) < 5f) continue;
                if (!OutilsPoseT4.HorsExclusions(x, z, exclusions)) continue;
                if (DansCouloirCameraSud(x, z, foyers, 16f, 5f)) continue;
                NatureVolumetriqueP1.Poser(groupe.transform,
                    "Buisson " + carte.Element + " (modele 3D CC0)",
                    AuSol(hauteur, x, z, 0.05f), OutilsPoseT4.Alea(rng, 0.9f, 1.5f),
                    EspeceNatureP1.Buisson,
                    OutilsPoseT4.Alea(rng, 0f, 180f), 0.4f,
                    carte.Niveau * 197 + buissons * 11, automneArbres);
                buissons++;
            }
            compteurs["buissons"] = buissons;

            int rochers = 0; essais = 0;
            while (rochers < 16 && essais++ < 4000)
            {
                float x = OutilsPoseT4.Alea(rng, -carte.Largeur / 2f + 4f, carte.Largeur / 2f - 4f);
                float z = OutilsPoseT4.Alea(rng, -carte.Profondeur / 2f + 4f, carte.Profondeur / 2f - 4f);
                float bord = Mathf.Max(Mathf.Abs(x) / (carte.Largeur / 2f),
                                       Mathf.Abs(z) / (carte.Profondeur / 2f));
                if (bord < 0.55f && carte.Element != "terre") continue;
                if (OutilsPoseT4.DistanceChemins(carte, x, z) < 6f) continue;
                if (!OutilsPoseT4.HorsExclusions(x, z, exclusions)) continue;
                if (DansCouloirCameraSud(x, z, foyers, 22f, 6f)) continue;
                float taille = OutilsPoseT4.Alea(rng, 2.2f, 4.2f);
                OutilsPoseT1.ModeleExistant(groupe.transform,
                    "Rocher limite naturelle (PolyHaven)",
                    "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                    AuSol(hauteur, x, z, taille * 0.18f), taille,
                    OutilsPoseT4.Alea(rng, 0f, 360f), matRocher);
                rochers++;
            }
            compteurs["rochers limites"] = rochers;

            // Anneau de bordure clairière élite/boss (nuit 2026-12-16 :
            // Lac Miroir élite quasi vide, les clairières ne se
            // lisaient pas). Props existants posés en couronne
            // 19-27 m (boss 22-30 m), secteur sud caméra toujours
            // libre, hors chemins/place/portails, centre de combat
            // dégagé. Pose seulement, aucun design par code.
            int bordureClairiere = 0;
            foreach (var a in carte.Ancrages)
            {
                if (a.Nom != "monstres_elite" && a.Type != TypeAncrage.Boss)
                    continue;
                float rayonMin = a.Type == TypeAncrage.Boss ? 22f : 19f;
                int poses = a.Type == TypeAncrage.Boss ? 14 : 12;
                for (int i = 0; i < poses; i++)
                {
                    float angle = i / (float)poses * Mathf.PI * 2f
                                + OutilsPoseT4.Alea(rng, -0.12f, 0.12f);
                    if (Mathf.Sin(angle) < -0.30f) continue; // sud caméra
                    float rayon = rayonMin + OutilsPoseT4.Alea(rng, 0f, 7f);
                    float x = a.Position.x + Mathf.Cos(angle) * rayon;
                    float z = a.Position.z + Mathf.Sin(angle) * rayon;
                    if (Mathf.Abs(x) > carte.Largeur / 2f - 4f
                        || Mathf.Abs(z) > carte.Profondeur / 2f - 4f) continue;
                    if (OutilsPoseT4.DistanceChemins(carte, x, z) < 7f) continue;
                    if (Vector2.Distance(new Vector2(x, z), carte.PlazaCentre)
                        < Mathf.Max(carte.PlazaTaille.x, carte.PlazaTaille.y) * 0.62f)
                        continue;
                    bool collision = false;
                    foreach (var p in pris)
                        if (Vector2.Distance(p, new Vector2(x, z)) < 5f)
                            collision = true;
                    if (collision) continue;
                    pris.Add(new Vector2(x, z));
                    // Feu/terre : rochers dominants ; eau : conifères +
                    // rochers ; sinon arbres de l'élément.
                    bool rocher = carte.Element == "feu" || carte.Element == "terre"
                        ? i % 3 != 2 : i % 3 == 2;
                    if (rocher)
                    {
                        float taille = OutilsPoseT4.Alea(rng, 2.4f, 4.0f);
                        OutilsPoseT1.ModeleExistant(groupe.transform,
                            "Rocher bordure clairière (PolyHaven)",
                            "Assets/Aubelia/AssetsExternesGratuits/PolyHavenCC0/rock_07/rock_07_2k.fbx",
                            AuSol(hauteur, x, z, taille * 0.18f), taille,
                            OutilsPoseT4.Alea(rng, 0f, 360f), matRocher);
                    }
                    else
                    {
                        NatureVolumetriqueP1.Poser(groupe.transform,
                            "Arbre bordure clairière " + carte.Element + " (modele 3D CC0)",
                            AuSol(hauteur, x, z, 0.15f),
                            OutilsPoseT4.Alea(rng, 6.5f, 8.8f),
                            i % 3 == 1 ? especeArbre2 : especeArbre,
                            OutilsPoseT4.Alea(rng, 0f, 180f), 0.45f,
                            carte.Niveau * 131 + 900 + bordureClairiere * 7,
                            automneArbres);
                    }
                    bordureClairiere++;
                }
            }
            compteurs["bordure clairière élite/boss"] = bordureClairiere;
        }

        // Couloir caméra sud d'un foyer (place/élite/boss) : rectangle
        // évasé vers le sud, libre de tout décor haut. La caméra basse
        // regarde depuis le sud ; un arbre/maison là-dedans cache le
        // joueur (Val de Givre élite, Racinebasse plaza, planche 0237).
        static bool DansCouloirCameraSud(float x, float z,
                                         List<Vector2> foyers,
                                         float profondeur, float demiLargeur)
        {
            foreach (var f in foyers)
            {
                float dz = f.y - z; // > 0 : au sud du foyer
                if (dz > 5f && dz < profondeur
                    && Mathf.Abs(x - f.x) < demiLargeur + dz * 0.18f)
                    return true;
            }
            return false;
        }

        // ---- Validation éditeur (miroir du validateur python) ----
        static int ValiderGraphe()
        {
            int erreurs = 0;
            foreach (var carte in DonneesMondeT4.Toutes)
            {
                var noms = new HashSet<string>();
                foreach (var a in carte.Ancrages)
                {
                    if (!noms.Add(a.Nom))
                    {
                        Debug.LogError("[T4] Ancrage en double " + carte.Id + "/" + a.Nom);
                        erreurs++;
                    }
                    if (a.Type != TypeAncrage.Portail) continue;
                    if (!DonneesMondeT4.Existe(a.ZoneCible, a.SpawnCible))
                    {
                        Debug.LogError("[T4] Portail " + carte.Id + "/" + a.Nom +
                            " vise un spawn inconnu : " + a.ZoneCible + "/" + a.SpawnCible);
                        erreurs++;
                    }
                }
                if (carte.Chemins.Length < 3)
                {
                    Debug.LogError("[T4] " + carte.Id + " : réseau de chemins trop pauvre.");
                    erreurs++;
                }
            }
            return erreurs;
        }

        static int ValiderEspacement()
        {
            int erreurs = 0;
            foreach (var carte in DonneesMondeT4.Toutes)
            {
                var packs = new List<AncrageT4>();
                foreach (var a in carte.Ancrages)
                    if (a.Type == TypeAncrage.Monstre || a.Type == TypeAncrage.Boss)
                        packs.Add(a);
                for (int i = 0; i < packs.Count; i++)
                for (int j = i + 1; j < packs.Count; j++)
                {
                    float d = Vector3.Distance(packs[i].Position, packs[j].Position);
                    if (d < 11f)
                    {
                        Debug.LogError("[T4] Packs " + carte.Id + " " + packs[i].Nom +
                            " / " + packs[j].Nom + " à " + d.ToString("0.0") + " m (<11 m).");
                        erreurs++;
                    }
                }
            }
            return erreurs;
        }

        static int ValiderSceneCourante()
        {
            var presents = new Dictionary<string, PointAncrageMonde>();
            foreach (var m in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsSortMode.None))
                presents[m.ZoneId + "/" + m.Nom] = m;
            if (presents.Count == 0)
            {
                Debug.Log("[T4] Aucun ancrage en scène courante : validation " +
                          "des données seulement (lancer un menu T4 Monde).");
                return 0;
            }
            int erreurs = 0;
            foreach (var carte in DonneesMondeT4.Toutes)
            {
                bool presente = false;
                foreach (var cle in presents.Keys)
                    if (cle.StartsWith(carte.ZoneId + "/")) presente = true;
                if (!presente) continue;
                foreach (var a in carte.Ancrages)
                    if (!presents.ContainsKey(carte.ZoneId + "/" + a.Nom))
                    {
                        Debug.LogError("[T4] Ancrage absent en scène : " +
                                       carte.ZoneId + "/" + a.Nom);
                        erreurs++;
                    }
            }
            Debug.Log("[T4] " + presents.Count + " ancrage(s) en scène courante.");
            return erreurs;
        }
    }
}
