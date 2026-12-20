// Aubelia Online — Environnement vivant : builder additif
// idempotent (2026-12-17, local seulement ; le parent transfère
// et teste en Play sur le PC de Dave).
//
// Couche « vie et détails » remplaçable : une seule racine
// « Environnement vivant — détails et décors (additif) » par
// scène, reconstruite par OutilsPoseT1.RacineFraiche
// (placements Dave* préservés, ré-exécution sans doublons).
// Scènes = catalogue DonneesGrandsDecors (27 scènes : T1
// ville+Abords, T2 forêt/Falaises/Crypte, T3 Mines x5, T4 18
// cartes élémentaires). T5Accueil et les 6 intérieurs
// visitables ne sont pas touchés.
//
// Recettes par type de map (centres toujours dégagés, décor en
// bordures/cours/points de repère — règle RO3 de Dave) :
// - ville : grappes de cour contre les bâtiments (tonneaux,
//   caisses garnies, piles de bois, charrettes, étals), clôtures
//   basses de cour, lanternes murales, nature seulement en
//   bordure intérieure de forteresse ; place/fontaine = exclusion
//   dure 15 m, aucune végétation dans la place.
// - Abords/forêt/Falaises/T4 : bordure périmétrique + lisière
//   près du décor existant (buissons olive, fougères, herbes
//   hautes, rochers, souches), grappes de cour des villages T4,
//   rives (roseaux/galets), feux de camp près des spawns,
//   lucioles/pollen/brume selon biome.
// - Crypte/Mines : caisses/tonneaux/chaudrons en bordures de
//   salles, rochers, lanternes, bougies/lucioles/brume ; jamais
//   dans une arène (exclusions monstres/boss).
//
// Itération 2 (2026-12-17, Play réel densité trop faible :
// ville 0/186, forêt 26/265, Abords 43/228, Crypte 22/88,
// T4 26-110/265 ; tonneaux géants au spawn Val de Givre,
// buissons lime sur neige) : bornes mesurées sur renderers/
// MeshFilters enfants (inactifs inclus, jamais « illisibles »
// si un renderer existe), échelle normalisée par hauteur
// cible, bâtiments = vraies grandes AABB seulement (avant :
// 129 « bâtiments » en ville), grappes contre façade côté
// cour (face la plus loin du chemin) avec essais x8 et marge
// bâtiment/chemin réduites pour la cour, nature en lisière +
// bordure + alignement chemin 3,5-7 m avec essais x6, biome
// sec strict (rochers/souches seulement), props de cour à
// >=6 m des spawns. Cibles : ville >=80, forêt >=120, T4
// principale >=140, crypte/mines entrée >=50, tris inchangés.
//
// Itération 3 (2026-12-17, Play it.2 : ville 77/186 OK,
// Abords 72, Crypte 61, Mines 45-72, ValGivre 76,
// ForetProfonde 86, mais forêt 26/265 inchangé, Falaises 31,
// Marais 3, LacMiroir 2, CrevasseGivre 0, Fournaise 2,
// HautesPierres 12, TerresBraise 31 ; cause dominante :
// rejets « dans/contre un bâtiment » x6504 forêt, x12191
// marais, x7015 lac, x6857 crevasse — les 43-55 AABB
// « bâtiments » incluaient terrain/sols/anneau montagnes/
// grands décors couvrant toute la carte, plus ancrages très
// larges spawn_depuis_falaises x1525, poi_feu_camp x1318,
// poi_plaza x4775 marais, chemin x2442 forêt) : AABB
// géantes exclues des bâtiments (emprise XZ >28 m ou
// hauteur >16 m, noms terrain/sol/ground/montagne/mountain/
// anneau/horizon/ciel ; fusion de renderers refusée si
// l'union devient géante), exclusion bâtiment seulement si
// candidat dans l'emprise XZ élargie 0,3 m max ET base de
// l'AABB au sol candidat (pas un toit/anneau en hauteur),
// grappes de cour seulement sur bâtiments plausibles
// (emprise 4-25 m, hauteur 2,5-12 m), rayons ancrages
// réduits pour la nature basse/rochers (buisson, fougère,
// herbe, galet, souche : monstres 7, boss 9, portails 4,5,
// spawns 4, POI 3 ; place/fontaine ville 15 gardée,
// poi_plaza T4 9 ; props cour/gros/clôtures inchangés,
// centre de combat toujours dégagé visuellement), distance
// chemin nature basse 1,6 m (refus sur chemin inchangé),
// alignement chemin 2,2-5 m, complément léger en fin de
// passe (galets/herbes/fougères) si tris/cible bloquent,
// ville plafonnée à 110 posés sans remplir la place.
// Cibles : forêt >=110, marais/lac/crevasse/fournaise >=60,
// falaises >=80, T4 principale >=120, budgets tris inchangés.
// Rapport : taille max des AABB bâtiments retenues + nombre
// d'AABB géantes exclues.
//
// Itération 4 (2026-12-17, Play it.3 : ValGivre/Braise 223,
// Crevasse/Fournaise 122, ForetProfonde 102, HautesPierres/
// Coeur 93, Abords 89, Crypte 86, Mines 44-76, mais T2Foret
// 26 posés exactement — souche3 galet5 roseaux17 rocher1,
// soit la seule recette rives — Falaises 57, Ville 55,
// Marais 43, Lac 41, branches 38-55 ; forêt : rejets « dans
// l'eau » x10089 dominant, trop près chemin x5269, hors carte
// x5566, ancrages x~4000, bâtiment x46 seulement) : cause
// racine = noms de terrains des builders (« Sol forêt —
// terrain herbe olive, lit de rivière carvé », « Sol Marais
// de brume », « Sol Lac Miroir ») relus comme surfaces d'eau
// par l'ancien SolValide, qui testait aussi le hit du sol
// lui-même ; s'y ajoutent les triggers ZoneSurface (zone
// rivière forêt 13x82 m, toit à y=1,9 au-dessus de berges
// sèches à y~1-2,4) et toute surface ShoreLine large posée
// sous le terrain. Correctif : raycastAll trié, sol/terrain
// d'abord et jamais « eau », triggers jamais obstacles
// (niveau lu sur ZoneSurface.niveauEau), surface d'eau
// rejetée seulement si solY < niveauEau + 0,15 (rive :
// solY < niveauEau - 0,45), aucune détection par bounds
// (surface géante >40 m jugée au même niveau, comptée au
// rapport), rejets eau journalisés par objet source.
// Relâche nature basse ciblée cartes sous cible seulement
// (forêt/falaises/ville/marais/branche) : chemin 1,2 m,
// spawns/portails 3 m, décor effectif plafonné 2,5 m,
// complément léger essais x60. Cibles : forêt >=100,
// falaises >=75, ville >=70 (plafond 110), marais >=70,
// branches >=55 ; budgets tris inchangés.
//
// Exclusions dures lues sur la scène réelle : ancrages
// PointAncrageMonde (monstres 12 m, boss 15 m, portails 8 m,
// spawns 7 m, PNJ 2,5 m, POI 6 m, fontaine/place ville 15 m /
// poi_plaza T4 9 m ; nature basse : 7/9/4,5/4/3 m), sommets
// des meshes chemin/rue (distance 2,8 m, 1,6 m nature basse,
// 1,2 m props de cour)
// + polylignes chemins T4 et rue anneau T1, AABB des vrais
// bâtiments, décor existant, eau au niveau réel (it.4 :
// solY < niveauEau + 0,15, terrain/sol jamais « eau »,
// triggers ZoneSurface lus par niveau), pente. Ancrage au sol par
// raycast terrain/sol réel de la scène, jamais hauteur devinée :
// sans sol touché, le candidat est rejeté.
// Placement déterministe seedé par carte (graine Grands décors
// + 1712) : même scène = même couche.
// Aucun design par code : modèles/prefabs existants seulement
// (voir DonneesEnvironnementVivant), échelle uniforme, le code
// pose/aligne/ancre. Colliders seulement gros props, ombres
// portées seulement props/rochers/buissons, lumières plafonnées
// par scène sans ombre. Vanne T2, animations, personnages,
// sauvegarde : intacts.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.GrandsDecors;
using Aubelia.PortComplet.Monde.NatureP1.Editor;
using Aubelia.PortComplet.Monde.T1;
using Aubelia.PortComplet.Monde.T1.Editor;

namespace Aubelia.EnvironnementVivant.Editor
{
    public static class ConstruireEnvironnementVivant
    {
        // ---------- Menus ----------
        [MenuItem("Aubelia/Environnement vivant/1. Tout poser (batch, sans dialogue)")]
        public static void MenuBatch()
        {
            Debug.Log("[Environnement vivant] " + ExecuterBatch());
        }

        [MenuItem("Aubelia/Environnement vivant/2. Poser dans la scène courante")]
        public static void MenuSceneCourante()
        {
            var scene = EditorSceneManager.GetActiveScene();
            string bilan = PoserDansSceneOuverte(scene.path, null);
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log("[Environnement vivant] " + bilan
                + " Scène non sauvée par ce menu (Ctrl+S).");
        }

        [MenuItem("Aubelia/Environnement vivant/3. Retirer la couche (scène courante)")]
        public static void MenuRetirer()
        {
            foreach (var racine in UnityEngine.SceneManagement
                         .SceneManager.GetActiveScene()
                         .GetRootGameObjects())
            {
                if (racine.name
                    != DonneesEnvironnementVivant.NomRacine) continue;
                foreach (var t in racine.GetComponentsInChildren<
                             Transform>(true))
                    if (t != racine.transform
                        && t.name.StartsWith("Dave",
                            StringComparison.OrdinalIgnoreCase)
                        && t.parent == racine.transform)
                        t.SetParent(null, true);
                UnityEngine.Object.DestroyImmediate(racine);
            }
            Debug.Log("[Environnement vivant] Couche retirée de la "
                + "scène courante, placements Dave* directs "
                + "préservés à la racine de la scène.");
        }

        [MenuItem("Aubelia/Environnement vivant/4. Valider le catalogue modèles")]
        public static void MenuValider()
        {
            var sb = new StringBuilder();
            foreach (var m in DonneesEnvironnementVivant.Modeles)
            {
                string trouve = ResoudreChemin(m);
                sb.AppendLine(m.Id + " : "
                    + (trouve != null ? trouve : "ABSENT (sauté)"));
            }
            Debug.Log("[Environnement vivant] Catalogue :\n" + sb);
        }

        /// <summary>Batch complet sans dialogue : pose la couche
        /// dans chaque scène du catalogue qui existe, sauvegarde,
        /// écrit un rapport par scène + bilan dans
        /// Captures/environnement-vivant-&lt;horodatage&gt;/.
        /// Retourne le bilan texte.</summary>
        public static string ExecuterBatch()
        {
            string dossier = Path.Combine(
                Directory.GetParent(Application.dataPath).FullName,
                "Captures", "environnement-vivant-"
                + DateTime.Now.ToString("yyyyMMdd-HHmm"));
            Directory.CreateDirectory(dossier);
            var bilan = new List<string>();
            foreach (string chemin in DonneesGrandsDecors.Scenes())
            {
                if (!File.Exists(chemin))
                {
                    bilan.Add(Path.GetFileNameWithoutExtension(chemin)
                        + " : scène absente (builder de tranche d'abord)");
                    continue;
                }
                EditorSceneManager.OpenScene(chemin,
                    OpenSceneMode.Single);
                bilan.Add(PoserDansSceneOuverte(chemin, dossier));
                EditorSceneManager.SaveScene(
                    EditorSceneManager.GetActiveScene(), chemin);
            }
            AssetDatabase.SaveAssets();
            string texte = string.Join("\n", bilan.ToArray());
            File.WriteAllText(Path.Combine(dossier, "bilan.md"),
                "# Environnement vivant — bilan batch\n\n" + texte
                + "\n");
            return texte + "\nRapports : " + dossier;
        }

