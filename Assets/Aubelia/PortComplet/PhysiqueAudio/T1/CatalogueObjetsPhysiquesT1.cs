// Aubelia Online — Port complet T1 (ville -> Abords), lot Physique/Elements/Son.
// Objets physiques de la ville et des Abords : tonneaux et caisses POUSSABLES,
// props avec collisions fideles (bancs, etals, piles de bois, clotures,
// rochers, braseros). Regle Dave : vraie physique pour chaque objet, aucun
// design par code — ce catalogue ne cree AUCUN mesh ni materiau visuel, il
// regle seulement masse / friction / amortissement / reactions sur des
// modeles poses par les scenes (ex. PolyHaven CC0 wine_barrel_01 /
// wooden_crate_01 / rock_07 deja dans AssetsExternesGratuits).
// La poussee par le personnage est dans PousseurObjetsT1 (un
// CharacterController ne pousse pas les Rigidbody tout seul).
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T1
{
    public enum TypeObjetT1
    {
        TonneauVide, TonneauPlein, CaisseBois, Sac, Panier,
        PileBois, Banc, EtalMarche, Cloture, Rocher, Brasero, Charrette
    }

    /// <summary>Reglages physiques d'un prop T1 (valeurs de depart, a juger en jeu).</summary>
    [System.Serializable]
    public sealed class PresetObjetT1
    {
        public TypeObjetT1 Type;
        public string Libelle;
        public bool Poussable;          // false = statique (collision seulement)
        public float MasseKg;
        public float FrictionDynamique; // glissement sur pave/herbe
        public float FrictionStatique;  // tenue a l'arret (pas de derive)
        public float Rebond;            // bounciness (bois/pierre : quasi nul)
        public float AmortissementLineaire;
        public float AmortissementAngulaire;
        public bool Inflammable;        // bois sec oui, pierre/fer non
        public float PointsDeVie;       // feu/chute (ReactionPhysiqueObjetAubelia)
        public float VolumeDeplaceM3;   // Archimede (fontaine/riviere)
        public float HauteurM;
        public float PriseAuVentM2;
        public string ColliderConseille; // pour les builders (aucun mesh cree ici)
        public float DistanceLodM;       // LOD/culling, jamais degradation du design
        public string Note;
    }

    public static class CatalogueObjetsPhysiquesT1
    {
        static readonly PresetObjetT1[] Presets =
        {
            new PresetObjetT1 { Type = TypeObjetT1.TonneauVide, Libelle = "Tonneau vide (cour, auberge)",
                Poussable = true, MasseKg = 18f, FrictionDynamique = 0.55f, FrictionStatique = 0.65f,
                Rebond = 0.05f, AmortissementLineaire = 0.15f, AmortissementAngulaire = 0.6f,
                Inflammable = true, PointsDeVie = 35f, VolumeDeplaceM3 = 0.22f, HauteurM = 0.9f,
                PriseAuVentM2 = 0.35f, ColliderConseille = "Capsule ou cylindre convexe (roule sur le flanc)",
                DistanceLodM = 45f, Note = "Flotte haut dans la fontaine, roule si on le couche." },
            new PresetObjetT1 { Type = TypeObjetT1.TonneauPlein, Libelle = "Tonneau plein (forge, reserve)",
                Poussable = true, MasseKg = 45f, FrictionDynamique = 0.65f, FrictionStatique = 0.75f,
                Rebond = 0.02f, AmortissementLineaire = 0.25f, AmortissementAngulaire = 0.9f,
                Inflammable = false, PointsDeVie = 60f, VolumeDeplaceM3 = 0.22f, HauteurM = 0.9f,
                PriseAuVentM2 = 0.35f, ColliderConseille = "Capsule ou cylindre convexe",
                DistanceLodM = 45f, Note = "Masse PolyHaven existante (45 kg) : poussee lente, endurance." },
            new PresetObjetT1 { Type = TypeObjetT1.CaisseBois, Libelle = "Caisse en bois (marche, Abords)",
                Poussable = true, MasseKg = 18f, FrictionDynamique = 0.6f, FrictionStatique = 0.7f,
                Rebond = 0.03f, AmortissementLineaire = 0.15f, AmortissementAngulaire = 0.5f,
                Inflammable = true, PointsDeVie = 30f, VolumeDeplaceM3 = 0.16f, HauteurM = 0.6f,
                PriseAuVentM2 = 0.4f, ColliderConseille = "BoxCollider a la taille du modele",
                DistanceLodM = 45f, Note = "Masse PolyHaven existante (18 kg). Glisse sur glace, brule sec." },
            new PresetObjetT1 { Type = TypeObjetT1.Sac, Libelle = "Sac de grain / farine",
                Poussable = true, MasseKg = 12f, FrictionDynamique = 0.8f, FrictionStatique = 0.9f,
                Rebond = 0f, AmortissementLineaire = 0.4f, AmortissementAngulaire = 1.2f,
                Inflammable = true, PointsDeVie = 15f, VolumeDeplaceM3 = 0.06f, HauteurM = 0.55f,
                PriseAuVentM2 = 0.25f, ColliderConseille = "Capsule couchee ou sphere aplatie",
                DistanceLodM = 35f, Note = "Mou : s'ecrase, ne rebondit jamais, coule mouille." },
            new PresetObjetT1 { Type = TypeObjetT1.Panier, Libelle = "Panier de marche",
                Poussable = true, MasseKg = 4f, FrictionDynamique = 0.5f, FrictionStatique = 0.6f,
                Rebond = 0.08f, AmortissementLineaire = 0.2f, AmortissementAngulaire = 0.4f,
                Inflammable = true, PointsDeVie = 10f, VolumeDeplaceM3 = 0.05f, HauteurM = 0.4f,
                PriseAuVentM2 = 0.3f, ColliderConseille = "Cylindre convexe ouvert = capsule basse",
                DistanceLodM = 35f, Note = "Leger : le vent des Abords peut le deplacer." },
            new PresetObjetT1 { Type = TypeObjetT1.PileBois, Libelle = "Pile de bois (cour de maison)",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.8f, FrictionStatique = 0.9f,
                Rebond = 0f, AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = true, PointsDeVie = 80f, VolumeDeplaceM3 = 0f, HauteurM = 1.1f,
                PriseAuVentM2 = 0f, ColliderConseille = "BoxCollider unique (pas un collider par buche)",
                DistanceLodM = 50f, Note = "Statique T1 : collision + ombre de contact, pas de buches libres." },
            new PresetObjetT1 { Type = TypeObjetT1.Banc, Libelle = "Banc sobre en bois",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.7f, FrictionStatique = 0.8f,
                Rebond = 0f, AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = true, PointsDeVie = 50f, VolumeDeplaceM3 = 0f, HauteurM = 0.55f,
                PriseAuVentM2 = 0f, ColliderConseille = "BoxCollider assise+dossier (2 boites max)",
                DistanceLodM = 45f, Note = "Assise a 0,45 m : on peut monter dessus (stepOffset 0,38 + saut)." },
            new PresetObjetT1 { Type = TypeObjetT1.EtalMarche, Libelle = "Etal de marche",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.7f, FrictionStatique = 0.8f,
                Rebond = 0f, AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = true, PointsDeVie = 70f, VolumeDeplaceM3 = 0f, HauteurM = 2.2f,
                PriseAuVentM2 = 0f, ColliderConseille = "BoxCollider comptoir + poteaux, auvent sans collider",
                DistanceLodM = 55f, Note = "Jamais dans le chemin (regle village) : collision = comptoir seulement." },
            new PresetObjetT1 { Type = TypeObjetT1.Cloture, Libelle = "Cloture des Abords",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.7f, FrictionStatique = 0.8f,
                Rebond = 0f, AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = true, PointsDeVie = 40f, VolumeDeplaceM3 = 0f, HauteurM = 1.05f,
                PriseAuVentM2 = 0f, ColliderConseille = "BoxCollider par segment droit, hauteur 1,05 m",
                DistanceLodM = 60f, Note = "1,05 m < saut 1,35 m : franchissable en sautant, bloquante a pied." },
            new PresetObjetT1 { Type = TypeObjetT1.Rocher, Libelle = "Rocher (Abords, bord de chemin)",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.9f, FrictionStatique = 1f,
                Rebond = 0f, AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = false, PointsDeVie = 999f, VolumeDeplaceM3 = 0f, HauteurM = 1.2f,
                PriseAuVentM2 = 0f, ColliderConseille = "MeshCollider non convexe (statique) ou sphere",
                DistanceLodM = 70f, Note = "PolyHaven rock_07 CC0. Limite naturelle, jamais un mur invisible." },
            new PresetObjetT1 { Type = TypeObjetT1.Brasero, Libelle = "Brasero / atre de forge",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.6f, FrictionStatique = 0.7f,
                Rebond = 0f, AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = false, PointsDeVie = 999f, VolumeDeplaceM3 = 0f, HauteurM = 0.8f,
                PriseAuVentM2 = 0f, ColliderConseille = "Cylindre + ZoneSurface Feu au-dessus (ZoneElementaireT1)",
                DistanceLodM = 45f, Note = "Feu reel : emetteur amb_feu + zone Feu (brule personnage et caisses)." },
            new PresetObjetT1 { Type = TypeObjetT1.Charrette, Libelle = "Charrette (place, Abords)",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.7f, FrictionStatique = 0.85f,
                Rebond = 0f, AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = true, PointsDeVie = 90f, VolumeDeplaceM3 = 0f, HauteurM = 1.4f,
                PriseAuVentM2 = 0f, ColliderConseille = "BoxCollider caisse + roues en cylindres statiques",
                DistanceLodM = 55f, Note = "Statique T1 (pas de vehicule) : caisses posees dessus restent physiques." },
        };

        public static IReadOnlyList<PresetObjetT1> Tous => Presets;

        public static PresetObjetT1 De(TypeObjetT1 type)
        {
            foreach (var p in Presets) if (p.Type == type) return p;
            return Presets[2];
        }

        static readonly Dictionary<TypeObjetT1, PhysicsMaterial> Materiaux =
            new Dictionary<TypeObjetT1, PhysicsMaterial>();

        /// <summary>Materiau PHYSIQUE (friction/rebond) partage par type. Pas un visuel.</summary>
        public static PhysicsMaterial MateriauPhysique(TypeObjetT1 type)
        {
            if (Materiaux.TryGetValue(type, out var m) && m != null) return m;
            var p = De(type);
            m = new PhysicsMaterial("PhysiqueT1_" + type)
            {
                dynamicFriction = p.FrictionDynamique,
                staticFriction = p.FrictionStatique,
                bounciness = p.Rebond,
                frictionCombine = PhysicsMaterialCombine.Average,
                bounceCombine = PhysicsMaterialCombine.Minimum,
            };
            Materiaux[type] = m;
            return m;
        }

        /// <summary>
        /// Branche un modele DEJA pose par la scene : collider existant respecte,
        /// Rigidbody + reactions (eau/feu/vent/impacts sonores reels) si poussable.
        /// Retourne les problemes trouves (vide = ok). Ne cree aucun visuel.
        /// </summary>
        public static List<string> AppliquerPreset(GameObject objet, TypeObjetT1 type)
        {
            var problemes = new List<string>();
            if (objet == null) { problemes.Add("objet null"); return problemes; }
            var p = De(type);
            var collider = objet.GetComponentInChildren<Collider>();
            if (collider == null)
            {
                problemes.Add(objet.name + " : aucun collider (conseille : " +
                              p.ColliderConseille + ") — pose par le builder, pas ici.");
                return problemes;
            }
            collider.sharedMaterial = MateriauPhysique(type);
            collider.isTrigger = false;

            var rb = objet.GetComponent<Rigidbody>();
            if (!p.Poussable)
            {
                if (rb != null && !rb.isKinematic)
                    problemes.Add(objet.name + " : preset statique mais Rigidbody dynamique " +
                                  "(rendre kinematic ou retirer, choix de scene).");
                return problemes;
            }
            if (rb == null) rb = objet.AddComponent<Rigidbody>();
            rb.mass = p.MasseKg;
            rb.linearDamping = p.AmortissementLineaire;
            rb.angularDamping = p.AmortissementAngulaire;
            rb.sleepThreshold = 0.08f;          // dort vite : budget physique RTX 3050
            rb.maxAngularVelocity = 7f;         // tonneau qui roule, pas toupie folle
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = p.MasseKg <= 20f
                ? CollisionDetectionMode.ContinuousDynamic
                : CollisionDetectionMode.Continuous;
            rb.useGravity = true;

            var reaction = objet.GetComponent<ReactionPhysiqueObjetAubelia>()
                           ?? objet.AddComponent<ReactionPhysiqueObjetAubelia>();
            if (reaction == null)
            {
                problemes.Add(objet.name + " : ReactionPhysique refusee " +
                              "(collider racine manquant ?).");
                return problemes;
            }
            reaction.volumeDeplace = p.VolumeDeplaceM3;
            reaction.hauteurObjet = p.HauteurM;
            reaction.priseAuVent = p.PriseAuVentM2;
            reaction.inflammable = p.Inflammable;
            reaction.pointsDeVie = p.PointsDeVie;
            reaction.materiauNormal = MateriauPhysique(type);
            // materiauGlace : assigne par la scene si l'objet va sur glace
            // (friction ~0,02) ; sans lui, la glace personnage glisse deja.
            return problemes;
        }
    }
}
