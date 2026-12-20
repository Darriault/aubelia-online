using System;
using System.Collections.Generic;
using UnityEngine;
using Aubelia.PortComplet.Gameplay.T2Combat;

namespace Aubelia.PortComplet.Gameplay.T4Combat
{
    /// <summary>
    /// Une aile de donjon : un élément, la carte dont on prend les
    /// packs (familles/niveau/palier), et l'accordage qui ouvre sa
    /// porte ("" = porte ouverte). En groupe, des membres différents
    /// peuvent porter des accordages différents ; en solo, l'autel
    /// d'accordage à l'entrée permet de changer (jamais enfermé,
    /// comme à la forge).
    /// </summary>
    [Serializable]
    public sealed class AileDonjonT4
    {
        public string Id;
        public string Nom;
        public string Element;
        public string CarteSourceId;   // packs de cette carte (6+12)
        public string AccordagePorte;  // braise/rosee/brume/pierre ou ""
        public string Mecanique;       // lisible, télégraphiée, esquivable
        public bool MecaniqueGroupe;   // pensée groupe, solo assoupli
    }

    /// <summary>
    /// Donjon multi-éléments : 3 ailes d'éléments distincts puis le
    /// boss de la carte d'ancrage. 2 donjons terre, 2 donjons feu,
    /// ancrés sur les branches Godot existantes (tombe_tailleur et
    /// fournaise_ancienne ont déjà leur boss ; carriere_adamantite
    /// et champs_cendre sont des branches farm promues en donjon,
    /// décision à valider par Dave).
    /// </summary>
    [Serializable]
    public sealed class DonjonDefT4
    {
        public string Id;
        public string Nom;
        public string ElementPrincipal; // terre / feu
        public string CarteBossId;      // carte du boss final
        public int Niveau;
        public AileDonjonT4[] Ailes;    // 3 ailes, éléments distincts
        public string[] RolesSuggeres;  // jamais obligatoires (solo possible)
    }

    /// <summary>
    /// Hook groupe pour l'intégration : qui fournit les membres.
    /// Le lot combat ne connaît pas le système de groupe (réseau,
    /// invitations) ; il consomme cette liste pour le scaling, les
    /// portes d'accordage et le butin par membre. En solo, une
    /// source d'un seul membre ("joueur") suffit.
    /// </summary>
    public interface ISourceGroupeT4
    {
        MembreGroupeT4[] Membres();
    }

    /// <summary>Source groupe fixe (solo ou scène de test).</summary>
    public sealed class SourceGroupeFixeT4 : ISourceGroupeT4
    {
        readonly MembreGroupeT4[] _membres;
        public SourceGroupeFixeT4(params MembreGroupeT4[] membres) =>
            _membres = membres ?? Array.Empty<MembreGroupeT4>();
        public MembreGroupeT4[] Membres() => _membres;
    }

    /// <summary>Catalogue des 4 donjons multi-éléments (2 terre, 2 feu).</summary>
    public static class CatalogueDonjonsT4
    {
        public const int TailleGroupeMax = 4;

        static AileDonjonT4 Aile(string id, string nom, string element,
            string carte, string accordage, string mecanique,
            bool groupe) => new AileDonjonT4
        {
            Id = id, Nom = nom, Element = element, CarteSourceId = carte,
            AccordagePorte = accordage, Mecanique = mecanique,
            MecaniqueGroupe = groupe,
        };