        // ---------- État d'une passe ----------
        sealed class Passe
        {
            public CarteGrandsDecors Carte;
            public ProfilVie Profil;
            public BudgetVie Budget;
            public HashSet<string> Milieux;
            public System.Random Rng;
            public Transform Racine;
            public Dictionary<string, int> Comptes =
                new Dictionary<string, int>();
            public Dictionary<string, int> Rejets =
                new Dictionary<string, int>();
            // It.4, diagnostic eau : rejets « dans l'eau » par
            // objet source (le plus rejetant nommé au rapport)
            // + surfaces/zones d'eau présentes mais ignorées
            // car le sol candidat est sec au-dessus du niveau
            // (dont surfaces géantes >40 m d'emprise XZ).
            public Dictionary<string, int> RejetsEauParObjet =
                new Dictionary<string, int>();
            public int EauIgnoreeSolSec, EauIgnoreeGeante;
            public int EauTriggerLue;
            public Dictionary<string, int> Essais =
                new Dictionary<string, int>();
            public HashSet<string> Manquants = new HashSet<string>();
            public List<Vector2> Poses = new List<Vector2>();
            public int TrisEstimes, Lumieres;
            public bool BudgetTrisAtteint;
            public int Restant(CategorieVie cat)
            {
                int pose = 0;
                foreach (var m in DonneesEnvironnementVivant.Modeles)
                    if (m.Categorie == cat)
                    {
                        int n; Comptes.TryGetValue(m.Id, out n);
                        pose += n;
                    }
                switch (cat)
                {
                    case CategorieVie.PropCour:
                        return Budget.PropsCour - pose;
                    case CategorieVie.PropGros:
                        return Budget.PropsGros - pose;
                    case CategorieVie.Cloture:
                        return Budget.Clotures - pose;
                    case CategorieVie.Lanterne:
                        return Budget.Lanternes - pose;
                    case CategorieVie.Nature:
                        return Budget.Nature - pose;
                    case CategorieVie.Rocher:
                        return Budget.Rochers - pose;
                    case CategorieVie.Particules:
                        return Budget.Particules - pose;
                    default: return 0;
                }
            }
            public void Compter(string id)
            {
                int n; Comptes.TryGetValue(id, out n);
                Comptes[id] = n + 1;
            }
            public void Rejeter(string raison)
            {
                int n; Rejets.TryGetValue(raison, out n);
                Rejets[raison] = n + 1;
            }
            public void RejeterEau(string objetSource)
            {
                Rejeter("dans l'eau");
                string cle = string.IsNullOrEmpty(objetSource)
                    ? "(objet eau sans nom)" : objetSource;
                int n; RejetsEauParObjet.TryGetValue(cle, out n);
                RejetsEauParObjet[cle] = n + 1;
            }
            public void Essayer(CategorieVie cat)
            {
                string cle = cat.ToString();
                int n; Essais.TryGetValue(cle, out n);
                Essais[cle] = n + 1;
            }
        }

        sealed class Exclusion
        {
            public Vector2 Pos; public float Rayon; public string Nom;
            // It.3 : rayon réduit nature basse (buisson, fougère,
            // herbe, galet, souche) ; = Rayon si pas de réduction
            // (PNJ, place/fontaine). EstPlace : plaza/fontaine,
            // pour le choix du côté cour des grappes.
            public float RayonNatureBasse;
            // It.4 : rayon nature basse relâché (spawns/
            // portails 3 m) pour les seules cartes sous cible ;
            // = RayonNatureBasse sinon (monstres/boss/POI/place
            // jamais relâchés, centre de combat dégagé).
            public float RayonNatureBasseRelache;
            public bool EstPlace;
        }

        sealed class ContexteScene
        {
            public List<Exclusion> Ancrages = new List<Exclusion>();
            public List<Exclusion> Decor = new List<Exclusion>();
            public List<Bounds> Batiments = new List<Bounds>();
            public List<Vector2> PointsChemin = new List<Vector2>();
            public Dictionary<string, List<Vector2>> GrilleChemin =
                new Dictionary<string, List<Vector2>>();
            public List<Vector2[]> PolylignesChemin =
                new List<Vector2[]>();
            public List<Vector3> Spawns = new List<Vector3>();
            // It.3, rapport : AABB géantes exclues des bâtiments
            // (emprise XZ >28 m ou hauteur >16 m, fusions
            // géantes refusées incluses) et taille max retenue.
            public int AabbGeantesExclues;
            public float TailleMaxBatiment;
            public float HauteurMaxBatiment;
        }

        /// <summary>Pose dans la scène déjà ouverte. dossierRapport
        /// null = pas de fichier (menu scène courante).</summary>
        public static string PoserDansSceneOuverte(
            string cheminScene, string dossierRapport)
        {
            var cartes = DonneesGrandsDecors.PourScene(cheminScene);
            string nomScene = Path.GetFileNameWithoutExtension(
                cheminScene);
            if (cartes.Count == 0)
                return nomScene + " : hors catalogue, rien posé.";
            var racine = OutilsPoseT1.RacineFraiche(
                null, DonneesEnvironnementVivant.NomRacine);
            var ctx = CollecterContexte(cheminScene);
            var rapport = new StringBuilder();
            rapport.AppendLine("# Environnement vivant — " + nomScene);
            rapport.AppendLine();
            rapport.AppendLine("Exclusions lues en scène : "
                + ctx.Ancrages.Count + " ancrages, "
                + ctx.Batiments.Count + " bâtiments (AABB), "
                + ctx.Decor.Count + " décors existants, "
                + ctx.PointsChemin.Count + " points chemin/rue, "
                + ctx.PolylignesChemin.Count + " polylignes chemins, "
                + ctx.Spawns.Count + " spawns joueur.");
            rapport.AppendLine("AABB bâtiments retenues : taille "
                + "max " + ctx.TailleMaxBatiment.ToString("0.0",
                    System.Globalization.CultureInfo
                        .InvariantCulture)
                + " m d'emprise, hauteur max "
                + ctx.HauteurMaxBatiment.ToString("0.0",
                    System.Globalization.CultureInfo
                        .InvariantCulture)
                + " m ; " + ctx.AabbGeantesExclues
                + " AABB géantes exclues (>28 m d'emprise ou "
                + ">16 m de haut : terrain, anneau montagnes, "
                + "grands décors).");
            var bilans = new List<string>();
            foreach (var carte in cartes)
            {
                var passe = new Passe
                {
                    Carte = carte,
                    Profil = DonneesEnvironnementVivant.Profil(carte),
                    Rng = new System.Random(carte.Graine + 1712),
                };
                passe.Budget = DonneesEnvironnementVivant.Budget(
                    passe.Profil);
                if (DonneesEnvironnementVivant.ThemeSec(carte.Theme)
                    && passe.Budget.Nature > 0)
                {
                    // Biome sec strict : aucune végétation verte,
                    // budget nature transféré aux rochers/souches/
                    // galets (densité gardée, tris max inchangé).
                    passe.Budget.Rochers += Mathf.RoundToInt(
                        passe.Budget.Nature * 0.7f);
                    passe.Budget.Nature = 0;
                }
                passe.Milieux = DonneesEnvironnementVivant.Milieux(
                    passe.Profil);
                var groupe = new GameObject(carte.Tranche + " — "
                    + carte.Nom + " (vie et détails)");
                groupe.transform.SetParent(racine.transform, false);
                passe.Racine = groupe.transform;

                PoserGrappesCour(passe, ctx);
                PoserBordure(passe, ctx);
                PoserLisiere(passe, ctx);
                PoserRives(passe, ctx);
                PoserComplementLeger(passe, ctx);
                PoserFeuxCamp(passe, ctx);
                PoserParticulesAmbiance(passe, ctx);

                int total = 0;
                foreach (var kv in passe.Comptes) total += kv.Value;
                bilans.Add(carte.Nom + " : " + total + " posés / "
                    + passe.Budget.TotalMax + " max, ~"
                    + passe.TrisEstimes + " tris, "
                    + passe.Lumieres + " lumières");
                rapport.AppendLine();
                rapport.AppendLine("## " + carte.Nom + " ("
                    + passe.Profil + ", thème " + carte.Theme + ")");
                rapport.AppendLine("Budget : props cour "
                    + passe.Budget.PropsCour + ", gros "
                    + passe.Budget.PropsGros + ", clôtures "
                    + passe.Budget.Clotures + ", lanternes "
                    + passe.Budget.Lanternes + ", nature "
                    + passe.Budget.Nature + ", rochers "
                    + passe.Budget.Rochers + ", feux "
                    + passe.Budget.FeuxCamp + ", particules "
                    + passe.Budget.Particules + ", lumières max "
                    + passe.Budget.LumieresMax + ", tris max "
                    + passe.Budget.TrisMaxEstimes + ".");
                rapport.AppendLine("Posés : " + total + " (~"
                    + passe.TrisEstimes + " tris mesurés sur meshes, "
                    + passe.Lumieres + " lumières). Cible minimale "
                    + "it.4 : " + CibleMinimale(passe) + " ("
                    + (total >= CibleMinimale(passe)
                        ? "atteinte" : "NON atteinte") + ").");
                // It.4 : diagnostic eau lisible — qui rejette,
                // et ce qui a été ignoré car sol sec au-dessus
                // du niveau (preuve du correctif noms/trigger).
                if (passe.RejetsEauParObjet.Count > 0)
                {
                    rapport.AppendLine("Rejets eau par objet "
                        + "source (diagnostic it.4) :");
                    var parObjet = new List<KeyValuePair<string,
                        int>>(passe.RejetsEauParObjet);
                    parObjet.Sort((x, y) =>
                        y.Value.CompareTo(x.Value));
                    foreach (var kv in parObjet)
                        rapport.AppendLine("- " + kv.Key + " x"
                            + kv.Value);
                }
                rapport.AppendLine("Eau présente mais ignorée "
                    + "(sol sec au-dessus du niveau) : x"
                    + passe.EauIgnoreeSolSec + ", dont surfaces "
                    + "géantes >40 m x" + passe.EauIgnoreeGeante
                    + " ; triggers ZoneSurface lus par niveau "
                    + "x" + passe.EauTriggerLue + ".");
                foreach (var kv in passe.Comptes)
                    rapport.AppendLine("- " + kv.Key + " x" + kv.Value);
                if (passe.Essais.Count > 0)
                {
                    rapport.AppendLine("Essais par catégorie "
                        + "(candidats testés, posés ou rejetés) :");
                    foreach (var kv in passe.Essais)
                        rapport.AppendLine("- " + kv.Key + " x"
                            + kv.Value);
                }
                if (passe.Manquants.Count > 0)
                    rapport.AppendLine("Modèles absents sautés : "
                        + string.Join(", ",
                            new List<string>(passe.Manquants)
                                .ToArray()));
                if (passe.Rejets.Count > 0)
                {
                    rapport.AppendLine("Candidats rejetés "
                        + "(exclusions, triés décroissant) :");
                    var rejetsTries = new List<KeyValuePair<string,
                        int>>(passe.Rejets);
                    rejetsTries.Sort((x, y) =>
                        y.Value.CompareTo(x.Value));
                    foreach (var kv in rejetsTries)
                        rapport.AppendLine("- " + kv.Key + " x"
                            + kv.Value);
                }
            }
            if (dossierRapport != null)
                File.WriteAllText(Path.Combine(dossierRapport,
                    "rapport-" + nomScene + ".md"),
                    rapport.ToString());
            return nomScene + " : "
                + string.Join(" | ", bilans.ToArray()) + ".";
        }

