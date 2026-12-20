// Coordinateur T1 : branche chaîne de quêtes + état joueur + sauvegarde +
// interface. Un seul composant à poser dans la scène ville/Abords (ou via
// AssembleurT1 qui crée tout). Récompenses réelles : exp -> niveaux ->
// déblocages 2/3/5/6/8/10, or -> inventaire existant, objet catalogue ->
// sac, objet d'histoire -> ObjetsQuete (marteau_apprenti, carnet_noe… :
// hors catalogue 66, jamais inventés comme équipements).
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.InterfaceEquipement;
using Aubelia.Quetes;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T1Quetes
{
    public class CoordinateurT1 : MonoBehaviour, IRecompensesT1
    {
        public EtatJoueurT1 Joueur { get; private set; } = new EtatJoueurT1();
        public ChaineQuetesT1 Chaine { get; private set; }
        public CatalogueGameplay Catalogue { get; private set; }
        public BarreSortsRuntime Barre { get; private set; }
        public SauvegardeT1 Sauvegarde { get; private set; }
        public DonneesReglagesT1 Reglages { get; private set; } = new DonneesReglagesT1();
        public int Emplacement { get; private set; } = 1;
        /// <summary>Verrou anti-écrasement P0 : seul le personnage
        /// chargé/créé sur son emplacement peut être sauvé (F5,
        /// autosave, cascades T2-T5). État par défaut, emplacement
        /// vide ou chargement refusé = sauvegarde bloquée.</summary>
        public VerrouSauvegardePersonnage Verrou { get; } =
            new VerrouSauvegardePersonnage();
        public bool SauvegardeAutorisee => Verrou.SauvegardeAutorisee;
        public string RaisonVerrouSauvegarde =>
            Verrou.DerniereRaisonBlocage.Length > 0
                ? Verrou.DerniereRaisonBlocage : Verrou.RaisonRefus;
        public bool EnCombat; // posé par le lot Combat (régénération réduite)

        /// <summary>Position réelle fournie par Monde/Personnage (optionnel).</summary>
        public IPositionJoueurT1 PositionJoueur;
        /// <summary>Le Monde téléporte le personnage après chargement.</summary>
        public event Action<string, Vector3, float> PositionAAppliquer;
        public event Action<string> Message;          // toast interface
        public event Action<string[]> Dialogue;       // lignes courtes
        public event Action<string> DeblocageObtenu;  // id catalogue
        public event Action ChoixRequis;              // classe/élément/évolution
        public event Action EtatChange;

        bool _initialise;
        float _autosaveDans = -1f;

        public void Initialiser(string dossierSauvegarde = null)
        {
            if (_initialise) return;
            _initialise = true;
            Catalogue = CatalogueGameplay.Charger();
            Barre = new BarreSortsRuntime(Catalogue);
            Sauvegarde = new SauvegardeT1(dossierSauvegarde);
            Reglages = Sauvegarde.ChargerReglages();
            // Persistance camera (audit interface 2026-12-16) :
            // PlayerPrefs fait foi (choix Parametres/F1-F3, decision
            // Dave "choix sauvegarde"). Le fichier reglages T1, jamais
            // reecrit en runtime, ecrasait ce choix a chaque demarrage ;
            // il ne sert plus qu'a amorcer un premier lancement.
            if (!ReglagesAubelia.CameraChoisieParJoueur)
                ReglagesAubelia.DefinirPresetCamera(Reglages.presetCamera);
            else
                Reglages.presetCamera = ReglagesAubelia.PresetCamera;
            ReglagesAubelia.CameraChangee += SurCameraChangee;
            Chaine = new ChaineQuetesT1(QuestCatalog.Load().quetes, this,
                                        () => Joueur.Niveau);
            Chaine.Dialogue += l => Dialogue?.Invoke(l);
            Chaine.ObjectifAvance += (q, o, n) =>
            { Message?.Invoke($"{o.Libelle} ({n}/{o.Quantite})"); EtatChange?.Invoke(); };
            Chaine.QueteCommencee += (q, _) =>
            { Message?.Invoke($"Quête : {q.titre}"); VerifierChoixRequis(); EtatChange?.Invoke(); };
            Chaine.QuetePreteARendre += q =>
            {
                Message?.Invoke($"Objectifs remplis : {q.titre} — " +
                                $"retourne voir {q.donneur}.");
                if (SauvegardeAutorisee) _autosaveDans = 0.5f;
                EtatChange?.Invoke();
            };
            Chaine.QueteTerminee += (q, _) =>
            {
                Message?.Invoke($"Quête terminée : {q.titre} (+{q.xp} exp, +{q.or} or)");
                // Autosave seulement si l'état chargé est cohérent
                // (verrou P0) ; sinon aucun écrasement différé.
                if (SauvegardeAutorisee) _autosaveDans = 0.5f;
                EtatChange?.Invoke();
            };
            BrancherJoueur();

            EvenementsT1.MonstreMort += (id, zone) =>
                Chaine.Signaler(TypeObjectifT1.Tuer, id);
            EvenementsT1.LootRamasse += (id, qte, zone) =>
            {
                // Butin catalogue -> sac ; cible Collecter -> progression.
                if (CatalogueItems.Existe(id) ||
                    EtatInventaireEquipement.Consommables.ContainsKey(id) ||
                    EtatInventaireEquipement.PrixBoutique.ContainsKey(id) ||
                    EtatInventaireEquipement.ValeursMateriaux.ContainsKey(id))
                    Joueur.Inventaire.Ajouter(id, qte);
                Chaine.Signaler(TypeObjectifT1.Collecter, id, qte);
                EtatChange?.Invoke();
            };
            EvenementsT1.ObjetQueteRamasse += id =>
                Chaine.Signaler(TypeObjectifT1.Collecter, id);
            EvenementsT1.PnjRejoint += id =>
                Chaine.Signaler(TypeObjectifT1.Parler, id);
            EvenementsT1.ZoneAtteinte += zone =>
            {
                Joueur.ZoneId = zone;
                Chaine.Signaler(TypeObjectifT1.Atteindre, zone);
                EtatChange?.Invoke();
            };
            EvenementsT1.ExperienceGagnee += (n, _) => Joueur.GagnerExperience(n);
        }

        // Réabonnement obligatoire après Nouveau/Charger (nouvel EtatJoueurT1).
        void BrancherJoueur()
        {
            Joueur.NiveauGagne += n =>
            {
                Message?.Invoke($"Niveau {n} !");
                ApprendreSortsDuNiveau();
                Chaine.Rafraichir();
                EtatChange?.Invoke();
            };
            Joueur.Inventaire.Change += () => EtatChange?.Invoke();
            Joueur.Forge.Change += () => { EssayerAccordageEnAttente(); EtatChange?.Invoke(); };
        }

        void Awake() => Initialiser();
        void SurCameraChangee(int preset) => SauverReglages();
        void OnDestroy() =>
            ReglagesAubelia.CameraChangee -= SurCameraChangee;

        void Update()
        {
            Joueur.Regenerer(Time.deltaTime, EnCombat);
            if (_autosaveDans > 0f)
            {
                _autosaveDans -= Time.deltaTime;
                if (_autosaveDans <= 0f) Sauver();
            }
        }

        // ---- Nouveau / charger / sauver ----
        public bool NouveauPersonnage(int emplacement, string nom,
                                      string apparence = "heros",
                                      string cheveux = "defaut",
                                      bool confirmerEcrasement = false)
        {
            Initialiser();
            // Vérifier AVANT toute mutation (P0) : une création refusée
            // ne doit pas laisser l'état « Voyageur niveau 1 » en
            // mémoire par-dessus un personnage réel.
            if (!EmplacementsAubelia.Valide(emplacement))
            {
                Message?.Invoke("Emplacement " + emplacement
                                + " invalide (1 à 3) : rien créé.");
                return false;
            }
            if (!confirmerEcrasement && Sauvegarde.Existe(emplacement))
            {
                Message?.Invoke("Emplacement occupé : "
                                + Sauvegarde.Resume(emplacement)
                                + " — supprime-le d'abord, rien n'a été écrasé.");
                return false;
            }
            Emplacement = emplacement;
            Joueur = new EtatJoueurT1
            {
                Nom = string.IsNullOrWhiteSpace(nom) ? "Voyageur" : nom.Trim(),
                Apparence = apparence, Cheveux = cheveux,
            };
            // Naissance en ville explicite (Dave, 2026-12-17) :
            // place/fontaine (spawn_joueur), jamais la forêt.
            Joueur.PlacerNaissance();
            BrancherJoueur();
            Joueur.KitDepart();
            Chaine.Restaurer(new ChaineQuetesT1.Instantane());
            ApprendreSortsDuNiveau();
            SynchroniserBarre();
            Verrou.MarquerNouveau(emplacement, Joueur.Nom);
            // Sauver() relit la position réelle via PositionJoueur
            // quand un pont est branché : sans détacher, une
            // création en jeu écrirait la position courante (ex.
            // forêt) par-dessus la naissance ville. On détache le
            // temps d'écrire, puis on téléporte le personnage
            // visible à son spawn de naissance.
            var positionBranchee = PositionJoueur;
            PositionJoueur = null;
            bool ok = Sauver(nouveauPersonnage: true,
                             confirmerEcrasement: confirmerEcrasement);
            PositionJoueur = positionBranchee;
            if (ok)
            {
                var naissance = new Vector3(EtatJoueurT1.PosNaissanceX,
                    EtatJoueurT1.PosNaissanceY, EtatJoueurT1.PosNaissanceZ);
                PositionAAppliquer?.Invoke(Joueur.ZoneId, naissance,
                                           Joueur.RotationY);
                PositionJoueur?.Teleporter(Joueur.ZoneId, naissance,
                                           Joueur.RotationY);
            }
            Chaine.Rafraichir();
            EtatChange?.Invoke();
            return ok;
        }

        public bool Charger(int emplacement)
        {
            Initialiser();
            if (!EmplacementsAubelia.Valide(emplacement))
            {
                Verrou.MarquerRefus(emplacement,
                    "emplacement invalide (1 à 3).");
                Message?.Invoke("Chargement refusé : " + Verrou.RaisonRefus);
                return false;
            }
            var d = Sauvegarde.ChargerPersonnage(emplacement, out string msg);
            if (d == null)
            {
                // Fail-closed (P0) : état en mémoire inchangé, mais
                // toute sauvegarde/autosave est verrouillée jusqu'à un
                // chargement ou une création réussis.
                if (Sauvegarde.Existe(emplacement))
                    Verrou.MarquerRefus(emplacement, msg);
                else
                    Verrou.MarquerAucun(emplacement,
                        "emplacement " + emplacement + " vide.");
                Message?.Invoke(msg + " Sauvegarde verrouillée, "
                                + "fichier d'origine intact.");
                return false;
            }
            Emplacement = emplacement;
            Verrou.MarquerCharge(emplacement, d.nom);
            Joueur = new EtatJoueurT1();
            SauvegardeT1.VersEtat(d, Joueur);
            BrancherJoueur();
            Chaine.Restaurer(d.quetes);
            SynchroniserBarre();
            PositionAAppliquer?.Invoke(Joueur.ZoneId,
                new Vector3(Joueur.PosX, Joueur.PosY, Joueur.PosZ), Joueur.RotationY);
            if (PositionJoueur != null)
                PositionJoueur.Teleporter(Joueur.ZoneId,
                    new Vector3(Joueur.PosX, Joueur.PosY, Joueur.PosZ), Joueur.RotationY);
            Message?.Invoke(msg == "OK" ? $"Bienvenue, {Joueur.Nom}." : msg);
            Chaine.Rafraichir();
            EtatChange?.Invoke();
            return true;
        }

        public bool Sauver(bool nouveauPersonnage = false,
                           bool confirmerEcrasement = false)
        {
            Initialiser();
            // Verrou P0 avant toute mutation/écriture : F5, autosave
            // et cascades T2-T5 passent tous par ici.
            if (!Verrou.PeutSauver(Emplacement, Joueur.Nom,
                                   nouveauPersonnage, out string raison))
            {
                _autosaveDans = -1f;
                Message?.Invoke(raison);
                return false;
            }
            if (PositionJoueur != null)
            {
                Joueur.ZoneId = PositionJoueur.ZoneId;
                var p = PositionJoueur.Position;
                Joueur.PosX = p.x; Joueur.PosY = p.y; Joueur.PosZ = p.z;
                Joueur.RotationY = PositionJoueur.RotationY;
            }
            var d = SauvegardeT1.DepuisEtat(Joueur, Chaine);
            bool ok = Sauvegarde.SauverPersonnage(Emplacement, d,
                                                  nouveauPersonnage,
                                                  out string msg,
                                                  confirmerEcrasement);
            if (!ok) Message?.Invoke(msg);
            return ok;
        }

        public void SauverReglages()
        {
            Reglages.presetCamera = ReglagesAubelia.PresetCamera;
            Sauvegarde.SauverReglages(Reglages, out _);
        }

        /// <summary>Emplacement choisi vide au démarrage (assembleur) :
        /// aucun personnage créé, sauvegarde verrouillée.</summary>
        public void SignalerEmplacementVide(int emplacement)
        {
            Initialiser();
            if (EmplacementsAubelia.Valide(emplacement))
                Emplacement = emplacement;
            Verrou.MarquerAucun(emplacement,
                "emplacement " + emplacement + " vide.");
            _autosaveDans = -1f;
        }

        /// <summary>Suppression confirmée à la sélection : l'état en
        /// mémoire ne réécrira jamais sur cet emplacement.</summary>
        public void SignalerSuppression(int emplacement)
        {
            Verrou.SignalerSuppression(emplacement);
            _autosaveDans = -1f;
        }

        // ---- Récompenses (IRecompensesT1) ----
        public void Octroyer(QuestData q)
        {
            if (q.or > 0) Joueur.Inventaire.AjouterOr(q.or);
            if (!string.IsNullOrEmpty(q.recompenseObjet))
            {
                if (CatalogueItems.Existe(q.recompenseObjet))
                    Joueur.Inventaire.Ajouter(q.recompenseObjet);
                else if (!Joueur.ObjetsQuete.Contains(q.recompenseObjet))
                    Joueur.ObjetsQuete.Add(q.recompenseObjet);
            }
            string idDeblocage = RegistreT1.IdDeblocage(q.Deblocage);
            if (!string.IsNullOrEmpty(idDeblocage) &&
                Joueur.AppliquerDeblocage(idDeblocage))
            {
                DeblocageObtenu?.Invoke(idDeblocage);
                Message?.Invoke("Déblocage : " + NomDeblocage(idDeblocage));
                if (idDeblocage == "accordage") EssayerAccordageEnAttente();
            }
            // Exp en dernier : le niveau gagné peut rendre la suivante
            // disponible, annoncée par la chaîne juste après.
            Joueur.GagnerExperience(q.xp);
            EtatChange?.Invoke();
        }

        public string NomDeblocage(string id)
        {
            foreach (var d in Catalogue.ClassesSorts.deblocages)
                if (d.id == id) return d.nom + " (niveau " + d.niveau + ")";
            return id;
        }

        // ---- Interactions ----
        /// <summary>Parler à un PNJ/interactable (id RegistreT1). Gère
        /// remise chez le donneur (quête prête), démarrage, rappel
        /// d'objectif (? gris).</summary>
        public bool ParlerPnj(string pnjId)
        {
            bool traite = Chaine.ParlerAuDonneur(pnjId);
            VerifierChoixRequis();
            EtatChange?.Invoke();
            return traite;
        }

        void VerifierChoixRequis()
        {
            var q = Chaine.Courante;
            if (!Chaine.Active || q == null) return;
            var objs = Chaine.Objectifs(q);
            for (int i = 0; i < objs.Count; i++)
                if (objs[i].Type == TypeObjectifT1.Choisir &&
                    Chaine.ProgressionDe(i) < objs[i].Quantite)
                { ChoixRequis?.Invoke(); return; }
        }

        /// <summary>Cible de choix en attente ("classe"/"element"/"evolution")
        /// ou "" — la fenêtre de choix s'en sert.</summary>
        public string ChoixEnAttente()
        {
            var q = Chaine.Courante;
            if (!Chaine.Active || q == null) return "";
            var objs = Chaine.Objectifs(q);
            for (int i = 0; i < objs.Count; i++)
                if (objs[i].Type == TypeObjectifT1.Choisir &&
                    Chaine.ProgressionDe(i) < objs[i].Quantite)
                    return objs[i].CibleId;
            return "";
        }

        /// <summary>Valide et applique un choix structurant. L'épreuve du
        /// maître (q05) reste un objectif Tuer séparé : choisir ne la saute pas.</summary>
        public bool AppliquerChoix(string cible, string valeur)
        {
            switch (cible)
            {
                case "classe":
                    if (Array.IndexOf(RegistreT1.ClassesBase, valeur) < 0) return false;
                    Joueur.ClasseId = valeur;
                    break;
                case "element":
                    if (Array.IndexOf(RegistreT1.Accordages, valeur) < 0) return false;
                    Joueur.ElementChoisi = valeur;
                    break;
                case "evolution":
                    if (Array.IndexOf(RegistreT1.Evolutions(Joueur.ClasseId), valeur) < 0)
                        return false;
                    Joueur.EvolutionId = valeur;
                    break;
                default: return false;
            }
            bool ok = Chaine.Choisir(cible, valeur);
            ApprendreSortsDuNiveau();
            // Accordage : tenté à l'octroi du déblocage (Octroyer) puis à
            // chaque changement forge, pas ici (évite le double message).
            EtatChange?.Invoke();
            return ok;
        }

        /// <summary>q08 choisit l'élément ; l'accordage lui-même exige palier
        /// de lame >= 2 + matériaux (ForgeAubelia). On pose dès que possible,
        /// sinon le choix reste en attente (nommé, pas perdu).</summary>
        void EssayerAccordageEnAttente()
        {
            if (string.IsNullOrEmpty(Joueur.ElementChoisi)) return;
            if (!Joueur.ADeblocage("accordage")) return;
            if (Joueur.Forge.AccordageActuel == Joueur.ElementChoisi) return;
            string r = Joueur.Forge.TenterAccordage(Joueur.ElementChoisi);
            Message?.Invoke(r);
        }

        // ---- Sorts : apprentissage auto T1 + barre 1-5 + essence R ----
        /// <summary>T1 : les actifs de la lignée (sans classe + classe +
        /// évolution) au niveau requis sont appris niveau 1 et auto-assignés
        /// au premier emplacement libre (règle Godot). L'arbre de points
        /// complet reste hors T1 (défaut nommé).</summary>
        public void ApprendreSortsDuNiveau()
        {
            foreach (var s in Catalogue.ClassesSorts.sorts)
            {
                if (s.EstPassif || s.niveauRequis > Joueur.Niveau) continue;
                if (s.classe != "sans_classe" && s.classe != Joueur.ClasseId &&
                    s.classe != Joueur.EvolutionId) continue;
                if (!Joueur.NiveauxSorts.ContainsKey(s.slug))
                {
                    Joueur.NiveauxSorts[s.slug] = 1;
                    Barre.AutoAssignerSiLibre(s.slug);
                }
            }
            SynchroniserBarre();
        }

        void SynchroniserBarre()
        {
            // État joueur <-> BarreSortsRuntime (source sauvegarde = joueur).
            for (int t = 1; t <= 5; t++)
            {
                string slug = Joueur.BarreSorts[t - 1];
                if (!string.IsNullOrEmpty(slug) &&
                    Joueur.NiveauxSorts.ContainsKey(slug))
                    Barre.Assigner(t, slug, Joueur.NiveauxSorts);
                else if (!string.IsNullOrEmpty(Barre.SortAssigne(t)))
                    Joueur.BarreSorts[t - 1] = Barre.SortAssigne(t);
            }
            var cycle = Catalogue.ClassesSorts.essence.cycle;
            if (Array.IndexOf(cycle, Joueur.Essence) < 0) Joueur.Essence = cycle[0];
            for (int i = 0; i < cycle.Length && Barre.Essence != Joueur.Essence; i++)
                Barre.CyclerEssence();
        }

        /// <summary>Touche R : cycle d'essence (sorts Runiste concernés).</summary>
        public string CyclerEssence()
        {
            Joueur.Essence = Barre.CyclerEssence();
            EtatChange?.Invoke();
            return Joueur.Essence;
        }

        /// <summary>Consommable depuis l'inventaire (données existantes).</summary>
        public string UtiliserConsommable(string itemId)
        {
            if (!EtatInventaireEquipement.Consommables.TryGetValue(itemId ?? "", out var c))
                return "Cet objet ne s'utilise pas comme ça.";
            if (!Joueur.Inventaire.Retirer(itemId)) return "Tu n'en as pas.";
            if (c.EffetSpecial == "retour_ville")
            {
                // Même point que la naissance : place/fontaine
                // (avant : Vector3.zero, position invalide qui
                // retombait sur les replis de chargement).
                Joueur.PlacerNaissance();
                var naissance = new Vector3(Joueur.PosX, Joueur.PosY,
                                            Joueur.PosZ);
                PositionAAppliquer?.Invoke(Joueur.ZoneId, naissance,
                                           Joueur.RotationY);
                PositionJoueur?.Teleporter(Joueur.ZoneId, naissance,
                                           Joueur.RotationY);
                return "Retour en ville d'Aubelia.";
            }
            float soin = c.Soin;
            if (itemId == "potion_sante")
                soin = Math.Max(60f, Joueur.VieMax * 0.35f);
            Joueur.Soigner(soin);
            Joueur.Mana = Math.Min(Joueur.ManaMax, Joueur.Mana + c.Sp);
            EtatChange?.Invoke();
            return c.Libelle + ".";
        }
    }
}
