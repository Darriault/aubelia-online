// Aubelia Online — Blueprint lot C, audits (2026-12-17).
// Fichier compagnon de BlueprintLotC.cs : même classe partial.
// Audit ancrage : volants/enfoncés/penchés/dynamiques/empreintes
// de la couche lot C, défilés 22 roches par portail, triggers
// armés, récoltes visibles complètes, territoires (une espèce
// par pack, distances chemin/place/inter-packs mesurées sur les
// ancrages de scène), anciens portails, effets de sort/non
// classés, horizon sans colliders, lumières locales sans
// ombres, LOD cull <= 0,4 %, caméras far 450 sans occlusion.
// Audit RTX 3050 : même modèle d'estimation que Z1 v11
// (batching par matériau en chunks de 64 000 sommets, instancing
// par tranches de 1023, SRP Batcher = slots individuels, terrain
// arbres/détails comptés, ombre borne haute x cascades), verdict
// draws scène <= 420 avant culling + directionnelle 1 Soft +
// shadowDistance URP <= 70 + couches terrain <= 4 + racine lot C
// présente, raisons d'échec listées. Estimation statique
// seulement : le verdict fps se fait au Profiler en Play.
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintLotC
    {
        static void AuditAncrage(CarteLotC carte)
        {
            _carte = carte;
            _zone = DonneesMondeT4.ParId(carte.Id);
            if (_zone == null) return;
            if (!OuvrirScene(carte)) return;
            _terrain = Object.FindFirstObjectByType<Terrain>();
            var racine = TrouverRacineLotC(carte);
            var lignes = new List<string>();
            var effetsComptes = new HashSet<int>();
            int total = 0, volants = 0, enfonces = 0, penches = 0,
                dynamiques = 0, dalles = 0, empreintes = 0;
            if (racine != null)
                foreach (Transform groupe in racine.transform)
                    foreach (Transform t in groupe)
                    {
                        var go = t.gameObject;
                        // Groupe défilé : ses roches sont vérifiées
                        // plus bas, pas son empreinte globale.
                        if (go.name.StartsWith("Défilé rocheux"))
                            continue;
                        var b = BoundsDe(go);
                        if (b.size == Vector3.one &&
                            go.GetComponentInChildren<Renderer>(true)
                                == null) continue;
                        total++;
                        float solHaut = Sol(b.center.x, b.center.z);
                        float solBasAudit = solHaut;
                        foreach (float cx in new[] { b.min.x, b.max.x })
                            foreach (float cz in new[] { b.min.z, b.max.z })
                            {
                                solHaut = Mathf.Max(solHaut,
                                    Sol(cx, cz));
                                solBasAudit = Mathf.Min(solBasAudit,
                                    Sol(cx, cz));
                            }
                        float ecart = b.min.y - solHaut;
                        bool dalle = go.name.Contains("_Block_") ||
                            go.name.Contains("_Square_") ||
                            go.name.Contains("_Tile_");
                        float empreinte = Mathf.Max(b.size.x, b.size.z);
                        bool tropLarge = empreinte > 6.5f &&
                            !go.name.Contains("Mountain_L");
                        if (dalle) dalles++;
                        if (tropLarge) empreintes++;
                        float haut = Vector3.Dot(t.up, Vector3.up);
                        if (Mathf.Abs(haut) < 0.05f) haut = 1f;
                        bool dyn = go.GetComponentInChildren<
                            Rigidbody>(true) != null;
                        // Flammes/vapeur/bougies posées en l'air
                        // volontairement (brasero +1,25 m) : pas
                        // des volants de décor.
                        bool effetAmbiance =
                            go.name.Contains("TinyFlames") ||
                            go.name.Contains("Steam") ||
                            go.name.Contains("Candles");
                        if (ecart > 0.12f && !effetAmbiance) volants++;
                        if (b.max.y < solBasAudit + 0.05f &&
                            !effetAmbiance) enfonces++;
                        if (haut < 0.85f) penches++;
                        if (dyn) dynamiques++;
                        if (((ecart > 0.12f ||
                              b.max.y < solBasAudit + 0.05f) &&
                             !effetAmbiance) || dalle || tropLarge ||
                            haut < 0.85f || dyn)
                            lignes.Add(go.name + " écartSol=" +
                                ecart.ToString("0.00") + "m haut=" +
                                haut.ToString("0.00") +
                                (dyn ? " DYNAMIQUE" : "") +
                                (dalle ? " DALLE-INTERDITE" : "") +
                                " empreinte=" +
                                empreinte.ToString("0.0") + "m pos=" +
                                t.position);
                    }

            // Effets : interdits (sort) et non classés hors liste
            // blanche nommée, dédupliqués mesh+particules.
            int effetsInterdits = 0, effetsNonClasses = 0;
            foreach (var pr in Object
                         .FindObjectsByType<ParticleSystemRenderer>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
            {
                string nom = pr.gameObject.name;
                if (!pr.enabled ||
                    !pr.gameObject.activeInHierarchy) continue;
                if (EstEffetSortInterdit(nom))
                {
                    if (effetsComptes.Add(
                            pr.gameObject.GetInstanceID()))
                    {
                        effetsInterdits++;
                        lignes.Add("EFFET-SORT-DECOR " + nom +
                            " pos=" + pr.transform.position);
                    }
                    continue;
                }
                bool autorise = false;
                foreach (string ok in EffetsAmbianceAutorises)
                    if (nom.Contains(ok)) { autorise = true; break; }
                if (!autorise)
                {
                    effetsNonClasses++;
                    if (effetsNonClasses <= 30)
                        lignes.Add("EFFET-NON-CLASSE " + nom +
                            " pos=" + pr.transform.position);
                }
            }

            int horizonColliders = 0, lumieresOmbre = 0;
            if (racine != null)
                foreach (var c in racine
                             .GetComponentsInChildren<Collider>(true))
                {
                    if (!c.enabled) continue;
                    for (var x = c.transform; x != null;
                         x = x.parent)
                        if (x.name.Contains("Mountain_L"))
                        {
                            horizonColliders++;
                            lignes.Add("HORIZON-COLLIDER " +
                                c.gameObject.name);
                            break;
                        }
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
            int batimentsDynamiques = 0;
            foreach (var rb in Object.FindObjectsByType<Rigidbody>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (!rb.isKinematic && EstBatimentLotC(rb.transform))
                {
                    batimentsDynamiques++;
                    lignes.Add("BATIMENT-DYNAMIQUE " +
                        rb.gameObject.name + " pos=" +
                        rb.transform.position);
                }

            // Récoltes attendues depuis les données.
            int recoltesAttendues = 0, portailsAttendus = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (a.Nom.StartsWith("poi_recolte_"))
                    recoltesAttendues++;
                if (a.Type == TypeAncrage.Portail) portailsAttendus++;
            }
            int recoltesVisibles = 0, defiles = 0, rochesDefile = 0,
                defileBlocsPlats = 0, anciensPortailsActifs = 0;
            if (racine != null)
                foreach (var t in racine
                             .GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.StartsWith("Gisement minerai visible") ||
                        t.name.StartsWith("Rack cuir visible") ||
                        t.name.StartsWith("Cristal visible"))
                        recoltesVisibles++;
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
                        if (rochesIci < 18)
                            lignes.Add("DEFILE-ROCHES-MANQUANTES " +
                                t.name + " : " + rochesIci +
                                "/22 roche(s) présente(s)");
                    }
                    if (t.name.StartsWith("Roche défilé "))
                    {
                        rochesDefile++;
                        if (t.name.Contains("_Flat_") ||
                            t.name.Contains("Stonehenge") ||
                            t.name.Contains("cliff_") ||
                            t.name.Contains("_Snow_Rock_"))
                            defileBlocsPlats++;
                    }
                }
            foreach (var t in Object.FindObjectsByType<Transform>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
                if (t.gameObject.activeInHierarchy &&
                    t.name.StartsWith("Portail portail_") &&
                    t.name.Contains("(piliers pierre + linteau)"))
                    anciensPortailsActifs++;

            // Triggers de défilé armés, destination/gate intacts.
            int triggersDefile = 0;
            foreach (var a in Object.FindObjectsByType<PointAncrageMonde>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (a.ZoneId != _zone.ZoneId ||
                    a.Type != TypeAncrage.Portail) continue;
                var col = a.GetComponent<BoxCollider>();
                var transition = a.GetComponent<TransitionZoneT4>();
                if (a.gameObject.activeInHierarchy && col != null &&
                    col.enabled && col.isTrigger &&
                    col.size.x >= 7f && col.size.z >= 6f &&
                    transition != null && transition.enabled &&
                    transition.zoneCible == a.ZoneCible &&
                    transition.spawnCible == a.SpawnCible &&
                    transition.gate == (a.Gate ?? ""))
                    triggersDefile++;
                else
                    lignes.Add("TRIGGER-DEFILE-ABSENT " + a.Nom +
                        " -> " + a.ZoneCible);
            }
            if (triggersDefile > portailsAttendus)
                lignes.Add("TRIGGERS-DEFILE-EN-TROP " +
                    triggersDefile + "/" + portailsAttendus +
                    " trigger(s) armé(s) : doublon d'ancrage " +
                    "portail à vérifier");

            // Territoires mesurés sur les ancrages de scène :
            // une espèce par pack (note), chemin >= 7 m, place
            // dégagée, inter-packs >= 16 m (élite/boss exceptés
            // du seuil inter-pack, gardien logique).
            var packsScene = new List<KeyValuePair<string, Vector2>>();
            int packsSurChemin = 0, packsDansPlace = 0;
            foreach (var a in _zone.Ancrages)
            {
                if (a.Type != TypeAncrage.Monstre) continue;
                PointAncrageMonde scene = null;
                foreach (var s in Object
                             .FindObjectsByType<PointAncrageMonde>(
                                 FindObjectsInactive.Include,
                                 FindObjectsSortMode.None))
                    if (s.ZoneId == _zone.ZoneId && s.Nom == a.Nom)
                    { scene = s; break; }
                Vector2 pos = scene != null
                    ? new Vector2(scene.transform.position.x,
                                  scene.transform.position.z)
                    : new Vector2(a.Position.x, a.Position.z);
                if (scene == null)
                    lignes.Add("PACK-ANCRAGE-ABSENT " + a.Nom +
                        " (position donnée utilisée)");
                packsScene.Add(new KeyValuePair<string, Vector2>(
                    a.Nom, pos));
                float dChemin = DistanceChemins(pos);
                if (dChemin < 7f)
                {
                    packsSurChemin++;
                    lignes.Add("PACK-SUR-CHEMIN " + a.Nom + " (" +
                        Espece(a.Note) + ") chemin=" +
                        dChemin.ToString("0.0") + "m pos=" + pos);
                }
                if (DansPlace(pos, 2f))
                {
                    packsDansPlace++;
                    lignes.Add("PACK-DANS-PLACE " + a.Nom + " pos=" +
                        pos);
                }
                if (DansDefile(pos, true))
                    lignes.Add("PACK-DANS-PAROI-DEFILE " + a.Nom +
                        " pos=" + pos);
            }
            float interPackMin = float.MaxValue;
            for (int i = 0; i < packsScene.Count; i++)
                for (int j = i + 1; j < packsScene.Count; j++)
                {
                    if (packsScene[i].Key.Contains("elite") ||
                        packsScene[j].Key.Contains("elite"))
                        continue;
                    float d = Vector2.Distance(packsScene[i].Value,
                        packsScene[j].Value);
                    interPackMin = Mathf.Min(interPackMin, d);
                    if (d < 16f)
                        lignes.Add("PACKS-TROP-PROCHES " +
                            packsScene[i].Key + " / " +
                            packsScene[j].Key + " = " +
                            d.ToString("0.0") + "m");
                }

            int lodGroupes = 0, lodCullTropTot = 0, lodDave = 0;
            float seuilCullMax = 0f;
            foreach (var groupe in Object.FindObjectsByType<LODGroup>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                var lods = groupe.GetLODs();
                if (lods.Length == 0) continue;
                if (SousDave(groupe.transform)) { lodDave++; continue; }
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

            if (racine == null)
                lignes.Add("RACINE LOT C ABSENTE (lancer appliquer)");
            if (recoltesVisibles < recoltesAttendues)
                lignes.Add("RECOLTE-INVISIBLE " + recoltesVisibles +
                    "/" + recoltesAttendues + " visuel(s) présent(s)");
            if (defiles < portailsAttendus)
                lignes.Add("DEFILE-ROCHEUX-MANQUANT " + defiles +
                    "/" + portailsAttendus + " défilé(s) présent(s)");
            if (defileBlocsPlats > 0)
                lignes.Add("DEFILE-BLOCS-PLATS " + defileBlocsPlats +
                    " paroi(s) Flat/Stonehenge/cliff/neige dans " +
                    "les défilés (attendu 0, pics Sharp_Rock)");
            if (anciensPortailsActifs > 0)
                lignes.Add("ANCIEN-PORTAIL-ACTIF " +
                    anciensPortailsActifs +
                    " groupe(s) piliers/linteau encore visible(s)");
            if (effetsNonClasses > 0)
                lignes.Add("EFFETS-NON-CLASSES-TOTAL " +
                    effetsNonClasses + " ParticleSystemRenderer " +
                    "actif(s) hors liste blanche nommée (attendu " +
                    "0, sinon les nommer)");

            string affichageAudit = _terrain == null
                ? "terrain absent"
                : "terrain détails " +
                  _terrain.detailObjectDistance.ToString("0") +
                  " m, arbres billboard " +
                  _terrain.treeBillboardDistance.ToString("0") + " m";
            string rapport = "[Blueprint Lot C audit ancrage] " +
                _zone.Scene + " : " + total + " objet(s) lot C, " +
                volants + " volant(s) (>0,12 m), " + enfonces +
                " enfoncé(s), " + dalles + " dalle(s) interdite(s), " +
                empreintes + " empreinte(s) >6,5 m, " + penches +
                " penché(s), " + dynamiques + " dynamique(s), " +
                effetsInterdits + " effet(s) de sort en décor, " +
                effetsNonClasses + " effet(s) non classé(s), " +
                batimentsDynamiques + " bâtiment(s) dynamique(s), " +
                horizonColliders + " collider(s) horizon " +
                "Mountain_L, " + lumieresOmbre +
                " lumière(s) locale(s) avec ombres, " +
                recoltesVisibles + "/" + recoltesAttendues +
                " visuel(s) de récolte, " + defiles + "/" +
                portailsAttendus + " défilé(s) rocheux, " +
                rochesDefile + " roche(s) de défilé (attendu " +
                (22 * portailsAttendus) + "), " + defileBlocsPlats +
                " bloc(s) plat(s) de défilé, " +
                anciensPortailsActifs + " ancien(s) portail(s) " +
                "actif(s), " + triggersDefile + "/" +
                portailsAttendus + " trigger(s) de défilé armé(s), " +
                packsSurChemin + " pack(s) sur chemin (<7 m), " +
                packsDansPlace + " pack(s) dans la place, " +
                "inter-pack min " +
                (interPackMin == float.MaxValue ? "n/a"
                    : interPackMin.ToString("0.0") + " m") +
                " (hors élite), " + lodGroupes + " LODGroup, " +
                "seuil cull max " +
                (seuilCullMax * 100f).ToString("0.00") +
                " % écran, " + lodCullTropTot + " cull trop tôt " +
                "(Dave* exclu : " + lodDave + "), " +
                affichageAudit + "." +
                (lignes.Count > 0
                    ? "\n" + string.Join("\n", lignes) : "");
            Debug.Log(rapport);
            string dossier = "Assets/Aubelia/Blueprint/Rapports";
            Directory.CreateDirectory(dossier);
            File.WriteAllText(dossier + "/audit-ancrage-lotc-" +
                _zone.Scene + ".txt", rapport);
            AssetDatabase.Refresh();
        }

        // ------------------------------------------------ audit RTX
        const int PlafondDrawsSceneLotC = 420;
        const int InstancesParDrawLotC = 1023;

        sealed class StatsRacineLotC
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

        static void AuditRtx(CarteLotC carte)
        {
            _carte = carte;
            _zone = DonneesMondeT4.ParId(carte.Id);
            if (_zone == null) return;
            if (!OuvrirScene(carte)) return;
            var scene = UnityEditor.SceneManagement.EditorSceneManager
                .GetActiveScene();
            var urp = GraphicsSettings.currentRenderPipeline
                as UniversalRenderPipelineAsset;
            bool srpBatcher = urp != null && urp.useSRPBatcher;
            int cascades = urp != null
                ? Mathf.Max(1, urp.shadowCascadeCount) : 1;

            var lodZero = new HashSet<Renderer>();
            var lodSecondaires = new HashSet<Renderer>();
            foreach (var groupe in Object.FindObjectsByType<LODGroup>(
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
                new Dictionary<string, List<StatsRacineLotC>>();
            var groupesOmbre =
                new Dictionary<string, List<StatsRacineLotC>>();
            var racines = new Dictionary<int, StatsRacineLotC>();
            var repetitionsIndiv = new Dictionary<string, int>();
            var sommetsBatch = new Dictionary<string, long>();

            foreach (var r in Object.FindObjectsByType<Renderer>(
                         FindObjectsSortMode.None))
            {
                if (!r.gameObject.activeInHierarchy || !r.enabled ||
                    r.forceRenderingOff ||
                    lodSecondaires.Contains(r)) continue;
                renderers++;
                var racineGo = r.transform.root.gameObject;
                StatsRacineLotC stats;
                if (!racines.TryGetValue(racineGo.GetInstanceID(),
                        out stats))
                {
                    stats = new StatsRacineLotC { Nom = racineGo.name };
                    racines.Add(racineGo.GetInstanceID(), stats);
                }
                stats.Renderers++;
                bool projette = r.shadowCastingMode !=
                    ShadowCastingMode.Off;
                bool dessineScene = r.shadowCastingMode !=
                    ShadowCastingMode.ShadowsOnly;
                if (projette)
                {
                    lanceursOmbre++;
                    stats.LanceursOmbre++;
                }
                var mf = r as MeshRenderer != null
                    ? r.GetComponent<MeshFilter>() : null;
                Mesh mesh = mf != null ? mf.sharedMesh : null;
                var smr = r as SkinnedMeshRenderer;
                if (mesh == null && smr != null) mesh = smr.sharedMesh;
                bool meshFixe = r is MeshRenderer && mf != null &&
                    mf.sharedMesh != null;
                if (meshFixe) mesh = mf.sharedMesh;
                long trisRenderer = 0;
                if (mesh != null)
                    for (int i = 0; i < mesh.subMeshCount; i++)
                        if (mesh.GetTopology(i) ==
                            MeshTopology.Triangles)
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
                bool statique = (flags &
                    StaticEditorFlags.BatchingStatic) != 0;
                if (statique) batching++;
                bool batchable = statique && meshFixe &&
                    !r.HasPropertyBlock();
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
                    else if (materiaux.Add(mat) && mat.enableInstancing)
                        materiauxInstancing++;
                    string cle;
                    if (batchable && mat != null)
                    {
                        cle = "B:" + mat.GetInstanceID() + ":" +
                            r.lightmapIndex;
                        if (dessineScene) slotsBatch++;
                        long sommets;
                        sommetsBatch.TryGetValue(cle, out sommets);
                        sommetsBatch[cle] = sommets +
                            mesh.vertexCount;
                    }
                    else if (meshFixe && mat != null &&
                             mat.enableInstancing &&
                             !r.HasPropertyBlock() && !srpBatcher)
                    {
                        cle = "I:" + mesh.GetInstanceID() + ":" +
                            mat.GetInstanceID() + ":" + slot;
                        if (dessineScene) slotsInst++;
                    }
                    else if (meshFixe && mat != null &&
                             mat.enableInstancing &&
                             !r.HasPropertyBlock() && srpBatcher)
                    {
                        cle = "U:" + r.GetInstanceID() + ":" + slot;
                        if (dessineScene)
                        { slotsIndiv++; slotsInstSrp++; }
                    }
                    else
                    {
                        cle = "U:" + r.GetInstanceID() + ":" + slot;
                        if (dessineScene) slotsIndiv++;
                        if (meshFixe && mat != null &&
                            !mat.enableInstancing)
                        {
                            string cleRep = mesh.GetInstanceID() +
                                ":" + mat.GetInstanceID() + ":" + slot;
                            int n;
                            repetitionsIndiv.TryGetValue(cleRep,
                                out n);
                            repetitionsIndiv[cleRep] = n + 1;
                        }
                    }
                    if (dessineScene)
                        AjouterMembreLotC(groupesScene, cle, stats);
                    if (projette)
                        AjouterMembreLotC(groupesOmbre, cle, stats);
                }
            }

            int nbTerrains = 0, couchesTerrain = 0, couchesMax = 0;
            int drawsTerrain = 0;
            long arbresTerrain = 0, detailsTerrain = 0;
            int drawsArbres = 0, drawsDetails = 0;
            bool terrainDrawInstanced = false;
            foreach (var terrain in Object.FindObjectsByType<Terrain>(
                         FindObjectsSortMode.None))
            {
                if (!terrain.gameObject.activeInHierarchy ||
                    !terrain.enabled ||
                    terrain.terrainData == null) continue;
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
                StatsRacineLotC stats;
                if (!racines.TryGetValue(racineGo.GetInstanceID(),
                        out stats))
                {
                    stats = new StatsRacineLotC { Nom = racineGo.name };
                    racines.Add(racineGo.GetInstanceID(), stats);
                }
                stats.DrawsScene += couches;
                stats.SlotsBruts += couches;
            }

            int drawsScene = CompterDrawsLotC(groupesScene, true,
                    sommetsBatch) + drawsTerrain;
            int drawsOmbre = CompterDrawsLotC(groupesOmbre, false,
                sommetsBatch);
            int drawsBatchScene = CompterDrawsPrefixeLotC(
                groupesScene, "B:", sommetsBatch);
            int drawsInstScene = CompterDrawsPrefixeLotC(
                groupesScene, "I:", sommetsBatch);
            int drawsIndivScene = CompterDrawsPrefixeLotC(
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
            var topRacines = new List<StatsRacineLotC>(racines.Values);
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
                    else
                        Debug.LogWarning("[Audit Lot C] " +
                            _zone.Scene + " directionnelle " + l.name +
                            " en " + l.shadows + " (cible Soft).");
                }
                else if (l.shadows != LightShadows.None)
                    localesOmbre++;
            }

            GameObject racineLotC = TrouverRacineLotC(carte);
            int collidersHorizon = 0, objetsLotC = 0;
            if (racineLotC != null)
            {
                objetsLotC = racineLotC
                    .GetComponentsInChildren<Transform>(true).Length;
                foreach (var c in racineLotC
                             .GetComponentsInChildren<Collider>(true))
                {
                    if (!c.enabled) continue;
                    for (var x = c.transform; x != null;
                         x = x.parent)
                        if (x.name.Contains("Mountain_L"))
                        { collidersHorizon++; break; }
                }
            }

            bool budgetOk = drawsScene <= PlafondDrawsSceneLotC;
            var sb = new StringBuilder();
            sb.AppendLine("Audit Blueprint Lot C RTX 3050 — " +
                scene.name + " (" + _zone.Nom + ")");
            sb.AppendLine("Hypothèse plafond : " +
                PlafondDrawsSceneLotC + " = draws frame de la " +
                "passe SCÈNE seulement (hors ombre, UI, post, " +
                "depth prepass), estimation avant culling (tous " +
                "LOD0 actifs comptés).");
            sb.AppendLine("Draws scène estimés : " + drawsScene +
                " / " + PlafondDrawsSceneLotC + " " +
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
                " ; slots bruts avant regroupement : " + slotsBruts);
            sb.AppendLine("Renderers actifs (LOD0) : " + renderers +
                " (LOD secondaires ignorés : " +
                lodSecondaires.Count + ") | triangles LOD0 (hors " +
                "terrain) : " + triangles + " | matériaux uniques : " +
                materiaux.Count + " (instancing " +
                materiauxInstancing + ")" +
                (slotsSansMateriau > 0
                    ? " | slots sans matériau : " + slotsSansMateriau
                    : ""));
            sb.AppendLine("BatchingStatic : " + batching + "/" +
                renderers + " renderers | lanceurs d'ombre : " +
                lanceursOmbre + "/" + renderers +
                " | triangles repassés en ombre : " +
                trianglesOmbre);
            sb.AppendLine("Top racines (draws attribués, somme = " +
                "total) :");
            foreach (var s in topRacines)
                sb.AppendLine("  - " + s.Nom + " : draws scène ≈ " +
                    s.DrawsScene.ToString("0.0") + " + ombre ≈ " +
                    s.DrawsOmbre.ToString("0.0") + " | triangles " +
                    s.Triangles + " (ombre " + s.TrianglesOmbre +
                    ") | renderers " + s.Renderers + " | lanceurs " +
                    s.LanceursOmbre + " | slots bruts " +
                    s.SlotsBruts);
            sb.AppendLine("Lumières directionnelles actives : " +
                directionnelles + " dont Soft " +
                directionnellesSoft + " (cible exactement 1 Soft) " +
                "| locales avec ombres (inactives incluses) : " +
                localesOmbre + " (cible 0)");
            sb.AppendLine("URP asset courant (lu, non muté) : " +
                (urp != null
                    ? "« " + urp.name + " » ombres " +
                      urp.shadowDistance + " m (cible <= 70 au " +
                      "Moyen), cascades " + cascades +
                      ", shadowmap " +
                      urp.mainLightShadowmapResolution + ", MSAA " +
                      urp.msaaSampleCount + ", renderScale " +
                      urp.renderScale + ", SRP Batcher " +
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
                (terrainDrawInstanced ? "oui" : "NON") +
                ") | détails " + detailsTerrain + " instance(s), " +
                drawsDetails + " couche(s) dessinée(s) | couche " +
                "lot C : " + (racineLotC != null
                    ? objetsLotC + " objets" : "ABSENTE") +
                " | colliders horizon Mountain_L actifs : " +
                collidersHorizon + " (cible 0)");
            sb.AppendLine("Limites : plancher batché en chunks de " +
                "64 000 sommets (plus gros matériau batché ≈ " +
                sommetsBatchMax + " sommets avec répétitions), " +
                "terrain en plancher par couche, aucun culling. " +
                "Frame Debugger / Profiler en Play tranche.");
            if (!budgetOk)
            {
                sb.AppendLine("ACTIONS si le dépassement se " +
                    "confirme en Play :");
                for (int i = 0; i < Mathf.Min(3, topRacines.Count);
                     i++)
                {
                    var s = topRacines[i];
                    sb.AppendLine("  - Racine « " + s.Nom + " » : ≈ " +
                        (s.DrawsScene + s.DrawsOmbre)
                            .ToString("0.0") + " draws attribués, " +
                        s.Triangles + " triangles, " + s.Renderers +
                        " renderers — fusionner/batcher/instancier " +
                        "là d'abord, ou scinder la scène.");
                }
                if (slotsRepetables > 0)
                    sb.AppendLine("  - Instancing à activer : " +
                        slotsRepetables + " slots individuels " +
                        "répétés même mesh+matériau en " +
                        groupesRepetables + " groupes.");
            }
            else if (slotsRepetables > 0)
                sb.AppendLine("Gisement (budget OK) : " +
                    slotsRepetables + " slots individuels répétés " +
                    "même mesh+matériau sans instancing (" +
                    groupesRepetables + " groupes).");

            var raisons = new List<string>();
            if (!budgetOk) raisons.Add("draws scène > " +
                PlafondDrawsSceneLotC + " avant culling");
            if (localesOmbre > 0) raisons.Add(localesOmbre +
                " lumière(s) locale(s) avec ombres");
            if (collidersHorizon > 0) raisons.Add(
                collidersHorizon + " collider(s) horizon " +
                "Mountain_L actif(s)");
            if (directionnelles != 1 || directionnellesSoft != 1)
                raisons.Add("directionnelles actives " +
                    directionnelles + " dont Soft " +
                    directionnellesSoft + " (cible 1 Soft)");
            if (urp == null) raisons.Add(
                "asset URP courant introuvable");
            else if (urp.shadowDistance > 70f) raisons.Add(
                "shadowDistance URP " + urp.shadowDistance +
                " m > 70 (préréglage Moyen en Play)");
            if (couchesMax > 4) raisons.Add("couches terrain " +
                couchesMax + " > 4");
            if (racineLotC == null) raisons.Add(
                "racine lot C ABSENTE (lancer appliquer)");
            sb.AppendLine("Verdict statique : " +
                (raisons.Count == 0
                    ? "conforme au contrat blueprint (estimation " +
                      "avant culling, directionnelle 1 Soft, URP " +
                      "<= 70 m, couches <= 4, racine lot C présente)"
                    : "à corriger : " + string.Join(" ; ", raisons)) +
                ". Reste à prouver en Play (Profiler RTX 3050, " +
                "1080p Moyen) : fps réels, draw calls frame, " +
                "affichage complet sans pop-in.");
            string rapport = sb.ToString();
            Debug.Log("[Audit Lot C RTX 3050]\n" + rapport);
            if (!budgetOk)
                Debug.LogWarning("[Audit Lot C] " + _zone.Scene +
                    " draws scène estimés " + drawsScene + " > " +
                    PlafondDrawsSceneLotC + " avant culling.");
            string dossier = "Assets/Aubelia/Blueprint/Rapports";
            Directory.CreateDirectory(dossier);
            string chemin = dossier + "/audit-lotc-" + _zone.Scene +
                "-" + System.DateTime.Now.ToString("yyyyMMdd-HHmmss") +
                ".txt";
            File.WriteAllText(chemin, rapport);
            AssetDatabase.Refresh();
            Debug.Log("[Audit Lot C] Rapport écrit : " + chemin);
        }

        static void AjouterMembreLotC(
            Dictionary<string, List<StatsRacineLotC>> groupes,
            string cle, StatsRacineLotC stats)
        {
            List<StatsRacineLotC> membres;
            if (!groupes.TryGetValue(cle, out membres))
            {
                membres = new List<StatsRacineLotC>();
                groupes.Add(cle, membres);
            }
            membres.Add(stats);
        }

        static int DrawsGroupeLotC(string cle, int membres,
            Dictionary<string, long> sommetsBatch)
        {
            if (cle.StartsWith("I:"))
                return (membres + InstancesParDrawLotC - 1) /
                    InstancesParDrawLotC;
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

        static int CompterDrawsLotC(
            Dictionary<string, List<StatsRacineLotC>> groupes,
            bool scene, Dictionary<string, long> sommetsBatch)
        {
            int total = 0;
            foreach (var kv in groupes)
            {
                int draws = DrawsGroupeLotC(kv.Key, kv.Value.Count,
                    sommetsBatch);
                total += draws;
                double part = (double)draws / kv.Value.Count;
                foreach (var stats in kv.Value)
                    if (scene) stats.DrawsScene += part;
                    else stats.DrawsOmbre += part;
            }
            return total;
        }

        static int CompterDrawsPrefixeLotC(
            Dictionary<string, List<StatsRacineLotC>> groupes,
            string prefixe, Dictionary<string, long> sommetsBatch)
        {
            int total = 0;
            foreach (var kv in groupes)
                if (kv.Key.StartsWith(prefixe))
                    total += DrawsGroupeLotC(kv.Key, kv.Value.Count,
                        sommetsBatch);
            return total;
        }
    }
}
