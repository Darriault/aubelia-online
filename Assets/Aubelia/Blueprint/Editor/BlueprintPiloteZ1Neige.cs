// Aubelia Online — Blueprint pilote Z1 Val de Givre, volet
// NEIGE + CHEMINS (v2, 2026-12-17, verdict Dave « à améliorer de
// beaucoup » : neige jaune sur capture).
// V3 chemins (2026-12-17, Dave : « Pourquoi y'a de la terre en
// genre de rivière? ») : le double système rubans mesh opaques
// chemin_terre (3,6 m + bord 6,2 m) + alphamap terre pleine
// (7 m + fondu = ~11 m bruns continus) lisait en coulée de terre.
// V4 (captures Dave 12 h 27, chemins toujours terre) : la
// teinte bleu-gris multipliée sur la texture chemin_terre
// (moy. 187,157,118) donnait du sable, pas de la neige. Les
// rubans portent maintenant la VRAIE texture neige
// sol_hiver_patch (160,183,194), les bords/fondus terre sont
// désactivés, et l'alphamap met la terre à ZÉRO sur tracés
// et place.
// V5 (captures Dave 12 h 32-12 h 33, « encore de la terre dans
// le cercle ») : l'anneau brun restant n'était pas un ruban de
// chemin mais « Berge de glace (terre sombre fondue) », créé
// par PoserPhysiqueElementaire autour de la surface gelée et
// absent du filtre v4. Tous les anneaux/fondus de terre de la
// scène Z1 sont maintenant désactivés (réversible), y compris
// cette berge ; la glace et l'alphamap neige font la transition.
// Correction : chemin = NEIGE TASSÉE. Alphamap resserrée en
// cloche sans plateau (principale ~3,8 m, secondaires ~2,7 m,
// fondus larges, bords irréguliers au bruit, plaques de neige
// qui traversent), terre réduite à un soupçon au centre (16 %),
// poids principal sur l'ardoise bleu-gris pâle (neige tassée /
// glace sale), et rubans mesh re-matérialisés en dérivés pâles
// bleu-gris (même texture chemin_terre, teinte seulement ; bord
// semi-transparent = fondu). Aucun asset d'origine modifié. Diagnostic : la texture
// sol_hiver_patch est bleu-gris (moy. 159,182,194), le jaune vient
// de la lumière chaude (soleil éditeur lerp vers (1,0.93,0.78) et
// clés jour/nuit « midi doré » d'AmbianceZoneT2) + splat plat sans
// chemins peints (le splat de build ne met que des plaques Perlin
// terre/ardoise, aucun poids sur les polylignes de chemins).
//
// Leviers qui SURVIVENT au runtime (AmbianceZoneT2.Appliquer écrase
// chaque frame soleil couleur/intensité, ambientLight plat et
// fogColor/densité) : brumeJour + densiteBrumeBase du composant,
// ambient TRILIGHT (Appliquer n'écrit que ambientLight, ignoré en
// mode Trilight), diffuseRemapMax des TerrainLayers T4_hiver_* et
// l'alphamap repeinte. Le soleil froid ci-dessous vaut pour
// l'éditeur/captures ; en Play, la teinte chaude des clés T2 reste
// (à corriger dans AmbianceZoneT2 si Dave veut du froid en jeu —
// hors volet, nommé dans le rapport). Skybox jamais touchée,
// aucun flag touché, aucun asset créé : recoloration + repaint
// seulement, idempotent (recalcul déterministe depuis les données
// DonneesMondeT4 « hiver » ; seule la roche existante est conservée
// en max pour ne pas perdre les bordures du build).
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Aubelia.PortComplet.Monde.T2;
using Aubelia.PortComplet.Monde.T4;

