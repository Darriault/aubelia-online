// Tracker HUD alimente par TOUTES les tranches (audit interface
// 2026-12-16, P0) : avant, QuestHud ne recevait que la quete T1 puis
// un texte statique "Chaine 1-10 terminee" pour toujours, et le
// bouton Suivre des livres T2-T5 ne montrait rien a l'ecran.
// Ici : quete T1 courante (si pas terminee) + suivies T2/T3/T4/T5
// (auto-suivies a l'acceptation, BasculerSuivi dans les livres),
// plafond coherent 5, objectifs et progression reels des chaines.
// Appele par chaque assembleur T2-T5 sur EtatChange ; l'ordre
// d'abonnement fait que cet agregat ecrase l'alimentation T1 seule.
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Combat;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.Gameplay.T5Quetes;
using UnityEngine;

namespace Aubelia.UI
{
    public static class TrackerQuetesAubelia
    {
        public const int SuiviMax = 5;

        static void Guidage(TrackedQuest suivie, string queteId,
            string cibleId, string libelle, bool donneur,
            bool prete = false)
        {
            if (string.IsNullOrEmpty(cibleId)) return;
            suivie.guidanceQuestId = queteId ?? "";
            suivie.guidanceTargetId = cibleId;
            suivie.guidanceLabel = libelle ?? "";
            suivie.guidanceIsGiver = donneur;
            suivie.guidanceReady = prete;
            suivie.guidancePriority =
                queteId == ReglagesAubelia.QueteSelectionneeGuidage
                    ? 0 : 1;
        }