        public static readonly DonjonDefT4[] Donjons =
        {
            // ---- Terre 1 : Tombe du Tailleur (branche donjon Godot)
            new DonjonDefT4
            {
                Id = "donjon_tombe_tailleur", Nom = "Tombe du Tailleur",
                ElementPrincipal = "terre", CarteBossId = "tombe_tailleur",
                Niveau = 40,
                RolesSuggeres = new[] { "survie", "degats", "soutien" },
                Ailes = new[]
                {
                    Aile("tombe_aile_terre", "Galerie des tailleurs",
                        "terre", "tombe_tailleur", "",
                        "Piliers télégraphiés sous cercles au sol, centre sûr entre eux.",
                        false),
                    Aile("tombe_aile_ombre", "Crypte voilée",
                        "ombre", "voile_perdu", "brume",
                        "Brume au sol : rester dans la lumière des braseros, sinon dégâts lents.",
                        false),
                    Aile("tombe_aile_lumiere", "Chambre d'aurore",
                        "lumiere", "jardins_aurore", "",
                        "Deux plaques de lumière à tenir ensemble pour ouvrir la chambre du Gardien (solo : une plaque reste enfoncée 20 s).",
                        true),
                },
            },
            // ---- Terre 2 : Carrière d'Adamantite (branche farm promue)
            new DonjonDefT4
            {
                Id = "donjon_carriere", Nom = "Carrière d'Adamantite",
                ElementPrincipal = "terre",
                CarteBossId = "carriere_adamantite", Niveau = 38,
                RolesSuggeres = new[] { "degats", "controle", "soutien" },
                Ailes = new[]
                {
                    Aile("carriere_aile_terre", "Front de taille",
                        "terre", "carriere_adamantite", "",
                        "Éboulis télégraphiés : sortir des cercles avant la chute.",
                        false),
                    Aile("carriere_aile_eau", "Galerie inondée",
                        "eau", "lac_miroir", "rosee",
                        "Rivière à geler (accordage de rosée) pour traverser ; l'eau profonde fait nager, pas mourir.",
                        false),
                    Aile("carriere_aile_feu", "Veine de braise",
                        "feu", "champs_cendre", "braise",
                        "Ronces de braise à brûler, puis sol chaud par plaques télégraphiées.",
                        false),
                },
            },
            // ---- Feu 1 : Fournaise Ancienne (branche boss Godot)
            new DonjonDefT4
            {
                Id = "donjon_fournaise", Nom = "Fournaise Ancienne",
                ElementPrincipal = "feu",
                CarteBossId = "fournaise_ancienne", Niveau = 32,
                RolesSuggeres = new[] { "survie", "degats", "soutien" },
                Ailes = new[]
                {
                    Aile("fournaise_aile_feu", "Gueule de la fournaise",
                        "feu", "fournaise_ancienne", "",
                        "Anneaux de braise en donut, centre sûr près des soufflets.",
                        false),
                    Aile("fournaise_aile_terre", "Scories durcies",
                        "terre", "pierre", "pierre",
                        "Rocher à abaisser (accordage de pierre), piliers de scories télégraphiés.",
                        false),
                    Aile("fournaise_aile_ombre", "Cendres voilées",
                        "ombre", "tourbieres_voile", "brume",
                        "Mur de brume à dissiper ; deux leviers de soufflet à actionner ensemble (solo : délai allongé).",
                        true),
                },
            },
            // ---- Feu 2 : Champs de Cendre (branche farm promue)
            new DonjonDefT4
            {
                Id = "donjon_champs_cendre", Nom = "Champs de Cendre",
                ElementPrincipal = "feu", CarteBossId = "champs_cendre",
                Niveau = 30,
                RolesSuggeres = new[] { "degats", "controle", "soutien" },
                Ailes = new[]
                {
                    Aile("champs_aile_feu", "Sillons de cendre",
                        "feu", "champs_cendre", "",
                        "Plaques de sol chaud télégraphiées qui se déplacent lentement.",
                        false),
                    Aile("champs_aile_nature", "Ronces brûlées",
                        "nature", "nid_racines", "braise",
                        "Ronces à brûler (accordage de braise), dryades qui soignent les packs : les cibler d'abord.",
                        false),
                    Aile("champs_aile_eau", "Flaques de cendre",
                        "eau", "lac_miroir", "rosee",
                        "Flaques à geler (accordage de rosée) pour traverser les sillons chauds ; la boue de cendre ralentit.",
                        false),
                },
            },
        };

        public static DonjonDefT4 ParId(string id)
        {
            foreach (var d in Donjons)
                if (d.Id == id) return d;
            return null;
        }

