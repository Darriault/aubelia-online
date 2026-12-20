using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T1Combat.Editor
{
    /// <summary>
    /// Validation éditeur du lot PERSONNAGES + COMBAT T1 : sorts T1 présents
    /// au catalogue avec placements du modèle Dave, définitions monstres/PNJ
    /// cohérentes, sprites directionnels chargeables (joueur, aubergiste,
    /// slime, lapin, gobelin), strips FX du présentateur présents.
    /// À exécuter sur le PC de Dave (Unity absent de la VM).
    /// </summary>
    public static class ValidationT1Combat
    {
        [MenuItem("Aubelia/Port complet/Valider personnages et combat T1")]
        public static void Valider()
        {
            var erreurs = new List<string>();
            var infos = new List<string>();
            CatalogueGameplay cat;
            try { cat = CatalogueGameplay.Charger(); }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Validation T1 combat",
                    "Catalogue illisible : " + e.Message, "OK");
                return;
            }

            // Sorts T1 : sans classe + Écuyer, placements attendus.
            var sortsAttendus = new Dictionary<string, string>
            {
                { "petit_soin", "self" }, { "frappe_maladroite", "front" },
                { "frappe_franche", "target" }, { "provocation_du_chemin", "self" },
                { "pas_d_arme", "dash" }, { "garde_levee", "front" },
                { "serment_du_premier_pas", "self" },
            };
            foreach (var kv in sortsAttendus)
            {
                var s = cat.Sort(kv.Key);
                if (s == null) { erreurs.Add("Sort T1 absent du catalogue : " + kv.Key); continue; }
                if (s.placement != kv.Value)
                    erreurs.Add("Sort " + kv.Key + " placement " + s.placement
                                + " (attendu " + kv.Value + ")");
                if (kv.Key == "frappe_franche" && !s.impactCentreTorse)
                    erreurs.Add("Frappe franche : impactCentreTorse doit être vrai (règle Dave)");
            }
            infos.Add("Sorts T1 vérifiés : " + sortsAttendus.Count);

            // Monstres Abords.
            foreach (var def in CatalogueMonstresT1.Tous)
            {
                if (def.PvMax <= 0 || def.Experience <= 0)
                    erreurs.Add("Monstre " + def.Id + " : PV/exp invalides");
                if (Resources.Load<Sprite>("AubeliaPerso/" + def.DossierSprite + "/idle_face") == null)
                    erreurs.Add("Sprite monstre introuvable : AubeliaPerso/"
                                + def.DossierSprite + "/idle_face");
            }
            if (CatalogueMonstresT1.Lapin.Degats != 0
                || CatalogueMonstresT1.Lapin.RayonAggro != 0f)
                erreurs.Add("Lapin des prés doit rester paisible (dégâts/aggro 0, Godot)");
            infos.Add("Monstres T1 : slime, lapin, gobelin");

            // PNJ : ids uniques, aubergiste ancre avec sprite.
            var ids = new HashSet<string>();
            foreach (var def in RegistrePnjT1.Tous)
            {
                if (!ids.Add(def.Id)) erreurs.Add("PNJ id en double : " + def.Id);
                if (string.IsNullOrEmpty(def.AncrageMonde))
                    erreurs.Add("PNJ " + def.Id + " sans ancrage Monde");
            }
            if (Resources.Load<Sprite>("AubeliaPerso/aubergiste/idle_face") == null)
                erreurs.Add("Sprite aubergiste (ancre) introuvable");
            if (Resources.Load<Sprite>("AubeliaPerso/joueur/idle_face") == null)
                erreurs.Add("Sprite joueur introuvable");
            // Art P0 : chaque donneur T1 a un corps 4 directions chargeable,
            // et la joueuse fille (femme-1) aussi.
            foreach (var def in RegistrePnjT1.Tous)
            {
                if (string.IsNullOrEmpty(def.DossierSprite))
                { erreurs.Add("PNJ " + def.Id + " sans corps (art P0)"); continue; }
                foreach (var dir in new[] { "face", "dos", "profil-est", "profil-ouest" })
                    if (Resources.Load<Sprite>("AubeliaPerso/" + def.DossierSprite
                            + "/idle_" + dir) == null)
                        erreurs.Add("Sprite PNJ introuvable : " + def.Id
                                    + " idle_" + dir);
            }
            foreach (var chemin in new[]
                     {
                         "AubeliaPerso/joueur_fille/idle_face",
                         "AubeliaPerso/joueur_fille/idle_dos",
                         "AubeliaPerso/joueur_fille/idle_profil-est",
                         "AubeliaPerso/joueur_fille/idle_profil-ouest",
                     })
                if (Resources.Load<Sprite>(chemin) == null)
                    erreurs.Add("Sprite joueuse fille introuvable : " + chemin);
            infos.Add("PNJ T1 : " + RegistrePnjT1.Tous.Length + " donneurs/ancres");

            // Strips FX utilisés par PresentateurVfxT1.
            foreach (var strip in new[] { "frappe_franche", "enduction_de_braise", "petit_soin" })
                if (Resources.Load<Sprite>("AubeliaPerso/fx/" + strip + "_1") == null)
                    erreurs.Add("Strip FX introuvable : " + strip);
            foreach (var sprite in new[] { "braise", "telegraph_ring", "zone_disc" })
                if (Resources.Load<Sprite>("AubeliaPerso/fx/" + sprite) == null)
                    erreurs.Add("Sprite FX introuvable : " + sprite);

            string resume = (erreurs.Count == 0
                    ? "T1 personnages/combat : aucune erreur.\n"
                    : "T1 personnages/combat : " + erreurs.Count + " erreur(s).\n")
                + string.Join("\n", infos)
                + (erreurs.Count > 0 ? "\n\n" + string.Join("\n", erreurs) : "");
            Debug.Log(resume);
            EditorUtility.DisplayDialog("Validation T1 combat", resume, "OK");
        }
    }
}