        // ---------- Contexte scène réelle ----------
        static ContexteScene CollecterContexte(string cheminScene)
        {
            var ctx = new ContexteScene();
            bool sceneVille = cheminScene.EndsWith(
                "T1VilleAbords.unity");
            foreach (var a in UnityEngine.Object
                         .FindObjectsByType<PointAncrageMonde>(
                             FindObjectsSortMode.None))
            {
                // It.3 : rayon plein (props/gros/clôtures) +
                // rayon réduit nature basse. Place/fontaine :
                // 15 m gardés en ville (place presque sans
                // végétation), poi_plaza T4 réduit à 9 m pour
                // toutes les catégories (x4775 rejets marais).
                float rayon, rayonBas, rayonBasRelache = 0f;
                bool estPlace = false;
                string nom = (a.Nom ?? "").ToLowerInvariant();
                switch (a.Type)
                {
                    case TypeAncrage.Boss:
                        rayon = DonneesEnvironnementVivant.DistBoss;
                        rayonBas = DonneesEnvironnementVivant
                            .DistBossNatureBasse;
                        break;
                    case TypeAncrage.Monstre:
                        rayon = DonneesEnvironnementVivant.DistMonstre;
                        rayonBas = DonneesEnvironnementVivant
                            .DistMonstreNatureBasse;
                        break;
                    case TypeAncrage.Portail:
                        rayon = DonneesEnvironnementVivant.DistPortail;
                        rayonBas = DonneesEnvironnementVivant
                            .DistPortailNatureBasse;
                        rayonBasRelache = DonneesEnvironnementVivant
                            .DistPortailNatureBasseRelache;
                        break;
                    case TypeAncrage.SpawnJoueur:
                        rayon = DonneesEnvironnementVivant.DistSpawn;
                        rayonBas = DonneesEnvironnementVivant
                            .DistSpawnNatureBasse;
                        rayonBasRelache = DonneesEnvironnementVivant
                            .DistSpawnNatureBasseRelache;
                        ctx.Spawns.Add(a.transform.position);
                        break;
                    case TypeAncrage.Pnj:
                        rayon = DonneesEnvironnementVivant.DistPnj;
                        rayonBas = rayon;
                        break;
                    default:
                        if (nom.Contains("fontaine")
                            || nom.Contains("plaza")
                            || nom.Contains("place"))
                        {
                            estPlace = true;
                            rayon = sceneVille
                                ? DonneesEnvironnementVivant
                                    .DistFontainePlace
                                : DonneesEnvironnementVivant
                                    .DistPlazaT4;
                            rayonBas = rayon;
                        }
                        else
                        {
                            rayon = DonneesEnvironnementVivant
                                .DistPoi;
                            rayonBas = DonneesEnvironnementVivant
                                .DistPoiNatureBasse;
                        }
                        break;
                }
                if (a.Type != TypeAncrage.Portail
                    && a.Type != TypeAncrage.SpawnJoueur)
                    rayonBasRelache = rayonBas;
                ctx.Ancrages.Add(new Exclusion
                {
                    Pos = new Vector2(a.transform.position.x,
                                      a.transform.position.z),
                    Rayon = rayon, RayonNatureBasse = rayonBas,
                    RayonNatureBasseRelache = rayonBasRelache,
                    EstPlace = estPlace, Nom = a.Nom,
                });
            }
            // Fontaine ville : exclusion dure même si l'ancrage
            // bouge (place presque sans végétation, règle Dave).
            if (sceneVille)
                ctx.Ancrages.Add(new Exclusion
                {
                    Pos = PlanVilleVasteT1.CentreFontaine,
                    Rayon = DonneesEnvironnementVivant
                        .DistFontainePlace,
                    RayonNatureBasse = DonneesEnvironnementVivant
                        .DistFontainePlace,
                    RayonNatureBasseRelache =
                        DonneesEnvironnementVivant
                            .DistFontainePlace,
                    EstPlace = true,
                    Nom = "fontaine/place ville (plan T1)",
                });

            string[] motsBatiment = { "maison", "auberge", "taverne",
                "forge", "mairie", "musee", "musée", "marche",
                "marché", "house_", "tavern", "blacksmith",
                "animal_shed", "windmill", "bibliotheque",
                "boulangerie", "batiment", "bâtiment" };
            string[] motsDecor = { "arbre", "conif", "peuplier",
                "chene", "haie", "buisson", "rocher", "etal",
                "banc", "lampadaire", "fontaine", "panneau",
                "enseigne", "cloture", "tonneau", "caisse",
                "potager", "stele", "cristal", "brasero",
                "enclume", "comptoir", "naturep1", "montagne",
                "falaise", "corniche", "mur", "paroi", "pilier",
                "colonne", "arche", "souche", "pile", "charrette" };
            // Jamais un bâtiment : props, enseignes, lampadaires,
            // nature, sols (it.2 : 129 faux bâtiments en ville
            // bloquaient toutes les cours, ville 0/186 au Play).
            string[] motsJamaisBatiment = { "enseigne", "panneau",
                "lampadaire", "etal", "banc", "tonneau", "caisse",
                "arbre", "conif", "peuplier", "chene", "haie",
                "buisson", "rocher", "montagne", "falaise",
                "corniche", "naturep1", "sol", "terrain", "ground",
                "mountain", "anneau", "horizon", "chemin",
                "rue", "place", "ciel", "nuage", "fontaine",
                "cloture", "potager", "stele", "cristal", "brasero",
                "enclume", "comptoir", "lanterne", "banniere",
                "sac", "pot", "seau", "table", "charrette" };
            var casesDecor = new HashSet<string>();
            foreach (var r in UnityEngine.Object
                         .FindObjectsByType<Renderer>(
                             FindObjectsSortMode.None))
            {
                string n = r.gameObject.name.ToLowerInvariant();
                var b = r.bounds;
                float emprise = Mathf.Max(b.size.x, b.size.z);
                float surface = b.size.x * b.size.z;
                bool jamais = false;
                foreach (string m in motsJamaisBatiment)
                    if (n.Contains(m)) { jamais = true; break; }
                bool nomBatiment = false;
                foreach (string m in motsBatiment)
                    if (n.Contains(m)) { nomBatiment = true; break; }
                // It.3 : AABB géante jamais un bâtiment —
                // emprise XZ >28 m ou hauteur >16 m = terrain,
                // anneau montagnes, grand décor couvrant la
                // carte (cause des x6504-x12191 rejets it.2).
                // Comptée au rapport, puis traitée comme décor
                // éventuel ci-dessous (emprise >20 m : ignorée).
                bool geante = emprise > 28f || b.size.y > 16f;
                if (geante) ctx.AabbGeantesExclues++;
                // Vrai bâtiment seulement : hauteur >2,5 m ET
                // emprise au sol >12 m2 ET (nom de bâtiment OU
                // gros volume plein). Un renderer de toit/mur
                // seul, un étal ou une enseigne ne comptent plus.
                bool volume = b.size.y > 3.5f && b.size.x > 4f
                    && b.size.z > 4f && surface > 20f;
                bool batiment = !jamais && !geante
                    && b.size.y > 2.5f
                    && surface > 12f && emprise <= 28f
                    && b.size.y <= 16f
                    && (nomBatiment || volume);
                if (batiment)
                {
                    // Fusionner les renderers d'un même bâtiment
                    // (murs/toit/porche) en une seule AABB : les
                    // grappes se posent contre la vraie façade.
                    // It.3 : fusion REFUSÉE si l'union devient
                    // géante (chaîne de renderers qui se touchent
                    // = AABB couvrant la carte) ; le renderer
                    // reste une AABB bâtiment séparée, plausible.
                    int fusion = -1;
                    for (int i = 0; i < ctx.Batiments.Count; i++)
                        if (ctx.Batiments[i].Intersects(b))
                        { fusion = i; break; }
                    if (fusion >= 0)
                    {
                        var uni = ctx.Batiments[fusion];
                        uni.Encapsulate(b);
                        if (Mathf.Max(uni.size.x, uni.size.z) > 28f
                            || uni.size.y > 16f)
                        {
                            ctx.AabbGeantesExclues++;
                            ctx.Batiments.Add(b);
                        }
                        else ctx.Batiments[fusion] = uni;
                    }
                    else ctx.Batiments.Add(b);
                    continue;
                }
                bool decor = false;
                foreach (string m in motsDecor)
                    if (n.Contains(m)) { decor = true; break; }
                if (!decor || b.size.y < 0.4f || emprise < 0.3f
                    || emprise > 20f) continue;
                string cle = Mathf.RoundToInt(b.center.x / 2f) + ":"
                    + Mathf.RoundToInt(b.center.z / 2f);
                if (!casesDecor.Add(cle)) continue;
                ctx.Decor.Add(new Exclusion
                {
                    Pos = new Vector2(b.center.x, b.center.z),
                    Rayon = Mathf.Clamp(emprise / 2f + 0.6f,
                                        1f, 8f),
                    RayonNatureBasse = Mathf.Clamp(
                        emprise / 2f + 0.6f, 1f, 8f),
                    RayonNatureBasseRelache = Mathf.Clamp(
                        emprise / 2f + 0.6f, 1f, 8f),
                    Nom = r.gameObject.name,
                });
            }

            // It.3, filet de sécurité + rapport : aucune AABB
            // bâtiment retenue ne dépasse 28 m d'emprise ni
            // 16 m de haut ; taille max retenue nommée.
            for (int i = ctx.Batiments.Count - 1; i >= 0; i--)
            {
                var b = ctx.Batiments[i];
                float emp = Mathf.Max(b.size.x, b.size.z);
                if (emp > 28f || b.size.y > 16f)
                {
                    ctx.Batiments.RemoveAt(i);
                    ctx.AabbGeantesExclues++;
                    continue;
                }
                if (emp > ctx.TailleMaxBatiment)
                    ctx.TailleMaxBatiment = emp;
                if (b.size.y > ctx.HauteurMaxBatiment)
                    ctx.HauteurMaxBatiment = b.size.y;
            }

            // Sommets des meshes chemin/rue/allée : distance réelle
            // au ruban posé, pas à son AABB géante.
            foreach (var mf in UnityEngine.Object
                         .FindObjectsByType<MeshFilter>(
                             FindObjectsSortMode.None))
            {
                string n = mf.gameObject.name.ToLowerInvariant();
                if (!(n.Contains("chemin") || n.Contains("rue ")
                      || n.StartsWith("rue") || n.Contains("allee")
                      || n.Contains("allée"))) continue;
                if (mf.sharedMesh == null) continue;
                var sommets = mf.sharedMesh.vertices;
                int pas = Mathf.Max(1, sommets.Length / 600);
                for (int i = 0; i < sommets.Length; i += pas)
                {
                    Vector3 monde = mf.transform.TransformPoint(
                        sommets[i]);
                    ctx.PointsChemin.Add(
                        new Vector2(monde.x, monde.z));
                }
                if (ctx.PointsChemin.Count > 6000) break;
            }
            foreach (var pc in ctx.PointsChemin)
            {
                string cle = Mathf.FloorToInt(pc.x / 4f) + ":"
                    + Mathf.FloorToInt(pc.y / 4f);
                List<Vector2> cellule;
                if (!ctx.GrilleChemin.TryGetValue(cle, out cellule))
                    ctx.GrilleChemin[cle] = cellule =
                        new List<Vector2>();
                cellule.Add(pc);
            }
            // Polylignes données : chemins T4 + rue anneau T1.
            foreach (var carte in DonneesGrandsDecors.Catalogue())
            {
                var t4 = Aubelia.PortComplet.Monde.T4
                    .DonneesMondeT4.ParId(carte.CarteId);
                if (t4 == null || t4.Chemins == null) continue;
                if (DonneesMondeT4Scene(t4) != cheminScene) continue;
                foreach (var ligne in t4.Chemins)
                    ctx.PolylignesChemin.Add(ligne);
            }
            if (cheminScene.EndsWith("T1VilleAbords.unity"))
                ctx.PolylignesChemin.Add(
                    PlanVilleVasteT1.PointsRueAnneau);
            return ctx;
        }

        static string DonneesMondeT4Scene(
            Aubelia.PortComplet.Monde.T4.ZoneElementaireMondeT4 t4)
        {
            return Aubelia.PortComplet.Monde.T4.DonneesMondeT4
                .DossierScenes + t4.Scene + ".unity";
        }

        // ---------- Validation candidat ----------
        static bool DansCarte(Passe p, float x, float z, float marge)
        {
            var c = p.Carte;
            if (p.Profil == ProfilVie.Ville)
            {
                // Ellipse forteresse, bordure intérieure seulement.
                float dx = (x - c.CentreX) / (c.DemiLargeur - marge);
                float dz = (z - c.CentreZ) / (c.DemiProfondeur - marge);
                return dx * dx + dz * dz <= 1f;
            }
            return Mathf.Abs(x - c.CentreX) <= c.DemiLargeur - marge
                && Mathf.Abs(z - c.CentreZ) <= c.DemiProfondeur - marge;
        }

