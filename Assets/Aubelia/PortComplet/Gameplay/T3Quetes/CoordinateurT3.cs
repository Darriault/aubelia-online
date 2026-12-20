// Coordinateur T3 : branche la descente des Mines (20->35) sur le
// coordinateur T2 existant (état joueur, sauvegardes v1+v2, événements
// EvenementsT1) SANS modifier aucun fichier T1/T2. Récompenses réelles
// (exp -> niveaux 20-35, or, matériaux/items, reliques d'histoire,
// spécialisation niveau 30), récolte, marchands, forge +10, sauvegarde
// sidecar v3 (migration v2). Points d'intégration Monde/Combat : mêmes
// appels qu'en T1/T2 (SignalerMonstreMort("rat_galerie","mines_1_10"),
// SignalerLoot("minerai_fer",1,"mines_1_10"), SignalerObjetQuete,
// SignalerPnj, SignalerZone("mines_etage_7")…) + ParlerPnj(donneur),
// SignalerEtage(n), PoserNoeudRecolte(…), Recolter(noeudId).
// Cibles à spawner : rat_galerie, slime_poussiere, chauve_souris,
// slime_cristal, gardien, taupe_acier, araignee_galerie,
// golem_braise_mines, boss_mines_20/30/40/50, taupe_argent,
// golem_adamantite, taupe_adamantite, golem_coeur ; interactables
// levier_pioche/cristal/flamme, brasero_gardien, fourneau_eteint,
// porte_cinquante ; donneurs pnj_bram_forgeron, pnj_contremaitre_mines,
// pnj_conservateur, pnj_eclaireuse_mines, pnj_marchand_mines,
// pnj_mineur_blesse, pnj_cartographe, pnj_forgeron_mines.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.InterfaceEquipement;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T3Quetes
{
    public class CoordinateurT3 : MonoBehaviour
    {
        public CoordinateurT2 T2 { get; private set; }
        public ChaineQuetesT3 Chaine { get; private set; }
        public EconomieT3 Economie { get; private set; }
        public SauvegardeT3 Sauvegarde { get; private set; }
        public readonly List<string> ZonesVisitees = new List<string>();
        public readonly Dictionary<string, NoeudRecolteT3> Noeuds =
            new Dictionary<string, NoeudRecolteT3>();
        public int EtageCourant { get; private set; }
        public int EtageMaxAtteint;
        public long OrGagneQuetes, OrDepenseForge;
        public int TentativesForge, Recoltes;

        public event Action<string> Message;
        public event Action<string[]> Dialogue;
        public event Action<string> DeblocageObtenu;
        public event Action EtatChange;

        bool _initialise;
        float _autosaveDans = -1f;
        /// <summary>Verrou sidecar v3 (P0) : réécriture seulement si
        /// chargé pour ce personnage, ou absent (migration).</summary>
        public VerrouExtensionSauvegarde VerrouExtension { get; } =
            new VerrouExtensionSauvegarde("T3");
        public void MarquerExtensionChargee(int emplacement, string nom) =>
            VerrouExtension.MarquerChargee(emplacement, nom);
        public void MarquerExtensionRefusee(int emplacement, string raison) =>
            VerrouExtension.MarquerRefusee(emplacement, raison);

        public EtatJoueurT1 Joueur => T2 != null ? T2.Joueur : null;
        public CoordinateurT1 T1 => T2 != null ? T2.T1 : null;

        public void Initialiser(CoordinateurT2 t2,
                                string dossierSauvegarde = null)
        {
            if (_initialise) return;
            _initialise = true;
            T2 = t2;
            Sauvegarde = new SauvegardeT3(dossierSauvegarde);
            Economie = new EconomieT3(Joueur.Inventaire);
            Chaine = new ChaineQuetesT3(
                () => Joueur.Niveau,
                () => T2.Chaine.Terminees.Contains("epilogue_aubelia"),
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
                Message?.Invoke(
                    $"Quête terminée : {q.Titre} (+{q.Xp} exp, +{q.Or} or)");
                if (q.BossGate > 0)
                    Message?.Invoke(q.BossGate >= 50
                        ? "Descente complète : étage 50 vaincu !"
                        : $"Boss-gate {q.BossGate} vaincu : étages " +
                          $"{q.BossGate + 1} à {q.BossGate + 10} ouverts.");
                if (T1.SauvegardeAutorisee) _autosaveDans = 0.5f;
                EtatChange?.Invoke();
            };
            Chaine.Dialogue += l => Dialogue?.Invoke(l);
            Chaine.QueteDisponible += q =>
                Message?.Invoke($"Nouvelle quête : {q.Titre} " +
                                $"({q.DonneurNom}, {q.LieuDepart})");

            // Même bus que T1/T2 : le Monde/Combat n'a rien de nouveau.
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
                string z = DefinitionsQuetesT3.NormaliserZone(zone);
                if (z.Length > 0)
                {
                    if (!ZonesVisitees.Contains(z)) ZonesVisitees.Add(z);
                    // Atteindre un palier : cible = zone ou palier signalé.
                    Chaine.Signaler(TypeObjectifT1.Atteindre, z, 1, z);
                    Chaine.Signaler(TypeObjectifT1.Atteindre, zone, 1, z);
                }
                EtatChange?.Invoke();
            };
            T2.EtatChange += () => EtatChange?.Invoke();
        }

        void Update()
        {
            foreach (var noeud in Noeuds.Values) noeud.Tick(Time.deltaTime);
            if (_autosaveDans > 0f)
            {
                _autosaveDans -= Time.deltaTime;
                if (_autosaveDans <= 0f) Sauver();
            }
        }

        /// <summary>Vérifie l'entrée T3 : épilogue T2 + niveau 20 +
        /// Éprouvé. Retourne les manquants (vide = Mines ouvertes).</summary>
        public List<string> DeblocagesManquants()
        {
            var manquants = new List<string>();
            var j = Joueur;
            if (!T2.Chaine.Terminees.Contains("epilogue_aubelia"))
                manquants.Add("épilogue T2 « La brume se lève »");
            if (!j.ADeblocage("eprouve"))
                manquants.Add("mode Éprouvé (Crypte, T2)");
            if (j.Niveau < 20)
                manquants.Add($"niveau 20 (tu es niveau {j.Niveau})");
            return manquants;
        }

        /// <summary>Parler à un PNJ : T3 d'abord (donneur/objectifs
        /// Mines), puis T2/T1 (forge chez Bram, etc.).</summary>
        public bool ParlerPnj(string pnjId)
        {
            if (Chaine.ParlerPnj(pnjId)) { EtatChange?.Invoke(); return true; }
            if (T2.ParlerPnj(pnjId)) return true;
            // Rappel ? gris seulement si rien d'autre n'a été traité.
            if (Chaine.EssayerRappel(pnjId))
            { EtatChange?.Invoke(); return true; }
            return false;
        }

        /// <summary>Le Monde signale l'étage courant (descente/ascenseur).
        /// Refus explicite au-delà du boss-gate ouvert.</summary>
        public bool SignalerEtage(int etage)
        {
            if (etage < 1 || etage > 50) return false;
            if (!Chaine.EtageAccessible(etage))
            {
                int gate = (etage - 1) / 10 * 10;
                // Boss vaincu mais quête pas remise : la tranche
                // s'ouvre chez le donneur, pas sur place.
                QueteT3 bossPrete = null;
                foreach (var q in DefinitionsQuetesT3.Histoire)
                    if (q.BossGate == gate && Chaine.PreteARendre(q))
                        bossPrete = q;
                Message?.Invoke(bossPrete != null
                    ? $"Étage {etage} verrouillé : retourne voir " +
                      $"{bossPrete.DonneurNom} pour ouvrir la tranche."
                    : $"Étage {etage} verrouillé : vaincs le Gardien de " +
                      $"l'étage {gate} pour ouvrir la tranche suivante.");
                return false;
            }
            EtageCourant = etage;
            EtageMaxAtteint = Math.Max(EtageMaxAtteint, etage);
            string tranche = DefinitionsQuetesT3.TrancheDeEtage(etage);
            if (!ZonesVisitees.Contains(tranche)) ZonesVisitees.Add(tranche);
            if (Array.IndexOf(DefinitionsQuetesT3.PaliersSurs, etage) >= 0)
                Chaine.Signaler(TypeObjectifT1.Atteindre,
                                "mines_palier" + etage, 1, tranche);
            EtatChange?.Invoke();
            return true;
        }

        // ---- Récolte ----
        public void PoserNoeudRecolte(NoeudRecolteT3 noeud)
        {
            if (noeud != null) Noeuds[noeud.Id] = noeud;
        }

        public string Recolter(string noeudId, double tirage = -1)
        {
            if (!Noeuds.TryGetValue(noeudId ?? "", out var noeud))
                return "Nœud de récolte introuvable.";
            string message = noeud.Recolter(Joueur.Inventaire,
                                            out int quantite, tirage);
            if (quantite > 0)
            {
                Recoltes++;
                Chaine.Signaler(TypeObjectifT1.Collecter, noeud.MateriauId,
                                quantite,
                                DefinitionsQuetesT3.TrancheDeEtage(noeud.Etage));
                EtatChange?.Invoke();
            }
            Message?.Invoke(message);
            return message;
        }

        // ---- Marchands / forge (stats économie suivies) ----
        public string Acheter(string marchandId, string itemId)
        {
            string message = Economie.Acheter(marchandId, itemId);
            Message?.Invoke(message); EtatChange?.Invoke();
            return message;
        }

        public string Vendre(string itemId)
        {
            string message = Economie.Vendre(itemId);
            Message?.Invoke(message); EtatChange?.Invoke();
            return message;
        }

        public string TenterAmelioration(string itemId, double tirage = -1)
        {
            var cout = Joueur.Forge.CoutProchainPlus(itemId);
            long orAvant = Joueur.Inventaire.Or;
            string message = ForgeT3.TenterAmelioration(
                Joueur.Forge, Joueur.Inventaire, itemId, tirage);
            if (cout != null && Joueur.Inventaire.Or < orAvant)
            {
                TentativesForge++;
                OrDepenseForge += orAvant - Joueur.Inventaire.Or;
                if (T1.SauvegardeAutorisee) _autosaveDans = 0.5f;
            }
            Message?.Invoke(message); EtatChange?.Invoke();
            return message;
        }

        public string TenterAccordage(string accordageId)
        {
            string message = ForgeT3.TenterAccordage(Joueur.Forge,
                                                     accordageId);
            Message?.Invoke(message); EtatChange?.Invoke();
            return message;
        }

        void Octroyer(QueteT3 q)
        {
            var j = Joueur;
            if (q.Or > 0) { j.Inventaire.AjouterOr(q.Or); OrGagneQuetes += q.Or; }
            foreach (var item in q.Items)
            {
                if (CatalogueItems.Existe(item.ItemId)
                    || EtatInventaireEquipement.Consommables.ContainsKey(item.ItemId)
                    || MateriauxT3.EstMateriau(item.ItemId)
                    || EtatInventaireEquipement.ValeursMateriaux.ContainsKey(item.ItemId)
                    || EtatInventaireEquipement.PrixBoutique.ContainsKey(item.ItemId))
                    j.Inventaire.Ajouter(item.ItemId, item.Quantite);
                else if (!j.ObjetsQuete.Contains(item.ItemId))
                    j.ObjetsQuete.Add(item.ItemId);
            }
            // Reliques ramassées en objectif (boss-gates) : objets d'histoire.
            foreach (var o in q.Objectifs)
                if (o.Type == TypeObjectifT1.Collecter
                    && o.CibleId.StartsWith("relique_")
                    && !j.ObjetsQuete.Contains(o.CibleId))
                    j.ObjetsQuete.Add(o.CibleId);
            // Déblocages : specialisation (boss 30, niveau 30), mines_50.
            if (!string.IsNullOrEmpty(q.DeblocageId)
                && j.AppliquerDeblocage(q.DeblocageId))
            {
                DeblocageObtenu?.Invoke(q.DeblocageId);
                Message?.Invoke("Déblocage : " +
                                (q.DeblocageId == "mines_50"
                                    ? "Descente des Mines complète (étage 50)"
                                    : T1.NomDeblocage(q.DeblocageId)));
            }
            j.GagnerExperience(q.Xp); // exp en dernier (niveau -> suivante)
            EtatChange?.Invoke();
        }

        /// <summary>Sauve T1 (v1) + T2 (v2) inchangés, puis T3 (v3).</summary>
        public bool Sauver()
        {
            // Fail-closed (P0) : verrou extension d'abord, et si la
            // couche inférieure refuse, ce sidecar n'est pas touché.
            if (!VerrouExtension.PeutSauver(
                    T1.Emplacement, Joueur.Nom,
                    Sauvegarde.ExisteExtension(T1.Emplacement),
                    out string raison))
            { Message?.Invoke(raison); return false; }
            if (!T2.Sauver()) return false;
            var d = SauvegardeT3.DepuisEtat(Joueur, Chaine, this);
            bool okT3 = Sauvegarde.SauverExtension(T1.Emplacement, d,
                                                   out string msg);
            if (!okT3) { Message?.Invoke(msg); return false; }
            VerrouExtension.MarquerChargee(T1.Emplacement, Joueur.Nom);
            return true;
        }

        /// <summary>Charge T1+T2 puis T3 (migration v2 si absente).</summary>
        public bool Charger(int emplacement)
        {
            if (!T2.Charger(emplacement)) return false;
            var d = Sauvegarde.ChargerExtension(emplacement, out string msg,
                                                out bool migree);
            if (d == null)
            {
                VerrouExtension.MarquerRefusee(emplacement, msg);
                Message?.Invoke(msg);
                return false;
            }
            VerrouExtension.MarquerChargee(emplacement, Joueur.Nom);
            SauvegardeT3.VersEtat(d, Joueur, Chaine, this);
            if (migree)
            {
                Message?.Invoke(msg);
                Sauver(); // pose le sidecar v3 migré
            }
            var manquants = DeblocagesManquants();
            if (manquants.Count > 0 && Joueur.Niveau >= 17)
                Message?.Invoke("Mines verrouillées, il manque : "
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
                var q = DefinitionsQuetesT3.ParId(id);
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