namespace Aubelia.Blueprint.Editor
{
    public static partial class BlueprintPiloteZ1T1
    {
        // Appelée par Appliquer() AVANT les poses v2 : ambiance
        // froide + couches hiver recolorées + alphamap repeinte
        // (chemins couche 2 le long des polylignes, plaques
        // d'ardoise couche 3, roche couche 1 sur pentes/bordures,
        // neige couche 0 partout ailleurs).
        static void AmbianceEtSplatNeige()
        {
            if (_terrain == null)
                _terrain = Object.FindFirstObjectByType<Terrain>();
            var zone = DonneesMondeT4.ParId("hiver");

            // --- 1. Ambiance froide -------------------------------
            // Soleil : celui référencé par AmbianceZoneT2 si présent
            // (c'est lui que le runtime pilote), sinon première
            // directionnelle. Blanc froid, jamais le midi doré.
            var ambiance = Object.FindFirstObjectByType<AmbianceZoneT2>();
            if (ambiance != null && SousDave(ambiance.transform))
                ambiance = null;
            Light soleil = ambiance != null ? ambiance.soleil : null;
            if (soleil == null)
                foreach (var l in Object.FindObjectsByType<Light>(
                             FindObjectsInactive.Include,
                             FindObjectsSortMode.None))
                    if (l.type == LightType.Directional &&
                        !SousDave(l.transform))
                    { soleil = l; break; }
            if (soleil != null && !SousDave(soleil.transform))
            {
                soleil.color = new Color(0.90f, 0.95f, 1.05f);
                soleil.intensity = 1.05f;
                soleil.shadows = LightShadows.Soft;
                soleil.shadowStrength = 0.62f; // validé T1/T2/T4
                EnregistrerInstance(soleil);
            }

            // Brume bleu-gris froide, exp2 douce : adoucit bordures
            // et horizon sans voiler la place (caméra basse).
            var brumeFroide = new Color(0.72f, 0.80f, 0.90f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = brumeFroide;
            RenderSettings.fogDensity = 0.0035f;

            // Ambient trilight froid : ciel bleu pâle, équateur
            // bleu-gris, sol bleuté (rebond neige dans l'ombre,
            // jamais gris chaud). Survit au runtime (voir en-tête).
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor =
                new Color(0.55f, 0.65f, 0.82f);
            RenderSettings.ambientEquatorColor =
                new Color(0.45f, 0.52f, 0.66f);
            RenderSettings.ambientGroundColor =
                new Color(0.30f, 0.34f, 0.44f);
            RenderSettings.ambientIntensity = 1f;
            // Réflexion contenue : pas de reflet skybox chaud qui
            // re-jaunit la neige. Skybox elle-même intacte.
            RenderSettings.reflectionIntensity = 0.6f;

            // Leviers runtime du composant : brume de jour froide.
            // Météo hiver = Vent (x0,75 dans Appliquer) : base
            // 0,0047 -> densité réelle ~0,0035 en Play.
            if (ambiance != null)
            {
                ambiance.brumeJour = brumeFroide;
                ambiance.densiteBrumeBase = 0.0047f;
                // Soleil froid aussi en Play (avant : les clés
                // jour/nuit réimposaient le midi doré, neige jaune).
                ambiance.teinteSoleil =
                    new Color(0.88f, 0.95f, 1.08f);
                EnregistrerInstance(ambiance);
            }

            // --- 2. TerrainLayers hiver recolorées ----------------
            // Noms du build (ConstruireMondeT4 : "T4_" + Id + "_sol"
            // etc., Id = "hiver"). Recoloration seulement, textures
            // existantes section 1 du blueprint.
            int couchesRecolorees = 0;
            if (_terrain != null && _terrain.terrainData != null)
                foreach (var couche in
                         _terrain.terrainData.terrainLayers)
                {
                    if (couche == null) continue;
                    Vector4 remap;
                    switch (couche.name)
                    {
                        // Neige : remap froid, casse le jaune résiduel
                        // du soleil chaud runtime.
                        case "T4_hiver_sol":
                            remap = new Vector4(0.80f, 0.87f, 0.97f, 1f);
                            break;
                        // Roche : froide bleutée (la roche_mousse
                        // verdâtre jurait sur neige).
                        case "T4_hiver_roche":
                            remap = new Vector4(0.66f, 0.72f, 0.80f, 1f);
                            break;
                        // Terre chemin : désaturée sombre, lisible
                        // sur neige sans ruban brun chaud.
                        case "T4_hiver_terre":
                            remap = new Vector4(0.52f, 0.50f, 0.47f, 1f);
                            break;
                        // Ardoise = neige tassée des chemins (v3) :
                        // bleu-gris PÂLE désaturé, juste plus sombre
                        // que la neige vierge. L'ancien remap saturé
                        // (0.58,0.68,0.84) aurait lu en glace/rivière.
                        case "T4_hiver_secondaire":
                            remap = new Vector4(0.66f, 0.74f, 0.86f, 1f);
                            break;
                        default:
                            continue; // jamais une couche non-hiver
                    }
                    couche.diffuseRemapMin = Vector4.zero;
                    couche.diffuseRemapMax = remap;
                    EditorUtility.SetDirty(couche);
                    couchesRecolorees++;
                }

            // --- 3. Repaint alphamap ------------------------------
            // Ordre build : [0] neige, [1] roche, [2] terre chemin,
            // [3] ardoise (= neige tassée v3). Chemin en cloche
            // sans plateau : principale ~3,8 m de cœur tassé,
            // secondaires ~2,7 m, fondus 2,6/2,2 m — jamais la
            // bande brune continue de ~11 m de la v2.
            string bilanSplat = "splat non repeint";
            if (_terrain == null || _terrain.terrainData == null ||
                zone == null)
            {
                Debug.LogWarning("[Blueprint Z1 neige] Terrain ou " +
                    "données « hiver » introuvables : ambiance " +
                    "appliquée, splat inchangé.");
            }
            else if (!CouchesHiverValides(_terrain.terrainData,
                         out string couchesLues))
            {
                // V11 : noms ET ordre exigés — peindre les poids
                // sur des couches différentes écrirait la neige
                // tassée dans la terre. Abandon alphamap nommé,
                // le reste du pilote continue.
                Debug.LogWarning("[Blueprint Z1 neige v11] " +
                    "Alphamap abandonnée : couches lues [" +
                    couchesLues + "], attendues exactement " +
                    "[T4_hiver_sol, T4_hiver_roche, " +
                    "T4_hiver_terre, T4_hiver_secondaire] dans " +
                    "cet ordre. Splat inchangé.");
                bilanSplat = "alphamap abandonnée (couches [" +
                    couchesLues + "] != ordre T4_hiver_* attendu)";
            }
            else
            {
                var data = _terrain.terrainData;
                int res = data.alphamapResolution; // 256 au build T4
                // V11 : recalcul DÉTERMINISTE, tableau neuf. Avant,
                // wRoche relisait alpha[.,.,1] de la passe
                // précédente : chaque réapplication érodait /
                // déplaçait la roche (non idempotent).
                var alpha = new float[res, res, 4];
                Vector3 origine = _terrain.transform.position;
                Vector3 taille = data.size; // 224x22x152 (tablier +28)
                float inv = 1f / (res - 1);
                // V7 (Dave 13 h 10) : embranchements qui manquaient
                // au réseau déclaré — Lac Miroir n'avait aucun
                // chemin, cuir/cristal aucun accès, la place ne
                // rejoignait pas le chemin principal. Tracés de
                // neige tassée seulement, aucun ruban mesh.
                var embranchements = new[]
                {
                    // V8 (Dave 13 h 21) : le chemin ne s'arrete
                    // plus sur un rond au seuil. Il continue
                    // au-dela de chaque portail, dans le defile
                    // rocheux, jusqu'a sortir du cadre utile.
                    new[] { new Vector2(-28f, -20f),
                            new Vector2(-25f, -29f),
                            new Vector2(-24f, -36f),
                            new Vector2(-24f, -46f) },
                    new[] { new Vector2(20f, -24f),
                            new Vector2(28f, -12f) },
                    new[] { new Vector2(44f, -12f),
                            new Vector2(48f, -20f) },
                    new[] { new Vector2(-50f, 12f),
                            new Vector2(-36f, 18f),
                            new Vector2(-16f, 16f) },
                    new[] { new Vector2(40f, -36f),
                            new Vector2(48f, -36f),
                            new Vector2(56f, -36f) },
                    new[] { new Vector2(48f, -29f),
                            new Vector2(48f, -36f),
                            new Vector2(48f, -46f) },
                    new[] { new Vector2(-72f, -32f),
                            new Vector2(-80f, -32f),
                            new Vector2(-90f, -32f) },
                    new[] { new Vector2(72f, 32f),
                            new Vector2(80f, 32f),
                            new Vector2(90f, 32f) },
                };
                // Parvis tassés aux seuils et récoltes : la neige
                // est piétinée là où on passe, fondu large, jamais
                // une place vide uniforme.
                float[,] parvis =
                {
                    { -80f, -32f }, { 80f, 32f }, { 64f, 32f },
                    { -24f, -36f }, { 48f, -36f },
                    { -16f, 0f }, { 28f, -12f }, { 48f, -20f },
                    { -16f, 16f }, { -28f, -20f }, { 32f, 30f },
                };
                try
                {
                    for (int j = 0; j < res; j++)
                    {
                        if (j % 32 == 0)
                            EditorUtility.DisplayProgressBar(
                                "Blueprint Z1 — neige et chemins",
                                "Repaint alphamap " + res + "x" + res,
                                (float)j / res);
                        float v = j * inv;
                        float z = origine.z + v * taille.z;
                        for (int i = 0; i < res; i++)
                        {
                            float u = i * inv;
                            float x = origine.x + u * taille.x;

                            // Chemins v3 : cloche sans plateau (le
                            // poids plein uniforme faisait la
                            // « rivière »), bords irréguliers au
                            // bruit, plaques de neige qui traversent
                            // le tracé (usure discontinue).
                            float bordBruit = (Mathf.PerlinNoise(
                                x * 0.055f + 140f, z * 0.055f + 60f)
                                - 0.5f) * 1.7f;
                            float usure = 0.72f + 0.5f *
                                Mathf.PerlinNoise(x * 0.085f + 210f,
                                                  z * 0.085f + 95f);
                            float wChemin = 0f;
                            for (int c = 0; c < zone.Chemins.Length; c++)
                            {
                                float demi = c == 0 ? 1.7f : 1.2f;
                                float feather = c == 0 ? 3.2f : 2.8f;
                                var poly = zone.Chemins[c];
                                for (int s = 0; s + 1 < poly.Length; s++)
                                {
                                    float d = DistanceSegmentNeige(
                                        x, z, poly[s], poly[s + 1])
                                        + bordBruit;
                                    if (d >= demi + feather) continue;
                                    float w = (1f - LisseNeige(
                                        demi * 0.35f,
                                        demi + feather, d)) * usure;
                                    if (w > wChemin) wChemin = w;
                                }
                            }
                            for (int c = 0;
                                 c < embranchements.Length; c++)
                            {
                                var poly = embranchements[c];
                                for (int s = 0; s + 1 < poly.Length; s++)
                                {
                                    float d = DistanceSegmentNeige(
                                        x, z, poly[s], poly[s + 1])
                                        + bordBruit;
                                    if (d >= 3.55f) continue;
                                    float w = (1f - LisseNeige(
                                        0.4f, 3.55f, d)) * usure;
                                    if (w > wChemin) wChemin = w;
                                }
                            }
                            for (int c = 0;
                                 c < parvis.GetLength(0); c++)
                            {
                                float dx = x - parvis[c, 0];
                                float dz = z - parvis[c, 1];
                                float d = Mathf.Sqrt(dx * dx + dz * dz);
                                if (d >= 8f) continue;
                                float w = 0.62f *
                                    (1f - LisseNeige(2.5f, 8f, d));
                                if (w > wChemin) wChemin = w;
                            }
                            wChemin = Mathf.Clamp01(wChemin);

                            // Place de Givreval : neige tassée douce
                            // sous les pavés/maisons, fondu 4 m,
                            // terre quasi absente (v3).
                            float dPlaza = Mathf.Max(
                                Mathf.Abs(x - zone.PlazaCentre.x)
                                    - zone.PlazaTaille.x * 0.5f,
                                Mathf.Abs(z - zone.PlazaCentre.y)
                                    - zone.PlazaTaille.y * 0.5f);
                            float wPlaza = 0.5f *
                                (1f - LisseNeige(-2f, 4f, dPlaza));

                            // Plaques d'ardoise : Perlin grandes
                            // (~60 m) + octave fine, hors chemins et
                            // hors place, jamais un aplat contrasté.
                            float nArdoise =
                                Mathf.PerlinNoise(x * 0.016f + 90f,
                                                  z * 0.016f) * 0.75f +
                                Mathf.PerlinNoise(x * 0.05f + 31f,
                                                  z * 0.05f + 17f) * 0.25f;
                            float wArdoise = LisseNeige(
                                    0.52f, 0.78f, nArdoise) * 0.7f
                                * (1f - wChemin)
                                * (1f - LisseNeige(2f, -2f, dPlaza));

                            // Roche : pentes (normale terrain) +
                            // bordures/tablier relevé, couloirs de
                            // chemin exemptés. Déterministe (v11) :
                            // aucune relecture de l'alphamap
                            // précédente.
                            float pente = 1f -
                                data.GetInterpolatedNormal(u, v).y;
                            float bord = Mathf.Max(
                                LisseNeige(66f, 86f, Mathf.Abs(x)),
                                LisseNeige(34f, 50f, Mathf.Abs(z)));
                            float wRoche = Mathf.Max(
                                LisseNeige(0.05f, 0.20f, pente) * 1.2f,
                                bord * 0.8f);
                            wRoche *= (1f - wChemin * 0.9f);

                            // V4 : terre ZÉRO sur chemin et place.
                            // Même 16 % de chemin_terre suffisait
                            // à salir tout le tracé en sable brun
                            // sur les captures de Dave.
                            float wTasse = Mathf.Max(
                                wChemin * 0.95f, wPlaza);
                            wArdoise = Mathf.Max(wArdoise, wTasse);
                            float wTerre = 0f;
                            // Neige de fond variée, reculée en douceur
                            // seulement : la neige reste présente
                            // DANS le chemin (tassée, pas absente).
                            float wNeige = (0.85f + 0.3f *
                                    Mathf.PerlinNoise(x * 0.045f + 7f,
                                                      z * 0.045f + 3f))
                                * (1f - 0.55f * Mathf.Clamp01(
                                    Mathf.Max(wTasse,
                                        Mathf.Max(wArdoise, wRoche))));

                            float total = wNeige + wRoche + wTerre
                                        + wArdoise;
                            if (total <= 0.001f)
                            {
                                alpha[j, i, 0] = 1f;
                                alpha[j, i, 1] = 0f;
                                alpha[j, i, 2] = 0f;
                                alpha[j, i, 3] = 0f;
                            }
                            else
                            {
                                alpha[j, i, 0] = wNeige / total;
                                alpha[j, i, 1] = wRoche / total;
                                alpha[j, i, 2] = wTerre / total;
                                alpha[j, i, 3] = wArdoise / total;
                            }
                        }
                    }
                }
                finally
                {
                    EditorUtility.ClearProgressBar();
                }
                data.SetAlphamaps(0, 0, alpha);
                data.SetBaseMapDirty();
                EditorUtility.SetDirty(data);
                bilanSplat = "alphamap " + res + "x" + res +
                    " repeinte v8 (chemins neige tassée en cloche, " +
                    "fondus élargis, embranchements Lac Miroir / cuir / " +
                    "cristal / place, chemins prolongés dans les " +
                    "défilés rocheux des 4 portails, parvis tassés et " +
                    "récoltes, terre ZÉRO, " +
                    "ardoise pâle, roche pentes/bordures)";
            }

            // --- 3b. Rubans mesh des chemins (v3) -----------------
            // Les rubans opaques chemin_terre du build (3,6 m +
            // bord 6,2 m) sont la moitié visible de la « rivière ».
            // On les re-matérialise en dérivés neige tassée (même
            // texture, teinte pâle bleu-gris ; bord semi-
            // transparent). Matériaux partagés T4_Chemin*_eau
            // jamais modifiés : les autres zones eau sont intactes.
            string bilanRubans = RubansCheminsNeigeTassee();

            // --- 4. Bilan -----------------------------------------
            Debug.Log("[Blueprint Z1 neige] Ambiance froide : soleil " +
                "(0.90,0.95,1.05) x1.05 Soft, brume exp2 " +
                "(0.72,0.80,0.90) densité 0.0035 (base runtime " +
                "0.0047, météo Vent x0.75), ambient trilight froid " +
                "ciel (0.55,0.65,0.82) / équateur (0.45,0.52,0.66) " +
                "/ sol (0.30,0.34,0.44), réflexion 0.6, skybox " +
                "intacte. " + couchesRecolorees + " couche(s) " +
                "T4_hiver_* recolorée(s) (neige remap " +
                "(0.80,0.87,0.97), ardoise pâle neige tassée, " +
                "terre désaturée sombre, roche froide). " +
                bilanSplat + ". " + bilanRubans +
                ". Note : en Play, AmbianceZoneT2 réimpose sa teinte " +
                "soleil chaude jour/nuit ; brume, trilight, remaps " +
                "et splat froids survivent.");
        }

        static bool CouchesHiverValides(TerrainData data,
            out string couchesLues)
        {
            string[] attendues =
            {
                "T4_hiver_sol", "T4_hiver_roche",
                "T4_hiver_terre", "T4_hiver_secondaire",
            };
            var noms = new System.Collections.Generic.List<string>();
            if (data != null && data.terrainLayers != null)
                foreach (var couche in data.terrainLayers)
                    noms.Add(couche != null ? couche.name : "(null)");
            couchesLues = string.Join(", ", noms);
            if (data == null || data.alphamapLayers != 4 ||
                noms.Count != attendues.Length)
                return false;
            for (int i = 0; i < attendues.Length; i++)
                if (noms[i] != attendues[i]) return false;
            return true;
        }

        // V3 : rubans mesh « Chemin hiver réseau N segI
        // (chemin_terre|bord fondu) » de la scène Z1 seulement
        // (le pilote ouvre T4ValDeGivre avant d'appliquer).
        // V5 : inclure aussi les anneaux de terre hors réseau,
        // surtout « Berge de glace (terre sombre fondue) » autour
        // de la surface gelée (le cercle brun des captures Dave).
        // Dérivés créés une fois sous Blueprint/Materiaux.
        static string RubansCheminsNeigeTassee()
        {
            int nCentre = 0, nBord = 0, nAnneauxTerre = 0;
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(
                         FindObjectsInactive.Include,
                         FindObjectsSortMode.None))
            {
                if (SousDave(r.transform)) continue;
                string nom = r.gameObject.name;
                // Réseau de chemins + couronne/fondu de place +
                // berge de glace : même terre brune continue,
                // même correction. La berge n'est pas un chemin :
                // elle est désactivée, la transition vient de
                // l'alphamap neige tassée sous la glace.
                bool estAnneauTerre =
                    nom.StartsWith("Berge de glace") ||
                    nom.Contains("(terre sombre fondue)") ||
                    nom.Contains("(terre sombre)");
                bool estBord = nom.Contains("(bord fondu)") ||
                    nom.StartsWith("Fondu de place") ||
                    estAnneauTerre;
                bool estCentre = nom.Contains("(chemin_terre)") ||
                    nom.StartsWith("Couronne terre battue");
                if (!estBord && !estCentre) continue;
                if (estBord)
                {
                    // V4/V5 : bord/fondu/anneau terre DÉSACTIVÉ
                    // (réversible), même sans matériau. Le fondu
                    // vient de l'alphamap neige tassée ; le ruban
                    // large gardait une coulée sable visible.
                    r.enabled = false;
                    nBord++;
                    if (estAnneauTerre) nAnneauxTerre++;
                    EnregistrerInstance(r);
                }
                else
                {
                    // V7 : centre de ruban aussi désactivé
                    // (réversible). Même en texture neige, son bord
                    // géométrique coupait net sous les arches et
                    // aux changements de chemin (Dave 13 h 10).
                    // L'alphamap neige tassée porte seule le tracé,
                    // avec fondu et embranchements continus.
                    r.enabled = false;
                    nCentre++;
                    EnregistrerInstance(r);
                }
            }
            return "rubans chemins v7 : " + nCentre +
                " centre(s) désactivé(s) (alphamap seule) + " +
                nBord +
                " bord(s)/fondu(s)/anneau(x) terre désactivé(s), " +
                "dont " + nAnneauxTerre +
                " berge(s)/anneau(x) de glace " +
                "(originaux T4_Chemin*_eau intacts)";
        }