        /// <summary>Nom/collider de sol réel : terrain ou
        /// surface porteuse. Un tel hit n'est JAMAIS une
        /// surface d'eau ni un chemin, même si son nom contient
        /// rivière/marais/lac/chemin (it.4, cause racine des
        /// x10089 rejets forêt : « Sol forêt — terrain herbe
        /// olive, lit de rivière carvé », « Sol Marais de
        /// brume », « Sol Lac Miroir »).</summary>
        static bool EstSolReel(string nomMinuscule, Collider col)
        {
            return col is TerrainCollider
                || nomMinuscule.Contains("sol")
                || nomMinuscule.Contains("terrain")
                || nomMinuscule.Contains("prairie")
                || nomMinuscule.Contains("plancher")
                || nomMinuscule.Contains("dalle");
        }

        /// <summary>Nom de surface d'eau visible. « glace »
        /// exclu : « Surface gelée (glace...) » contient « lac »
        /// mais c'est un sol gelé praticable, pas de l'eau.</summary>
        static bool EstNomEau(string nomMinuscule)
        {
            if (nomMinuscule.Contains("glace")) return false;
            return nomMinuscule.Contains("eau")
                || nomMinuscule.Contains("riviere")
                || nomMinuscule.Contains("rivière")
                || nomMinuscule.Contains("ruisseau")
                || nomMinuscule.Contains("shore")
                || nomMinuscule.Contains("water")
                || nomMinuscule.Contains("lac")
                || nomMinuscule.Contains("marais");
        }

        static bool EstNomChemin(string nomMinuscule)
        {
            return nomMinuscule.Contains("chemin")
                || nomMinuscule.Contains("rue")
                || nomMinuscule.Contains("place")
                || nomMinuscule.Contains("pave")
                || nomMinuscule.Contains("pavé")
                || nomMinuscule.Contains("allee")
                || nomMinuscule.Contains("allée")
                || nomMinuscule.Contains("pont")
                || nomMinuscule.Contains("escalier");
        }

        /// <summary>Niveau d'eau local réel au point, lu sur
        /// les hits triés : triggers ZoneSurface eau (niveau
        /// déclaré, le toit du volume ne compte jamais) et
        /// surfaces d'eau non-trigger distinctes du sol.
        /// Aucune détection par bounds : une surface géante
        /// >40 m (plan ShoreLine couvrant la carte) est jugée
        /// au même niveau que les autres et seulement comptée
        /// au rapport. Retourne -infini sans eau au point.
        /// solY sert à écarter une eau perchée >2,5 m au-dessus
        /// du sol candidat (cascade, toit d'eau).</summary>
        static float NiveauEauLocal(Passe p, RaycastHit[] touches,
            Collider colliderSol, float solY, out string objetEau,
            out bool surfaceGeante)
        {
            float niveau = float.NegativeInfinity;
            objetEau = null;
            surfaceGeante = false;
            foreach (var t in touches)
            {
                if (t.collider == colliderSol) continue;
                string n = t.collider.gameObject.name
                    .ToLowerInvariant();
                if (t.collider.isTrigger)
                {
                    // Zone physique : jamais un obstacle, seul
                    // son niveau d'eau déclaré compte.
                    var zone = t.collider
                        .GetComponentInParent<
                            Aubelia.Physique.ZoneSurface>();
                    if (zone != null && zone.EstEau)
                    {
                        if (p != null) p.EauTriggerLue++;
                        if (zone.niveauEau > niveau)
                        {
                            niveau = zone.niveauEau;
                            objetEau = t.collider.gameObject.name
                                + " (ZoneSurface, niveau "
                                + zone.niveauEau.ToString("0.00",
                                    System.Globalization
                                        .CultureInfo
                                        .InvariantCulture)
                                + " m)";
                            surfaceGeante = false;
                        }
                    }
                    continue;
                }
                if (EstSolReel(n, t.collider)) continue;
                if (!EstNomEau(n)) continue;
                if (t.point.y > solY + 2.5f) continue;
                if (t.point.y > niveau)
                {
                    niveau = t.point.y;
                    objetEau = t.collider.gameObject.name;
                    var bounds = t.collider.bounds;
                    surfaceGeante = Mathf.Max(bounds.size.x,
                        bounds.size.z) > 40f;
                }
            }
            return niveau;
        }

        /// <summary>Sol réel par raycastAll trié (haut vers
        /// bas) : sol/terrain d'abord, puis obstacles au-dessus
        /// de lui. Retourne false sans sol touché, sur
        /// chemin/rue/place/pont, dans l'eau au niveau réel
        /// (solY &lt; niveauEau + 0,15 ; rive autorisée :
        /// seulement solY &lt; niveauEau - 0,45, roseaux en
        /// eau peu profonde) ou sur pente forte. Jamais de
        /// hauteur devinée, jamais de rejet eau par nom/bounds
        /// seul (it.4).</summary>
        static bool SolValide(Passe p, float x, float z,
            out float solY, bool riveAutorisee = false)
        {
            solY = 0f;
            var touches = Physics.RaycastAll(
                new Vector3(x, 120f, z), Vector3.down, 240f);
            Array.Sort(touches, (a, c) =>
                c.point.y.CompareTo(a.point.y));
            RaycastHit meilleur = default(RaycastHit);
            bool trouve = false;
            foreach (var t in touches)
            {
                if (t.collider.isTrigger) continue;
                string n = t.collider.gameObject.name
                    .ToLowerInvariant();
                if (!EstSolReel(n, t.collider)) continue;
                meilleur = t; trouve = true; break;
            }
            if (!trouve) { p.Rejeter("aucun sol raycast"); return false; }
            float solCandidat = meilleur.point.y;
            // Obstacle chemin/place/pont posé SUR le sol (hit
            // distinct du sol, fenêtre +2,5 m gardée it.3).
            foreach (var t in touches)
            {
                if (t.collider.isTrigger) continue;
                if (t.collider == meilleur.collider) continue;
                if (t.point.y < solCandidat - 0.05f) continue;
                if (t.point.y > solCandidat + 2.5f) continue;
                string n = t.collider.gameObject.name
                    .ToLowerInvariant();
                if (EstSolReel(n, t.collider)) continue;
                if (EstNomChemin(n))
                { p.Rejeter("sur chemin/rue/place/pont"); return false; }
            }
            string objetEau; bool geante;
            float niveauEau = NiveauEauLocal(p, touches,
                meilleur.collider, solCandidat, out objetEau,
                out geante);
            if (!float.IsNegativeInfinity(niveauEau))
            {
                float seuil = riveAutorisee
                    ? niveauEau - 0.45f : niveauEau + 0.15f;
                if (solCandidat < seuil)
                { p.RejeterEau(objetEau); return false; }
                // Eau présente au point mais sol sec au-dessus
                // du niveau : candidat gardé, compté au rapport.
                p.EauIgnoreeSolSec++;
                if (geante) p.EauIgnoreeGeante++;
            }
            float penteMin = p.Carte.Interieur ? 0.92f : 0.82f;
            if (meilleur.normal.y < penteMin)
            { p.Rejeter("pente trop forte"); return false; }
            solY = solCandidat;
            return true;
        }

        /// <summary>Point d'eau réel pour le sondage des rives
        /// (it.4, même classement que SolValide : le terrain
        /// nommé rivière/marais/lac n'est plus un « point
        /// d'eau » partout). Vrai si un niveau d'eau local
        /// couvre le sol du point (solY &lt; niveau + 0,15).</summary>
        static bool PointEauReel(float x, float z)
        {
            var touches = Physics.RaycastAll(
                new Vector3(x, 120f, z), Vector3.down, 240f);
            Array.Sort(touches, (a, c) =>
                c.point.y.CompareTo(a.point.y));
            foreach (var t in touches)
            {
                if (t.collider.isTrigger) continue;
                string n = t.collider.gameObject.name
                    .ToLowerInvariant();
                if (!EstSolReel(n, t.collider)) continue;
                string objetEau; bool geante;
                float niveau = NiveauEauLocal(null, touches,
                    t.collider, t.point.y, out objetEau,
                    out geante);
                return !float.IsNegativeInfinity(niveau)
                    && t.point.y < niveau + 0.15f;
            }
            return false;
        }

        /// <summary>Relâche nature basse it.4 : seulement les
        /// cartes sous cible au Play it.3 (forêt, falaises,
        /// ville, thème marais, branches élémentaires). Les
        /// maps qui montent gardent les rayons it.3.</summary>
        static bool RelacheNatureBasse(Passe p)
        {
            return p.Profil == ProfilVie.Foret
                || p.Profil == ProfilVie.Falaises
                || p.Profil == ProfilVie.Ville
                || p.Profil == ProfilVie.ElementaireBranche
                || p.Carte.Theme == ThemeDecor.Marais;
        }

        static float DistCheminBasse(Passe p)
        {
            return RelacheNatureBasse(p)
                ? DonneesEnvironnementVivant
                    .DistCheminNatureBasseRelache
                : DonneesEnvironnementVivant
                    .DistCheminNatureBasse;
        }

        static float DistanceSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = ab.sqrMagnitude < 0.0001f ? 0f
                : Mathf.Clamp01(Vector2.Dot(point - a, ab)
                                / ab.sqrMagnitude);
            return Vector2.Distance(point, a + ab * t);
        }

