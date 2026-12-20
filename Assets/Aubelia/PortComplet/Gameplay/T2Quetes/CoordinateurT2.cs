// Coordinateur T2 : branche la chaîne Forêt/Falaises/Crypte sur le
// coordinateur T1 existant (état joueur, sauvegarde v1, événements
// EvenementsT1) SANS modifier aucun fichier T1. Récompenses réelles
// (exp -> niveaux 11-20, or, items catalogue/consommables/matériaux,
// objets d'histoire, déblocage Éprouvé), sauvegarde sidecar v2.
// Points d'intégration Monde/Combat : les mêmes appels qu'en T1
// (EvenementsT1.SignalerMonstreMort("loup","foret"), SignalerLoot,
// SignalerObjetQuete, SignalerPnj, SignalerZone("falaises")…) +
// ParlerPnj("pnj_cartographe") à proximité. Cibles à spawner : loup,
// dryade, loutre, araignee, araignee_mere, veilleur, slime_cristal,
// fossile, cle_brume, coeur_brume, fragment_carte, outil, cuir.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.InterfaceEquipement;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T2Quetes
{
    public class CoordinateurT2 : MonoBehaviour
    {
        public CoordinateurT1 T1 { get; private set; }
        public ChaineQuetesT2 Chaine { get; private set; }
        public CompetencesT2 Competences { get; private set; }
        public SauvegardeT2 Sauvegarde { get; private set; }
        public readonly List<string> ZonesVisitees = new List<string>();

        public event Action<string> Message;
        public event Action<string[]> Dialogue;
        public event Action<string> DeblocageObtenu;
        public event Action EtatChange;

        bool _initialise;
        float _autosaveDans = -1f;
        /// <summary>Verrou sidecar v2 (P0) : réécriture seulement si
        /// chargé pour ce personnage, ou absent (migration).</summary>
        public VerrouExtensionSauvegarde VerrouExtension { get; } =
            new VerrouExtensionSauvegarde("T2");
        public void MarquerExtensionChargee(int emplacement, string nom) =>
            VerrouExtension.MarquerChargee(emplacement, nom);
        public void MarquerExtensionRefusee(int emplacement, string raison) =>
            VerrouExtension.MarquerRefusee(emplacement, raison);

        public EtatJoueurT1 Joueur => T1 != null ? T1.Joueur : null;

        public void Initialiser(CoordinateurT1 t1, string dossierSauvegarde = null)
        {
            if (_initialise) return;
            _initialise = true;
            T1 = t1;
            T1.Initialiser(dossierSauvegarde);
            Sauvegarde = new SauvegardeT2(dossierSauvegarde);
            Competences = new CompetencesT2(T1.Catalogue);
            Competences.ReprendreDepuisT1(Joueur);
            Chaine = new ChaineQuetesT2(
                () => Joueur.Niveau,
                () => T1.Chaine.Terminee,
                Octroyer);
            Chaine.QueteCommencee += (q, _) =>
            { Message?.Invoke($"Quête : {q.Titre}"); EtatChange?.Invoke(); };
            Chaine.ObjectifAvance += (q, o, n) =>
            { Message?.Invoke($"{o.Libelle} ({n}/{o.Quantite})"); EtatChange?.Invoke(); };
            Chaine.QuetePreteARendre += q =>
            {
                Message?.Invoke($"Objectifs remplis : {q.Titre} — " +
                                $"retourne voir {q.DonneurNom}.");
                if (T1.SauvegardeAutorisee) _autosaveDans = 0.5f;
                EtatChange?.Invoke();
            };
            Chaine.QueteTerminee += (q, _) =>
            {
                Message?.Invoke($"Quête terminée : {q.Titre} (+{q.Xp} exp, +{q.Or} or)");
                if (T1.SauvegardeAutorisee) _autosaveDans = 0.5f;
                EtatChange?.Invoke();
            };
            Chaine.Dialogue += l => Dialogue?.Invoke(l);
            Chaine.QueteDisponible += q =>
                Message?.Invoke($"Nouvelle quête : {q.Titre} ({q.DonneurNom}, {q.LieuDepart})");

            // Même bus que T1 : le Monde/Combat n'a rien de nouveau à faire.
            EvenementsT1.MonstreMort += (id, zone) =>
                Chaine.Signaler(TypeObjectifT1.Tuer, id, 1, zone);
            EvenementsT1.LootRamasse += (id, qte, zone) =>
                Chaine.Signaler(TypeObjectifT1.Collecter, id, qte, zone);
            EvenementsT1.ObjetQueteRamasse += id =>
                Chaine.Signaler(TypeObjectifT1.Collecter, id, 1, "");
            EvenementsT1.PnjRejoint += id =>
                Chaine.Signaler(TypeObjectifT1.Parler, id, 1, "");
            EvenementsT1.ZoneAtteinte += zone =>
            {
                string z = DefinitionsQuetesT2.NormaliserZone(zone);
                if (z.Length > 0 && !ZonesVisitees.Contains(z))
                    ZonesVisitees.Add(z);
                Chaine.Signaler(TypeObjectifT1.Atteindre, z, 1, z);
                EtatChange?.Invoke();
            };
            T1.EtatChange += () => EtatChange?.Invoke();
        }

        void Update()
        {
            if (_autosaveDans > 0f)
            {
                _autosaveDans -= Time.deltaTime;
                if (_autosaveDans <= 0f) Sauver();
            }
        }

        /// <summary>Vérifie les déblocages T1 (classe 5, éléments 8,
        /// évolution 10) + la suite. Retourne la liste des manquants
        /// (vide = T2 ouverte). Jamais de réparation silencieuse.</summary>
        public List<string> DeblocagesManquants()
        {
            var manquants = new List<string>();
            var j = Joueur;
            if (!j.ADeblocage("classe") || j.ClasseId == "sans_classe")
                manquants.Add("classe (niveau 5, q05)");
            if (!j.ADeblocage("accordage") || string.IsNullOrEmpty(j.ElementChoisi))
                manquants.Add("éléments/accordage (niveau 8, q08)");
            if (!j.ADeblocage("evolution") || string.IsNullOrEmpty(j.EvolutionId))
                manquants.Add("évolution (niveau 10, q10)");
            if (!T1.Chaine.Terminee)
                manquants.Add("chaîne T1 1-10 terminée");
            return manquants;
        }

        /// <summary>Parler à un PNJ : T2 d'abord (donneur/objectifs), puis
        /// T1 (forge chez Bram, etc.). Un seul appel pour le Monde.</summary>
        public bool ParlerPnj(string pnjId)
        {
            if (Chaine.ParlerPnj(pnjId)) { EtatChange?.Invoke(); return true; }
            if (T1.ParlerPnj(pnjId)) return true;
            // Rappel ? gris seulement si rien d'autre n'a été traité.
            if (Chaine.EssayerRappel(pnjId))
            { EtatChange?.Invoke(); return true; }
            return false;
        }

        void Octroyer(QueteT2 q)
        {
            var j = Joueur;
            if (q.Or > 0) j.Inventaire.AjouterOr(q.Or);
            foreach (var item in q.Items)
            {
                if (CatalogueItems.Existe(item.ItemId)
                    || EtatInventaireEquipement.Consommables.ContainsKey(item.ItemId)
                    || EtatInventaireEquipement.ValeursMateriaux.ContainsKey(item.ItemId))
                    j.Inventaire.Ajouter(item.ItemId, item.Quantite);
                else if (!j.ObjetsQuete.Contains(item.ItemId))
                    j.ObjetsQuete.Add(item.ItemId);
            }
            // Objets d'histoire ramassés en objectif (fossile, clé, cœur).
            foreach (var o in q.Objectifs)
                if (o.Type == TypeObjectifT1.Collecter
                    && (o.CibleId == "fossile" || o.CibleId == "cle_brume"
                        || o.CibleId == "coeur_brume")
                    && !j.ObjetsQuete.Contains(o.CibleId))
                    j.ObjetsQuete.Add(o.CibleId);
            if (!string.IsNullOrEmpty(q.DeblocageId)
                && j.AppliquerDeblocage(q.DeblocageId))
            {
                DeblocageObtenu?.Invoke(q.DeblocageId);
                Message?.Invoke("Déblocage : " + T1.NomDeblocage(q.DeblocageId));
            }
            j.GagnerExperience(q.Xp); // exp en dernier (niveau -> suivante)
            EtatChange?.Invoke();
        }

        /// <summary>Sauve T1 (v1) puis l'extension T2 (v2),
        /// fail-closed (P0) : verrou extension d'abord, et si T1
        /// refuse, le sidecar n'est pas touché.</summary>
        public bool Sauver()
        {
            if (!VerrouExtension.PeutSauver(
                    T1.Emplacement, Joueur.Nom,
                    Sauvegarde.ExisteExtension(T1.Emplacement),
                    out string raison))
            { Message?.Invoke(raison); return false; }
            if (!T1.Sauver()) return false;
            var d = SauvegardeT2.DepuisEtat(Joueur, Chaine, Competences,
                                            ZonesVisitees);
            bool okT2 = Sauvegarde.SauverExtension(T1.Emplacement, d,
                                                   out string msg);
            if (!okT2) { Message?.Invoke(msg); return false; }
            VerrouExtension.MarquerChargee(T1.Emplacement, Joueur.Nom);
            return true;
        }

        /// <summary>Charge T1 puis l'extension T2 (migration v1 si absente).</summary>
        public bool Charger(int emplacement)
        {
            if (!T1.Charger(emplacement)) return false;
            var d = Sauvegarde.ChargerExtension(emplacement, out string msg,
                                                out bool migree);
            if (d == null)
            {
                VerrouExtension.MarquerRefusee(emplacement, msg);
                Message?.Invoke(msg);
                return false;
            }
            VerrouExtension.MarquerChargee(emplacement, Joueur.Nom);
            SauvegardeT2.VersEtat(d, Joueur, Chaine, Competences,
                                  ZonesVisitees);
            if (migree)
            {
                Competences.ReprendreDepuisT1(Joueur);
                Message?.Invoke(msg);
                Sauver(); // pose le sidecar v2 migré
            }
            var manquants = DeblocagesManquants();
            if (manquants.Count > 0 && Joueur.Niveau >= 10)
                Message?.Invoke("T2 verrouillée, il manque : "
                                + string.Join(", ", manquants));
            EtatChange?.Invoke();
            return true;
        }

        /// <summary>Texte tracker HUD : quêtes suivies + objectifs.</summary>
        public string TexteSuivi()
        {
            var lignes = new List<string>();
            foreach (var id in Chaine.Suivies)
            {
                var q = DefinitionsQuetesT2.ParId(id);
                if (q == null) continue;
                lignes.Add(q.Titre);
                for (int i = 0; i < q.Objectifs.Length; i++)
                    lignes.Add($"  {q.Objectifs[i].Libelle} " +
                               $"({Chaine.ProgressionDe(q, i)}/{q.Objectifs[i].Quantite})");
                if (Chaine.PreteARendre(q))
                    lignes.Add($"  Retourner voir {q.DonneurNom}");
            }
            return string.Join("\n", lignes);
        }
    }
}
