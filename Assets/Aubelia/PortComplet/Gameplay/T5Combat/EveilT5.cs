using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T5Combat
{
    /// <summary>
    /// Voie d'éveil (niveau 50) d'une classe d'évolution.
    /// Proposition à valider par Dave (PLAN T5 : l'éveil est absent
    /// côté Godot au-delà du déblocage "eveil" niveau 50, quête
    /// debloc_eveil : cœur d'étoile + cœur de montagne, "points
    /// bonus et frappe légendaire"). Choix simple et logique, dans
    /// la continuité de la spécialisation T4 sans la répéter :
    ///  - 2 voies par classe d'évolution (8 classes, 16 voies), axe
    ///    orthogonal à la branche de spécialisation (niveau 30) :
    ///    "frappe" (la frappe légendaire : ultime éveillé plus fort
    ///    et plus fréquent) ou "coeur" (tenir et relever : dégâts
    ///    reçus réduits, soins/boucliers renforcés). Les 2 choix se
    ///    combinent : 4 façons de jouer chaque évolution, jamais
    ///    une nouvelle classe ;
    ///  - chiffres uniformes par aspect (lisibles, pas d'empilement
    ///    caché) : le nom, l'accroche et la mutation d'ultime sont
    ///    propres à chaque évolution, les multiplicateurs non ;
    ///  - aucun sort, icône ni strip nouveau (règle Dave : aucun
    ///    design par code) : l'ultime éveillé hérite de l'ultime
    ///    existant de la classe (placement Dave, élément, icône,
    ///    strip), chiffres renforcés seulement. Art d'éveil dédié
    ///    à générer et valider avec Dave avant le rendu final ;
    ///  - premier choix gratuit au niveau 50 + déblocage éveil +
    ///    spécialisation choisie ; changement à la forge d'un
    ///    village contre de l'or (jamais enfermé, comme
    ///    l'accordage et la spécialisation).
    /// </summary>
    [Serializable]
    public sealed class VoieEveilT5
    {
        public string Id;
        public string Nom;
        public string ClasseEvolutionId;
        public string Aspect;         // frappe / coeur
        public string Accroche;       // une phrase, choix lisible
        public string PassifNom;
        public string PassifDescription;
        public string UltimeSlug;     // ultime existant de la classe
        public string MutationUltime; // ce qui change, placement inchangé
        // Multiplicateurs de l'aspect (1 = neutre, uniformes par aspect).
        public float MultDegats = 1f;         // tous les dégâts de sorts
        public float MultDegatsUltime = 1f;   // en plus, ultime éveillé
        public float MultSoin = 1f;           // soins et boucliers donnés
        public float ReductionRecus;          // 0,08 = -8 % dégâts reçus
        public float MultRecharge = 1f;       // recharges des sorts
        public float MultRechargeUltime = 1f; // recharge de l'ultime éveillé
    }

    /// <summary>Ultime éveillé d'une classe d'évolution (8).</summary>
    [Serializable]
    public sealed class UltimeEveilT5
    {
        public string ClasseEvolutionId;
        public string UltimeBaseSlug; // ultime du catalogue
        public string Slug;           // UltimeBaseSlug + "_eveil"
        public string Nom;            // nom affiché de la forme éveillée
        public string Description;    // logique, placement Dave rappelé
    }

    /// <summary>Catalogue des 16 voies + 8 ultimes éveillés.</summary>
    public static class CatalogueEveilT5
    {
        public const int NiveauEveil = 50;
        public const int CoutChangementForgeOr = 3000; // proposition Dave
        // Ultime éveillé vs ultime normal : puissance x1,60, recharge
        // x1,25, coût SP +10. Le gain net reste un moment fort, pas
        // un bouton à spammer (audit EquilibrageT5).
        public const float MultPuissanceUltimeEveil = 1.60f;
        public const float MultRechargeUltimeEveil = 1.25f;
        public const int CoutSpSupplementaire = 10;
        // +3 points de compétence au niveau 50 : déjà au catalogue
        // (PointsCompetenceGagnes), pas doublé ici.

        static VoieEveilT5 Frappe(string id, string nom, string classe,
            string accroche, string passif, string ultime,
            string mutation) => new VoieEveilT5
        {
            Id = id, Nom = nom, ClasseEvolutionId = classe,
            Aspect = "frappe", Accroche = accroche,
            PassifNom = passif,
            PassifDescription = "Dégâts de sorts +8 %, ultime éveillé "
                + "+20 % de dégâts et -15 % de recharge.",
            UltimeSlug = ultime, MutationUltime = mutation,
            MultDegats = 1.08f, MultDegatsUltime = 1.20f,
            MultRechargeUltime = 0.85f,
        };

        static VoieEveilT5 Coeur(string id, string nom, string classe,
            string accroche, string passif, string ultime,
            string mutation) => new VoieEveilT5
        {
            Id = id, Nom = nom, ClasseEvolutionId = classe,
            Aspect = "coeur", Accroche = accroche,
            PassifNom = passif,
            PassifDescription = "Dégâts reçus -8 %, soins et "
                + "boucliers +20 %, recharges -8 %.",
            UltimeSlug = ultime, MutationUltime = mutation,
            MultSoin = 1.20f, ReductionRecus = 0.08f,
            MultRecharge = 0.92f,
        };

        public static readonly VoieEveilT5[] Voies =
        {
            // ---- Garde-Brume : trancher le seuil ou devenir le rempart
            Frappe("garde_brume_eveil_frappe", "Seuil qui tranche",
                "garde_brume",
                "La brume ne garde plus seulement : elle juge.",
                "Brume tranchante", "forteresse_blanche",
                "La forteresse éveillée blesse les ennemis dedans "
                + "(ellipse au sol back/front, bottes visibles)."),
            Coeur("garde_brume_eveil_coeur", "Rempart vivant",
                "garde_brume",
                "Tant que tu tiens, personne ne tombe derrière toi.",
                "Rempart vivant", "forteresse_blanche",
                "La forteresse éveillée soigne et protège plus fort "
                + "les alliés dedans (ellipse back/front)."),
            // ---- Lame des Cendres : braise légendaire ou cendre qui veille
            Frappe("lame_cendres_eveil_frappe", "Braise légendaire",
                "lame_cendres",
                "La frappe légendaire porte ton nom dans la cendre.",
                "Braise légendaire", "danse_des_braises",
                "La danse éveillée concentre son explosion finale "
                + "sur la cible, impact centré torse."),
            Coeur("lame_cendres_eveil_coeur", "Cendre qui veille",
                "lame_cendres",
                "On ne brûle pas ce qui est déjà cendre.",
                "Cendre froide", "danse_des_braises",
                "La danse éveillée rend un bouclier de cendre à la "
                + "fin (centré, visage dégagé)."),
            // ---- Pisteur Sylvestre : la forêt chasse ou la racine tient
            Frappe("pisteur_eveil_frappe", "Forêt qui chasse",
                "pisteur_sylvestre",
                "Ce n'est plus toi qui traques : c'est la forêt.",
                "Forêt prédatrice", "foret_qui_se_referme",
                "La forêt éveillée marque les proies dedans : "
                + "dégâts reçus en hausse (ellipse plate au sol)."),
            Coeur("pisteur_eveil_coeur", "Racine profonde",
                "pisteur_sylvestre",
                "Enraciné, tu ne plies plus sous la tempête.",
                "Racine profonde", "foret_qui_se_referme",
                "La forêt éveillée régénère les alliés dedans "
                + "(ellipse plate au sol, bottes visibles)."),
            // ---- Fauconnier des Falaises : chute finale ou vent portant
            Frappe("fauconnier_eveil_frappe", "Chute sans retour",
                "fauconnier_falaises",
                "Le ciel tombe une fois, et il ne se relève pas.",
                "Chute sans retour", "chute_du_ciel",
                "La chute éveillée vise d'abord la proie marquée, "
                + "vagues concentrées au torse."),
            Coeur("fauconnier_eveil_coeur", "Vent qui porte",
                "fauconnier_falaises",
                "Le vent te porte, et ceux qui volent avec toi.",
                "Vent portant", "chute_du_ciel",
                "La chute éveillée rend de l'endurance au groupe "
                + "dans la zone (ellipse plate au sol)."),
            // ---- Géomancien : la montagne tombe ou la pierre tient
            Frappe("geomancien_eveil_frappe", "Montagne qui tombe",
                "geomancien_profondeurs",
                "La salle entière devient ton arme.",
                "Montagne qui tombe", "eveil_de_la_montagne",
                "La montagne éveillée regroupe puis écrase au "
                + "centre (ellipse horizontale, jamais tournée)."),
            Coeur("geomancien_eveil_coeur", "Pierre qui tient",
                "geomancien_profondeurs",
                "La pierre ne promet rien, mais elle tient.",
                "Pierre qui tient", "eveil_de_la_montagne",
                "La montagne éveillée dresse un rempart qui "
                + "protège les alliés au centre (ellipse au sol)."),
            // ---- Tisseur d'Échos : chœur déchaîné ou écho gardien
            Frappe("tisseur_eveil_frappe", "Chœur déchaîné",
                "tisseur_echos",
                "Tous tes sorts reviennent, et ils crient ensemble.",
                "Chœur déchaîné", "choeur_des_echos",
                "Le chœur éveillé rejoue les sorts à pleine "
                + "puissance (impacts torse, zones au sol)."),
            Coeur("tisseur_eveil_coeur", "Écho qui garde",
                "tisseur_echos",
                "Un écho veille quand tu ne peux plus lancer.",
                "Écho gardien", "choeur_des_echos",
                "Le chœur éveillé commence par un bouclier "
                + "d'écho sur le groupe (centré, visage dégagé)."),
            // ---- Veilleur d'Aube : l'aube juge ou l'aube relève
            Frappe("veilleur_eveil_frappe", "Aube qui juge",
                "veilleur_aube",
                "La première lumière est aussi la dernière pour l'ombre.",
                "Aube qui juge", "lever_du_jour",
                "Le lever du jour éveillé blesse l'ombre à pleine "
                + "puissance dans la zone (ellipse au sol)."),
            Coeur("veilleur_eveil_coeur", "Aube qui relève",
                "veilleur_aube",
                "Personne ne reste à terre quand le jour se lève.",
                "Aube qui relève", "lever_du_jour",
                "Le lever du jour éveillé soigne fort et purifie "
                + "le groupe dans la zone (ellipse au sol)."),
            // ---- Passeur d'Ombres : traversée finale ou voile protecteur
            Frappe("passeur_eveil_frappe", "Traversée finale",
                "passeur_ombres",
                "Tu traverses, et les ombres paient le passage.",
                "Traversée finale", "traversee_des_ombres",
                "La traversée éveillée frappe chaque cible marquée "
                + "une fois de plus, impacts au torse."),
            Coeur("passeur_eveil_coeur", "Voile qui protège",
                "passeur_ombres",
                "Entre deux ombres, il y a une place pour les tiens.",
                "Voile protecteur", "traversee_des_ombres",
                "La traversée éveillée laisse un voile qui "
                + "protège le groupe à l'arrivée (centré)."),
        };

        public static readonly UltimeEveilT5[] Ultimes =
        {
            new UltimeEveilT5 { ClasseEvolutionId = "garde_brume",
                UltimeBaseSlug = "forteresse_blanche",
                Slug = "forteresse_blanche_eveil",
                Nom = "Forteresse éveillée",
                Description = "Grande zone de brume dense éveillée : "
                    + "ellipse plate au sol back/front, bottes "
                    + "visibles, rien ne monte le long du corps." },
            new UltimeEveilT5 { ClasseEvolutionId = "lame_cendres",
                UltimeBaseSlug = "danse_des_braises",
                Slug = "danse_des_braises_eveil",
                Nom = "Danse des braises éveillée",
                Description = "Tourbillon de lames et de braises "
                    + "éveillé, explosion finale centrée torse de "
                    + "la cible, traînée derrière jamais sous les pieds." },
            new UltimeEveilT5 { ClasseEvolutionId = "pisteur_sylvestre",
                UltimeBaseSlug = "foret_qui_se_referme",
                Slug = "foret_qui_se_referme_eveil",
                Nom = "Forêt éveillée",
                Description = "Grande zone de ronces et racines "
                    + "éveillée : ellipse plate au sol centrée sur "
                    + "le point visé, silhouette verticale." },
            new UltimeEveilT5 { ClasseEvolutionId = "fauconnier_falaises",
                UltimeBaseSlug = "chute_du_ciel",
                Slug = "chute_du_ciel_eveil",
                Nom = "Chute du ciel éveillée",
                Description = "Faucon et volée éveillés en vagues "
                    + "sur la zone visée, impacts au torse des "
                    + "cibles, départ depuis l'arme." },
            new UltimeEveilT5 { ClasseEvolutionId = "geomancien_profondeurs",
                UltimeBaseSlug = "eveil_de_la_montagne",
                Slug = "eveil_de_la_montagne_eveil",
                Nom = "Montagne éveillée",
                Description = "Piliers et rocs éveillés en vagues, "
                    + "regroupement au centre, ellipse horizontale "
                    + "jamais tournée." },
            new UltimeEveilT5 { ClasseEvolutionId = "tisseur_echos",
                UltimeBaseSlug = "choeur_des_echos",
                Slug = "choeur_des_echos_eveil",
                Nom = "Chœur des échos éveillé",
                Description = "Derniers sorts rejoués en séquence "
                    + "éveillée dans la zone, chaque impact garde "
                    + "son placement d'origine." },
            new UltimeEveilT5 { ClasseEvolutionId = "veilleur_aube",
                UltimeBaseSlug = "lever_du_jour",
                Slug = "lever_du_jour_eveil",
                Nom = "Lever du jour éveillé",
                Description = "Aube éveillée en zone : purification, "
                    + "soin, aveuglement, ellipse plate au sol "
                    + "back/front." },
            new UltimeEveilT5 { ClasseEvolutionId = "passeur_ombres",
                UltimeBaseSlug = "traversee_des_ombres",
                Slug = "traversee_des_ombres_eveil",
                Nom = "Traversée des ombres éveillée",
                Description = "Frappes éveillées entre les ombres, "
                    + "chaque impact centré torse, effet d'arme "
                    + "sur le lanceur." },
        };

        public static VoieEveilT5 ParId(string id)
        {
            foreach (var v in Voies)
                if (v.Id == id) return v;
            return null;
        }

        /// <summary>Les 2 voies offertes à une classe d'évolution.</summary>
        public static VoieEveilT5[] PourClasse(string classeEvolutionId)
        {
            var liste = new List<VoieEveilT5>();
            foreach (var v in Voies)
                if (v.ClasseEvolutionId == classeEvolutionId) liste.Add(v);
            return liste.ToArray();
        }

        public static UltimeEveilT5 UltimePour(string classeEvolutionId)
        {
            foreach (var u in Ultimes)
                if (u.ClasseEvolutionId == classeEvolutionId) return u;
            return null;
        }

        /// <summary>
        /// Construit le SortDef de l'ultime éveillé depuis l'ultime
        /// du catalogue : placement Dave, élément, icône, strip,
        /// ancres et drapeaux copiés tels quels (aucun art nouveau),
        /// seuls le nom, le niveau requis (50), le coût SP et la
        /// recharge changent. Remplace l'ultime dans l'emplacement
        /// "ult" de la barre 1-5, pas de bouton supplémentaire.
        /// </summary>
        public static SortDef CreerSortEveil(CatalogueGameplay cat,
            string classeEvolutionId)
        {
            var def = UltimePour(classeEvolutionId);
            if (def == null || cat == null) return null;
            var b = cat.Sort(def.UltimeBaseSlug);
            if (b == null) return null;
            return new SortDef
            {
                slug = def.Slug, nom = def.Nom, classe = b.classe,
                type = "ultime_eveil", element = b.element,
                description = def.Description, parNiveau = b.parNiveau,
                index = b.index, coutSP = b.coutSP + CoutSpSupplementaire,
                niveauMax = 1, coutPoints = 0,
                niveauRequis = NiveauEveil,
                nbParticules = b.nbParticules,
                incantation = b.incantation,
                recharge = Mathf.Round(b.recharge
                    * MultRechargeUltimeEveil),
                prerequis = Array.Empty<PrerequisDef>(),
                iconeGodot = b.iconeGodot, iconeUnity = b.iconeUnity,
                iconeMd5 = b.iconeMd5,
                placement = b.placement,
                ancreSignature = b.ancreSignature,
                motifVfx = b.motifVfx,
                motifVfxFichier = b.motifVfxFichier,
                motifSecondaire = b.motifSecondaire,
                particule = b.particule, stripPixel = b.stripPixel,
                impactSlug = b.impactSlug,
                impactCentreTorse = b.impactCentreTorse,
                effetArmeSurLanceur = b.effetArmeSurLanceur,
                stripBack = b.stripBack, stripFront = b.stripFront,
                impactDiffere = b.impactDiffere, derriere = b.derriere,
                sansRotation = b.sansRotation,
                pixelEchelle = b.pixelEchelle, pixelDuree = b.pixelDuree,
                pixelYOffset = b.pixelYOffset,
                pixelForward = b.pixelForward, pixelSplit = b.pixelSplit,
                porteeVisee = b.porteeVisee,
            };
        }
    }

    /// <summary>
    /// État et règles du choix d'éveil d'un joueur. Déblocage :
    /// niveau 50 + déblocage "eveil" (quête debloc_eveil, cœur
    /// d'étoile + cœur de montagne) + spécialisation choisie
    /// (niveau 30, T4) + classe d'évolution. Premier choix
    /// gratuit ; changement à la forge contre
    /// CoutChangementForgeOr. Persistance sauvegarde hors lot :
    /// l'intégration lit VoieId et réinjecte via Restaurer.
    /// </summary>
    public sealed class GestionEveilT5
    {
        public string ClasseEvolutionId { get; private set; } = "";
        public VoieEveilT5 Voie { get; private set; }
        public string VoieId => Voie != null ? Voie.Id : "";
        public string UltimeEveilSlug => Voie == null ? ""
            : CatalogueEveilT5.UltimePour(ClasseEvolutionId)?.Slug ?? "";

        public bool Debloque(int niveau, bool deblocageEveil,
            bool specialisationChoisie) =>
            niveau >= CatalogueEveilT5.NiveauEveil && deblocageEveil
            && specialisationChoisie
            && !string.IsNullOrEmpty(ClasseEvolutionId);

        public void DefinirClasseEvolution(string classeEvolutionId)
        {
            ClasseEvolutionId = classeEvolutionId ?? "";
            if (Voie != null
                && Voie.ClasseEvolutionId != ClasseEvolutionId)
                Voie = null;
        }

        /// <summary>
        /// Choisit (ou change à la forge) la voie d'éveil. Refus
        /// motivés, rien ne casse : niveau, déblocage,
        /// spécialisation, mauvaise classe, or.
        /// </summary>
        public bool Choisir(string voieId, int niveau,
            bool deblocageEveil, bool specialisationChoisie,
            bool aLaForge, int orDisponible,
            out int orDepense, out string raison)
        {
            orDepense = 0;
            raison = "";
            var voie = CatalogueEveilT5.ParId(voieId);
            if (voie == null)
            {
                raison = "Voie d'éveil inconnue.";
                PublierRefus(niveau, raison);
                return false;
            }
            if (string.IsNullOrEmpty(ClasseEvolutionId))
            {
                raison = "Choisis d'abord ton évolution (niveau 10).";
                PublierRefus(niveau, raison);
                return false;
            }
            if (voie.ClasseEvolutionId != ClasseEvolutionId)
            {
                raison = "Cette voie n'est pas celle de ta classe.";
                PublierRefus(niveau, raison);
                return false;
            }
            if (niveau < CatalogueEveilT5.NiveauEveil)
            {
                raison = "Éveil au niveau "
                    + CatalogueEveilT5.NiveauEveil + ".";
                PublierRefus(niveau, raison);
                return false;
            }
            if (!deblocageEveil)
            {
                raison = "Rapporte un cœur d'étoile et un cœur de "
                    + "montagne (quête L'éveil).";
                PublierRefus(niveau, raison);
                return false;
            }
            if (!specialisationChoisie)
            {
                raison = "Choisis d'abord ta spécialisation "
                    + "(niveau 30).";
                PublierRefus(niveau, raison);
                return false;
            }
            bool premiere = Voie == null;
            if (!premiere && Voie.Id == voie.Id)
            {
                raison = "C'est déjà ta voie d'éveil.";
                return false;
            }
            if (!premiere)
            {
                if (!aLaForge)
                {
                    raison = "Changer de voie d'éveil se fait à la "
                        + "forge d'un village.";
                    PublierRefus(niveau, raison);
                    return false;
                }
                if (orDisponible
                    < CatalogueEveilT5.CoutChangementForgeOr)
                {
                    raison = "Il faut "
                        + CatalogueEveilT5.CoutChangementForgeOr
                        + " or pour changer de voie d'éveil.";
                    PublierRefus(niveau, raison);
                    return false;
                }
                orDepense = CatalogueEveilT5.CoutChangementForgeOr;
            }
            Voie = voie;
            EvenementsCombatT5.PublierEveil(new ChoixEveilT5
            {
                ClasseEvolutionId = ClasseEvolutionId,
                VoieId = voie.Id, NomVoie = voie.Nom,
                Aspect = voie.Aspect,
                UltimeEveilSlug = UltimeEveilSlug,
                Niveau = niveau, Debloque = true,
                PremiereFois = premiere, Raison = "",
            });
            return true;
        }

        void PublierRefus(int niveau, string raison)
        {
            EvenementsCombatT5.PublierEveil(new ChoixEveilT5
            {
                ClasseEvolutionId = ClasseEvolutionId,
                VoieId = VoieId,
                NomVoie = Voie != null ? Voie.Nom : "",
                Aspect = Voie != null ? Voie.Aspect : "",
                UltimeEveilSlug = UltimeEveilSlug,
                Niveau = niveau, Debloque = false,
                PremiereFois = false, Raison = raison,
            });
        }

        /// <summary>Réinjection sauvegarde (voie déjà choisie).</summary>
        public void Restaurer(string classeEvolutionId, string voieId)
        {
            DefinirClasseEvolution(classeEvolutionId);
            var voie = CatalogueEveilT5.ParId(voieId);
            Voie = voie != null
                && voie.ClasseEvolutionId == ClasseEvolutionId
                ? voie : null;
        }

        // --- Hooks chiffres pour l'intégration (T2/T3/T4 inchangés) ---

        /// <summary>
        /// Multiplicateur de dégâts d'un sort : passif de voie, et
        /// pour l'ultime éveillé la puissance d'éveil (x1,60) plus
        /// le bonus Frappe éventuel. Se compose avec
        /// GestionSpecialisationT4.MultiplicateurDegats (T4) :
        /// l'intégration multiplie les deux, plafond lisible
        /// (spécialisation ~x1,2 x éveil ~x1,08, ultime ~x2,07 max).
        /// </summary>
        public float MultiplicateurDegats(bool estUltimeEveil)
        {
            if (Voie == null) return 1f;
            float mult = Voie.MultDegats;
            if (estUltimeEveil)
                mult *= CatalogueEveilT5.MultPuissanceUltimeEveil
                    * Voie.MultDegatsUltime;
            return mult;
        }

        public int AppliquerDegats(int degatsBase, bool estUltimeEveil)
            => Mathf.Max(1, Mathf.RoundToInt(degatsBase
                * MultiplicateurDegats(estUltimeEveil)));

        public int AppliquerSoin(int soinBase, bool estUltimeEveil)
        {
            if (Voie == null) return soinBase;
            float mult = Voie.MultSoin;
            if (estUltimeEveil)
                mult *= CatalogueEveilT5.MultPuissanceUltimeEveil;
            return Mathf.Max(1, Mathf.RoundToInt(soinBase * mult));
        }

        public int AppliquerDegatsRecus(int degatsBase) =>
            Voie == null ? degatsBase
            : Mathf.Max(1, Mathf.RoundToInt(degatsBase
                * (1f - Voie.ReductionRecus)));

        public float MultiplicateurRecharge(bool ultimeEveil) =>
            Voie == null ? 1f
            : ultimeEveil ? Voie.MultRechargeUltime
            : Voie.MultRecharge;
    }
}