        /// <summary>Exclusions dures complètes pour un candidat.
        /// rayonProp = demi-emprise du modèle à poser.
        /// distCheminForce : 1,2 m pour les props de cour contre
        /// façade, 1,6 m nature basse (défaut 2,8 m) ;
        /// margeBatiment réduite en cour (le prop doit pouvoir
        /// toucher la façade sans entrer dans l'AABB, expansion
        /// plafonnée à 0,3 m it.3) ; propCour = refus à &lt;6 m
        /// d'un spawn joueur (premier plan caméra) ;
        /// natureBasse = rayons ancrages réduits it.3 (buisson,
        /// fougère, herbe, galet, souche seulement), relâchés
        /// it.4 sur cartes sous cible (spawns/portails 3 m,
        /// décor effectif plafonné 2,5 m). Refus sur
        /// chemin/place/portail/porte inchangés (ancrages +
        /// raycast sol).</summary>
        static bool Valide(Passe p, ContexteScene ctx, float x, float z,
            float rayonProp, out float solY,
            float distEntrePoses = -1f, bool rive = false,
            bool ignorerBatiments = false,
            float distCheminForce = -1f, float margeBatiment = 0.8f,
            bool propCour = false, bool natureBasse = false)
        {
            solY = 0f;
            if (!DansCarte(p, x, z, 2f))
            { p.Rejeter("hors carte/bordure"); return false; }
            var point = new Vector2(x, z);
            bool relache = natureBasse && RelacheNatureBasse(p);
            foreach (var e in ctx.Ancrages)
            {
                float rayonAncrage = !natureBasse ? e.Rayon
                    : relache && e.RayonNatureBasseRelache > 0f
                        ? e.RayonNatureBasseRelache
                        : e.RayonNatureBasse;
                if (Vector2.Distance(point, e.Pos)
                    < rayonAncrage + rayonProp)
                { p.Rejeter("exclusion ancrage " + e.Nom
                      + (natureBasse
                          ? " (rayon nature basse)" : ""));
                  return false; }
            }
            if (propCour) foreach (var spawn in ctx.Spawns)
                if (Vector2.Distance(point,
                        new Vector2(spawn.x, spawn.z))
                    < DonneesEnvironnementVivant.DistSpawnPropCour
                      + rayonProp)
                { p.Rejeter("prop cour trop près d'un spawn (<6m)");
                  return false; }
            foreach (var e in ctx.Decor)
            {
                // It.4 : rayon décor effectif plafonné à 2,5 m
                // pour la nature basse des cartes relâchées.
                float rayonDecor = e.Rayon * 0.5f;
                if (relache)
                    rayonDecor = Mathf.Min(rayonDecor,
                        DonneesEnvironnementVivant
                            .RayonDecorNatureBasseMax);
                if (Vector2.Distance(point, e.Pos)
                    < rayonDecor + rayonProp)
                { p.Rejeter("dans le décor existant"); return false; }
            }
            float distCheminBase = distCheminForce >= 0f
                ? distCheminForce
                : DonneesEnvironnementVivant.DistChemin;
            float distChemin = distCheminBase + rayonProp;
            int cx0 = Mathf.FloorToInt((x - distChemin) / 4f);
            int cx1 = Mathf.FloorToInt((x + distChemin) / 4f);
            int cz0 = Mathf.FloorToInt((z - distChemin) / 4f);
            int cz1 = Mathf.FloorToInt((z + distChemin) / 4f);
            for (int gx = cx0; gx <= cx1; gx++)
                for (int gz = cz0; gz <= cz1; gz++)
                {
                    List<Vector2> cellule;
                    if (!ctx.GrilleChemin.TryGetValue(
                            gx + ":" + gz, out cellule)) continue;
                    foreach (var pc in cellule)
                        if (Vector2.Distance(point, pc) < distChemin)
                        { p.Rejeter("trop près d'un chemin/rue");
                          return false; }
                }
            foreach (var ligne in ctx.PolylignesChemin)
                for (int i = 0; i + 1 < ligne.Length; i++)
                    if (DistanceSegment(point, ligne[i], ligne[i + 1])
                        < distCheminBase + 1.2f + rayonProp)
                    { p.Rejeter("trop près d'un chemin (données)");
                      return false; }
            float minPoses = distEntrePoses >= 0f ? distEntrePoses
                : DonneesEnvironnementVivant.DistEntrePoses;
            foreach (var pose in p.Poses)
                if (Vector2.Distance(point, pose) < minPoses)
                { p.Rejeter("trop près d'une pose de la passe");
                  return false; }
            if (!SolValide(p, x, z, out solY, rive)) return false;
            // It.3 : « dans/contre un bâtiment » seulement si le
            // candidat est dans l'emprise XZ élargie de 0,3 m
            // max (marge cour plus petite gardée) ET que la base
            // de l'AABB est au sol candidat — base pas plus de
            // 2 m au-dessus du sol (un toit ou un anneau en
            // hauteur n'exclut plus le sol en dessous ; une base
            // enterrée de fondation exclut toujours) et le haut
            // dépasse le sol. Vérifié après le raycast sol,
            // seul moyen de connaître la hauteur du candidat.
            if (!ignorerBatiments)
            {
                float expansion = Mathf.Min(margeBatiment, 0.3f);
                foreach (var b in ctx.Batiments)
                    if (x > b.min.x - expansion
                        && x < b.max.x + expansion
                        && z > b.min.z - expansion
                        && z < b.max.z + expansion
                        && b.min.y - solY < 2f
                        && b.max.y > solY + 0.5f)
                    { p.Rejeter("dans/contre un bâtiment");
                      return false; }
            }
            return true;
        }

        // ---------- Pose modèle ----------
        static string ResoudreChemin(ModeleVie modele)
        {
            foreach (string chemin in modele.Chemins)
                if (AssetDatabase.LoadAssetAtPath<GameObject>(chemin)
                    != null)
                    return chemin;
            return null;
        }

        static bool MilieuOk(Passe p, ModeleVie modele)
        {
            foreach (string milieu in modele.Milieux)
                if (p.Milieux.Contains(milieu)) return true;
            return false;
        }

        /// <summary>Choisit un modèle pondéré de la catégorie,
        /// compatible milieu + biome (sec = pas de vert tendre).
        /// legerSeulement (complément fin de passe it.3) :
        /// galets/herbes/fougères seulement. Sinon, si les tris
        /// dépassent 70 % du budget en nature/rochers, les
        /// modèles légers sont préférés (comptes avant tris).</summary>
        static ModeleVie Choisir(Passe p, CategorieVie cat,
            bool legerSeulement = false,
            params string[] idsExclus)
        {
            var candidats = new List<ModeleVie>();
            foreach (var m in DonneesEnvironnementVivant.Modeles)
            {
                if (m.Categorie != cat || !MilieuOk(p, m)) continue;
                if (legerSeulement && !DonneesEnvironnementVivant
                        .EstModeleLeger(m.Id))
                    continue;
                bool exclu = false;
                foreach (string id in idsExclus)
                    if (m.Id == id) exclu = true;
                if (exclu) continue;
                if (DonneesEnvironnementVivant.ThemeSec(p.Carte.Theme)
                    && DonneesEnvironnementVivant
                        .VegetationVerte(m.Id))
                    continue; // givre/braise : rochers/souches seuls
                if (p.Carte.Interieur && m.Id == "banniere") continue;
                candidats.Add(m);
            }
            if (candidats.Count == 0) return null;
            if (!legerSeulement
                && (cat == CategorieVie.Nature
                    || cat == CategorieVie.Rocher)
                && p.TrisEstimes
                    > p.Budget.TrisMaxEstimes * 0.7f)
            {
                var legers = candidats.FindAll(m =>
                    DonneesEnvironnementVivant.EstModeleLeger(m.Id));
                if (legers.Count > 0) candidats = legers;
            }
            return candidats[p.Rng.Next(candidats.Count)];
        }

