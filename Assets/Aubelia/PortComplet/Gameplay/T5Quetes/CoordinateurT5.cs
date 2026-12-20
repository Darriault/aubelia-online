// Coordinateur T5 : branche l'endgame (éveil niveau 50 + contrats
// Standard/Éprouvé) sur le coordinateur T4 existant (état joueur,
// sauvegardes v1-v4, événements EvenementsT1) SANS modifier aucun
// fichier T1-T4. Récompenses réelles (or, matériaux T5/T6 jamais en
// vente, drapeaux d'éveil par élément — hooks combat, aucun chiffre
// de sort inventé), sauvegarde sidecar v5 (migration v4).
// Points d'intégration Monde/Combat : mêmes appels qu'en T1-T4
// (SignalerMonstreMort, SignalerLoot, SignalerObjetQuete, SignalerPnj,
// SignalerZone) + ParlerPnj(donneur). Cibles déjà spawnées par T4
// (monstres des 18 zones, boss de branche, brasero_sanctuaire,
// gates ronces/brume) : aucun nouveau spawn requis par ce lot.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.Gameplay.T4Quetes;
using Aubelia.PortComplet.InterfaceEquipement;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T5Quetes
{
    public class CoordinateurT5 : MonoBehaviour
    {
        public CoordinateurT4 T4 { get; private set; }
        public ChaineQuetesT5 Chaine { get; private set; }
        public SauvegardeT5 Sauvegarde { get; private set; }
        public long OrGagneEndgame;
        public int ContratsTermines, ContratsEprouveTermines;

        public event Action<string> Message;
        public event Action<string[]> Dialogue;
        public event Action<string> DeblocageObtenu;
        public event Action EtatChange;

        bool _initialise;
        float _autosaveDans = -1f;
        /// <summary>Verrou sidecar v5 (P0) : réécriture seulement si
        /// chargé pour ce personnage, ou absent (migration).</summary>
        public VerrouExtensionSauvegarde VerrouExtension { get; } =
            new VerrouExtensionSauvegarde("T5");
        public void MarquerExtensionChargee(int emplacement, string nom) =>
            VerrouExtension.MarquerChargee(emplacement, nom);
        public void MarquerExtensionRefusee(int emplacement, string raison) =>
            VerrouExtension.MarquerRefusee(emplacement, raison);

        public EtatJoueurT1 Joueur => T4 != null ? T4.Joueur : null;
        public CoordinateurT1 T1 => T4 != null ? T4.T1 : null;

        public void Initialiser(CoordinateurT4 t4,
                                string dossierSauvegarde = null)
        {
            if (_initialise) return;
            _initialise = true;
            T4 = t4;
            Sauvegarde = new SauvegardeT5(dossierSauvegarde);
            Chaine = new ChaineQuetesT5(
                () => Joueur.Niveau,
                () => T4.Chaine.Terminees.Contains(
                    DefinitionsEndgameT5.QueteOuverture),
                Octroyer);
            Chaine.QueteCommencee += (q, _) =>
            { Message?.Invoke($"Quête : {q.Titre}"); EtatChange?.Invoke(); };
            Chaine.ObjectifAvance += (q, o, n) =>
            {
                int cible = Chaine.QuantiteCible(
                    q, Array.IndexOf(q.Objectifs, o));
                Message?.Invoke($"{o.Libelle} ({n}/{cible})");
                EtatChange?.Invoke();
            };
            Chaine.QuetePreteARendre += q =>
            {
                Message?.Invoke($"Objectifs remplis : {q.Titre} — " +
                                $"retourne voir {q.DonneurNom}.");
                if (T1.SauvegardeAutorisee) _autosaveDans = 0.5f;
                EtatChange?.Invoke();
            };
            Chaine.QueteTerminee += (q, palier, _) =>
            {
                Message?.Invoke(
                    $"Quête terminée : {q.Titre}" +
                    (palier == PalierContratT5.Eprouve ? " (Éprouvé)" : "") +
                    $" (+{DefinitionsEndgameT5.OrEffectif(q, palier)} or)");
                if (T1.SauvegardeAutorisee) _autosaveDans = 0.5f;
                EtatChange?.Invoke();
            };
            Chaine.Dialogue += l => Dialogue?.Invoke(l);
            Chaine.QueteDisponible += q =>
                Message?.Invoke($"Nouvelle quête : {q.Titre} " +
                                $"({q.DonneurNom}, {q.LieuDepart})");

            // Même bus que T1-T4 : le Monde/Combat n'a rien de nouveau.
            EvenementsT1.MonstreMort += (id, zone) =>
                Chaine.Signaler(TypeObjectifT1.Tuer, id, 1, zone);
            EvenementsT1.LootRamasse += (id, qte, zone) =>
                Chaine.Signaler(TypeObjectifT1.Collecter, id, qte, zone);
            EvenementsT1.ObjetQueteRamasse += id =>
                Chaine.Signaler(TypeObjectifT1.Collecter, id, 1, "");
            EvenementsT1.PnjRejoint += id => ParlerPnj(id);
            EvenementsT1.ZoneAtteinte += zone =>
            {
                string z = DefinitionsQuetesT4.NormaliserZone(zone);
                if (z.Length > 0)
                    Chaine.Signaler(TypeObjectifT1.Atteindre, z, 1, z);
                EtatChange?.Invoke();
            };
            T4.EtatChange += () => EtatChange?.Invoke();
        }

        void Update()
        {
            if (_autosaveDans > 0f)
            {
                _autosaveDans -= Time.deltaTime;
                if (_autosaveDans <= 0f) Sauver();
            }
        }

        /// <summary>Entrée endgame : boss final T4 + niveau 50 + drapeau
        /// éveil. Retourne les manquants (vide = endgame ouvert).</summary>
        public List<string> DeblocagesManquants()
        {
            var manquants = new List<string>();
            var j = Joueur;
            if (!T4.Chaine.Terminees.Contains(
                    DefinitionsEndgameT5.QueteOuverture))
                manquants.Add("Gardien du Cœur élémentaire (boss final T4)");
            if (j.Niveau < 50)
                manquants.Add($"niveau 50 (tu es niveau {j.Niveau})");
            if (!j.ADeblocage("eveil"))
                manquants.Add("éveil (accordé par le boss final)");
            return manquants;
        }

        /// <summary>Parler à un PNJ : T5 d'abord (éveil/contrats), puis
        /// T4 (gates, Acte II) qui délègue à T3/T2/T1.</summary>
        public bool ParlerPnj(string pnjId)
        {
            if (Chaine.ParlerPnj(pnjId)) { EtatChange?.Invoke(); return true; }
            if (T4.ParlerPnj(pnjId)) return true;
            // Rappel ? gris seulement si rien d'autre n'a été traité.
            if (Chaine.EssayerRappel(pnjId))
            { EtatChange?.Invoke(); return true; }
            return false;
        }

        /// <summary>Démarre un contrat au palier choisi (journal).
        /// Éprouvé refusé avec message tant que l'éveil n'est pas
        /// complet — jamais de repli silencieux en Standard.</summary>
        public string DemarrerContrat(string queteId, PalierContratT5 palier)
        {
            var q = DefinitionsEndgameT5.ParId(queteId);
            if (q == null) return "Contrat introuvable.";
            if (palier == PalierContratT5.Eprouve && !Chaine.EveilComplet)
                return "Palier Éprouvé verrouillé : termine l'éveil " +
                       $"complet d'abord ({Chaine.EveilsTermines}/7).";
            if (!Chaine.Disponible(q))
                return "Contrat indisponible (niveau 50 et boss final requis).";
            Chaine.Demarrer(q, palier);
            EtatChange?.Invoke();
            return palier == PalierContratT5.Eprouve
                ? $"Contrat Éprouvé : {q.Titre} (quantités doublées)."
                : $"Contrat : {q.Titre}.";
        }

        void Octroyer(QueteT5 q, PalierContratT5 palier)
        {
            var j = Joueur;
            int or = DefinitionsEndgameT5.OrEffectif(q, palier);
            if (or > 0) { j.Inventaire.AjouterOr(or); OrGagneEndgame += or; }
            foreach (var item in q.Items)
            {
                int qte = DefinitionsEndgameT5.QuantiteItem(item, palier);
                if (CatalogueItems.Existe(item.ItemId)
                    || EtatInventaireEquipement.Consommables.ContainsKey(item.ItemId)
                    || MateriauxT3.EstMateriau(item.ItemId)
                    || EtatInventaireEquipement.ValeursMateriaux.ContainsKey(item.ItemId)
                    || EtatInventaireEquipement.PrixBoutique.ContainsKey(item.ItemId))
                    j.Inventaire.Ajouter(item.ItemId, qte);
                else if (!j.ObjetsQuete.Contains(item.ItemId))
                    j.ObjetsQuete.Add(item.ItemId);
            }
            if (q.Repetables)
            {
                ContratsTermines++;
                if (palier == PalierContratT5.Eprouve)
                    ContratsEprouveTermines++;
            }
            // Drapeaux d'éveil : eveil_<élément>, eveil_complet (hooks
            // combat/classes, effets chiffrés hors de ce lot).
            if (!string.IsNullOrEmpty(q.DeblocageId)
                && j.AppliquerDeblocage(q.DeblocageId))
            {
                DeblocageObtenu?.Invoke(q.DeblocageId);
                Message?.Invoke("Déblocage : " + NomDeblocageT5(q.DeblocageId));
            }
            EtatChange?.Invoke();
        }

        public string NomDeblocageT5(string id) => id switch
        {
            "eveil_eau" => "Éveil de l'eau",
            "eveil_nature" => "Éveil de la nature",
            "eveil_feu" => "Éveil du feu",
            "eveil_ombre" => "Éveil de l'ombre",
            "eveil_terre" => "Éveil de la terre",
            "eveil_lumiere" => "Éveil de la lumière",
            "eveil_complet" => "Éveil complet — contrats Éprouvé ouverts",
            _ => T4.NomDeblocageT4(id),
        };

        /// <summary>Sauve T1+T2+T3+T4 inchangés, puis T5 (v5).</summary>
        public bool Sauver()
        {
            // Fail-closed (P0) : verrou extension d'abord, et si la
            // couche inférieure refuse, ce sidecar n'est pas touché.
            if (!VerrouExtension.PeutSauver(
                    T1.Emplacement, Joueur.Nom,
                    Sauvegarde.ExisteExtension(T1.Emplacement),
                    out string raison))
            { Message?.Invoke(raison); return false; }
            if (!T4.Sauver()) return false;
            var d = SauvegardeT5.DepuisEtat(Joueur, Chaine, this);
            bool okT5 = Sauvegarde.SauverExtension(T1.Emplacement, d,
                                                   out string msg);
            if (!okT5) { Message?.Invoke(msg); return false; }
            VerrouExtension.MarquerChargee(T1.Emplacement, Joueur.Nom);
            return true;
        }

        /// <summary>Charge T1+T2+T3+T4 puis T5 (migration v4 si absente).</summary>
        public bool Charger(int emplacement)
        {
            if (!T4.Charger(emplacement)) return false;
            var d = Sauvegarde.ChargerExtension(emplacement, out string msg,
                                                out bool migree);
            if (d == null)
            {
                VerrouExtension.MarquerRefusee(emplacement, msg);
                Message?.Invoke(msg);
                return false;
            }
            VerrouExtension.MarquerChargee(emplacement, Joueur.Nom);
            SauvegardeT5.VersEtat(d, Joueur, Chaine, this);
            if (migree)
            {
                Message?.Invoke(msg);
                Sauver(); // pose le sidecar v5 migré
            }
            var manquants = DeblocagesManquants();
            if (manquants.Count > 0 && Joueur.Niveau >= 48)
                Message?.Invoke("Endgame verrouillé, il manque : "
                                + string.Join(", ", manquants));
            EtatChange?.Invoke();
            return true;
        }

        /// <summary>Texte tracker HUD : quêtes suivies + objectifs
        /// (quantités effectives selon le palier).</summary>
        public string TexteSuivi()
        {
            var lignes = new List<string>();
            foreach (var id in Chaine.Suivies)
            {
                var q = DefinitionsEndgameT5.ParId(id);
                if (q == null) continue;
                lignes.Add(q.Titre + (Chaine.PalierDe(id)
                    == PalierContratT5.Eprouve ? " (Éprouvé)" : ""));
                for (int i = 0; i < q.Objectifs.Length; i++)
                    lignes.Add($"  {q.Objectifs[i].Libelle} " +
                               $"({Chaine.ProgressionDe(q, i)}/" +
                               $"{Chaine.QuantiteCible(q, i)})");
                if (Chaine.PreteARendre(q))
                    lignes.Add($"  Retourner voir {q.DonneurNom}");
            }
            return string.Join("\n", lignes);
        }
    }
}
