// Aubelia Online — Port complet, lot Physique/Elements/Son.
// Porte elementaire 3D : geler la riviere, abaisser le rocher, bruler les
// ronces, dissiper la brume (element_env.gd), + gates multi-elements
// (futur Godot : "2 terre + 2 feu en groupe").
// AUCUN design par code : les 6 etapes visuelles sont des objets/images
// poses par la scene (art au niveau des references, frames Godot
// assets/elements-env/*_1..6.png comme reference de sequence). Ce script
// ne fait qu'ancrer la sequence, couper les colliders au bon moment,
// activer/desactiver les surfaces et objets branches, ecrire le flag.
// Physique reelle : obstacle = colliders solides tant que fermee ; pont de
// glace ouvert = SurfaceAuSol Glace (on glisse dessus pour de vrai) ;
// rocher abaisse = marche pierre ; ronces brulees = passage libre ;
// brume dissipee = objet revele. Tout passe par les listes branchees.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.Audio;

namespace Aubelia.PortComplet.PhysiqueAudio
{
    /// <summary>Exigence d'une gate multi-elements (ex. 2 porteurs Terre).</summary>
    [Serializable]
    public sealed class ExigencePorteAubelia
    {
        public ElementAubelia Element;
        public int NombrePorteurs = 1;

        public ExigencePorteAubelia() { }
        public ExigencePorteAubelia(ElementAubelia element, int nombrePorteurs)
        {
            Element = element; NombrePorteurs = Mathf.Max(1, nombrePorteurs);
        }
    }

    public class PorteElementaireAubelia : MonoBehaviour
    {
        [Header("Identite (catalogue Godot, flags jamais renommes)")]
        public TypePorteElementaire type = TypePorteElementaire.Glace;
        [Tooltip("Vide = element_env_<type>. Sinon flag exact du catalogue (14 portes).")]
        public string flag = "";
        public string libelle = "";

        [Header("Exigences (vide = 1 porteur de l'element du type, comme Godot)")]
        public ExigencePorteAubelia[] exigences;

        [Header("Visuel pose par la scene (6 etapes, art reel — jamais genere ici)")]
        [Tooltip("Etapes 1..6 de l'ouverture. Etape 1 = fermee, 6 = ouverte.")]
        public GameObject[] etapesVisuelles;

        [Header("Physique branchee par la scene")]
        [Tooltip("Colliders de l'obstacle : actifs tant que fermee/en ouverture.")]
        public Collider[] collidersObstacle;
        [Tooltip("Mur invisible de la ligne de gate (zones elementaires Godot).")]
        public Collider[] collidersMurGate;
        [Tooltip("Actives apres ouverture : pont de glace (SurfaceAuSol Glace), " +
                 "marche du rocher, pierre runique revelee, poche recompense...")]
        public GameObject[] aActiverApresOuverture;
        [Tooltip("Desactives apres ouverture : zone d'eau de la riviere gelee, " +
                 "nappe de feu des ronces, volume de brume...")]
        public GameObject[] aDesactiverApresOuverture;

        [Header("Rythme (Godot : 6 frames x 0,34 s)")]
        public float dureeParEtape = ElementsAccordagesAubelia.DureeFrameOuverture;

        public EtatPorteElementaire Etat { get; private set; } = EtatPorteElementaire.Fermee;
        public string Flag => string.IsNullOrEmpty(flag)
            ? ElementsAccordagesAubelia.FlagParDefaut(type) : flag;
        public DefinitionPorteAubelia Definition => ElementsAccordagesAubelia.DefinitionDe(type);

        /// <summary>Toast a afficher (indice, refus, ouverture) — branche par le HUD.</summary>
        public event Action<string> Message;
        /// <summary>Ouverture terminee (flag deja ecrit) — poches, sorties, quetes.</summary>
        public event Action<PorteElementaireAubelia> Ouverte;
        /// <summary>Progression multi-elements : (recus, requis).</summary>
        public event Action<int, int> Progression;

        IRegistreFlagsAubelia _flags;
        readonly Dictionary<string, ElementAubelia> _contributions =
            new Dictionary<string, ElementAubelia>();
        bool _configure;