        /// <summary>Pose un modèle existant, échelle uniforme,
        /// centre XZ au point, pied au sol réel. Retourne false si
        /// modèle absent (sauté + rapport) ou budget tris atteint.</summary>
        static bool Poser(Passe p, ModeleVie modele, float x, float solY,
            float z, float yawDeg, float tailleForcee = -1f,
            float hauteurPose = 0f)
        {
            if (modele == null) return false;
            // It.3 : ville maintenue ~77-110 posés (77 OK au
            // Play it.2), place jamais remplie — plafond dur,
            // les recettes suivantes ne posent plus rien.
            if (p.Profil == ProfilVie.Ville
                && p.Poses.Count
                    >= DonneesEnvironnementVivant.PlafondVille)
                return false;
            if (p.TrisEstimes >= p.Budget.TrisMaxEstimes)
            { p.BudgetTrisAtteint = true; return false; }
            float taille = tailleForcee > 0f ? tailleForcee
                : Mathf.Lerp(modele.TailleMin, modele.TailleMax,
                             (float)p.Rng.NextDouble());
            var positionSol = new Vector3(x, solY, z);

            // Nature olive validée : pose NatureP1 (LOD, vent,
            // matériaux olive, pied compensé) plutôt que FBX brut.
            if (modele.Id == "buisson_olive")
            {
                var buisson = NatureVolumetriqueP1.Poser(p.Racine,
                    "Vie buisson olive", positionSol, taille,
                    EspeceNatureP1.Buisson, yawDeg, 0f,
                    p.Carte.Graine + p.Poses.Count);
                if (buisson == null)
                { p.Manquants.Add(modele.Id); return false; }
                return Enregistrer(p, modele, buisson, x, z);
            }
            if (modele.Id == "fougere")
            {
                var fougere = NatureVolumetriqueP1.PoserFougereCC0(
                    p.Racine, "Vie fougère", positionSol, taille,
                    yawDeg);
                if (fougere == null)
                { p.Manquants.Add(modele.Id); return false; }
                return Enregistrer(p, modele, fougere, x, z);
            }
            if (modele.Id == "arbuste_polyhaven")
            {
                var arbuste = NatureVolumetriqueP1.PoserModeleCC0(
                    p.Racine, "Vie arbuste", "shrub_04", positionSol,
                    taille, yawDeg, false, ombre: false);
                if (arbuste == null)
                { p.Manquants.Add(modele.Id); return false; }
                return Enregistrer(p, modele, arbuste, x, z);
            }

            string chemin = ResoudreChemin(modele);
            if (chemin == null)
            { p.Manquants.Add(modele.Id); return false; }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                chemin);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(
                prefab);
            go.name = "Vie " + modele.Id;
            go.transform.SetParent(p.Racine, false);
            go.transform.position = Vector3.zero;
            go.transform.rotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;
            // Particules : bornes de ParticleSystemRenderer non
            // fiables (simulation), échelle = taille cible bornée,
            // pose directe au point. Jamais géant ni invisible.
            if (modele.Categorie == CategorieVie.Particules)
            {
                go.transform.localScale = Vector3.one
                    * Mathf.Clamp(taille, 0.5f, 1.5f);
                go.transform.position = new Vector3(x,
                    solY + hauteurPose, z);
                NettoyerPose(modele, go);
                return Enregistrer(p, modele, go, x, z);
            }
            Bounds bornes;
            if (!MesurerBornes(go, out bornes))
            {
                UnityEngine.Object.DestroyImmediate(go);
                p.Manquants.Add(modele.Id
                    + " (aucun renderer enfant)");
                return false;
            }
            float empriseNative = Mathf.Max(bornes.size.x,
                                            bornes.size.z);
            // Échelle normalisée par HAUTEUR cible (it.2) :
            // tonneau ~0,9 m quelle que soit l'unité native.
            // Plafond emprise x1,4 pour les modèles larges/bas
            // (table, pile de bois, charrette) ; nature/rochers
            // gardent l'emprise en primaire, hauteur plafonnée
            // à 1,5x la cible (pas de rocher-tour).
            float ratioTaille = taille / Mathf.Max(0.01f,
                (modele.TailleMin + modele.TailleMax) * 0.5f);
            float hauteurCible = modele.HauteurCible
                * Mathf.Clamp(ratioTaille, 0.75f, 1.3f);
            float echelleHauteur = hauteurCible
                / Mathf.Max(bornes.size.y, 0.01f);
            float echelleEmprise = taille
                / Mathf.Max(empriseNative, 0.01f);
            float echelle;
            if (modele.Categorie == CategorieVie.Nature
                || modele.Categorie == CategorieVie.Rocher)
                echelle = Mathf.Min(echelleEmprise,
                    echelleHauteur * 1.5f);
            else
                echelle = Mathf.Min(echelleHauteur,
                    echelleEmprise * 1.4f);
            echelle = Mathf.Clamp(echelle, 0.0005f, 200f);
            go.transform.localScale = Vector3.one * echelle;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            Vector3 decalage = Quaternion.Euler(0f, yawDeg, 0f)
                * new Vector3(bornes.center.x, 0f, bornes.center.z);
            go.transform.position = new Vector3(
                x - decalage.x * echelle,
                solY + hauteurPose - bornes.min.y * echelle
                    - modele.Enfoncement,
                z - decalage.z * echelle);
            NettoyerPose(modele, go);
            if (modele.Collider)
            {
                var col = go.AddComponent<BoxCollider>();
                col.center = bornes.center;
                col.size = bornes.size;
            }
            return Enregistrer(p, modele, go, x, z);
        }

        /// <summary>Bornes monde du modèle instancié à l'origine :
        /// encapsule les bounds de TOUS les renderers enfants
        /// (inactifs inclus) ET les coins des meshes partagés
        /// transformés (MeshFilter + SkinnedMeshRenderer). Un
        /// renderer enfant existant donne toujours des bornes :
        /// plus de modèle sauté « bornes illisibles » (caisses,
        /// sac, pot, chaudron, clôture, lanterne, bannière...).</summary>
        static bool MesurerBornes(GameObject go, out Bounds bornes)
        {
            bornes = new Bounds(Vector3.zero, Vector3.zero);
            bool premier = true;
            var renderers = go.GetComponentsInChildren<Renderer>(
                true);
            foreach (var r in renderers)
            {
                if (r is ParticleSystemRenderer) continue;
                var b = r.bounds;
                if (b.size.sqrMagnitude < 0.000001f) continue;
                if (premier) { bornes = b; premier = false; }
                else bornes.Encapsulate(b);
            }
            foreach (var mf in go.GetComponentsInChildren<
                         MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                EncapsulerMesh(ref bornes, ref premier,
                    mf.transform.localToWorldMatrix,
                    mf.sharedMesh.bounds);
            }
            foreach (var smr in go.GetComponentsInChildren<
                         SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) continue;
                EncapsulerMesh(ref bornes, ref premier,
                    smr.transform.localToWorldMatrix,
                    smr.sharedMesh.bounds);
            }
            if (premier)
            {
                if (renderers.Length == 0) return false;
                // Renderer présent mais bounds vides : bornes de
                // repli 1 m sur les positions enfants, l'échelle
                // hauteur fera le reste. Jamais sauté.
                bornes = new Bounds(go.transform.position,
                    Vector3.one);
                foreach (var t in go.GetComponentsInChildren<
                             Transform>(true))
                    bornes.Encapsulate(t.position);
                if (bornes.size.y < 0.05f)
                    bornes.Expand(new Vector3(0.5f, 0.5f, 0.5f));
            }
            if (bornes.size.y < 0.02f)
                bornes.Expand(new Vector3(0f, 0.1f, 0f));
            return true;
        }

        static void EncapsulerMesh(ref Bounds bornes,
            ref bool premier, Matrix4x4 matrice, Bounds local)
        {
            for (int i = 0; i < 8; i++)
            {
                var coin = new Vector3(
                    (i & 1) == 0 ? local.min.x : local.max.x,
                    (i & 2) == 0 ? local.min.y : local.max.y,
                    (i & 4) == 0 ? local.min.z : local.max.z);
                Vector3 monde = matrice.MultiplyPoint3x4(coin);
                if (premier)
                {
                    bornes = new Bounds(monde, Vector3.zero);
                    premier = false;
                }
                else bornes.Encapsulate(monde);
            }
        }

        /// <summary>Colliders/lumières du prefab retirés (seul le
        /// gros prop reçoit une boîte propre, lumières plafonnées
        /// par le builder), ombres et batching selon modèle.</summary>
        static void NettoyerPose(ModeleVie modele, GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(
                         true))
                UnityEngine.Object.DestroyImmediate(col);
            foreach (var lum in go.GetComponentsInChildren<Light>(
                         true))
                UnityEngine.Object.DestroyImmediate(lum);
            foreach (var r in go.GetComponentsInChildren<Renderer>(
                         true))
            {
                r.shadowCastingMode = modele.OmbrePortee
                    ? ShadowCastingMode.On : ShadowCastingMode.Off;
                r.receiveShadows = true;
                var flags = GameObjectUtility.GetStaticEditorFlags(
                    r.gameObject);
                GameObjectUtility.SetStaticEditorFlags(r.gameObject,
                    flags | StaticEditorFlags.BatchingStatic);
            }
        }

        static bool Enregistrer(Passe p, ModeleVie modele,
            GameObject go, float x, float z)
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(
                         true))
                if (mf.sharedMesh != null)
                    p.TrisEstimes += mf.sharedMesh.triangles.Length
                        / 3;
            p.Compter(modele.Id);
            p.Poses.Add(new Vector2(x, z));
            return true;
        }

        /// <summary>Lumière douce plafonnée, sans ombre (perf).</summary>
        static void AjouterLumiere(Passe p, Vector3 position,
            Color couleur, float intensite, float portee,
            bool scintille)
        {
            if (p.Lumieres >= p.Budget.LumieresMax) return;
            var go = new GameObject("Vie lumière douce");
            go.transform.SetParent(p.Racine, false);
            go.transform.position = position;
            var lumiere = go.AddComponent<Light>();
            lumiere.type = LightType.Point;
            lumiere.color = couleur;
            lumiere.intensity = intensite;
            lumiere.range = portee;
            lumiere.shadows = LightShadows.None;
            if (scintille)
            {
                var s = go.AddComponent<ScintillementFeuAubelia>();
                s.intensiteBase = intensite;
            }
            p.Lumieres++;
        }

        // ---------- Recettes ----------
        static float Alea(Passe p, float min, float max)
        {
            return Mathf.Lerp(min, max, (float)p.Rng.NextDouble());
        }

        /// <summary>Distance approchée au chemin/place le plus
        /// proche (points mesh + polylignes + ancrages place) :
        /// sert à choisir le côté COUR d'un bâtiment, celui qui
        /// ne donne ni sur la rue ni sur la place.</summary>
        static float DistanceCheminPlace(ContexteScene ctx,
            float x, float z)
        {
            var point = new Vector2(x, z);
            float min = 999f;
            foreach (var pc in ctx.PointsChemin)
            {
                float d = Vector2.Distance(point, pc);
                if (d < min) min = d;
            }
            foreach (var ligne in ctx.PolylignesChemin)
                for (int i = 0; i + 1 < ligne.Length; i++)
                {
                    float d = DistanceSegment(point, ligne[i],
                        ligne[i + 1]);
                    if (d < min) min = d;
                }
            foreach (var e in ctx.Ancrages)
                if (e.EstPlace)
                {
                    float d = Vector2.Distance(point, e.Pos)
                        - e.Rayon;
                    if (d < min) min = d;
                }
            return min;
        }

        /// <summary>Point contre une face de l'AABB bâtiment :
        /// face 0=+X, 1=-X, 2=+Z, 3=-Z ; t le long de la face,
        /// decal = distance à la façade. yaw = face tournée vers
        /// l'extérieur (lanterne/étal), yawParallele = clôture.</summary>
        static void PointFacade(Bounds b, int face, float t,
            float decal, out float x, out float z, out float yaw,
            out float yawParallele)
        {
            float tx = Mathf.Lerp(b.min.x + 0.6f, b.max.x - 0.6f, t);
            float tz = Mathf.Lerp(b.min.z + 0.6f, b.max.z - 0.6f, t);
            switch (face)
            {
                case 0: x = b.max.x + decal; z = tz;
                    yaw = 90f; yawParallele = 0f; break;
                case 1: x = b.min.x - decal; z = tz;
                    yaw = -90f; yawParallele = 0f; break;
                case 2: x = tx; z = b.max.z + decal;
                    yaw = 0f; yawParallele = 90f; break;
                default: x = tx; z = b.min.z - decal;
                    yaw = 180f; yawParallele = 90f; break;
            }
        }

        /// <summary>Faces d'un bâtiment triées côté cour d'abord :
        /// distance au chemin/place décroissante, léger bruit
        /// seedé pour ne pas aligner toutes les cours pareil.</summary>
        static int[] FacesCoteCour(Passe p, ContexteScene ctx,
            Bounds b)
        {
            var scores = new float[4];
            for (int face = 0; face < 4; face++)
            {
                float x, z, yaw, yawP;
                PointFacade(b, face, 0.5f, 2f, out x, out z,
                    out yaw, out yawP);
                scores[face] = DistanceCheminPlace(ctx, x, z)
                    + Alea(p, 0f, 2f);
            }
            var faces = new[] { 0, 1, 2, 3 };
            Array.Sort(faces, (a, c) =>
                scores[c].CompareTo(scores[a]));
            return faces;
        }

        /// <summary>Grappes de cour contre les vrais bâtiments :
        /// 2-4 props groupés contre la façade côté cour (face la
        /// plus loin du chemin/place), essais x8 par grappe
        /// jusqu'à quota, marge bâtiment et distance chemin
        /// réduites pour la cour, refus sur chemin/place/
        /// portail/porte et à &lt;6 m d'un spawn gardés. Gros
        /// prop occasionnel, lanterne de façade, clôture basse
        /// parallèle à la façade. Rues et place libres.</summary>
        static void PoserGrappesCour(Passe p, ContexteScene ctx)
        {
            if (p.Carte.Interieur)
            {
                // Bordures de salles : dispersion près du décor
                // existant (murs/props), arènes exclues par ancrages.
                Disperser(p, ctx, CategorieVie.PropCour,
                    p.Budget.PropsCour, presDecor: true);
                return;
            }
            var batiments = new List<Bounds>();
            foreach (var b in ctx.Batiments)
            {
                // It.3 : grappes de cour seulement sur bâtiments
                // plausibles (emprise 4-25 m, hauteur 2,5-12 m) —
                // ni grand décor retenu, ni tour, ni cabanon.
                float emprise = Mathf.Max(b.size.x, b.size.z);
                if (emprise < 4f || emprise > 25f
                    || b.size.y < 2.5f || b.size.y > 12f)
                    continue;
                if (DansCarte(p, b.center.x, b.center.z, -6f))
                    batiments.Add(b);
            }
            if (batiments.Count == 0) return;
            // Quota de grappes par bâtiment déduit du budget :
            // ville 14 bâtiments -> 3 grappes (~9 props) chacun.
            int quotaGrappes = Mathf.Clamp(Mathf.CeilToInt(
                (p.Budget.PropsCour + p.Budget.PropsGros)
                / (float)batiments.Count / 2.5f), 2, 8);
            int quotaClotures = p.Profil == ProfilVie.Ville
                || p.Profil == ProfilVie.ElementairePrincipale
                ? 2 : 1;
            foreach (var b in batiments)
            {
                if (p.Restant(CategorieVie.PropCour) <= 0
                    && p.Restant(CategorieVie.PropGros) <= 0
                    && p.Restant(CategorieVie.Cloture) <= 0)
                    return;
                int[] faces = FacesCoteCour(p, ctx, b);
                int grappesPosees = 0;
                // Essais x8 : chaque essai change de face/position
                // le long de la façade jusqu'au quota ou épuisement.
                for (int essai = 0;
                     essai < quotaGrappes * 8
                     && grappesPosees < quotaGrappes; essai++)
                {
                    if (p.Restant(CategorieVie.PropCour) <= 0
                        && p.Restant(CategorieVie.PropGros) <= 0)
                        break;
                    // 3 essais sur 4 côté cour (faces 0-1 triées),
                    // le 4e explore les autres faces si cour pleine.
                    int face = essai % 4 != 3
                        ? faces[essai % 2]
                        : faces[2 + essai / 4 % 2];
                    float t = Alea(p, 0.08f, 0.92f);
                    bool grosChoisi =
                        p.Restant(CategorieVie.PropGros) > 0
                        && p.Rng.NextDouble() < 0.16;
                    if (grosChoisi)
                    {
                        var gros = Choisir(p, CategorieVie.PropGros);
                        if (gros == null) continue;
                        p.Essayer(CategorieVie.PropGros);
                        float gx, gz, gyaw, gyawP;
                        PointFacade(b, face, t, Alea(p, 2.2f, 3.4f),
                            out gx, out gz, out gyaw, out gyawP);
                        float solYG;
                        if (Valide(p, ctx, gx, gz,
                                gros.TailleMax / 2f, out solYG,
                                distEntrePoses: 1.2f,
                                distCheminForce: 1.6f,
                                margeBatiment: 0.3f, propCour: true)
                            && Poser(p, gros, gx, solYG, gz,
                                gyaw + Alea(p, -25f, 25f)))
                            grappesPosees++;
                        continue;
                    }
                    float cx, cz, cyaw, cyawP;
                    PointFacade(b, face, t, Alea(p, 1.0f, 2.2f),
                        out cx, out cz, out cyaw, out cyawP);
                    int membres = 2 + p.Rng.Next(3);
                    int posesGrappe = 0;
                    for (int i = 0; i < membres; i++)
                    {
                        if (p.Restant(CategorieVie.PropCour) <= 0)
                            break;
                        var modele = Choisir(p,
                            CategorieVie.PropCour);
                        if (modele == null) break;
                        p.Essayer(CategorieVie.PropCour);
                        float ox = cx + Alea(p, -0.9f, 0.9f);
                        float oz = cz + Alea(p, -0.9f, 0.9f);
                        float solY;
                        if (Valide(p, ctx, ox, oz,
                                modele.TailleMax / 2f, out solY,
                                distEntrePoses: 0.55f,
                                distCheminForce:
                                    DonneesEnvironnementVivant
                                        .DistCheminCour,
                                margeBatiment: 0.15f,
                                propCour: true)
                            && Poser(p, modele, ox, solY, oz,
                                Alea(p, 0f, 360f)))
                            posesGrappe++;
                    }
                    if (posesGrappe > 0) grappesPosees++;
                    // Lanterne de façade côté cour, contre le mur.
                    if (posesGrappe > 0
                        && p.Restant(CategorieVie.Lanterne) > 0
                        && p.Rng.NextDouble() < 0.45)
                    {
                        var lanterne = DonneesEnvironnementVivant
                            .ParId("lanterne_murale");
                        p.Essayer(CategorieVie.Lanterne);
                        float lx, lz, lyaw, lyawP;
                        PointFacade(b, face, t, 0.3f,
                            out lx, out lz, out lyaw, out lyawP);
                        float solY;
                        if (Valide(p, ctx, lx, lz, 0.3f, out solY,
                                distEntrePoses: 0.4f,
                                ignorerBatiments: true,
                                distCheminForce:
                                    DonneesEnvironnementVivant
                                        .DistCheminCour,
                                propCour: true)
                            && Poser(p, lanterne, lx, solY, lz,
                                lyaw, hauteurPose: 2.3f))
                            AjouterLumiere(p,
                                new Vector3(lx, solY + 2.3f, lz),
                                new Color(1f, 0.82f, 0.58f),
                                1.1f, 7f, true);
                    }
                }
                // Clôtures basses de cour, parallèles à la façade
                // côté cour, essais x8 par segment visé.
                int cloturesPosees = 0;
                for (int essai = 0;
                     essai < quotaClotures * 8
                     && cloturesPosees < quotaClotures; essai++)
                {
                    if (p.Restant(CategorieVie.Cloture) <= 0) break;
                    var cloture = Choisir(p, CategorieVie.Cloture);
                    if (cloture == null) break;
                    p.Essayer(CategorieVie.Cloture);
                    float fx, fz, fyaw, fyawP;
                    PointFacade(b, faces[essai % 2],
                        Alea(p, 0.15f, 0.85f), Alea(p, 3.2f, 4.6f),
                        out fx, out fz, out fyaw, out fyawP);
                    float solY;
                    if (Valide(p, ctx, fx, fz,
                            cloture.TailleMax / 2f, out solY,
                            distEntrePoses: 1.9f,
                            distCheminForce:
                                DonneesEnvironnementVivant
                                    .DistCheminCour,
                            margeBatiment: 0.3f, propCour: true)
                        && Poser(p, cloture, fx, solY, fz, fyawP))
                        cloturesPosees++;
                }
            }
        }

        /// <summary>Bordure périmétrique : nature/rochers/clôtures
        /// le long du cadre de la carte, jamais au centre. Ville :
        /// bordure intérieure de forteresse, nature basse seulement.</summary>
        static void PoserBordure(Passe p, ContexteScene ctx)
        {
            var c = p.Carte;
            int cible = p.Profil == ProfilVie.Ville
                ? p.Budget.Nature + p.Budget.Rochers
                : (p.Budget.Nature + p.Budget.Rochers) / 2;
            int essais = cible * 18; // it.2 : x3 candidats
            for (int i = 0; i < essais && cible > 0; i++)
            {
                float x, z, yawTangent;
                if (p.Profil == ProfilVie.Ville)
                {
                    float angle = Alea(p, 0f, Mathf.PI * 2f);
                    float rayon = Alea(p, 0.86f, 0.96f);
                    x = c.CentreX + Mathf.Cos(angle)
                        * c.DemiLargeur * rayon;
                    z = c.CentreZ + Mathf.Sin(angle)
                        * c.DemiProfondeur * rayon;
                    yawTangent = -angle * Mathf.Rad2Deg;
                }
                else
                {
                    int cote = p.Rng.Next(4);
                    float t = Alea(p, -1f, 1f);
                    float marge = Alea(p, 2.5f, 6f);
                    if (cote == 0) { x = c.CentreX + t * c.DemiLargeur;
                        z = c.CentreZ + c.DemiProfondeur - marge;
                        yawTangent = 0f; }
                    else if (cote == 1) { x = c.CentreX + t
                        * c.DemiLargeur;
                        z = c.CentreZ - c.DemiProfondeur + marge;
                        yawTangent = 0f; }
                    else if (cote == 2) { x = c.CentreX
                        + c.DemiLargeur - marge;
                        z = c.CentreZ + t * c.DemiProfondeur;
                        yawTangent = 90f; }
                    else { x = c.CentreX - c.DemiLargeur + marge;
                        z = c.CentreZ + t * c.DemiProfondeur;
                        yawTangent = 90f; }
                }
                // Clôture basse alignée sur la bordure (cours /
                // lisière), sinon nature ou rocher.
                if (p.Restant(CategorieVie.Cloture) > 0
                    && p.Rng.NextDouble() < 0.3)
                {
                    var cloture = Choisir(p, CategorieVie.Cloture);
                    if (cloture != null)
                        p.Essayer(CategorieVie.Cloture);
                    float solY;
                    if (cloture != null && Valide(p, ctx, x, z,
                            cloture.TailleMax / 2f, out solY,
                            distEntrePoses: 1.9f,
                            distCheminForce:
                                DonneesEnvironnementVivant
                                    .DistCheminCour,
                            margeBatiment: 0.3f, propCour: true))
                        if (Poser(p, cloture, x, solY, z, yawTangent))
                            cible--;
                    continue;
                }
                var cat = p.Rng.NextDouble() < 0.72
                    ? CategorieVie.Nature : CategorieVie.Rocher;
                if (p.Restant(cat) <= 0) continue;
                var modele = Choisir(p, cat);
                if (modele != null) p.Essayer(cat);
                float solY2;
                bool basse = modele != null
                    && DonneesEnvironnementVivant
                        .EstNatureBasse(modele.Id);
                if (modele != null && Valide(p, ctx, x, z,
                        modele.TailleMax / 2f, out solY2,
                        distCheminForce: basse
                            ? DistCheminBasse(p) : -1f,
                        natureBasse: basse))
                    if (Poser(p, modele, x, solY2, z,
                            Alea(p, 0f, 360f)))
                        cible--;
            }
        }

        /// <summary>Lisière : dispersion acceptée seulement près
        /// du décor existant (sous-bois, pied d'arbre, bord de
        /// rocher) ou en bordure — les clairières restent vides
        /// par construction, en plus des exclusions monstres.</summary>
        static void PoserLisiere(Passe p, ContexteScene ctx)
        {
            if (p.Carte.Interieur)
            {
                Disperser(p, ctx, CategorieVie.Rocher,
                    p.Restant(CategorieVie.Rocher), presDecor: true);
                Disperser(p, ctx, CategorieVie.Cloture,
                    p.Restant(CategorieVie.Cloture), presDecor: true);
                Disperser(p, ctx, CategorieVie.PropGros,
                    p.Restant(CategorieVie.PropGros), presDecor: true);
                return;
            }
            int cibleNature = p.Restant(CategorieVie.Nature);
            int cibleRocher = p.Restant(CategorieVie.Rocher);
            Disperser(p, ctx, CategorieVie.Nature, cibleNature,
                presDecor: true);
            Disperser(p, ctx, CategorieVie.Rocher, cibleRocher,
                presDecor: true);
            // Props de cour restants (peu de bâtiments ou cours
            // pleines) : campements discrets près du décor,
            // jamais près d'un spawn ni sur chemin/place.
            Disperser(p, ctx, CategorieVie.PropCour,
                p.Restant(CategorieVie.PropCour), presDecor: true);
            Disperser(p, ctx, CategorieVie.Cloture,
                p.Restant(CategorieVie.Cloture), presDecor: true);
            Disperser(p, ctx, CategorieVie.PropGros,
                p.Restant(CategorieVie.PropGros), presDecor: true);
        }

        /// <summary>Candidat en alignement de chemin : point du
        /// ruban/polyligne + décalage perpendiculaire 2,2-5 m
        /// (it.3 ; refus sur chemin et distance 1,6 m nature
        /// basse / 2,8 m autres inchangés en validation).
        /// La nature borde les chemins (vivant, lisible) sans
        /// jamais boucher la circulation ni les clairières.</summary>
        static bool PointAlignementChemin(Passe p,
            ContexteScene ctx, out float x, out float z)
        {
            x = 0f; z = 0f;
            float decal = Alea(p,
                DonneesEnvironnementVivant.AlignCheminMin,
                DonneesEnvironnementVivant.AlignCheminMax);
            if (p.Rng.NextDouble() < 0.5f) decal = -decal;
            if (ctx.PolylignesChemin.Count > 0
                && (ctx.PointsChemin.Count == 0
                    || p.Rng.NextDouble() < 0.5))
            {
                var ligne = ctx.PolylignesChemin[
                    p.Rng.Next(ctx.PolylignesChemin.Count)];
                if (ligne.Length < 2) return false;
                int i = p.Rng.Next(ligne.Length - 1);
                Vector2 a = ligne[i], b = ligne[i + 1];
                Vector2 point = Vector2.Lerp(a, b,
                    (float)p.Rng.NextDouble());
                Vector2 dir = (b - a).normalized;
                Vector2 perp = new Vector2(-dir.y, dir.x);
                x = point.x + perp.x * decal;
                z = point.y + perp.y * decal;
                return true;
            }
            if (ctx.PointsChemin.Count == 0) return false;
            var pc = ctx.PointsChemin[
                p.Rng.Next(ctx.PointsChemin.Count)];
            float angle = Alea(p, 0f, Mathf.PI * 2f);
            x = pc.x + Mathf.Cos(angle) * decal;
            z = pc.y + Mathf.Sin(angle) * decal;
            return true;
        }

        /// <summary>Candidat en bordure de carte (bande 2,5-8 m
        /// à l'intérieur du cadre jouable).</summary>
        static void PointBordureCarte(Passe p, out float x,
            out float z)
        {
            var c = p.Carte;
            int cote = p.Rng.Next(4);
            float t = Alea(p, -1f, 1f);
            float marge = Alea(p, 2.5f, 8f);
            if (cote == 0) { x = c.CentreX + t * c.DemiLargeur;
                z = c.CentreZ + c.DemiProfondeur - marge; }
            else if (cote == 1) { x = c.CentreX + t * c.DemiLargeur;
                z = c.CentreZ - c.DemiProfondeur + marge; }
            else if (cote == 2) { x = c.CentreX + c.DemiLargeur
                - marge; z = c.CentreZ + t * c.DemiProfondeur; }
            else { x = c.CentreX - c.DemiLargeur + marge;
                z = c.CentreZ + t * c.DemiProfondeur; }
        }

        /// <summary>Dispersion acceptée seulement en lisière près
        /// du décor existant, en bordure de carte ou en alignement
        /// de chemin 2,2-5 m (intérieur : près décor/bordure de
        /// salles). Clairères de combat exclues par les ancrages
        /// monstres/boss (rayons réduits nature basse it.3,
        /// centre toujours dégagé visuellement). Essais x6 vs
        /// it.1 (cible x84) ; legerSeulement = complément fin
        /// de passe galets/herbes/fougères, essais réduits.</summary>
        static void Disperser(Passe p, ContexteScene ctx,
            CategorieVie cat, int cible, bool presDecor,
            bool legerSeulement = false, int essaisParCible = 84)
        {
            var c = p.Carte;
            int essais = Mathf.Max(cible * essaisParCible, 240);
            bool prop = cat == CategorieVie.PropCour
                || cat == CategorieVie.PropGros
                || cat == CategorieVie.Cloture;
            for (int i = 0; i < essais && cible > 0; i++)
            {
                if (p.Restant(cat) <= 0) return;
                float x, z;
                double tirage = p.Rng.NextDouble();
                if (presDecor && ctx.Decor.Count > 0
                    && tirage < 0.45)
                {
                    var ancre = ctx.Decor[p.Rng.Next(ctx.Decor.Count)];
                    float angle = Alea(p, 0f, Mathf.PI * 2f);
                    float dist = ancre.Rayon * 0.5f
                        + Alea(p, 0.8f, 4.5f);
                    x = ancre.Pos.x + Mathf.Cos(angle) * dist;
                    z = ancre.Pos.y + Mathf.Sin(angle) * dist;
                }
                else if (!c.Interieur && tirage < 0.8
                    && PointAlignementChemin(p, ctx, out x, out z))
                {
                    // alignement chemin 2,2-5 m (x/z déjà posés)
                }
                else if (tirage < 0.95)
                {
                    PointBordureCarte(p, out x, out z);
                }
                else
                {
                    x = c.CentreX + Alea(p, -c.DemiLargeur,
                                          c.DemiLargeur);
                    z = c.CentreZ + Alea(p, -c.DemiProfondeur,
                                          c.DemiProfondeur);
                }
                var modele = Choisir(p, cat, legerSeulement);
                if (modele == null) continue;
                p.Essayer(cat);
                bool basse = !prop && DonneesEnvironnementVivant
                    .EstNatureBasse(modele.Id);
                float solY;
                if (Valide(p, ctx, x, z,
                        modele.TailleMax / 2f, out solY,
                        distEntrePoses: prop ? 0.8f : -1f,
                        distCheminForce: prop
                            ? DonneesEnvironnementVivant
                                .DistCheminCour
                            : basse
                                ? DistCheminBasse(p)
                                : -1f,
                        margeBatiment: prop ? 0.3f : 0.8f,
                        propCour: prop, natureBasse: basse)
                    && Poser(p, modele, x, solY, z,
                        Alea(p, 0f, 360f)))
                    cible--;
            }
        }

        /// <summary>Cible minimale de posés par profil (it.4,
        /// comptes Play it.3) : forêt >=100 (déclencheur gardé
        /// à 110), falaises >=75 (80), ville >=70 (80, plafond
        /// 110), marais >=70 via principale 120, branches
        /// >=55 (60). Sert à déclencher le complément léger
        /// et au rapport, budgets inchangés.</summary>
        static int CibleMinimale(Passe p)
        {
            switch (p.Profil)
            {
                case ProfilVie.Ville: return 80;
                case ProfilVie.Abords: return 70;
                case ProfilVie.Foret: return 110;
                case ProfilVie.Falaises: return 80;
                case ProfilVie.Crypte: return 50;
                case ProfilVie.MinesEntree: return 50;
                case ProfilVie.Mines: return 40;
                case ProfilVie.ElementairePrincipale: return 120;
                default: return 60; // branche élémentaire
            }
        }

        /// <summary>Complément léger de fin de passe (it.3) :
        /// si la cible minimale n'est pas atteinte ou si les
        /// tris dépassent 65 % du budget avant les comptes,
        /// remplir le budget nature/rochers restant avec les
        /// seuls modèles légers (galets/herbes/fougères ; en
        /// biome sec galets seuls, en intérieur galets seuls).
        /// Mêmes exclusions (rayons nature basse, chemin
        /// 1,6 m ou 1,2 m relâché it.4), essais réduits pour
        /// ne pas doubler le temps de batch sur les cartes
        /// encore bloquées (x60 cartes relâchées it.4).
        /// Budgets tris inchangés, plafond ville gardé.</summary>
        static void PoserComplementLeger(Passe p,
            ContexteScene ctx)
        {
            if (p.Profil == ProfilVie.Ville
                && p.Poses.Count
                    >= DonneesEnvironnementVivant.PlafondVille)
                return;
            bool trisPres = p.TrisEstimes
                > p.Budget.TrisMaxEstimes * 0.65f;
            if (p.Poses.Count >= CibleMinimale(p) && !trisPres)
                return;
            if (p.Restant(CategorieVie.Nature) > 0)
                Disperser(p, ctx, CategorieVie.Nature,
                    p.Restant(CategorieVie.Nature),
                    presDecor: true, legerSeulement: true,
                    essaisParCible: RelacheNatureBasse(p)
                        ? 60 : 36);
            if (p.Restant(CategorieVie.Rocher) > 0)
                Disperser(p, ctx, CategorieVie.Rocher,
                    p.Restant(CategorieVie.Rocher),
                    presDecor: true, legerSeulement: true,
                    essaisParCible: RelacheNatureBasse(p)
                        ? 60 : 36);
        }

        /// <summary>Rives : grille de sondage, points de terre à
        /// 4 m d'un point d'eau = roseaux/galets/souches. Aucun
        /// poisson/grenouille (aucun modèle réel, nommé).</summary>
        static void PoserRives(Passe p, ContexteScene ctx)
        {
            if (p.Carte.Interieur
                || p.Profil == ProfilVie.Ville) return;
            var c = p.Carte;
            int cible = Mathf.Min(26,
                p.Restant(CategorieVie.Nature)
                + p.Restant(CategorieVie.Rocher));
            if (cible <= 0) return;
            var pointsEau = new List<Vector2>();
            for (float x = c.CentreX - c.DemiLargeur; x <= c.CentreX
                     + c.DemiLargeur; x += 6f)
                for (float z = c.CentreZ - c.DemiProfondeur;
                     z <= c.CentreZ + c.DemiProfondeur; z += 6f)
                    // It.4 : point d'eau au niveau réel seulement
                    // (avant : le terrain nommé rivière/marais/lac
                    // faisait de toute la grille des « points
                    // d'eau », roseaux posés n'importe où).
                    if (PointEauReel(x, z))
                        pointsEau.Add(new Vector2(x, z));
            if (pointsEau.Count == 0) return;
            int essais = cible * 30; // it.2 : x3 candidats
            for (int i = 0; i < essais && cible > 0; i++)
            {
                var eau = pointsEau[p.Rng.Next(pointsEau.Count)];
                float angle = Alea(p, 0f, Mathf.PI * 2f);
                float dist = Alea(p, 3.5f, 6.5f);
                float x = eau.x + Mathf.Cos(angle) * dist;
                float z = eau.y + Mathf.Sin(angle) * dist;
                // Biome sec : pas de roseaux verts, galets/
                // rochers/souches seulement sur les rives.
                var modele = p.Rng.NextDouble() < 0.6
                        && !DonneesEnvironnementVivant
                            .ThemeSec(p.Carte.Theme)
                    ? DonneesEnvironnementVivant.ParId("roseaux")
                    : Choisir(p, CategorieVie.Rocher);
                if (modele == null
                    || p.Restant(modele.Categorie) <= 0) continue;
                p.Essayer(modele.Categorie);
                bool basse = DonneesEnvironnementVivant
                    .EstNatureBasse(modele.Id);
                float solY;
                if (Valide(p, ctx, x, z, modele.TailleMax / 2f,
                        out solY, rive: true,
                        distCheminForce: basse
                            ? DistCheminBasse(p) : -1f,
                        natureBasse: basse))
                    if (Poser(p, modele, x, solY, z,
                            Alea(p, 0f, 360f)))
                        cible--;
            }
        }

        /// <summary>Feu de camp : anneau de galets + souches
        /// sièges + flammes/fumée existantes + lumière scintillante,
        /// cherché en anneau 10-15 m autour d'un spawn (hors
        /// exclusions). Point de vie lisible en caméra basse.</summary>
        static void PoserFeuxCamp(Passe p, ContexteScene ctx)
        {
            for (int feu = 0; feu < p.Budget.FeuxCamp; feu++)
            {
                if (ctx.Spawns.Count == 0) return;
                var spawn = ctx.Spawns[feu % ctx.Spawns.Count];
                bool pose = false;
                for (int essai = 0; essai < 120 && !pose; essai++)
                {
                    p.Essayer(CategorieVie.Particules);
                    float angle = Alea(p, 0f, Mathf.PI * 2f);
                    float dist = Alea(p, 10f, 15f);
                    float cx = spawn.x + Mathf.Cos(angle) * dist;
                    float cz = spawn.z + Mathf.Sin(angle) * dist;
                    float solY;
                    if (!Valide(p, ctx, cx, cz, 1.6f, out solY))
                        continue;
                    var galet = DonneesEnvironnementVivant
                        .ParId("galet");
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i / 7f * Mathf.PI * 2f;
                        Poser(p, galet, cx + Mathf.Cos(a) * 0.75f,
                              solY, cz + Mathf.Sin(a) * 0.75f,
                              Alea(p, 0f, 360f), 0.42f);
                    }
                    var souche = DonneesEnvironnementVivant
                        .ParId("souche");
                    Poser(p, souche, cx + 1.5f, solY, cz + 0.4f,
                          Alea(p, 0f, 360f), 0.7f);
                    Poser(p, souche, cx - 1.4f, solY, cz - 0.6f,
                          Alea(p, 0f, 360f), 0.65f);
                    var flammes = DonneesEnvironnementVivant
                        .ParId("feu_camp");
                    Poser(p, flammes, cx, solY, cz, 0f, 0.85f);
                    var fumee = DonneesEnvironnementVivant
                        .ParId("fumee_camp");
                    Poser(p, fumee, cx, solY + 0.5f, cz, 0f, 0.7f);
                    AjouterLumiere(p,
                        new Vector3(cx, solY + 0.8f, cz),
                        new Color(1f, 0.72f, 0.45f), 1.8f, 9f, true);
                    pose = true;
                }
                if (!pose) p.Rejeter("feu de camp sans emplacement");
            }
        }

        /// <summary>Particules d'ambiance selon biome, ancrées
        /// près du décor/bordures (jamais centre de clairière) :
        /// lucioles forêt/marais/crypte, pollen jour, brume au sol
        /// Falaises/marais/crypte, bougies Crypte/Mines.</summary>
        static void PoserParticulesAmbiance(Passe p,
            ContexteScene ctx)
        {
            var ids = new List<string>();
            switch (p.Profil)
            {
                case ProfilVie.Ville:
                    ids.Add("pollen"); break;
                case ProfilVie.Crypte:
                    ids.AddRange(new[] { "bougies", "lucioles",
                        "brume_sol", "bougies" }); break;
                case ProfilVie.MinesEntree:
                case ProfilVie.Mines:
                    ids.AddRange(new[] { "bougies", "pollen" });
                    break;
                case ProfilVie.Falaises:
                    ids.AddRange(new[] { "brume_sol", "pollen",
                        "lucioles" }); break;
                default:
                    if (p.Carte.Theme == ThemeDecor.Marais)
                        ids.AddRange(new[] { "lucioles", "brume_sol",
                            "pollen" });
                    else if (p.Carte.Theme == ThemeDecor.Givre)
                        // V11 : pas de pollen sur la neige — brume
                        // au sol seulement (poudreuse/brouillard
                        // de givre).
                        ids.AddRange(new[] { "brume_sol",
                            "brume_sol" });
                    else if (DonneesEnvironnementVivant.ThemeSec(
                                 p.Carte.Theme))
                        ids.AddRange(new[] { "pollen", "pollen" });
                    else
                        ids.AddRange(new[] { "lucioles", "pollen",
                            "pollen" });
                    break;
            }
            int posees = 0;
            foreach (string id in ids)
            {
                if (posees >= p.Budget.Particules) break;
                var modele = DonneesEnvironnementVivant.ParId(id);
                if (modele == null || !MilieuOk(p, modele)) continue;
                for (int essai = 0; essai < 80; essai++)
                {
                    float x, z;
                    if (ctx.Decor.Count > 0)
                    {
                        var ancre = ctx.Decor[
                            p.Rng.Next(ctx.Decor.Count)];
                        float angle = Alea(p, 0f, Mathf.PI * 2f);
                        float dist = ancre.Rayon + Alea(p, 1f, 5f);
                        x = ancre.Pos.x + Mathf.Cos(angle) * dist;
                        z = ancre.Pos.y + Mathf.Sin(angle) * dist;
                    }
                    else
                    {
                        x = p.Carte.CentreX + Alea(p,
                            -p.Carte.DemiLargeur, p.Carte.DemiLargeur);
                        z = p.Carte.CentreZ + Alea(p,
                            -p.Carte.DemiProfondeur,
                            p.Carte.DemiProfondeur);
                    }
                    p.Essayer(CategorieVie.Particules);
                    float solY;
                    if (!Valide(p, ctx, x, z, 1.2f, out solY,
                            distEntrePoses: 6f))
                        continue;
                    float hauteur = id == "lucioles" ? 1.1f
                        : id == "pollen" ? 1.4f
                        : id == "bougies" ? 0.15f : 0.25f;
                    if (Poser(p, modele, x, solY, z, 0f, 1f,
                            hauteurPose: hauteur))
                    {
                        posees++;
                        if (id == "bougies")
                            AjouterLumiere(p,
                                new Vector3(x, solY + 0.5f, z),
                                new Color(1f, 0.8f, 0.55f),
                                0.9f, 6f, true);
                    }
                    break;
                }
            }
        }
    }
}