        // Scaling groupe, simple et prévisible : chaque membre de
        // plus rend les monstres plus coriaces, pas plus meurtriers
        // en proportion, et l'XP par membre monte un peu (jouer en
        // groupe paie, sans punir le solo).
        public static float MultPv(int tailleGroupe) =>
            1f + 0.60f * Mathf.Clamp(tailleGroupe - 1, 0,
                TailleGroupeMax - 1);
        public static float MultDegats(int tailleGroupe) =>
            1f + 0.10f * Mathf.Clamp(tailleGroupe - 1, 0,
                TailleGroupeMax - 1);
        public static float MultExperience(int tailleGroupe) =>
            1f + 0.10f * Mathf.Clamp(tailleGroupe - 1, 0,
                TailleGroupeMax - 1);

        /// <summary>
        /// Applique le scaling de groupe à une définition de monstre
        /// ou de boss (PV/dégâts/XP). Le butin reste tiré par membre :
        /// l'intégration appelle TirerButin une fois par membre.
        /// </summary>
        public static void AppliquerScalingGroupe(
            DefinitionMonstreT2 def, int tailleGroupe)
        {
            def.PvMax = Mathf.RoundToInt(def.PvMax * MultPv(tailleGroupe));
            def.Degats = Mathf.Max(1, Mathf.RoundToInt(
                def.Degats * MultDegats(tailleGroupe)));
            def.Experience = Mathf.RoundToInt(
                def.Experience * MultExperience(tailleGroupe));
        }
    }

    /// <summary>
    /// Session d'instance d'un donjon : membres (hook groupe),
    /// ailes terminées, portes d'accordage, boss vaincu. Logique
    /// pure sans scène : le bootstrap pose les monstres, la session
    /// dit ce qui est ouvert et publie DonjonChange (T4).
    /// </summary>
    public sealed class SessionDonjonT4
    {
        public DonjonDefT4 Donjon { get; private set; }
        public MembreGroupeT4[] Membres { get; private set; } =
            Array.Empty<MembreGroupeT4>();
        public bool Ouverte { get; private set; }
        public bool BossVaincu { get; private set; }
        readonly HashSet<string> _ailesTerminees = new HashSet<string>();

        public int TailleGroupe => Mathf.Max(1, Membres.Length);
        public IReadOnlyCollection<string> AilesTerminees =>
            _ailesTerminees;

        /// <summary>
        /// Ouvre l'instance. Refus motivés : groupe trop grand,
        /// niveau trop bas pour un membre (donjon -5 toléré).
        /// </summary>
        public bool Ouvrir(DonjonDefT4 donjon, ISourceGroupeT4 source,
            out string raison)
        {
            raison = "";
            if (donjon == null) { raison = "Donjon inconnu."; return false; }
            var membres = source != null ? source.Membres()
                : Array.Empty<MembreGroupeT4>();
            if (membres.Length == 0)
            {
                raison = "Aucun membre dans le groupe.";
                return false;
            }
            if (membres.Length > CatalogueDonjonsT4.TailleGroupeMax)
            {
                raison = "Groupe de "
                    + CatalogueDonjonsT4.TailleGroupeMax + " maximum.";
                return false;
            }
            foreach (var m in membres)
            {
                if (m.Niveau < donjon.Niveau - 5)
                {
                    raison = m.Id + " est niveau " + m.Niveau
                        + " : donjon niveau " + donjon.Niveau + ".";
                    return false;
                }
            }
            Donjon = donjon;
            Membres = membres;
            Ouverte = true;
            BossVaincu = false;
            _ailesTerminees.Clear();
            Publier("ouvert", null);
            return true;
        }

        /// <summary>
        /// Porte d'aile : ouverte si aucun accordage requis, ou si un
        /// membre du groupe porte l'accordage (en solo, l'autel
        /// d'entrée permet de changer avant de tenter).
        /// </summary>
        public bool PorteAileOuverte(AileDonjonT4 aile, out string raison)
        {
            raison = "";
            if (!Ouverte) { raison = "Instance fermée."; return false; }
            if (string.IsNullOrEmpty(aile.AccordagePorte)) return true;
            foreach (var m in Membres)
                if (m.AccordageId == aile.AccordagePorte) return true;
            raison = "Il faut un accordage de " + aile.AccordagePorte
                + " dans le groupe (autel d'entrée en solo).";
            return false;
        }