        static Material MateriauDeriveNeige(Material origine,
            string nom, Color teinte, bool transparent)
        {
            const string dossier = "Assets/Aubelia/Blueprint/Materiaux";
            string chemin = dossier + "/" + nom + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m == null)
            {
                if (!AssetDatabase.IsValidFolder(dossier))
                    AssetDatabase.CreateFolder(
                        "Assets/Aubelia/Blueprint", "Materiaux");
                m = new Material(origine.shader);
                AssetDatabase.CreateAsset(m, chemin);
            }
            // V4 : VRAIE texture neige existante, pas une teinte
            // sur chemin_terre. Normal/occlusion/metal de la
            // terre retirés (ils gardaient le grain de sable).
            var neige = AssetDatabase.LoadAssetAtPath<Texture2D>(
                "Assets/Aubelia/PortComplet/Monde/T4/" +
                "TexturesDediees/sol_hiver_patch.png");
            if (neige != null)
            {
                if (m.HasProperty("_BaseMap"))
                {
                    m.SetTexture("_BaseMap", neige);
                    m.SetTextureScale("_BaseMap",
                        new Vector2(2f, 2f));
                }
                if (m.HasProperty("_MainTex"))
                    m.SetTexture("_MainTex", neige);
            }
            foreach (string prop in new[] { "_BumpMap",
                         "_MetallicGlossMap", "_OcclusionMap" })
                if (m.HasProperty(prop))
                    m.SetTexture(prop, null);
            m.DisableKeyword("_NORMALMAP");
            m.SetColor("_BaseColor", teinte);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 0.10f);
            m.SetFloat("_Cull", 0f);
            if (transparent)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend",
                    (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend",
                    (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = 3000;
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static float LisseNeige(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static float DistanceSegmentNeige(float x, float z,
            Vector2 a, Vector2 b)
        {
            float abx = b.x - a.x, abz = b.y - a.y;
            float carre = abx * abx + abz * abz;
            float t = carre < 0.001f ? 0f : Mathf.Clamp01(
                ((x - a.x) * abx + (z - a.y) * abz) / carre);
            float dx = x - (a.x + abx * t);
            float dz = z - (a.y + abz * t);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