        public static void Rafraichir()
        {
            var hud = Object.FindFirstObjectByType<QuestHud>();
            if (hud == null) return;
            var suivies = new List<TrackedQuest>();

            var t1 = Object.FindFirstObjectByType<CoordinateurT1>();
            if (t1 != null && t1.Chaine != null && t1.Chaine.Courante != null)
            {
                var chaine = t1.Chaine;
                var q = chaine.Courante;
                var suivie = new TrackedQuest(q.titre,
                    $"{q.chapitre} — {q.lieuFin}");
                if (chaine.EnAttenteNiveau)
                    suivie.objectives.Add(new QuestObjective(
                        $"Atteindre le niveau {q.niveau}",
                        t1.Joueur.Niveau, q.niveau));
                else if (!chaine.Active)
                {
                    suivie.objectives.Add(new QuestObjective(
                        $"Parler à {q.donneur} ({q.lieuDepart})", 0, 1));
                    var donneurs = RegistreT1.Donneurs(q.id);
                    if (donneurs.Length > 0)
                        Guidage(suivie, q.id, donneurs[0].PnjId,
                                donneurs[0].Nom, true);
                    // Distance reelle au donneur present en scene
                    // (avant : distanceMeters jamais alimente, le
                    // tracker n'affichait jamais de distance).
                    foreach (var d in RegistreT1.Donneurs(q.id))
                    {
                        var pnj = PnjT1.ParId(d.PnjId) ?? PnjT1.ParId(
                            d.PnjId.StartsWith("pnj_")
                                ? d.PnjId.Substring(4) : d.PnjId);
                        if (pnj == null) continue;
                        var pos = pnj.transform.position;
                        suivie.distanceMeters = Vector2.Distance(
                            new Vector2(t1.Joueur.PosX, t1.Joueur.PosZ),
                            new Vector2(pos.x, pos.z));
                        break;
                    }
                }
                else
                {
                    var objs = chaine.Objectifs(q);
                    for (int i = 0; i < objs.Count; i++)
                    {
                        suivie.objectives.Add(new QuestObjective(
                            objs[i].Libelle, chaine.ProgressionDe(i),
                            objs[i].Quantite));
                        if (string.IsNullOrEmpty(suivie.guidanceTargetId)
                            && chaine.ProgressionDe(i) < objs[i].Quantite
                            && objs[i].Type != TypeObjectifT1.Choisir)
                            Guidage(suivie, q.id, objs[i].CibleId,
                                    objs[i].Libelle, false);
                    }
                    if (chaine.PreteARendre)
                    {
                        // Prête à remettre : retour au donneur (? doré).
                        // q05 : le maître de la classe choisie.
                        var donneurs = RegistreT1.Donneurs(q.id);
                        var donneur = donneurs.Length > 0
                            ? donneurs[0] : null;
                        if (chaine.Choix.TryGetValue("classe",
                                out string classe))
                            foreach (var d in donneurs)
                                if (d.PnjId == "pnj_maitre_" + classe)
                                    donneur = d;
                        string nom = donneur != null
                            ? donneur.Nom : q.donneur;
                        suivie.objectives.Add(new QuestObjective(
                            $"Retourner voir {nom}", 0, 1));
                        if (donneur != null)
                            Guidage(suivie, q.id, donneur.PnjId,
                                    $"Retourner voir {nom}", true,
                                    prete: true);
                    }
                }
                suivies.Add(suivie);
            }

            // Quête T1 sélectionnée au livre (Dave, 2026-12-19) :
            // si ce n'est pas la courante, elle entre quand même
            // au tracker avec guidage vers son donneur (sauf si
            // déjà terminée) — sélectionner = suivre.
            if (t1 != null && t1.Chaine != null
                && !string.IsNullOrEmpty(t1.Chaine.QueteSuivieId)
                && (t1.Chaine.Courante == null
                    || t1.Chaine.QueteSuivieId != t1.Chaine.Courante.id)
                && !t1.Chaine.Terminees.Contains(
                       t1.Chaine.QueteSuivieId))
            {
                foreach (var q in t1.Chaine.Quetes)
                {
                    if (q.id != t1.Chaine.QueteSuivieId) continue;
                    var suivie = new TrackedQuest(q.titre,
                        $"{q.chapitre} — {q.lieuFin}");
                    suivie.objectives.Add(new QuestObjective(
                        $"Parler à {q.donneur} ({q.lieuDepart})",
                        0, 1));
                    var donneurs = RegistreT1.Donneurs(q.id);
                    if (donneurs.Length > 0)
                        Guidage(suivie, q.id, donneurs[0].PnjId,
                                donneurs[0].Nom, true);
                    suivies.Insert(0, suivie);
                    break;
                }
            }

            var t2 = Object.FindFirstObjectByType<CoordinateurT2>();
            if (t2 != null && t2.Chaine != null)
                foreach (string id in t2.Chaine.Suivies)
                {
                    var q = DefinitionsQuetesT2.ParId(id);
                    if (q == null || t2.Chaine.Etat(q) == EtatQueteT2.Terminee)
                        continue;
                    var suivie = new TrackedQuest(q.Titre,
                        $"{q.Chapitre} — {q.LieuFin}");
                    if (t2.Chaine.Etat(q) == EtatQueteT2.Disponible)
                        Guidage(suivie, q.Id, q.DonneurId,
                                q.DonneurNom, true);
                    for (int i = 0; i < q.Objectifs.Length; i++)
                    {
                        suivie.objectives.Add(new QuestObjective(
                            q.Objectifs[i].Libelle,
                            t2.Chaine.ProgressionDe(q, i),
                            q.Objectifs[i].Quantite));
                        if (string.IsNullOrEmpty(suivie.guidanceTargetId)
                            && t2.Chaine.Etat(q) == EtatQueteT2.EnCours
                            && t2.Chaine.ProgressionDe(q, i)
                               < q.Objectifs[i].Quantite
                            && q.Objectifs[i].Type != TypeObjectifT1.Choisir)
                            Guidage(suivie, q.Id, q.Objectifs[i].CibleId,
                                    q.Objectifs[i].Libelle, false);
                    }
                    if (t2.Chaine.PreteARendre(q))
                    {
                        suivie.objectives.Add(new QuestObjective(
                            $"Retourner voir {q.DonneurNom}", 0, 1));
                        Guidage(suivie, q.Id, q.DonneurId,
                                $"Retourner voir {q.DonneurNom}",
                                true, prete: true);
                    }
                    suivies.Add(suivie);
                }

            var t3 = Object.FindFirstObjectByType<CoordinateurT3>();
            if (t3 != null && t3.Chaine != null)
                foreach (string id in t3.Chaine.Suivies)
                {
                    var q = DefinitionsQuetesT3.ParId(id);
                    if (q == null || t3.Chaine.Etat(q) == EtatQueteT3.Terminee)
                        continue;
                    var suivie = new TrackedQuest(q.Titre,
                        $"{q.Chapitre} — {q.LieuFin}");
                    if (t3.Chaine.Etat(q) == EtatQueteT3.Disponible)
                        Guidage(suivie, q.Id, q.DonneurId,
                                q.DonneurNom, true);
                    for (int i = 0; i < q.Objectifs.Length; i++)
                    {
                        suivie.objectives.Add(new QuestObjective(
                            q.Objectifs[i].Libelle,
                            t3.Chaine.ProgressionDe(q, i),
                            q.Objectifs[i].Quantite));
                        if (string.IsNullOrEmpty(suivie.guidanceTargetId)
                            && t3.Chaine.Etat(q) == EtatQueteT3.EnCours
                            && t3.Chaine.ProgressionDe(q, i)
                               < q.Objectifs[i].Quantite
                            && q.Objectifs[i].Type != TypeObjectifT1.Choisir)
                            Guidage(suivie, q.Id, q.Objectifs[i].CibleId,
                                    q.Objectifs[i].Libelle, false);
                    }
                    if (t3.Chaine.PreteARendre(q))
                    {
                        suivie.objectives.Add(new QuestObjective(
                            $"Retourner voir {q.DonneurNom}", 0, 1));
                        Guidage(suivie, q.Id, q.DonneurId,
                                $"Retourner voir {q.DonneurNom}",
                                true, prete: true);
                    }
                    suivies.Add(suivie);
                }

            var t4 = Object.FindFirstObjectByType<CoordinateurT4>();
            if (t4 != null && t4.Chaine != null)
                foreach (string id in t4.Chaine.Suivies)
                {
                    var q = DefinitionsQuetesT4.ParId(id);
                    if (q == null || t4.Chaine.Etat(q) == EtatQueteT4.Terminee)
                        continue;
                    var suivie = new TrackedQuest(q.Titre,
                        $"{q.Chapitre} — {q.LieuFin}");
                    if (t4.Chaine.Etat(q) == EtatQueteT4.Disponible)
                        Guidage(suivie, q.Id, q.DonneurId,
                                q.DonneurNom, true);
                    for (int i = 0; i < q.Objectifs.Length; i++)
                    {
                        suivie.objectives.Add(new QuestObjective(
                            q.Objectifs[i].Libelle,
                            t4.Chaine.ProgressionDe(q, i),
                            q.Objectifs[i].Quantite));
                        if (string.IsNullOrEmpty(suivie.guidanceTargetId)
                            && t4.Chaine.Etat(q) == EtatQueteT4.EnCours
                            && t4.Chaine.ProgressionDe(q, i)
                               < q.Objectifs[i].Quantite
                            && q.Objectifs[i].Type != TypeObjectifT1.Choisir)
                            Guidage(suivie, q.Id, q.Objectifs[i].CibleId,
                                    q.Objectifs[i].Libelle, false);
                    }
                    if (t4.Chaine.PreteARendre(q))
                    {
                        suivie.objectives.Add(new QuestObjective(
                            $"Retourner voir {q.DonneurNom}", 0, 1));
                        Guidage(suivie, q.Id, q.DonneurId,
                                $"Retourner voir {q.DonneurNom}",
                                true, prete: true);
                    }
                    suivies.Add(suivie);
                }

            var t5 = Object.FindFirstObjectByType<CoordinateurT5>();
            if (t5 != null && t5.Chaine != null)
                foreach (string id in t5.Chaine.Suivies)
                {
                    var q = DefinitionsEndgameT5.ParId(id);
                    if (q == null || t5.Chaine.Etat(q) == EtatQueteT5.Terminee)
                        continue;
                    var suivie = new TrackedQuest(q.Titre,
                        $"{q.Chapitre} — {q.LieuFin}");
                    if (t5.Chaine.Etat(q) == EtatQueteT5.Disponible)
                        Guidage(suivie, q.Id, q.DonneurId,
                                q.DonneurNom, true);
                    for (int i = 0; i < q.Objectifs.Length; i++)
                    {
                        suivie.objectives.Add(new QuestObjective(
                            q.Objectifs[i].Libelle,
                            t5.Chaine.ProgressionDe(q, i),
                            t5.Chaine.QuantiteCible(q, i)));
                        if (string.IsNullOrEmpty(suivie.guidanceTargetId)
                            && t5.Chaine.Etat(q) == EtatQueteT5.EnCours
                            && t5.Chaine.ProgressionDe(q, i)
                               < t5.Chaine.QuantiteCible(q, i)
                            && q.Objectifs[i].Type != TypeObjectifT1.Choisir)
                            Guidage(suivie, q.Id, q.Objectifs[i].CibleId,
                                    q.Objectifs[i].Libelle, false);
                    }
                    if (t5.Chaine.PreteARendre(q))
                    {
                        suivie.objectives.Add(new QuestObjective(
                            $"Retourner voir {q.DonneurNom}", 0, 1));
                        Guidage(suivie, q.Id, q.DonneurId,
                                $"Retourner voir {q.DonneurNom}",
                                true, prete: true);
                    }
                    suivies.Add(suivie);
                }

            if (suivies.Count > SuiviMax)
                suivies.RemoveRange(SuiviMax, suivies.Count - SuiviMax);
            hud.SetQuests(suivies);
        }
    }
}
