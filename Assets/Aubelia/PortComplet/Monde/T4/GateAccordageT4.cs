// Aubelia Online — T4 Monde élémentaire : gate d'accordage
// (port de Godot scripts/element_env.gd, idée Dave 15 déc. 2026 :
// l'accordage de forge devient une clé du monde).
//
// E près de l'obstacle avec le bon élément d'accordage = animation
// dessinée frame par frame (images existantes assets/elements-env
// Godot, copiées sous T4/TexturesDediees/gates/, 6 frames par
// kind : glace/ronces/brume/rocher), puis barrières retirées et
// flag "element_env_<zone>_<kind>" émis pour la sauvegarde.
// Mauvais élément = indice Godot, rien ne casse. Aucun design ni
// son par code : frames dessinées + sons réels existants seulement.
//
// Branchement intégration : ElementAccordageActuel (élément de
// l'accordage porté, "" si aucun) + FlagDejaOuvert (sauvegarde) +
// écouter OnGateOuverte pour écrire le flag et sauvegarder.
using System;
using System.Collections;
using UnityEngine;
using Aubelia.Audio;
using Aubelia.PortComplet.Gameplay.T1Combat;

namespace Aubelia.PortComplet.Monde.T4
{
    public sealed class GateAccordageT4 : MonoBehaviour
    {
        [Header("Gate (DonneesMondeT4 / element_env.gd)")]
        public string zoneId;
        public string kind;            // glace, ronces, brume, rocher
        public string elementRequis;   // eau, feu, ombre, terre
        public string accordage;       // rosée, braise, brume, pierre
        public string flagId;          // element_env_<zone>_<kind>
        [TextArea] public string prompt;
        [TextArea] public string indice;
        [TextArea] public string messageOuvert;

        [Header("Art dessiné existant (6 frames)")]
        public SpriteRenderer rendu;
        public Sprite[] frames;        // frame 1 = fermé, frame 6 = ouvert
        public GameObject[] barrieres; // colliders du pocket (Godot barrier)
        // Art P2 : couches de frames en profondeur + masses volumétriques
        // et limites naturelles, retirées à l'ouverture comme les barrières.
        public SpriteRenderer[] rendusSupplementaires;
        public GameObject[] volumes;

        public bool Ouverte { get; private set; }
        bool _animation;

        /// <summary>Élément de l'accordage porté (lot forge/intégration).</summary>
        public static Func<string> ElementAccordageActuel;
        /// <summary>Flag déjà ouvert en sauvegarde (lot sauvegarde).</summary>
        public static Func<string, bool> FlagDejaOuvert;
        /// <summary>Ouverture : l'intégration écrit le flag + sauvegarde.</summary>
        public static event Action<GateAccordageT4> OnGateOuverte;
        /// <summary>Refus/indice : le HUD affiche le texte (toast Godot).</summary>
        public static event Action<GateAccordageT4, string> OnGateIndice;

        void Start()
        {
            if (FlagDejaOuvert != null && FlagDejaOuvert(flagId))
                AppliquerOuverte(false);
            else if (frames != null && frames.Length > 0)
                AppliquerFrame(0);
        }

        public string PromptInteractif()
        {
            return Ouverte ? "Passage ouvert" : prompt;
        }

        /// <summary>Interaction E (lot système) : même logique que Godot.</summary>
        public bool Interagir()
        {
            if (_animation) return false;
            if (Ouverte)
            {
                EmettreIndice("Le passage est déjà ouvert.");
                return false;
            }
            string element = ElementAccordageActuel != null
                ? ElementAccordageActuel() : "";
            if (element != elementRequis)
            {
                AubeliaAudio.Ui("ui_erreur", 0.7f);
                EmettreIndice(indice);
                return false;
            }
            StartCoroutine(AnimerOuverture());
            return true;
        }

        IEnumerator AnimerOuverture()
        {
            _animation = true;
            // Le joueur incante face à l'obstacle pendant les
            // frames dessinées : c'est sa lame accordée qui agit
            // (geler la rivière, brûler les ronces…), pas un
            // obstacle qui s'ouvre tout seul.
            var joueur = FindFirstObjectByType<JoueurT1>();
            if (joueur != null)
            {
                float duree = frames != null
                    ? frames.Length * 0.34f : 1.2f;
                joueur.BloquerIncantation(duree);
                if (joueur.Anim != null)
                {
                    Vector3 versGate = transform.position
                        - joueur.transform.position;
                    versGate.y = 0f;
                    joueur.Anim.FaceTowards(versGate);
                    joueur.Anim.DefinirIncantationDuree(duree);
                }
            }
            // Son réel existant (Godot : spell_cast) ; aucun son généré.
            AubeliaAudio.Ui("ui_confirmation", 0.8f);
            if (frames != null)
                for (int i = 0; i < frames.Length; i++)
                {
                    AppliquerFrame(i);
                    yield return new WaitForSeconds(0.34f); // rythme Godot
                }
            if (joueur != null && joueur.Anim != null)
            {
                joueur.Anim.TerminerIncantation();
                joueur.Anim.JouerSort();
            }
            AppliquerOuverte(true);
            _animation = false;
        }

        void AppliquerOuverte(bool emettre)
        {
            Ouverte = true;
            if (frames != null && frames.Length > 0)
                AppliquerFrame(frames.Length - 1);
            if (barrieres != null)
                foreach (var b in barrieres)
                    if (b != null) b.SetActive(false);
            // Volume Art P2 retiré : couches, masses et limites
            // naturelles disparaissent avec l'obstacle dessiné.
            if (volumes != null)
                foreach (var v in volumes)
                    if (v != null) v.SetActive(false);
            var col = GetComponent<Collider>();
            if (col != null && !col.isTrigger) col.enabled = false;
            if (emettre)
            {
                EmettreIndice(messageOuvert);
                if (OnGateOuverte != null) OnGateOuverte(this);
            }
        }

        void AppliquerFrame(int i)
        {
            if (rendu != null) rendu.sprite = frames[i];
            if (rendusSupplementaires != null)
                foreach (var r in rendusSupplementaires)
                    if (r != null) r.sprite = frames[i];
        }

        void EmettreIndice(string texte)
        {
            Debug.Log("[T4] Gate " + flagId + " : " + texte);
            if (OnGateIndice != null) OnGateIndice(this, texte);
        }
    }
}
