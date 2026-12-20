using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T4Combat.Editor
{
    /// <summary>
    /// Validation éditeur du lot COMBAT/SPÉCIALISATION T4 :
    /// spécialisation niveau 30 (8 classes d'évolution, 2 branches
    /// chacune, sorts mutés et ultimes présents au catalogue avec
    /// placement Dave), monde élémentaire 6 cartes + 12 branches
    /// (niveaux/paliers/éléments/gates, 4 monstres par carte,
    /// faiblesses et accordages), boss de branche et Gardien du
    /// Cœur niveau 46, donjons multi-éléments 2 terre + 2 feu
    /// (3 ailes d'éléments distincts), scaling de groupe.
    /// À exécuter sur le PC de Dave (Unity absent de la VM, aucun
    /// Play prétendu).
    /// </summary>
    public static class ValidationT4Combat
    {
        [MenuItem("Aubelia/Port complet/Valider combat et spécialisation T4")]
        public static void Valider()
        {
            var erreurs = new List<string>();
            var infos = new List<string>();
            CatalogueGameplay cat;
            try { cat = CatalogueGameplay.Charger(); }
            catch (System.Exception e)
            {
                EditorUtility.DisplayDialog("Validation T4 combat",
                    "Catalogue illisible : " + e.Message, "OK");
                return;
            }

            // Spécialisation : 16 branches, 2 par évolution, sorts réels.
            string[] evolutions =
            {
                "garde_brume", "lame_cendres", "pisteur_sylvestre",
                "fauconnier_falaises", "geomancien_profondeurs",
                "tisseur_echos", "veilleur_aube", "passeur_ombres",
            };
            if (CatalogueEffetsSpecialisationT4.Branches.Length != 16)
                erreurs.Add("Branches spécialisation : "
                    + CatalogueEffetsSpecialisationT4.Branches.Length
                    + " (attendu 16)");
            foreach (string evolution in evolutions)
            {
                var branches =
                    CatalogueEffetsSpecialisationT4.PourClasse(evolution);
                if (branches.Length != 2)
                    erreurs.Add(evolution + " : " + branches.Length
                        + " branches (attendu 2)");
                foreach (var b in branches)
                {
                    var sort = cat.Sort(b.SortMuteSlug);
                    if (sort == null || sort.classe != evolution)
                        erreurs.Add(b.Id + " : sort muté "
                            + b.SortMuteSlug + " absent ou autre classe");
                    else if (sort.placement == "target"
                             && !sort.impactCentreTorse)
                        erreurs.Add(b.Id + " : " + sort.slug
                            + " target sans impact torse (règle Dave)");
                    else if (sort.placement == "zone"
                             && !(sort.stripBack && sort.stripFront))
                        erreurs.Add(b.Id + " : " + sort.slug
                            + " zone sans couches back/front");
                    var ultime = cat.Sort(b.UltimeSlug);
                    if (ultime == null || ultime.classe != evolution
                        || ultime.type != "ultime")
                        erreurs.Add(b.Id + " : ultime " + b.UltimeSlug
                            + " absent ou autre classe");
                }
            }
            infos.Add("Spécialisation niveau "
                + CatalogueEffetsSpecialisationT4.NiveauSpecialisation
                + " : 16 branches vérifiées");

            // Choix de branche : refus avant 30, accepté à 30 débloqué.
            var gestion = new GestionSpecialisationT4();
            gestion.DefinirClasseEvolution("garde_brume");
            if (gestion.Choisir("garde_brume_rempart", 29, true, false, 0,
                    out _, out _))
                erreurs.Add("Spécialisation acceptée avant le niveau 30");
            if (!gestion.Choisir("garde_brume_rempart", 30, true, false, 0,
                    out _, out string raison))
                erreurs.Add("Spécialisation refusée à 30 : " + raison);
            if (gestion.Choisir("lame_cendres_duel", 30, true, true, 9999,
                    out _, out _))
                erreurs.Add("Branche d'une autre classe acceptée");

            // Cartes élémentaires : 6 + 12, données Godot.
            int principales = 0, branchesCartes = 0, boss = 0;
            foreach (var carte in CatalogueElementaireT4.Cartes)
            {
                if (carte.EstBranche) branchesCartes++;
                else principales++;
                if (carte.Monstres.Length != 4)
                    erreurs.Add(carte.Id + " : " + carte.Monstres.Length
                        + " monstres (attendu 4)");
                if (CatalogueElementaireT4.FaiblessesPour(carte.Element)
                        .Length == 0)
                    erreurs.Add(carte.Id + " : élément " + carte.Element
                        + " sans faiblesse");
                if (!string.IsNullOrEmpty(carte.Gate)
                    && string.IsNullOrEmpty(
                        CatalogueElementaireT4.AccordageGate(carte)))
                    erreurs.Add(carte.Id + " : gate " + carte.Gate
                        + " sans accordage");
                if (!string.IsNullOrEmpty(carte.BossNom))
                {
                    boss++;
                    var def = CatalogueElementaireT4.CreerBoss(carte,
                        false);
                    if (!def.Boss || def.PvMax <= 0)
                        erreurs.Add(carte.Id + " : boss invalide");
                }
                var monstre = CatalogueElementaireT4.CreerMonstre(carte,
                    0, false, false);
                if (monstre.Element != carte.Element)
                    erreurs.Add(carte.Id
                        + " : élément monstre != élément carte");
            }
            if (principales != 6 || branchesCartes != 12)
                erreurs.Add("Cartes : " + principales + " principales, "
                    + branchesCartes + " branches (attendu 6 + 12)");
            infos.Add("Cartes élémentaires : 6 + 12, boss : " + boss);

            // Gardien du Cœur : stats Godot exactes.
            var coeur = CatalogueElementaireT4.Carte("coeur");
            var gardien = CatalogueElementaireT4.CreerBoss(coeur, false);
            if (gardien.Niveau != 46 || gardien.PvMax != 16000
                || gardien.Degats != 34 || gardien.Experience != 2500
                || gardien.OrMin != 800)
                erreurs.Add("Gardien du Cœur != Godot (46/16000/34/2500/800) : "
                    + gardien.Niveau + "/" + gardien.PvMax + "/"
                    + gardien.Degats + "/" + gardien.Experience + "/"
                    + gardien.OrMin);

            // Donjons : 2 terre + 2 feu, 3 ailes distinctes, groupe.
            int terre = 0, feu = 0;
            foreach (var donjon in CatalogueDonjonsT4.Donjons)
            {
                if (donjon.ElementPrincipal == "terre") terre++;
                else if (donjon.ElementPrincipal == "feu") feu++;
                var elements = new HashSet<string>();
                foreach (var aile in donjon.Ailes)
                {
                    elements.Add(aile.Element);
                    if (CatalogueElementaireT4.Carte(aile.CarteSourceId)
                            == null)
                        erreurs.Add(donjon.Id + " : aile " + aile.Id
                            + " carte source inconnue "
                            + aile.CarteSourceId);
                }
                if (donjon.Ailes.Length != 3 || elements.Count != 3)
                    erreurs.Add(donjon.Id
                        + " : ailes/éléments != 3 distincts");
                var session = new SessionDonjonT4();
                var solo = new SourceGroupeFixeT4(new MembreGroupeT4
                {
                    Id = "joueur", Niveau = donjon.Niveau,
                    AccordageId = "braise",
                });
                if (!session.Ouvrir(donjon, solo, out string refus))
                    erreurs.Add(donjon.Id + " : ouverture solo refusée : "
                        + refus);
                else if (session.BossAccessible)
                    erreurs.Add(donjon.Id
                        + " : boss accessible ailes non terminées");
            }
            if (terre != 2 || feu != 2)
                erreurs.Add("Donjons terre/feu : " + terre + "/" + feu
                    + " (attendu 2/2)");
            if (CatalogueDonjonsT4.MultPv(1) != 1f
                || CatalogueDonjonsT4.MultPv(4) <= 2f)
                erreurs.Add("Scaling groupe PV inattendu");
            infos.Add("Donjons multi-éléments : 2 terre + 2 feu vérifiés");

            string rapport = string.Join("\n", infos)
                + "\n\nErreurs : " + erreurs.Count
                + (erreurs.Count > 0
                    ? "\n" + string.Join("\n", erreurs) : "");
            Debug.Log("Validation T4 combat\n" + rapport);
            EditorUtility.DisplayDialog("Validation T4 combat", rapport,
                "OK");
        }
    }
}
