// Aubelia Online — T5 Monde/Perf/Durcissement : validation
// éditeur des registres T5 (parité, budgets, préréglages,
// défauts, checklist) + estimation draw calls de la scène
// ouverte. Contrôle éditeur seulement, pas un Play Mode :
// le verdict moteur/perf se fait sur le PC de Dave.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Monde.T5.Editor
{
    public static class ValiderT5MondePerf
    {
        [MenuItem("Aubelia/T5/Monde/Valider parité, perf et durcissement")]
        public static void Valider()
        {
            var problemes = new List<string>();

            // Parité : chaque ligne complète, états couverts.
            foreach (var l in DonneesPariteT5.Lignes)
                if (string.IsNullOrEmpty(l.Domaine) ||
                    string.IsNullOrEmpty(l.Preuve) ||
                    string.IsNullOrEmpty(l.Reste))
                    problemes.Add("Parité incomplète : " + l.Domaine);
            if (DonneesPariteT5.Lignes.Length < 12)
                problemes.Add("Parité : moins de 12 domaines");

            // Budgets cohérents (plafonds RTX 3050).
            problemes.AddRange(BudgetsPerfMondeT5.VerifierCoherence());
            if (BudgetsPerfMondeT5.ConseilsLodOcclusion.Length < 8)
                problemes.Add("Conseils LOD/occlusion incomplets");

            // Préréglages monotones Faible -> Ultra.
            var p = PrereglagesGraphiquesT5.Tous;
            for (int i = 1; i < p.Length; i++)
            {
                if (p[i].OmbresDistanceM < p[i - 1].OmbresDistanceM)
                    problemes.Add("Préréglage " + p[i].Nom +
                        " : ombres non monotones");
                if (p[i].LodBias < p[i - 1].LodBias)
                    problemes.Add("Préréglage " + p[i].Nom +
                        " : LOD bias non monotone");
                if (p[i].TextureMipmapLimite >
                    p[i - 1].TextureMipmapLimite)
                    problemes.Add("Préréglage " + p[i].Nom +
                        " : textures dégradées vs niveau inférieur");
            }
            if (PrereglagesGraphiquesT5.ParDefaut !=
                PrereglagesGraphiquesT5.Moyen)
                problemes.Add("Défaut graphique != Moyen RTX 3050");

            // Défauts priorisés, P0 présents et nommés.
            int p0 = 0;
            var ids = new HashSet<string>();
            foreach (var d in RegistreDefautsArtT5.Tous)
            {
                if (!ids.Add(d.Id))
                    problemes.Add("Défaut en double : " + d.Id);
                if (d.Priorite == 0) p0++;
                if (string.IsNullOrEmpty(d.PreuveExigee))
                    problemes.Add("Défaut sans preuve exigée : " +
                        d.Id);
            }
            if (p0 == 0)
                problemes.Add("Aucun défaut P0 : registre suspect");

            // Checklist build + verdicts non vides.
            if (ChecklistBuildWindowsT5.Etapes.Length < 6)
                problemes.Add("Checklist build incomplète");
            if (ChecklistBuildWindowsT5.PlanVerdictsDave.Length < 5)
                problemes.Add("Plan de verdicts incomplet");

            // Scène ouverte : estimation renderers/matériaux
            // (proxy draw calls, à confirmer au Frame Debugger).
            var renderers = Object.FindObjectsByType<Renderer>(
                FindObjectsSortMode.None);
            var materiaux = new HashSet<Material>();
            int lodGroups = Object.FindObjectsByType<LODGroup>(
                FindObjectsSortMode.None).Length;
            foreach (var r in renderers)
                foreach (var m in r.sharedMaterials)
                    if (m != null) materiaux.Add(m);

            string bilan =
                "T5 Monde/Perf : parité " +
                DonneesPariteT5.Lignes.Length + " domaines, " +
                "budgets " + BudgetsPerfMondeT5.Zones.Length +
                " familles, préréglages " + p.Length +
                " (défaut Moyen), défauts " +
                RegistreDefautsArtT5.Tous.Length + " (" + p0 +
                " P0), checklist " +
                ChecklistBuildWindowsT5.Etapes.Length +
                " phases. Scène ouverte : " + renderers.Length +
                " renderers, " + materiaux.Count +
                " matériaux, " + lodGroups + " LODGroup " +
                "(nature P1 : 1 par pose depuis PERF/LOD, Docs/perf-lod.md).";
            if (problemes.Count == 0)
                Debug.Log("[Aubelia T5] OK — " + bilan);
            else
                Debug.LogError("[Aubelia T5] " + problemes.Count +
                    " problème(s) :\n- " +
                    string.Join("\n- ", problemes) + "\n" + bilan);
        }

        [MenuItem("Aubelia/T5/Monde/Appliquer préréglage Moyen (RTX 3050)")]
        public static void AppliquerMoyen()
        {
            var p = PrereglagesGraphiquesT5.Appliquer(
                PrereglagesGraphiquesT5.Moyen);
            Debug.Log("[Aubelia T5] Préréglage appliqué : " +
                p.Nom + " (render scale URP cible " +
                p.RenderScaleUrp + ", MSAA cible " +
                p.AntiAliasing + " — brancher sur l'asset URP).");
        }
    }
}