        /// <summary>
        /// Branche le registre de flags (sauvegarde) avant l'activation.
        /// Sans appel, le registre de session partage est utilise.
        /// </summary>
        public void Configurer(IRegistreFlagsAubelia registre)
        {
            _flags = registre ?? RegistreFlagsPhysiqueAudio.Courant;
            _configure = true;
            AppliquerEtatDepuisFlag();
        }

        void Awake()
        {
            if (!_configure) Configurer(RegistreFlagsPhysiqueAudio.Courant);
        }

        /// <summary>
        /// Au chargement : si le flag est vrai, la porte nait ouverte, sans
        /// animation ni son (element_env.gd _ready : frame 6, collision retiree).
        /// </summary>
        public void AppliquerEtatDepuisFlag()
        {
            if (_flags != null && _flags.Lire(Flag))
            {
                Etat = EtatPorteElementaire.Ouverte;
                AppliquerVisuel(ElementsAccordagesAubelia.NombreFramesOuverture);
                AppliquerPhysiqueOuverte();
            }
            else
            {
                Etat = EtatPorteElementaire.Fermee;
                AppliquerVisuel(1);
                AppliquerPhysiqueFermee();
            }
        }

        public string Invite
        {
            get
            {
                if (Etat == EtatPorteElementaire.Ouverte) return "Passage ouvert";
                if (Etat == EtatPorteElementaire.EnOuverture) return "Ouverture en cours...";
                if (EstMultiElements)
                    return Definition.Invite + " (" + ContributionsRecues() + "/" +
                           ContributionsRequises() + " porteurs)";
                return Definition.Invite;
            }
        }

        public bool EstMultiElements =>
            exigences != null && exigences.Length > 0 &&
            (exigences.Length > 1 || exigences[0].NombrePorteurs > 1);

        ExigencePorteAubelia[] ExigencesEffectives =>
            exigences != null && exigences.Length > 0
                ? exigences
                : new[] { new ExigencePorteAubelia(Definition.ElementRequis, 1) };

        public int ContributionsRequises()
        {
            int total = 0;
            foreach (var ex in ExigencesEffectives) total += ex.NombrePorteurs;
            return total;
        }

        public int ContributionsRecues() => _contributions.Count;

        /// <summary>
        /// Interaction (touche E pres de l'obstacle, comme Godot).
        /// accordageDebloque/palierLame : diagnostic seulement — la condition
        /// qui ouvre reste l'element porte, exactement comme Godot
        /// (forge_variant_element). Mauvais element = indice, rien ne casse,
        /// aucun flag ecrit, aucune collision touchee.
        /// </summary>
        public ResultatPorteAubelia Interagir(string idPorteur, AccordageAubelia accordage,
            bool accordageDebloque = true, int palierLame = 99)
        {
            if (Etat == EtatPorteElementaire.Ouverte)
            {
                Message?.Invoke("Le passage est déjà ouvert.");
                return ResultatPorteAubelia.DejaOuverte;
            }
            if (Etat == EtatPorteElementaire.EnOuverture)
                return ResultatPorteAubelia.EnCoursDOuverture;

            if (!accordageDebloque ||
                palierLame < ElementsAccordagesAubelia.PalierLameMinimumAccordage)
            {
                Message?.Invoke(Definition.Indice +
                    " (Accordages : quête de niveau " +
                    ElementsAccordagesAubelia.NiveauDeblocageAccordage +
                    ", lame de palier " +
                    ElementsAccordagesAubelia.PalierLameMinimumAccordage + " minimum.)");
                JouerRefus();
                return ResultatPorteAubelia.AccordageNonDebloque;
            }
            if (accordage == AccordageAubelia.Aucun)
            {
                Message?.Invoke(Definition.Indice);
                JouerRefus();
                return ResultatPorteAubelia.SansAccordage;
            }

            var element = ElementsAccordagesAubelia.ElementDe(accordage);
            if (!ElementAccepte(element))
            {
                Message?.Invoke(Definition.Indice);
                JouerRefus();
                return ResultatPorteAubelia.MauvaisElement;
            }

            string porteur = string.IsNullOrEmpty(idPorteur) ? "joueur" : idPorteur;
            if (_contributions.ContainsKey(porteur))
                return ResultatPorteAubelia.ContributionDoublon;
            _contributions[porteur] = element;
            Progression?.Invoke(ContributionsRecues(), ContributionsRequises());

            if (!ExigencesRemplies())
            {
                Message?.Invoke("La porte réagit à ton accordage... Il faut encore " +
                    (ContributionsRequises() - ContributionsRecues()) +
                    " porteur(s) du bon élément, en même temps.");
                return ResultatPorteAubelia.ContributionAcceptee;
            }

            StartCoroutine(Ouvrir());
            return ResultatPorteAubelia.OuvertureLancee;
        }

