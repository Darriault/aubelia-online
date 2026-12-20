// Aubelia Online — Blueprint lot D, audits (2026-12-17) :
// ancrage (volants/enfoncés/penchés/dynamiques/défilés/
// récoltes/territoires/effets/LOD) et RTX 3050 (<= 420 draws
// scène avant culling, modèle d'estimation du pilote Z1 v11 :
// batching par matériau en chunks de 64000 sommets, instancing
// par tranches de 1023 sauf SRP Batcher, terrain en plancher
// par couche + arbres/détails, ombre borne haute x cascades).
// Estimation statique éditeur seulement : le verdict fps se
// fait au Profiler en Play sur le PC de Dave.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T3;
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotD
    {
        // Sol d'audit : terrain (T4) ou plancher d'étage le plus
        // proche sous l'objet (Mines, étages à -14 m).
        static float SolAudit(float x, float z, float yObjet)
        {
            if (!_scene.EstMines) return Sol(x, z);
            float meilleur = 0f;
            float ecart = float.MaxValue;
            for (int pos = 1; pos <= 10; pos++)
            {
                float y = (pos - 1) * DonneesMinesT3.PasVertical;
                float e = Mathf.Abs(yObjet - y);
                if (e < ecart) { ecart = e; meilleur = y; }
            }
            return meilleur;
        }

        static void AuditAncrage(SceneLotD scene)
        {
            _scene = scene;
            _zone = scene.EstMines
                ? null : DonneesMondeT4.ParId(scene.Id);
            if (!OuvrirScene(scene)) return;
            _terrain = scene.EstMines
                ? null : Object.FindFirstObjectByType<Terrain>();
            var racine = TrouverRacineLotD(scene);
            var lignes = new List<string>();

            int total = 0, volants = 0, enfonces = 0, penches = 0,
                dynamiques = 0, dalles = 0, empreintes = 0;
            if (racine != null)
                foreach (Transform groupe in racine.transform)
                    foreach (Transform t in groupe)
                    {
                        var go = t.gameObject;
                        // Sous-groupes (récolte/défilé) : auditer
                        // leurs enfants posés, pas l'empreinte du
                        // groupe entier.
                        var cibles = new List<Transform>();
                        if (go.name.StartsWith("Récolte visible ") ||
                            go.name.StartsWith("Défilé rocheux — "))
                        {
                            foreach (Transform enfant in t)
                                cibles.Add(enfant);
                        }
                        else cibles.Add(t);
                        foreach (var cible in cibles)
                        {
                            var b = BoundsDe(cible.gameObject);
                            if (b.size == Vector3.one &&
                                cible.GetComponentInChildren<Renderer>(
                                    true) == null) continue;
                            total++;
                            float solHaut = SolAudit(b.center.x,
                                b.center.z, b.min.y);
                            float solBas = solHaut;
                            if (!scene.EstMines)
                                foreach (float cx in new[]
                                         { b.min.x, b.max.x })
                                    foreach (float cz in new[]
                                             { b.min.z, b.max.z })
                                    {
                                        solHaut = Mathf.Max(solHaut,
                                            Sol(cx, cz));
                                        solBas = Mathf.Min(solBas,
                                            Sol(cx, cz));
                                    }
                            float ecart = b.min.y - solHaut;
                            bool dalle =
                                cible.name.Contains("_Block_") ||
                                cible.name.Contains("_Square_") ||
                                cible.name.Contains("_Tile_");
                            float empreinte = Mathf.Max(b.size.x,
                                                        b.size.z);
                            bool tropLarge = empreinte > 6.5f &&
                                !cible.name.Contains("Mountain_L");
                            if (dalle) dalles++;
                            if (tropLarge) empreintes++;
                            float haut = Vector3.Dot(cible.up,
                                                     Vector3.up);
                            if (Mathf.Abs(haut) < 0.05f) haut = 1f;
                            bool dyn = cible.GetComponentInChildren<
                                Rigidbody>(true) != null;
                            if (ecart > 0.12f) volants++;
                            if (b.max.y < solBas + 0.05f) enfonces++;
                            if (haut < 0.85f) penches++;
                            if (dyn) dynamiques++;
                            if (ecart > 0.12f || dalle || tropLarge ||
                                b.max.y < solBas + 0.05f ||
                                haut < 0.85f || dyn)
                                lignes.Add(cible.name + " écartSol=" +
                                    ecart.ToString("0.00") +
                                    "m haut=" +
                                    haut.ToString("0.00") +
                                    (dyn ? " DYNAMIQUE" : "") +
                                    (dalle ? " DALLE-INTERDITE" : "") +
                                    " empreinte=" +
                                    empreinte.ToString("0.0") +
                                    "m pos=" + cible.position);
                        }
                    }
            else
                lignes.Add("RACINE LOT D ABSENTE (lancer " +
                           scene.Scene + " (appliquer))");

            // Effets : interdits actifs + non classés hors liste
            // blanche nommée (aucun effet de sort en décor).
            string[] effetsAutorises =
            {
                "RisingSteam", "PressurisedSteam", "Vapeur",
                "TinyFlames", "MediumFlames", "Brasero",
                "SmokeEffect", "GroundFog", "FireFlies",
                "DustMotesEffect", "Candles", "Vie ",
                "Fontaine", "Eclaboussure", "Poudreuse",
                "Motes", "Feu de camp", "Feu du palier",
                "feu_camp", "fumee_camp", "brume_sol", "pollen",
                "lucioles", "bougies", "Lanterne",
            };
            int effetsInterdits = 0, effetsNonClasses = 0;
            var effetsComptes = new HashSet<int>();
            foreach (var pr in Object.FindObjectsByType<
                         ParticleSystemRenderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!pr.enabled ||
                    !pr.gameObject.activeInHierarchy) continue;
                string nom = pr.gameObject.name;
                if (EstEffetSortInterdit(nom))
                {
                    if (effetsComptes.Add(
                            pr.gameObject.GetInstanceID()))
                    {
                        effetsInterdits++;
                        lignes.Add("EFFET-INTERDIT " + nom +
                            " pos=" + pr.transform.position);
                    }
                    continue;
                }
                bool autorise = false;
                foreach (string ok in effetsAutorises)
                    if (nom.Contains(ok)) { autorise = true; break; }
                if (!autorise)
                {
                    effetsNonClasses++;
                    if (effetsNonClasses <= 30)
                        lignes.Add("EFFET-NON-CLASSE " + nom +
                            " pos=" + pr.transform.position);
                }
            }
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!r.enabled ||
                    !r.gameObject.activeInHierarchy) continue;
                if (EstEffetSortInterdit(r.gameObject.name) &&
                    effetsComptes.Add(r.gameObject.GetInstanceID()))
                {
                    effetsInterdits++;
                    lignes.Add("EFFET-INTERDIT " +
                        r.gameObject.name + " pos=" +
                        r.transform.position);
                }
            }

            int batimentsDynamiques = 0;
            foreach (var rb in Object.FindObjectsByType<Rigidbody>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (!rb.isKinematic && EstBatimentLotD(rb.transform))
                {
                    batimentsDynamiques++;
                    lignes.Add("BATIMENT-DYNAMIQUE " +
                        rb.gameObject.name + " pos=" +
                        rb.transform.position);
                }

            int horizonColliders = 0, lumieresOmbre = 0;
            foreach (var c in Object.FindObjectsByType<Collider>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!c.enabled || c.isTrigger) continue;
                for (var x = c.transform; x != null; x = x.parent)
                    if (x.name.Contains("Mountain_L"))
                    { horizonColliders++; break; }
            }
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (l.type != LightType.Directional &&
                    l.shadows != LightShadows.None &&
                    !SousDave(l.transform))
                {
                    lumieresOmbre++;
                    lignes.Add("LUMIERE-LOCALE-AVEC-OMBRES " +
                        l.gameObject.name +
                        (l.gameObject.activeInHierarchy
                            ? "" : " (inactive)"));
                }

            // Défilés, récoltes, anciens portails, rubans.
            int defiles = 0, rochesDefile = 0, defileBlocsPlats = 0,
                recoltesVisibles = 0, anciensPortailsActifs = 0,
                rubansActifs = 0;
            if (racine != null)
                foreach (var t in racine.GetComponentsInChildren<
                             Transform>(true))
                {
                    if (t.name.StartsWith("Défilé rocheux — "))
                    {
                        defiles++;
                        int rochesIci = 0;
                        foreach (var enfant in t
                                     .GetComponentsInChildren<
                                         Transform>(true))
                            if (enfant.name.StartsWith(
                                    "Roche défilé "))
                                rochesIci++;
                        int attendues = scene.EstMines ? 6 : 22;
                        if (rochesIci < attendues - 4)
                            lignes.Add("DEFILE-ROCHES-MANQUANTES " +
                                t.name + " : " + rochesIci + "/" +
                                attendues + " roche(s) présente(s)");
                    }
                    if (t.name.StartsWith("Roche défilé "))
                    {
                        rochesDefile++;
                        if (t.name.Contains("_Flat_") ||
                            t.name.Contains("Stonehenge") ||
                            t.name.Contains("cliff_"))
                            defileBlocsPlats++;
                    }
                    if (t.name.StartsWith("Récolte visible "))
                        recoltesVisibles++;
                }
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (!t.gameObject.activeInHierarchy) continue;
                if (t.name.Contains("(piliers pierre + linteau"))
                    anciensPortailsActifs++;
                if (!scene.EstMines &&
                    (t.name.Contains("(chemin_terre)") ||
                     t.name.Contains("(bord fondu)")))
                    rubansActifs++;
            }

            // Attendus depuis les données.
            int defilesAttendus = 0, recoltesAttendues = 0,
                triggersAttendus = 0;
            if (scene.EstMines)
                foreach (var etage in DonneesMinesT3.GenererTranche(
                             scene.Tranche))
                    foreach (var a in etage.Ancrages)
                    {
                        if (a.Type == TypeAncrage.Portail)
                        {
                            triggersAttendus++;
                            if (!a.Nom.StartsWith(
                                    "portail_ascenseur"))
                                defilesAttendus++;
                        }
                        if (a.Nom.StartsWith("poi_filon_") ||
                            (a.Nom.StartsWith("poi_") &&
                             a.Nom.Contains(
                                 DonneesMinesT3.Cristaux[
                                     etage.PalierCristal - 1])))
                            recoltesAttendues++;
                    }
            else
                foreach (var a in _zone.Ancrages)
                {
                    if (a.Type == TypeAncrage.Portail)
                    { defilesAttendus++; triggersAttendus++; }
                    if (a.Nom.StartsWith("poi_recolte_"))
                        recoltesAttendues++;
                }
            if (defiles < defilesAttendus)
                lignes.Add("DEFILE-ROCHEUX-MANQUANT " + defiles +
                    "/" + defilesAttendus);
            if (recoltesVisibles < recoltesAttendues)
                lignes.Add("RECOLTE-INVISIBLE " +
                    recoltesVisibles + "/" + recoltesAttendues);
            if (defileBlocsPlats > 0)
                lignes.Add("DEFILE-BLOCS-PLATS " +
                    defileBlocsPlats + " (attendu 0)");
            if (anciensPortailsActifs > 0)
                lignes.Add("ANCIEN-PORTAIL-ACTIF " +
                    anciensPortailsActifs + " (attendu 0)");
            if (rubansActifs > 0)
                lignes.Add("RUBAN-CHEMIN-VISIBLE " + rubansActifs +
                    " (attendu 0 si alphamap appliquée)");

            // Triggers de défilé armés.
            int triggers = 0;
            var ancragesScene = AncragesScene();
            if (scene.EstMines)
                foreach (var etage in DonneesMinesT3.GenererTranche(
                             scene.Tranche))
                    foreach (var a in etage.Ancrages)
                    {
                        if (a.Type != TypeAncrage.Portail) continue;
                        PointAncrageMonde sceneA;
                        if (!ancragesScene.TryGetValue(
                                a.Nom, out sceneA))
                        {
                            lignes.Add("TRIGGER-ABSENT " + a.Nom +
                                " (ancrage absent de la scène)");
                            continue;
                        }
                        var col = sceneA.GetComponent<BoxCollider>();
                        var transition = sceneA
                            .GetComponent<TransitionEtageT3>();
                        if (sceneA.gameObject.activeInHierarchy &&
                            col != null && col.enabled &&
                            col.isTrigger && transition != null &&
                            transition.enabled)
                            triggers++;
                        else
                            lignes.Add("TRIGGER-DEFILE-ABSENT " +
                                a.Nom);
                    }
            else
                foreach (var a in Object.FindObjectsByType<
                             PointAncrageMonde>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
                {
                    if (a.ZoneId != _zone.ZoneId ||
                        a.Type != TypeAncrage.Portail) continue;
                    var col = a.GetComponent<BoxCollider>();
                    var transition =
                        a.GetComponent<TransitionZoneT4>();
                    if (a.gameObject.activeInHierarchy &&
                        col != null && col.enabled && col.isTrigger &&
                        col.size.x >= 7f && col.size.z >= 6f &&
                        transition != null && transition.enabled &&
                        transition.zoneCible == a.ZoneCible)
                        triggers++;
                    else
                        lignes.Add("TRIGGER-DEFILE-ABSENT " + a.Nom +
                            " -> " + a.ZoneCible);
                }
            if (triggers > triggersAttendus)
                lignes.Add("TRIGGERS-EN-TROP " + triggers + "/" +
                    triggersAttendus + " (doublon d'ancrage ?)");

            // Territoires : une espèce par pack, hors chemin/
            // place, espacés (positions de scène).
            string bilanTerritoires;
            if (scene.EstMines)
            {
                int packs = 0;
                float minDist = float.MaxValue;
                foreach (var etage in DonneesMinesT3.GenererTranche(
                             scene.Tranche))
                {
                    var positions = new List<Vector2>();
                    foreach (var a in etage.Ancrages)
                        if (a.Type == TypeAncrage.Monstre)
                        {
                            packs++;
                            positions.Add(new Vector2(
                                a.Position.x, a.Position.z));
                        }
                    for (int i = 0; i < positions.Count; i++)
                        for (int j = i + 1; j < positions.Count; j++)
                            minDist = Mathf.Min(minDist,
                                Vector2.Distance(positions[i],
                                                 positions[j]));
                }
                bilanTerritoires = packs + " pack(s) Mines " +
                    "(une famille par pack, salles séparées, " +
                    "distance min intra-étage " +
                    (minDist == float.MaxValue
                        ? "n/a" : minDist.ToString("0.0") + " m") +
                    ", paliers sûrs et arènes boss sans pack)";
                if (minDist < 18f)
                    lignes.Add("PACKS-MINES-TROP-PROCHES min=" +
                        minDist.ToString("0.0") + " m (< 18)");
            }
            else
            {
                int packs = 0, packsSurChemin = 0;
                float minDist = float.MaxValue;
                var positions = new List<Vector2>();
                var especes = new List<string>();
                foreach (var a in _zone.Ancrages)
                {
                    if (a.Type != TypeAncrage.Monstre) continue;
                    packs++;
                    especes.Add(a.Nom + "=" + Espece(a.Note));
                    PointAncrageMonde sceneA;
                    var pos = ancragesScene.TryGetValue(
                            a.Nom, out sceneA)
                        ? new Vector2(
                            sceneA.transform.position.x,
                            sceneA.transform.position.z)
                        : new Vector2(a.Position.x, a.Position.z);
                    positions.Add(pos);
                    if (DistanceChemins(pos) < 7f ||
                        DansPlace(pos, 2f))
                    {
                        packsSurChemin++;
                        lignes.Add("PACK-SUR-CHEMIN/PLACE " +
                            a.Nom + " (" + Espece(a.Note) +
                            ") chemin=" +
                            DistanceChemins(pos).ToString("0.0") +
                            " m pos=" + pos);
                    }
                }
                for (int i = 0; i < positions.Count; i++)
                    for (int j = i + 1; j < positions.Count; j++)
                        minDist = Mathf.Min(minDist,
                            Vector2.Distance(positions[i],
                                             positions[j]));
                bilanTerritoires = packs + " pack(s) une espèce (" +
                    string.Join(", ", especes) +
                    "), distance min " +
                    (minDist == float.MaxValue
                        ? "n/a" : minDist.ToString("0.0") + " m") +
                    ", " + packsSurChemin +
                    " sur chemin/place (attendu 0)";
            }

            // LOD pop-in + caméras.
            int lodGroupes = 0, lodCullTropTot = 0, lodDave = 0;
            float seuilCullMax = 0f;
            foreach (var groupe in Object.FindObjectsByType<LODGroup>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                var lods = groupe.GetLODs();
                if (lods.Length == 0) continue;
                if (SousDave(groupe.transform))
                { lodDave++; continue; }
                lodGroupes++;
                float seuil = lods[lods.Length - 1]
                    .screenRelativeTransitionHeight;
                seuilCullMax = Mathf.Max(seuilCullMax, seuil);
                if (seuil > 0.004f)
                {
                    lodCullTropTot++;
                    lignes.Add("LOD-CULL-TROP-TOT " + groupe.name +
                        " racine=" + groupe.transform.root.name +
                        " seuil=" +
                        (seuil * 100f).ToString("0.00") + " %");
                }
            }
            foreach (var cam in Object.FindObjectsByType<Camera>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (!SousDave(cam.transform) &&
                    (cam.useOcclusionCulling ||
                     cam.farClipPlane < 450f))
                    lignes.Add("CAMERA-AFFICHAGE " + cam.name +
                        " far=" + cam.farClipPlane.ToString("0") +
                        " occlusion=" + cam.useOcclusionCulling);

            string rapport = "[Blueprint Lot D audit ancrage] " +
                scene.Scene + " : " + total + " objet(s) lot D, " +
                volants + " volant(s) (>0,12 m), " + enfonces +
                " enfoncé(s), " + dalles + " dalle(s) interdite(s), " +
                empreintes + " empreinte(s) >6,5 m, " + penches +
                " penché(s), " + dynamiques + " dynamique(s), " +
                effetsInterdits + " effet(s) de sort interdit(s), " +
                effetsNonClasses + " effet(s) non classé(s), " +
                batimentsDynamiques + " bâtiment(s) dynamique(s), " +
                horizonColliders + " collider(s) horizon " +
                "Mountain_L, " + lumieresOmbre +
                " lumière(s) locale(s) avec ombres, " +
                recoltesVisibles + "/" + recoltesAttendues +
                " récolte(s) visible(s), " + defiles + "/" +
                defilesAttendus + " défilé(s) rocheux (" +
                rochesDefile + " roche(s), " + defileBlocsPlats +
                " bloc(s) plat(s)), " + anciensPortailsActifs +
                " ancien(s) portail(s) actif(s), " + rubansActifs +
                " ruban(s) chemin visible(s), " + triggers + "/" +
                triggersAttendus + " trigger(s) armé(s), " +
                lodGroupes + " LODGroup seuil cull max " +
                (seuilCullMax * 100f).ToString("0.00") +
                " % écran (" + lodCullTropTot + " cull trop tôt, " +
                lodDave + " Dave* exclu(s)). Territoires : " +
                bilanTerritoires + "." +
                (lignes.Count > 0
                    ? "\n" + string.Join("\n", lignes) : "");
            Debug.Log(rapport);
            string dossier = "Assets/Aubelia/Blueprint/Rapports";
            Directory.CreateDirectory(dossier);
            string chemin = dossier + "/audit-ancrage-lotd-" +
                scene.Scene + ".txt";
            File.WriteAllText(chemin, rapport);
            AssetDatabase.Refresh();
            Debug.Log("[Blueprint Lot D] Rapport écrit : " + chemin);
        }

        // ------------------------------------------------ audit RTX
        const int PlafondDrawsScene = 420;
        const int InstancesParDraw = 1023;

        sealed class StatsRacineLotD
        {
            public string Nom;
            public int Renderers;
            public int LanceursOmbre;
            public int SlotsBruts;
            public long Triangles;
            public long TrianglesOmbre;
            public double DrawsScene;
            public double DrawsOmbre;
        }

        static void AuditRtx(SceneLotD scene)
        {
            _scene = scene;
            _zone = scene.EstMines
                ? null : DonneesMondeT4.ParId(scene.Id);
            if (!OuvrirScene(scene)) return;
            var sceneUnity = EditorSceneManager.GetActiveScene();
            var urp = GraphicsSettings.currentRenderPipeline
                as UniversalRenderPipelineAsset;
            bool srpBatcher = urp != null && urp.useSRPBatcher;
            int cascades = urp != null
                ? Mathf.Max(1, urp.shadowCascadeCount) : 1;

            var lodZero = new HashSet<Renderer>();
            var lodSecondaires = new HashSet<Renderer>();
            foreach (var groupe in Object
                         .FindObjectsByType<LODGroup>(
                             FindObjectsSortMode.None))
            {
                var lods = groupe.GetLODs();
                for (int i = 0; i < lods.Length; i++)
                    foreach (var r in lods[i].renderers)
                        if (r != null)
                            (i == 0 ? lodZero : lodSecondaires).Add(r);
            }
            lodSecondaires.ExceptWith(lodZero);

            int renderers = 0, lanceursOmbre = 0, batching = 0;
            int slotsBruts = 0, slotsBatch = 0, slotsInst = 0;
            int slotsIndiv = 0, slotsSansMateriau = 0,
                slotsInstSrp = 0;
            long triangles = 0, trianglesOmbre = 0;
            var materiaux = new HashSet<Material>();
            int materiauxInstancing = 0;
            var groupesScene =
                new Dictionary<string, List<StatsRacineLotD>>();
            var groupesOmbre =
                new Dictionary<string, List<StatsRacineLotD>>();
            var racines = new Dictionary<int, StatsRacineLotD>();
            var repetitionsIndiv = new Dictionary<string, int>();
            var sommetsBatch = new Dictionary<string, long>();

            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsSortMode.None))
            {
                if (!r.gameObject.activeInHierarchy || !r.enabled
                    || r.forceRenderingOff
                    || lodSecondaires.Contains(r))
                    continue;
                renderers++;
                var racineGo = r.transform.root.gameObject;
                StatsRacineLotD stats;
                if (!racines.TryGetValue(racineGo.GetInstanceID(),
                        out stats))
                {
                    stats = new StatsRacineLotD
                        { Nom = racineGo.name };
                    racines.Add(racineGo.GetInstanceID(), stats);
                }
                stats.Renderers++;
                bool projette = r.shadowCastingMode
                    != ShadowCastingMode.Off;
                bool dessineScene = r.shadowCastingMode
                    != ShadowCastingMode.ShadowsOnly;
                if (projette)
                {
                    lanceursOmbre++;
                    stats.LanceursOmbre++;
                }
                var mf = r as MeshRenderer != null
                    ? r.GetComponent<MeshFilter>() : null;
                Mesh mesh = mf != null ? mf.sharedMesh : null;
                var smr = r as SkinnedMeshRenderer;
                if (mesh == null && smr != null)
                    mesh = smr.sharedMesh;
                bool meshFixe = r is MeshRenderer && mf != null
                    && mf.sharedMesh != null;
                if (meshFixe) mesh = mf.sharedMesh;
                long trisRenderer = 0;
                if (mesh != null)
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        if (mesh.GetTopology(i)
                            == MeshTopology.Triangles)
                            trisRenderer += (long)mesh
                                .GetIndexCount(i) / 3;
                if (dessineScene)
                {
                    triangles += trisRenderer;
                    stats.Triangles += trisRenderer;
                }
                if (projette)
                {
                    trianglesOmbre += trisRenderer;
                    stats.TrianglesOmbre += trisRenderer;
                }
                var flags = GameObjectUtility.GetStaticEditorFlags(
                    r.gameObject);
                bool statique = (flags
                    & StaticEditorFlags.BatchingStatic) != 0;
                if (statique) batching++;
                bool batchable = statique && meshFixe
                    && !r.HasPropertyBlock();
                var mats = r.sharedMaterials;
                int nbSlots = Mathf.Max(1, mats.Length);
                if (mesh != null)
                    nbSlots = Mathf.Max(nbSlots, mesh.subMeshCount);
                if (dessineScene)
                {
                    slotsBruts += nbSlots;
                    stats.SlotsBruts += nbSlots;
                }
                for (int slot = 0; slot < nbSlots; slot++)
                {
                    Material mat = mats.Length > 0
                        ? mats[Mathf.Min(slot, mats.Length - 1)]
                        : null;
                    if (mat == null) slotsSansMateriau++;
                    else if (materiaux.Add(mat)
                             && mat.enableInstancing)
                        materiauxInstancing++;
                    string cle;
                    if (batchable && mat != null)
                    {
                        cle = "B:" + mat.GetInstanceID() + ":"
                            + r.lightmapIndex;
                        if (dessineScene) slotsBatch++;
                        long sommets;
                        sommetsBatch.TryGetValue(cle, out sommets);
                        sommetsBatch[cle] = sommets
                            + mesh.vertexCount;
                    }
                    else if (meshFixe && mat != null
                             && mat.enableInstancing
                             && !r.HasPropertyBlock() && !srpBatcher)
                    {
                        cle = "I:" + mesh.GetInstanceID() + ":"
                            + mat.GetInstanceID() + ":" + slot;
                        if (dessineScene) slotsInst++;
                    }
                    else if (meshFixe && mat != null
                             && mat.enableInstancing
                             && !r.HasPropertyBlock() && srpBatcher)
                    {
                        cle = "U:" + r.GetInstanceID() + ":" + slot;
                        if (dessineScene)
                        { slotsIndiv++; slotsInstSrp++; }
                    }
                    else
                    {
                        cle = "U:" + r.GetInstanceID() + ":" + slot;
                        if (dessineScene) slotsIndiv++;
                        if (meshFixe && mat != null
                            && !mat.enableInstancing)
                        {
                            string cleRep = mesh.GetInstanceID()
                                + ":" + mat.GetInstanceID()
                                + ":" + slot;
                            int n;
                            repetitionsIndiv.TryGetValue(cleRep,
                                out n);
                            repetitionsIndiv[cleRep] = n + 1;
                        }
                    }
                    if (dessineScene)
                        AjouterMembreLotD(groupesScene, cle, stats);
                    if (projette)
                        AjouterMembreLotD(groupesOmbre, cle, stats);
                }
            }

            int nbTerrains = 0, couchesTerrain = 0, couchesMax = 0;
            int drawsTerrain = 0;
            long arbresTerrain = 0, detailsTerrain = 0;
            int drawsArbres = 0, drawsDetails = 0;
            bool terrainDrawInstanced = false;
            foreach (var terrain in Object
                         .FindObjectsByType<Terrain>(
                             FindObjectsSortMode.None))
            {
                if (!terrain.gameObject.activeInHierarchy
                    || !terrain.enabled
                    || terrain.terrainData == null)
                    continue;
                nbTerrains++;
                int couches = terrain.terrainData
                    .terrainLayers.Length;
                couchesTerrain += couches;
                couchesMax = Mathf.Max(couchesMax, couches);
                drawsTerrain += couches;
                var td = terrain.terrainData;
                terrainDrawInstanced |= terrain.drawInstanced;
                var instances = td.treeInstances;
                arbresTerrain += instances.Length;
                var prototypesUtilises = new HashSet<int>();
                foreach (var inst in instances)
                    prototypesUtilises.Add(inst.prototypeIndex);
                int drawsArbresIci = terrain.drawInstanced
                    ? prototypesUtilises.Count : instances.Length;
                drawsArbres += drawsArbresIci;
                for (int couche = 0;
                     couche < td.detailPrototypes.Length; couche++)
                {
                    var grille = td.GetDetailLayer(0, 0,
                        td.detailWidth, td.detailHeight, couche);
                    long n = 0;
                    foreach (int v in grille) n += v;
                    detailsTerrain += n;
                    if (n > 0) { drawsDetails++; drawsTerrain++; }
                }
                drawsTerrain += drawsArbresIci;
                var racineGo = terrain.transform.root.gameObject;
                StatsRacineLotD stats;
                if (!racines.TryGetValue(racineGo.GetInstanceID(),
                        out stats))
                {
                    stats = new StatsRacineLotD
                        { Nom = racineGo.name };
                    racines.Add(racineGo.GetInstanceID(), stats);
                }
                stats.DrawsScene += couches;
                stats.SlotsBruts += couches;
            }

            int drawsScene = CompterDrawsLotD(groupesScene, true,
                    sommetsBatch)
                + drawsTerrain;
            int drawsOmbre = CompterDrawsLotD(groupesOmbre, false,
                sommetsBatch);
            int drawsBatchScene = CompterDrawsPrefixeLotD(
                groupesScene, "B:", sommetsBatch);
            int drawsInstScene = CompterDrawsPrefixeLotD(
                groupesScene, "I:", sommetsBatch);
            int drawsIndivScene = CompterDrawsPrefixeLotD(
                groupesScene, "U:", sommetsBatch);
            int drawsOmbreHaute = drawsOmbre * cascades;

            int slotsRepetables = 0, groupesRepetables = 0;
            foreach (var kv in repetitionsIndiv)
                if (kv.Value >= 4)
                {
                    slotsRepetables += kv.Value;
                    groupesRepetables++;
                }
            long sommetsBatchMax = 0;
            foreach (var kv in sommetsBatch)
                sommetsBatchMax = System.Math.Max(sommetsBatchMax,
                    kv.Value);

            var topRacines =
                new List<StatsRacineLotD>(racines.Values);
            topRacines.Sort((a, b) =>
            {
                int cmp = (b.DrawsScene + b.DrawsOmbre).CompareTo(
                    a.DrawsScene + a.DrawsOmbre);
                return cmp != 0 ? cmp
                    : b.Triangles.CompareTo(a.Triangles);
            });
            if (topRacines.Count > 8)
                topRacines.RemoveRange(8, topRacines.Count - 8);

            int directionnelles = 0, directionnellesSoft = 0,
                localesOmbre = 0;
            foreach (var l in Object.FindObjectsByType<Light>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (l.type == LightType.Directional)
                {
                    if (!l.isActiveAndEnabled) continue;
                    directionnelles++;
                    if (l.shadows == LightShadows.Soft)
                        directionnellesSoft++;
                }
                else if (l.shadows != LightShadows.None)
                    localesOmbre++;
            }

            GameObject racineLotD = null;
            foreach (var go in sceneUnity.GetRootGameObjects())
                if (go.name == scene.Racine &&
                    (racineLotD == null || go.activeInHierarchy))
                    racineLotD = go;
            int collidersHorizon = 0, objetsLotD = 0;
            if (racineLotD != null)
            {
                objetsLotD = racineLotD
                    .GetComponentsInChildren<Transform>(true).Length;
                foreach (var c in racineLotD
                             .GetComponentsInChildren<Collider>(true))
                {
                    if (!c.enabled) continue;
                    for (var x = c.transform; x != null;
                         x = x.parent)
                        if (x.name.Contains("Mountain_L"))
                        { collidersHorizon++; break; }
                }
            }

            bool budgetOk = drawsScene <= PlafondDrawsScene;
            var sb = new StringBuilder();
            sb.AppendLine("Audit Blueprint lot D — " + scene.Scene);
            sb.AppendLine("Hypothèse plafond : " +
                PlafondDrawsScene + " = draws frame de la passe " +
                "SCÈNE seulement (hors ombre, UI, post, depth " +
                "prepass), estimation avant culling (tous LOD0 " +
                "actifs comptés)." +
                (scene.EstMines
                    ? " Mines : la scène-tranche empile 10 " +
                      "étages, l'estimation les compte tous ; " +
                      "en frame, le frustum ne dessine que " +
                      "l'étage visible — plafond par tranche à " +
                      "confirmer au Profiler, pas un verdict."
                    : ""));
            sb.AppendLine("Draws scène estimés : " + drawsScene +
                " / " + PlafondDrawsScene + " " +
                (budgetOk ? "OK (avant culling)"
                          : "DÉPASSEMENT de l'estimation sans " +
                            "culling — pas un verdict frame") +
                " | draws ombre estimés : " + drawsOmbre +
                " | total scène+ombre : " +
                (drawsScene + drawsOmbre));
            sb.AppendLine("Détail scène : batchés " +
                drawsBatchScene + " (pour " + slotsBatch +
                " slots) + instanciés " + drawsInstScene +
                " (pour " + slotsInst + " slots) + individuels " +
                drawsIndivScene + " (pour " + slotsIndiv +
                " slots) + terrain " + drawsTerrain +
                " ; slots bruts avant regroupement : " +
                slotsBruts);
            sb.AppendLine("Renderers actifs (LOD0) : " + renderers +
                " (LOD secondaires ignorés : " +
                lodSecondaires.Count + ") | triangles LOD0 " +
                "(hors terrain) : " + triangles +
                " | matériaux uniques : " + materiaux.Count +
                " (instancing " + materiauxInstancing + ")" +
                (slotsSansMateriau > 0
                    ? " | slots sans matériau : " +
                      slotsSansMateriau : ""));
            sb.AppendLine("BatchingStatic : " + batching + "/" +
                renderers + " renderers | lanceurs d'ombre : " +
                lanceursOmbre + "/" + renderers +
                " | triangles repassés en ombre : " +
                trianglesOmbre);
            sb.AppendLine("Top racines (draws attribués) :");
            foreach (var s in topRacines)
                sb.AppendLine("  - " + s.Nom + " : draws scène ≈ " +
                    s.DrawsScene.ToString("0.0") + " + ombre ≈ " +
                    s.DrawsOmbre.ToString("0.0") +
                    " | triangles " + s.Triangles +
                    " (ombre " + s.TrianglesOmbre + ")" +
                    " | renderers " + s.Renderers +
                    " | lanceurs " + s.LanceursOmbre +
                    " | slots bruts " + s.SlotsBruts);
            sb.AppendLine("Lumières directionnelles actives : " +
                directionnelles + " dont Soft " +
                directionnellesSoft +
                (scene.EstMines
                    ? " (Mines : douce sans ombres du builder " +
                      "acceptée, cible <= 1)"
                    : " (cible exactement 1 Soft)") +
                " | locales avec ombres (inactives incluses) : " +
                localesOmbre + " (cible 0)");
            sb.AppendLine("URP asset courant (lu, non muté) : " +
                (urp != null
                    ? "« " + urp.name + " » ombres " +
                      urp.shadowDistance + " m (cible <= 70 au " +
                      "Moyen), cascades " + cascades +
                      ", shadowmap " +
                      urp.mainLightShadowmapResolution +
                      ", MSAA " + urp.msaaSampleCount +
                      ", renderScale " + urp.renderScale +
                      ", SRP Batcher " +
                      (srpBatcher ? "ACTIF" : "inactif")
                    : "INTROUVABLE"));
            if (srpBatcher)
                sb.AppendLine("SRP Batcher actif : " + slotsInstSrp +
                    " slot(s) instancing compté(s) en draws " +
                    "individuels (setpass réduit, pas les draws).");
            sb.AppendLine("Ombre borne haute : " + drawsOmbreHaute +
                " draws (x" + cascades + " cascade(s)).");
            sb.AppendLine("Terrains : " + nbTerrains +
                " | TerrainLayers total " + couchesTerrain +
                ", max/terrain " + couchesMax + " (cible <= 4) " +
                "| arbres " + arbresTerrain + " instance(s), " +
                drawsArbres + " draw(s) (drawInstanced " +
                (terrainDrawInstanced ? "oui" : "NON") + ")" +
                " | détails " + detailsTerrain +
                " instance(s), " + drawsDetails +
                " couche(s) dessinée(s) | couche lot D : " +
                (racineLotD != null
                    ? objetsLotD + " objets" : "ABSENTE") +
                " | colliders horizon Mountain_L actifs : " +
                collidersHorizon + " (cible 0)");
            sb.AppendLine("Limites : batché en chunks de 64000 " +
                "sommets (plus gros matériau ≈ " +
                sommetsBatchMax + " sommets avec répétitions), " +
                "terrain en plancher par couche, aucun culling. " +
                "Frame Debugger / Profiler en Play tranche.");
            if (!budgetOk)
            {
                sb.AppendLine("ACTIONS si le dépassement se " +
                    "confirme en Play :");
                for (int i = 0; i < Mathf.Min(3,
                         topRacines.Count); i++)
                {
                    var s = topRacines[i];
                    sb.AppendLine("  - Racine « " + s.Nom + " » : ≈ " +
                        (s.DrawsScene + s.DrawsOmbre)
                            .ToString("0.0") + " draws attribués, " +
                        s.Triangles + " triangles, " +
                        s.Renderers + " renderers.");
                }
                if (slotsRepetables > 0)
                    sb.AppendLine("  - Instancing à activer : " +
                        slotsRepetables + " slots individuels " +
                        "répétés même mesh+matériau en " +
                        groupesRepetables + " groupes.");
            }
            else if (slotsRepetables > 0)
                sb.AppendLine("Gisement (budget OK) : " +
                    slotsRepetables + " slots individuels " +
                    "répétés même mesh+matériau sans instancing " +
                    "(" + groupesRepetables + " groupes).");

            var raisons = new List<string>();
            if (!budgetOk) raisons.Add("draws scène > " +
                PlafondDrawsScene + " avant culling");
            if (localesOmbre > 0) raisons.Add(localesOmbre +
                " lumière(s) locale(s) avec ombres");
            if (collidersHorizon > 0) raisons.Add(
                collidersHorizon + " collider(s) horizon " +
                "Mountain_L actif(s)");
            if (scene.EstMines)
            {
                if (directionnelles > 1) raisons.Add(
                    "directionnelles actives " + directionnelles +
                    " (cible <= 1 en Mines)");
            }
            else if (directionnelles != 1 ||
                     directionnellesSoft != 1)
                raisons.Add("directionnelles actives " +
                    directionnelles + " dont Soft " +
                    directionnellesSoft + " (cible 1 Soft)");
            if (urp == null) raisons.Add("asset URP courant " +
                "introuvable");
            else if (urp.shadowDistance > 70f) raisons.Add(
                "shadowDistance URP " + urp.shadowDistance +
                " m > 70 (préréglage Moyen en Play ou asset " +
                "nommé ci-dessus)");
            if (couchesMax > 4) raisons.Add("couches terrain " +
                couchesMax + " > 4");
            if (racineLotD == null) raisons.Add(
                "racine lot D ABSENTE (lancer " + scene.Scene +
                " (appliquer))");
            sb.AppendLine("Verdict statique : " +
                (raisons.Count == 0
                    ? "conforme au contrat blueprint (estimation " +
                      "avant culling, URP <= 70 m, couches <= 4, " +
                      "racine lot D présente)"
                    : "à corriger : " +
                      string.Join(" ; ", raisons)) +
                ". Reste à prouver en Play (Profiler RTX 3050, " +
                "1080p Moyen) : fps réels, draws frame, " +
                "affichage complet sans pop-in.");
            string rapport = sb.ToString();
            Debug.Log("[Audit Lot D RTX 3050]\n" + rapport);
            if (!budgetOk)
                Debug.LogWarning("[Audit Lot D] " + scene.Scene +
                    " draws scène estimés " + drawsScene + " > " +
                    PlafondDrawsScene + " avant culling (ombre " +
                    drawsOmbre + " en plus, " + lanceursOmbre +
                    " lanceurs, " + triangles +
                    " triangles LOD0).");
            string dossier = "Assets/Aubelia/Blueprint/Rapports";
            Directory.CreateDirectory(dossier);
            string chemin = dossier + "/audit-rtx-lotd-" +
                scene.Scene + "-" +
                System.DateTime.Now.ToString("yyyyMMdd-HHmmss") +
                ".txt";
            File.WriteAllText(chemin, rapport);
            AssetDatabase.Refresh();
            Debug.Log("[Audit Lot D] Rapport écrit : " + chemin);
        }

        static void AjouterMembreLotD(
            Dictionary<string, List<StatsRacineLotD>> groupes,
            string cle, StatsRacineLotD stats)
        {
            List<StatsRacineLotD> membres;
            if (!groupes.TryGetValue(cle, out membres))
            {
                membres = new List<StatsRacineLotD>();
                groupes.Add(cle, membres);
            }
            membres.Add(stats);
        }

        static int DrawsGroupeLotD(string cle, int membres,
            Dictionary<string, long> sommetsBatch)
        {
            if (cle.StartsWith("I:"))
                return (membres + InstancesParDraw - 1) /
                       InstancesParDraw;
            if (cle.StartsWith("B:") && sommetsBatch != null)
            {
                long sommets;
                if (sommetsBatch.TryGetValue(cle, out sommets) &&
                    sommets > 0)
                    return (int)System.Math.Max(1,
                        (sommets + 63999) / 64000);
            }
            return 1;
        }

        static int CompterDrawsLotD(
            Dictionary<string, List<StatsRacineLotD>> groupes,
            bool scene, Dictionary<string, long> sommetsBatch)
        {
            int total = 0;
            foreach (var kv in groupes)
            {
                int draws = DrawsGroupeLotD(kv.Key, kv.Value.Count,
                    sommetsBatch);
                total += draws;
                double part = (double)draws / kv.Value.Count;
                foreach (var stats in kv.Value)
                    if (scene) stats.DrawsScene += part;
                    else stats.DrawsOmbre += part;
            }
            return total;
        }

        static int CompterDrawsPrefixeLotD(
            Dictionary<string, List<StatsRacineLotD>> groupes,
            string prefixe, Dictionary<string, long> sommetsBatch)
        {
            int total = 0;
            foreach (var kv in groupes)
                if (kv.Key.StartsWith(prefixe))
                    total += DrawsGroupeLotD(kv.Key, kv.Value.Count,
                        sommetsBatch);
            return total;
        }
    }
}
