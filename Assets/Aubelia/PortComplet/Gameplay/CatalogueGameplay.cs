using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay
{
    // Catalogues data-driven générés depuis Godot (skill_trees.gd, spell_fx.gd,
    // game_data.gd, data/quests.json) par Outils/generer_catalogues.py.
    // Ne pas éditer les JSON à la main : régénérer, puis valider via le menu
    // « Aubelia/Port complet/Valider classes, sorts et quêtes ».
    // Aucun art n'est créé ici : icônes/VFX sont des références vers des
    // assets dessinés (règle Dave : aucun design par code).

    [Serializable] public class ClasseDef
    {
        public string id, nom, base_, palier, accroche;
        // JsonUtility ne mappe pas "base" sur un champ nommé base_ : voir Chargeur.
        public string baseId => base_;
    }

    [Serializable] public class ElementDef { public string id, nom; }
    [Serializable] public class TableElement { public string element; public string[] contre; }
    [Serializable] public class PrerequisDef { public string slug; public int niveau; }

    [Serializable] public class SortDef
    {
        public string slug, nom, classe, type, element, description, parNiveau;
        public int index, coutSP, niveauMax, coutPoints, niveauRequis, nbParticules;
        public float incantation, recharge;
        public PrerequisDef[] prerequis;
        public string iconeGodot, iconeUnity, iconeMd5;
        // Placement validé Dave (PIXEL_CFG Godot) : target = impact centré
        // torse du monstre, self = lanceur (ellipse au sol, bottes visibles
        // si split > 0), zone = point visé au sol, dash = traînée derrière,
        // front = effet d'arme/bouclier devant le lanceur.
        public string placement, ancreSignature, motifVfx, motifVfxFichier, motifSecondaire, particule, stripPixel, impactSlug;
        public bool impactCentreTorse, effetArmeSurLanceur, stripBack, stripFront, impactDiffere, derriere, sansRotation;
        public float pixelEchelle, pixelDuree, pixelYOffset, pixelForward, pixelSplit, porteeVisee;
        public bool EstPassif => type == "passif";
        public bool ZoneAuSol => placement == "zone" || (placement == "self" && pixelSplit > 0f);
    }

    [Serializable] public class DeblocageDef
    {
        public string id, nom, queteGodot, description;
        public int niveau;
    }

    [Serializable] public class EpreuveClasseDef
    {
        public string classe, maitre, objectif, armeEssai;
        public int compte;
    }

    [Serializable] public class EssenceDef
    {
        public string touche, defaut;
        public string[] cycle, sortsConcernes;
    }

    [Serializable] public class BarreSortsDef
    {
        public string[] touches, emplacements;
        public string regle;
    }

    [Serializable] public class PointsCompetenceDef
    {
        public string regle;
        public int niveau10Evolue, niveau50, coutArbreComplet, coutLignee;
    }

    [Serializable] public class CaracteristiquesDef
    {
        public string[] ids;
        public int base_, deblocageNiveau;
    }

    [Serializable] public class CatalogueClassesSorts
    {
        public string genereLe, source;
        public ClasseDef[] classes;
        public ElementDef[] elements;
        public TableElement[] fortContre, faibleContre;
        public SortDef[] sorts;
        public DeblocageDef[] deblocages;
        public EpreuveClasseDef[] epreuvesClasse;
        public EssenceDef essence;
        public BarreSortsDef barreSorts;
        public PointsCompetenceDef pointsCompetence;
        public CaracteristiquesDef caracteristiques;
    }

    [Serializable] public class ObjectifQueteGodot
    {
        public string type, target, label, drop_from, poi;
        public int count;
        public bool consume;
    }

    [Serializable] public class ItemRecompense { public string item; public int quantite; }

    [Serializable] public class RecompenseQuete
    {
        public int xp, gold;
        public string unlock;
        public ItemRecompense[] items;
    }

    [Serializable] public class QueteGodotDef
    {
        public string id, title, family, giver, turn_in, requires, zone;
        public string description, accept_text, complete_text;
        public int chapter, level_min;
        public ObjectifQueteGodot[] objectives;
        public RecompenseQuete rewards;
    }

    [Serializable] public class QueteTrameUnityDef
    {
        public string id, titre, deblocage, lieuDepart, lieuFin;
        public int niveau;
    }

    [Serializable] public class TrameUnityDef
    {
        public string fichier, arc;
        public string[] regles;
        public QueteTrameUnityDef[] quetes;
    }

    [Serializable] public class CatalogueQuetes
    {
        public string genereLe, source;
        public QueteGodotDef[] quetesGodot;
        public TrameUnityDef trameUnityExistante;
        public DeblocageDef[] deblocages;
    }

    /// <summary>Accès indexé aux catalogues + règles chiffrées reprises de Godot.</summary>
    public sealed class CatalogueGameplay
    {
        public CatalogueClassesSorts ClassesSorts { get; private set; }
        public CatalogueQuetes Quetes { get; private set; }
        readonly Dictionary<string, SortDef> _sorts = new Dictionary<string, SortDef>();
        readonly Dictionary<string, ClasseDef> _classes = new Dictionary<string, ClasseDef>();
        readonly Dictionary<string, QueteGodotDef> _quetes = new Dictionary<string, QueteGodotDef>();
        // PERF 2026-12-16 : multiplicateur élémentaire précalculé
        // ((attaque, défense) -> facteur), lu à chaque tick de zone/impact
        // au lieu de balayer fortContre/faibleContre + Array.IndexOf.
        readonly Dictionary<(string, string), float> _multElement =
            new Dictionary<(string, string), float>();

        public static CatalogueGameplay Charger()
        {
            var c = new CatalogueGameplay();
            // "base" est un mot-clé C# : on renomme la clé JSON avant parsing.
            c.ClassesSorts = JsonUtility.FromJson<CatalogueClassesSorts>(
                Lire("classes-sorts").Replace("\"base\":", "\"base_\":"));
            c.Quetes = JsonUtility.FromJson<CatalogueQuetes>(Lire("quetes"));
            foreach (var s in c.ClassesSorts.sorts) c._sorts[s.slug] = s;
            foreach (var cl in c.ClassesSorts.classes) c._classes[cl.id] = cl;
            foreach (var q in c.Quetes.quetesGodot) c._quetes[q.id] = q;
            // Faible d'abord, fort ensuite : le fort gagne si les deux
            // tables se recouvrent (même ordre que l'ancien balayage).
            c.IndexerTableElement(c.ClassesSorts.faibleContre, 0.5f);
            c.IndexerTableElement(c.ClassesSorts.fortContre, 1.5f);
            return c;
        }

        static string Lire(string nom)
        {
            var t = Resources.Load<TextAsset>("AubeliaGameplay/" + nom);
            if (t == null) throw new InvalidOperationException(
                "Catalogue introuvable : Resources/AubeliaGameplay/" + nom + ".json");
            return t.text;
        }

        // Clé null = ArgumentNullException sur Dictionary : gardes
        // (un emplacement de barre vide donne un slug null légitime).
        public SortDef Sort(string slug) =>
            slug != null && _sorts.TryGetValue(slug, out var s) ? s : null;
        public ClasseDef Classe(string id) =>
            id != null && _classes.TryGetValue(id, out var c) ? c : null;
        public QueteGodotDef Quete(string id) =>
            id != null && _quetes.TryGetValue(id, out var q) ? q : null;

        void IndexerTableElement(TableElement[] table, float facteur)
        {
            if (table == null) return;
            foreach (var t in table)
            {
                if (t == null || t.element == null || t.contre == null)
                    continue;
                foreach (var defense in t.contre)
                    if (defense != null)
                        _multElement[(t.element, defense)] = facteur;
            }
        }

        public IEnumerable<SortDef> SortsDeClasse(string classeId)
        {
            foreach (var s in ClassesSorts.sorts)
                if (s.classe == classeId) yield return s;
        }

        /// <summary>Table d'éléments Godot : fort +50 %, faible 50 %, même élément 60 %.</summary>
        public float MultiplicateurElement(string attaque, string defense)
        {
            if (attaque == "neutre" || defense == "neutre"
                || string.IsNullOrEmpty(attaque)
                || string.IsNullOrEmpty(defense)) return 1f;
            if (attaque == defense) return 0.6f;
            return _multElement.TryGetValue(
                (attaque, defense), out var mult) ? mult : 1f;
        }

        /// <summary>Barème Godot : +1/niveau dès le 2, +2 évolution, +2 au 30, +3 au 50.</summary>
        public static int PointsCompetenceGagnes(int niveau, bool evolutionFaite)
        {
            int total = Mathf.Max(0, niveau - 1);
            if (evolutionFaite) total += 2;
            if (niveau >= 30) total += 2;
            if (niveau >= 50) total += 3;
            return total;
        }

        /// <summary>Même contrat que GameData.can_learn_skill (raison lisible pour l'UI).</summary>
        public bool PeutApprendre(string slug, int niveau, string classeBase, string classeAvancee,
            IReadOnlyDictionary<string, int> niveauxSorts, int pointsRestants, out string raison)
        {
            raison = "";
            var s = Sort(slug);
            if (s == null) { raison = "Compétence inconnue."; return false; }
            if (s.classe != classeBase && s.classe != classeAvancee)
            { raison = "Aperçu seulement : ce n'est pas ta lignée."; return false; }
            int actuel = niveauxSorts.TryGetValue(slug, out var n) ? n : 0;
            if (actuel >= s.niveauMax) { raison = "Niveau maximum atteint."; return false; }
            if (niveau < s.niveauRequis) { raison = "Requiert le niveau " + s.niveauRequis + "."; return false; }
            foreach (var pre in s.prerequis)
            {
                int pn = niveauxSorts.TryGetValue(pre.slug, out var v) ? v : 0;
                if (pn < pre.niveau)
                {
                    var ps = Sort(pre.slug);
                    raison = "Requiert " + (ps != null ? ps.nom : pre.slug) + " niveau " + pre.niveau + ".";
                    return false;
                }
            }
            if (pointsRestants < s.coutPoints)
            { raison = "Pas assez de points (" + s.coutPoints + " requis)."; return false; }
            return true;
        }
    }
}
