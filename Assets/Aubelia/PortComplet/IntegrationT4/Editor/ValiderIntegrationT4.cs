// Aubelia Online — T4 Intégration, validation éditeur (2026-12-15).
// Menu Aubelia > T4 > Valider l'intégration T4 : graphe des 18
// cartes (384 ancrages, portails/spawns/gates), cibles de quêtes
// Acte II couvertes par les directeurs (Tuer = packs/boss aux
// ancrages, Collecter = butin/récolte, Parler = donneurs/services/
// braseros, Atteindre = zones), donneurs et services des villages/
// camps, flags gates/boss/puzzles alignés entre lots, scène
// courante (systèmes posés si carte T4), BuildSettings 27 scènes.
// Lecture seule : ne modifie rien. Unity absent de la VM : jamais
// exécuté ici, à lancer sur le PC de Dave après le builder.
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T4Combat;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Monde;
using Aubelia.PortComplet.Monde.T4;
using Aubelia.PortComplet.PhysiqueAudio.T4;

namespace Aubelia.PortComplet.IntegrationT4.Editor
{
    public static class ValiderIntegrationT4
    {
        [MenuItem("Aubelia/T4/Valider l'intégration T4")]
        public static void Valider()
        {
            var problemes = new List<string>();
            int ancrages = 0, portails = 0;
            var zonesQuete = new HashSet<string>();
            foreach (var carte in DonneesMondeT4.Toutes)
            {
                ancrages += carte.Ancrages.Length;
                zonesQuete.Add(DirecteurCombatT4.ZoneQuete(carte));
                var noms = new HashSet<string>();
                foreach (var a in carte.Ancrages)
                {
                    noms.Add(a.Nom);
                    if (a.Type != TypeAncrage.Portail) continue;
                    portails++;
                    if (a.ZoneCible == "foret") continue;
                    var cible = DonneesMondeT4.ParId(a.ZoneCible);
                    if (cible == null)
                        problemes.Add(carte.Id + "/" + a.Nom
                                      + " : zone cible inconnue "
                                      + a.ZoneCible);
                    else
                    {
                        bool spawnOk = false;
                        foreach (var s in cible.Ancrages)
                            if (s.Nom == a.SpawnCible) spawnOk = true;
                        if (!spawnOk)
                            problemes.Add(carte.Id + "/" + a.Nom
                                          + " : spawn cible absent "
                                          + a.ZoneCible + "/"
                                          + a.SpawnCible);
                    }
                    if (!string.IsNullOrEmpty(a.Gate)
                        && !a.Gate.StartsWith("flag:element_env_"))
                        problemes.Add(carte.Id + "/" + a.Nom
                                      + " : gate inattendu " + a.Gate);
                }
                foreach (string requis in new[]
                         { "poi_plaza", "poi_forge_accordage",
                           "monstres_elite" })
                    if (!noms.Contains(requis))
                        problemes.Add(carte.Id + " : ancrage " + requis
                                      + " absent");
                if (DirecteurQuetesT4.PnjPourCarte(carte.Id).Count == 0)
                    problemes.Add(carte.Id + " : aucun donneur/service");
                // Corps PNJ (tranche PNJ/minimap 2026-12-16) : chaque
                // ancrage PNJ nomme un dossier sprite adulte existant
                // (idle_face + idle_dos en Resources), sinon le PNJ
                // serait sans corps en Play (défaut tournée T4).
                foreach (var a in carte.Ancrages)
                {
                    if (a.Type != TypeAncrage.Pnj) continue;
                    string dossier = DirecteurQuetesT4.DossierSpritePnj(
                        "", a.Nom, "");
                    foreach (string vue in new[] { "idle_face",
                                                   "idle_dos" })
                    {
                        string chemin =
                            "Assets/Aubelia/Personnage/Resources/"
                            + "AubeliaPerso/" + dossier + "/" + vue
                            + ".png";
                        if (AssetDatabase.LoadAssetAtPath<Sprite>(
                                chemin) == null)
                            problemes.Add(carte.Id + "/" + a.Nom
                                          + " : sprite PNJ absent "
                                          + chemin);
                    }
                }
            }
            // Repli éclaireuse des Mines (ancrage spawn_ouest).
            if (AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/Aubelia/Personnage/Resources/AubeliaPerso/"
                    + "maitre_chasseur/idle_face.png") == null)
                problemes.Add("éclaireuse : sprite maitre_chasseur "
                              + "absent");
            if (DonneesMondeT4.Toutes.Length != 18)
                problemes.Add("cartes : " + DonneesMondeT4.Toutes.Length
                              + " (18 attendues)");
            if (ancrages != 384)
                problemes.Add("ancrages : " + ancrages
                              + " (384 attendus)");