        bool ElementAccepte(ElementAubelia element)
        {
            foreach (var ex in ExigencesEffectives)
            {
                if (ex.Element != element) continue;
                int deja = 0;
                foreach (var c in _contributions.Values)
                    if (c == element) deja++;
                if (deja < ex.NombrePorteurs) return true;
            }
            return false;
        }

        bool ExigencesRemplies()
        {
            foreach (var ex in ExigencesEffectives)
            {
                int recus = 0;
                foreach (var c in _contributions.Values)
                    if (c == ex.Element) recus++;
                if (recus < ex.NombrePorteurs) return false;
            }
            return true;
        }

        /// <summary>Un porteur s'eloigne/retire son accordage : sa contribution tombe.</summary>
        public void RetirerContribution(string idPorteur)
        {
            if (Etat != EtatPorteElementaire.Fermee) return;
            if (_contributions.Remove(idPorteur))
                Progression?.Invoke(ContributionsRecues(), ContributionsRequises());
        }

        IEnumerator Ouvrir()
        {
            Etat = EtatPorteElementaire.EnOuverture;
            // Godot jouait spell_cast procedural ; repli reel assume de la
            // carte audio en attendant la banque elementaire reelle.
            var ev = CarteEvenementsAudioAubelia.Trouver("porte/ouverture");
            if (ev != null && ev.Clips.Length > 0)
                AubeliaAudio.PlayAt(ev.Clips[0], transform.position, ev.Volume);

            int etapes = ElementsAccordagesAubelia.NombreFramesOuverture;
            for (int i = 1; i <= etapes; i++)
            {
                AppliquerVisuel(i);
                yield return new WaitForSeconds(dureeParEtape);
            }

            // Comme Godot : flag + sauvegarde d'abord, collision retiree,
            // signal emis. Le registre branche par le lot sauvegarde ecrit
            // sur FlagChange (save immediat, pas de porte re-fermee au reload).
            _flags?.Ecrire(Flag, true);
            Etat = EtatPorteElementaire.Ouverte;
            AppliquerPhysiqueOuverte();
            Message?.Invoke(string.IsNullOrEmpty(libelle)
                ? Definition.MessageOuverture
                : Definition.MessageOuverture + " " + libelle);
            Ouverte?.Invoke(this);
        }

        void JouerRefus()
        {
            var ev = CarteEvenementsAudioAubelia.Trouver("porte/refus");
            if (ev != null && ev.Clips.Length > 0)
                AubeliaAudio.Ui(ev.Clips[0], ev.Volume);
        }

        void AppliquerVisuel(int etape)
        {
            if (etapesVisuelles == null) return;
            for (int i = 0; i < etapesVisuelles.Length; i++)
                if (etapesVisuelles[i] != null)
                    etapesVisuelles[i].SetActive(i == etape - 1);
        }

        void AppliquerPhysiqueFermee()
        {
            BasculerColliders(collidersObstacle, true);
            BasculerColliders(collidersMurGate, true);
            BasculerObjets(aActiverApresOuverture, false);
            BasculerObjets(aDesactiverApresOuverture, true);
        }

        void AppliquerPhysiqueOuverte()
        {
            BasculerColliders(collidersObstacle, false);
            BasculerColliders(collidersMurGate, false);
            BasculerObjets(aActiverApresOuverture, true);
            BasculerObjets(aDesactiverApresOuverture, false);
        }

        static void BasculerColliders(Collider[] colliders, bool actif)
        {
            if (colliders == null) return;
            foreach (var c in colliders)
                if (c != null) c.enabled = actif;
        }

        static void BasculerObjets(GameObject[] objets, bool actif)
        {
            if (objets == null) return;
            foreach (var o in objets)
                if (o != null) o.SetActive(actif);
        }
    }
}