        public bool AileTerminee(AileDonjonT4 aile) =>
            _ailesTerminees.Contains(aile.Id);

        public void MarquerAileTerminee(AileDonjonT4 aile)
        {
            if (!Ouverte || aile == null) return;
            if (_ailesTerminees.Add(aile.Id)) Publier("aile", aile);
        }

        /// <summary>Le boss n'est accessible qu'ailes terminées.</summary>
        public bool BossAccessible =>
            Ouverte && _ailesTerminees.Count >= Donjon.Ailes.Length;

        public void MarquerBossVaincu()
        {
            if (!Ouverte || BossVaincu) return;
            BossVaincu = true;
            Publier("boss", null);
        }

        public void Fermer()
        {
            if (!Ouverte) return;
            Ouverte = false;
            Publier(BossVaincu ? "termine" : "ferme", null);
        }

        /// <summary>
        /// Définition d'un monstre d'aile, scaling groupe appliqué.
        /// Packs de la carte source, élément de l'aile (la carte
        /// source a déjà cet élément dans le catalogue).
        /// </summary>
        public DefinitionMonstreT2 CreerMonstreAile(AileDonjonT4 aile,
            int index, bool elite, bool eprouve)
        {
            var carte = CatalogueElementaireT4.Carte(aile.CarteSourceId);
            var def = CatalogueElementaireT4.CreerMonstre(carte, index,
                elite, eprouve);
            CatalogueDonjonsT4.AppliquerScalingGroupe(def, TailleGroupe);
            return def;
        }

        /// <summary>
        /// Boss final du donjon. Tombe/Fournaise : boss Godot de la
        /// carte. Carrière/Champs (branches farm promues) : élite
        /// gardienne renforcée en boss d'instance, nommé, sans flag
        /// Godot (répétable, butin par membre) — à valider par Dave.
        /// </summary>
        public DefinitionMonstreT2 CreerBossFinal(bool eprouve)
        {
            var carte = CatalogueElementaireT4.Carte(Donjon.CarteBossId);
            DefinitionMonstreT2 def;
            if (!string.IsNullOrEmpty(carte.BossNom))
            {
                def = CatalogueElementaireT4.CreerBoss(carte, eprouve);
            }
            else
            {
                def = CatalogueElementaireT4.CreerEliteGate(carte,
                    eprouve);
                def.Boss = true;
                def.Elite = true;
                def.DelaiReapparition = 0f;
                def.PvMax *= 6;
                def.Experience *= 6;
                def.OrMin = def.OrMax = 300;
                def.IdQuete = "boss_" + Donjon.Id;
                def.NomAffiche = Donjon.Id == "donjon_carriere"
                    ? "Contremaître d'adamantite"
                    : "Moissonneur de cendre";
            }
            CatalogueDonjonsT4.AppliquerScalingGroupe(def, TailleGroupe);
            return def;
        }

        void Publier(string etape, AileDonjonT4 aile)
        {
            EvenementsCombatT4.PublierDonjon(new DonjonT4
            {
                DonjonId = Donjon.Id, NomDonjon = Donjon.Nom,
                ElementPrincipal = Donjon.ElementPrincipal,
                Niveau = Donjon.Niveau, TailleGroupe = TailleGroupe,
                MultPvMonstres = CatalogueDonjonsT4.MultPv(TailleGroupe),
                MultDegatsMonstres =
                    CatalogueDonjonsT4.MultDegats(TailleGroupe),
                MultExperience =
                    CatalogueDonjonsT4.MultExperience(TailleGroupe),
                Etape = etape,
                AileId = aile != null ? aile.Id : "",
                ElementAile = aile != null ? aile.Element : "",
            });
        }
    }
}