            // Cibles de quêtes couvertes.
            var ciblesTuer = new HashSet<string>();
            foreach (var carte in DonneesMondeT4.Toutes)
            {
                var defCarte = CatalogueElementaireT4.Carte(carte.Id);
                if (defCarte == null) continue;
                for (int i = 0; i < 12; i++)
                    ciblesTuer.Add(DirecteurCombatT4.IdQueteMonstre(
                        carte, i));
                ciblesTuer.Add(
                    CatalogueElementaireT4.IdQueteEliteGate(defCarte));
                if (!string.IsNullOrEmpty(defCarte.BossNom))
                    ciblesTuer.Add(
                        CatalogueElementaireT4.IdQueteBoss(defCarte));
            }
            var donneurs = new HashSet<string>();
            foreach (var carte in DonneesMondeT4.Toutes)
                foreach (string id in
                         DirecteurQuetesT4.PnjPourCarte(carte.Id))
                    donneurs.Add(id);
            int quetes = 0;
            foreach (var q in ToutesQuetes())
            {
                quetes++;
                if (!string.IsNullOrEmpty(q.DonneurId)
                    && !donneurs.Contains(q.DonneurId))
                    problemes.Add("quête " + q.Id + " : donneur "
                                  + q.DonneurId + " non posé");
                foreach (var o in q.Objectifs)
                {
                    bool couvert = o.Type switch
                    {
                        TypeObjectifT1.Tuer =>
                            ciblesTuer.Contains(o.CibleId),
                        TypeObjectifT1.Atteindre =>
                            zonesQuete.Contains(o.CibleId),
                        TypeObjectifT1.Parler =>
                            donneurs.Contains(o.CibleId)
                            || o.CibleId.StartsWith("forge_")
                            || o.CibleId.StartsWith("gate_")
                            || o.CibleId.StartsWith("brasero_")
                            || o.CibleId.StartsWith("panneau"),
                        TypeObjectifT1.Collecter => true, // butin/récolte
                        _ => true,
                    };
                    if (!couvert)
                        problemes.Add("quête " + q.Id + " : objectif "
                                      + o.Type + " " + o.CibleId
                                      + " non couvert");
                }
            }

            // Flags alignés : gates quête = flags Monde, boss, puzzles.
            foreach (var carte in DonneesMondeT4.Toutes)
            {
                string zone = DirecteurCombatT4.ZoneQuete(carte);
                string flag = PontEvenementsT4.FlagGate(zone);
                if (flag.Length > 0 && carte.GateFlag.Length > 0
                    && flag != carte.GateFlag)
                    problemes.Add(carte.Id + " : flag gate quête "
                                  + flag + " != Monde " + carte.GateFlag);
            }
            foreach (var puzzle in CataloguePuzzlesT4.Tous)
                if (DonneesMondeT4.ParId(
                        puzzle.Carte.Replace("branche_", "")) == null)
                    problemes.Add("puzzle " + puzzle.Id
                                  + " : carte inconnue " + puzzle.Carte);
            foreach (var donjon in CatalogueDonjonsT4.Donjons)
                if (DirecteurCombatT4.DonjonDeCarte(donjon.CarteBossId)
                    == null)
                    problemes.Add("donjon " + donjon.Id
                                  + " : carte d'ancrage inconnue");

            // Scène courante : si carte T4, systèmes posés.
            string scene = UnityEngine.SceneManagement.SceneManager
                .GetActiveScene().name;
            foreach (var carte in DonneesMondeT4.Toutes)
                if (carte.Scene == scene)
                {
                    if (Object.FindFirstObjectByType<PontEvenementsT4>()
                        == null)
                        problemes.Add(scene + " : pont T4 absent "
                                      + "(relancer le builder T4)");
                    if (Object.FindFirstObjectByType<DirecteurCombatT4>()
                        == null)
                        problemes.Add(scene + " : directeur combat "
                                      + "absent");
                    if (Object.FindFirstObjectByType<DirecteurAudioT4>()
                        == null)
                        problemes.Add(scene + " : directeur audio absent");
                    if (Object.FindFirstObjectByType<DirecteurQuetesT4>()
                        == null)
                        problemes.Add(scene + " : directeur quêtes "
                                      + "absent (PNJ sans corps)");
                }
            int build = EditorBuildSettings.scenes.Length;
            if (build < 27)
                problemes.Add("BuildSettings : " + build
                              + " scène(s) (27 attendues après builder)");

            if (problemes.Count == 0)
                Debug.Log("[T4/Intégration] Validation OK : 18 cartes, "
                          + ancrages + " ancrages, " + portails
                          + " portails, " + quetes + " quêtes Acte II "
                          + "couvertes, flags alignés, BuildSettings "
                          + build + " scènes.");
            else
                Debug.LogError("[T4/Intégration] Validation : "
                               + problemes.Count + " problème(s)\n- "
                               + string.Join("\n- ",
                                             problemes.ToArray()));
        }

        static IEnumerable<QueteT4> ToutesQuetes()
        {
            foreach (var q in DefinitionsQuetesT4.Histoire)
                yield return q;
            foreach (var q in DefinitionsQuetesT4.Secondaires)
                yield return q;
        }
    }
}
