// Coordinateur T4 : branche l'Acte II élémentaire (35->50) sur le
// coordinateur T3 existant (état joueur, sauvegardes v1+v2+v3,
// événements EvenementsT1) SANS modifier aucun fichier T1/T2/T3.
// Récompenses réelles (exp -> niveaux 35-50, or, matériaux hauts
// paliers, reliques, cartes débloquées, éveil niveau 50), gates par
// accordage vérifié, services de village (marchand/auberge, forge
// déléguée T3), récolte, spécialisation (choix de branche), sauvegarde
// sidecar v4 (migration v3). Points d'intégration Monde/Combat :
// mêmes appels qu'en T1/T2/T3 (SignalerMonstreMort("loup_neiges",
// "elem_hiver"), SignalerLoot("cristal_royal",1,"elem_hiver"),
// SignalerObjetQuete, SignalerPnj, SignalerZone("elem_hiver")…) +
// ParlerPnj(donneur/gate), PoserNoeudRecolte(…), Recolter(noeudId),
// Reposer(zoneId), ChoisirSpecialisation(brancheId).
// Cibles à spawner : monstres des 18 zones (DefinitionsQuetesT4.
// Principales/Branches.Monstres), gardiens de gate gardien_glace,
// mere_racines, veilleur_suie, dormeur_col, geant_granit,
// gardien_coeur_elementaire, boss de branche mammouth_crevasse,
// coeur_fournaise, gardien_tombe, septieme_gardien ; interactables
// gate_glace_hiver, gate_ronces_foret, gate_brume_braise,
// gate_rocher_brume, gate_glace_pierre, gate_ronces_nid,
// gate_brume_voile, forge_givreval/racinebasse/cendrefour/voilebas/
// taillebasse/seuil_coeur, brasero_coeur, brasero_sanctuaire ;
// donneurs/services : Villages/Camps de DefinitionsQuetesT4.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.Gameplay.T1Quetes;
using Aubelia.PortComplet.Gameplay.T2Quetes;
using Aubelia.PortComplet.Gameplay.T3Quetes;
using Aubelia.PortComplet.InterfaceEquipement;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T4Quetes
{
    public class CoordinateurT4 : MonoBehaviour
    {
        public CoordinateurT3 T3 { get; private set; }
        public ChaineQuetesT4 Chaine { get; private set; }
        public EconomieT4 Economie { get; private set; }
        public SauvegardeT4 Sauvegarde { get; private set; }
        public readonly EtatSpecialisationT4 Specialisation =
            new EtatSpecialisationT4();
        public readonly List<string> ZonesVisitees = new List<string>();
        public readonly Dictionary<string, NoeudRecolteT4> Noeuds =
            new Dictionary<string, NoeudRecolteT4>();
        public string ZoneCourante { get; private set; } = "";
        public long OrGagneQuetes;
        public int Recoltes;

        public event Action<string> Message;
        public event Action<string[]> Dialogue;
        public event Action<string> DeblocageObtenu;
        public event Action EtatChange;

        bool _initialise;
        float _autosaveDans = -1f;
        /// <summary>Verrou sidecar v4 (P0) : réécriture seulement si
        /// chargé pour ce personnage, ou absent (migration).</summary>
        public VerrouExtensionSauvegarde VerrouExtension { get; } =
            new VerrouExtensionSauvegarde("T4");
        public void MarquerExtensionChargee(int emplacement, string nom) =>
            VerrouExtension.MarquerChargee(emplacement, nom);
        public void MarquerExtensionRefusee(int emplacement, string raison) =>
            VerrouExtension.MarquerRefusee(emplacement, raison);

        public EtatJoueurT1 Joueur => T3 != null ? T3.Joueur : null;
        public CoordinateurT1 T1 => T3 != null ? T3.T1 : null;
        public CoordinateurT2 T2 => T3 != null ? T3.T2 : null;

        public void Initialiser(CoordinateurT3 t3,
                                string dossierSauvegarde = null)
        {
            if (_initialise) return;
            _initialise = true;
            T3 = t3;
            Sauvegarde = new SauvegardeT4(dossierSauvegarde);
            Economie = new EconomieT4(Joueur.Inventaire);
            Chaine = new ChaineQuetesT4(
                () => Joueur.Niveau,
                () => T3.Chaine.Terminees.Contains("gardien_coeur_montagne"),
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
                if (T1.SauvegardeAutorisee) _autosaveDans = 0.5f;
                EtatChange?.Invoke();
            };
            Chaine.Dialogue += l => Dialogue?.Invoke(l);
            Chaine.QueteDisponible += q =>
                Message?.Invoke($"Nouvelle quête : {q.Titre} " +
                                $"({q.DonneurNom}, {q.LieuDepart})");

            // Même bus que T1/T2/T3 : le Monde/Combat n'a rien de nouveau.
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
                {
                    ZoneCourante = z;
                    if (!ZonesVisitees.Contains(z)) ZonesVisitees.Add(z);
                    Chaine.Signaler(TypeObjectifT1.Atteindre, z, 1, z);
                }
                EtatChange?.Invoke();
            };
            T3.EtatChange += () => EtatChange?.Invoke();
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

        /// <summary>Vérifie l'entrée T4 : descente T3 complète + niveau
        /// 35 + spécialisation. Retourne les manquants (vide = Acte II
        /// ouvert). Aucune réparation silencieuse.</summary>
        public List<string> DeblocagesManquants()
        {
            var manquants = new List<string>();
            var j = Joueur;
            if (!T3.Chaine.Terminees.Contains("gardien_coeur_montagne"))
                manquants.Add("descente des Mines complète (boss étage 50, T3)");
            if (!j.ADeblocage("specialisation"))
                manquants.Add("spécialisation (Gardien de l'étage 30, niveau 30)");
            if (j.Niveau < 35)
                manquants.Add($"niveau 35 (tu es niveau {j.Niveau})");
            return manquants;
        }

        /// <summary>Parler à un PNJ/interactable : gate d'abord
        /// (accordage vérifié), puis T4, puis T3/T2/T1.</summary>
        public bool ParlerPnj(string pnjId)
        {
            string zoneGate = DefinitionsQuetesT4.ZoneDeGate(pnjId);
            if (zoneGate.Length > 0) return TraverserGate(zoneGate);
            if (Chaine.ParlerPnj(pnjId)) { EtatChange?.Invoke(); return true; }
            if (T3.ParlerPnj(pnjId)) return true;
            // Rappel ? gris seulement si rien d'autre n'a été traité.
            if (Chaine.EssayerRappel(pnjId))
            { EtatChange?.Invoke(); return true; }
            return false;
        }

        /// <summary>Gate élémentaire : l'accordage de la lame est la clé
        /// (glace→rosée, ronces→braise, brume→brume, rocher→pierre).
        /// Refus explicite avec l'accordage requis et la forge la plus
        /// proche ; une fois traversée, la gate reste ouverte.</summary>
        public bool TraverserGate(string zoneId)
        {
            var zone = DefinitionsQuetesT4.ZoneParId(
                DefinitionsQuetesT4.NormaliserZone(zoneId));
            if (zone == null || zone.Gate.Length == 0) return false;
            string interactable = DefinitionsQuetesT4.GateInteractable(zone.Id);
            if (!Chaine.GatesOuvertes.Contains(zone.Id))
            {
                string actuel = Joueur.Forge.AccordageActuel;
                if (actuel != zone.AccordageGate)
                {
                    string nomRequis = ForgeAubelia.Accordages.TryGetValue(
                        zone.AccordageGate, out var a) ? a.Nom
                        : zone.AccordageGate;
                    var village = DefinitionsQuetesT4.VillageParZone(
                        zone.Principale ? zone.Id : zone.ParentId);
                    Message?.Invoke(
                        $"Gate de {zone.Gate} fermée : il faut {nomRequis} " +
                        $"sur ta lame (actuel : {Joueur.Forge.NomAccordage()}). " +
                        $"Forge la plus proche : {village.ForgeronNom}, {village.Nom}.");
                    return false;
                }
                Chaine.GatesOuvertes.Add(zone.Id);
                var suivante = DefinitionsQuetesT4.Suivante(zone.Id);
                Message?.Invoke(suivante != null
                    ? $"Gate de {zone.Gate} ouverte : route vers {suivante.Nom}."
                    : $"Gate de {zone.Gate} ouverte.");
                if (T1.SauvegardeAutorisee) _autosaveDans = 0.5f;
            }
            bool traite = Chaine.Signaler(TypeObjectifT1.Parler,
                                          interactable, 1, "");
            EtatChange?.Invoke();
            return traite || Chaine.GatesOuvertes.Contains(zone.Id);
        }

        public bool GateOuverte(string zoneId) =>
            Chaine.GatesOuvertes.Contains(
                DefinitionsQuetesT4.NormaliserZone(zoneId));

        // ---- Services de village ----
        /// <summary>Repos à l'auberge du village (restaure vie/mana/
        /// endurance, prix selon la carte). Camps : refus explicite.</summary>
        public string Reposer(string zoneId)
        {
            string z = DefinitionsQuetesT4.NormaliserZone(zoneId);
            var village = DefinitionsQuetesT4.VillageParZone(z);
            if (village == null || !village.Auberge)
                return "Pas d'auberge ici : les camps de branche n'ont " +
                       "que forge et panneau. Retour au village parent.";
            int prix = EconomieT4.PrixRepos(z);
            if (!Joueur.Inventaire.DepenserOr(prix))
                return $"Repos à {village.Nom} : {prix} or (tu en as " +
                       $"{Joueur.Inventaire.Or}). Régénère dehors ou " +
                       "prends un contrat au panneau.";
            Joueur.RestaurerTout();
            Economie.OrDepenseRepos += prix;
            Economie.ReposPris++;
            string message = $"Repos à {village.Nom} chez " +
                             $"{village.AubergisteNom} (-{prix} or) : " +
                             "vie, mana et endurance restaurés.";
            Message?.Invoke(message); EtatChange?.Invoke();
            if (T1.SauvegardeAutorisee) _autosaveDans = 0.5f;
            return message;
        }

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

        /// <summary>Forge de village/camp : déléguée à T3 (mêmes
        /// formules, stats et lueur), accordage = clé des gates.</summary>
        public string TenterAmelioration(string itemId, double tirage = -1) =>
            T3.TenterAmelioration(itemId, tirage);

        public string TenterAccordage(string accordageId) =>
            T3.TenterAccordage(accordageId);

        /// <summary>Choix/changement de branche de spécialisation (K).</summary>
        public string ChoisirSpecialisation(string brancheId)
        {
            string message = Specialisation.Choisir(Joueur, brancheId);
            Message?.Invoke(message); EtatChange?.Invoke();
            if (T1.SauvegardeAutorisee) _autosaveDans = 0.5f;
            return message;
        }

        // ---- Récolte hauts paliers ----
        public void PoserNoeudRecolte(NoeudRecolteT4 noeud)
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
                                quantite, noeud.ZoneId);
                EtatChange?.Invoke();
            }
            Message?.Invoke(message);
            return message;
        }

        void Octroyer(QueteT4 q)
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
            // Reliques ramassées en objectif (gates/boss) : histoire.
            foreach (var o in q.Objectifs)
                if (o.Type == TypeObjectifT1.Collecter
                    && o.CibleId.StartsWith("relique_")
                    && !j.ObjetsQuete.Contains(o.CibleId))
                    j.ObjetsQuete.Add(o.CibleId);
            // Déblocages : carte_<zone> (gate traversée), eveil (niv. 50).
            if (!string.IsNullOrEmpty(q.DeblocageId)
                && j.AppliquerDeblocage(q.DeblocageId))
            {
                DeblocageObtenu?.Invoke(q.DeblocageId);
                Message?.Invoke("Déblocage : " + NomDeblocageT4(q.DeblocageId));
            }
            j.GagnerExperience(q.Xp); // exp en dernier (niveau -> suivante)
            EtatChange?.Invoke();
        }

        public string NomDeblocageT4(string id)
        {
            if (id != null && id.StartsWith("carte_"))
            {
                var z = DefinitionsQuetesT4.ZoneParId(id.Substring(6));
                if (z != null) return "Carte ouverte : " + z.Nom
                                      + " (" + z.Village + ")";
            }
            if (id == "specialisation_choisie")
                return "Spécialisation choisie";
            return T1.NomDeblocage(id);
        }

        /// <summary>Sauve T1+T2+T3 inchangés, puis T4 (v4).</summary>
        public bool Sauver()
        {
            // Fail-closed (P0) : verrou extension d'abord, et si la
            // couche inférieure refuse, ce sidecar n'est pas touché.
            if (!VerrouExtension.PeutSauver(
                    T1.Emplacement, Joueur.Nom,
                    Sauvegarde.ExisteExtension(T1.Emplacement),
                    out string raison))
            { Message?.Invoke(raison); return false; }
            if (!T3.Sauver()) return false;
            var d = SauvegardeT4.DepuisEtat(Joueur, Chaine, this);
            bool okT4 = Sauvegarde.SauverExtension(T1.Emplacement, d,
                                                   out string msg);
            if (!okT4) { Message?.Invoke(msg); return false; }
            VerrouExtension.MarquerChargee(T1.Emplacement, Joueur.Nom);
            return true;
        }

        /// <summary>Charge T1+T2+T3 puis T4 (migration v3 si absente).</summary>
        public bool Charger(int emplacement)
        {
            if (!T3.Charger(emplacement)) return false;
            var d = Sauvegarde.ChargerExtension(emplacement, out string msg,
                                                out bool migree);
            if (d == null)
            {
                VerrouExtension.MarquerRefusee(emplacement, msg);
                Message?.Invoke(msg);
                return false;
            }
            VerrouExtension.MarquerChargee(emplacement, Joueur.Nom);
            SauvegardeT4.VersEtat(d, Joueur, Chaine, this);
            if (migree)
            {
                Message?.Invoke(msg);
                Sauver(); // pose le sidecar v4 migré
            }
            var manquants = DeblocagesManquants();
            if (manquants.Count > 0 && Joueur.Niveau >= 30)
                Message?.Invoke("Acte II verrouillé, il manque : "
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
                var q = DefinitionsQuetesT4.ParId(id);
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
