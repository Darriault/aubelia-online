// Aubelia Online — Port complet T3, lot Physique/Son (Mines).
// Objets physiques des mines : wagonnet vide/charge, rocher d'eboulis,
// bloc de minerai, cristal recoltable, caisse, sac de minerai, poutre
// d'etai, grille/porte boss-gate, levier, enclume de forge de mine,
// stalactite tombante, baril. Meme contrat T1/T2 : aucun mesh ni
// materiau visuel cree, masse/friction/reactions sur des modeles poses
// par les scenes (rock_07 / wooden_crate_01 / wine_barrel_01 CC0 deja
// integres). Flottabilite logique : tout coule sauf caisse/sac vides
// (bois/toile) ; le baril plein coule, vide il flotte bas.
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T3
{
    public enum TypeObjetT3
    {
        WagonnetVide, WagonnetCharge, RocherEboulis, BlocMinerai,
        CristalRecoltable, CaisseMine, SacMinerai, PoutreEtai,
        GrilleBossGate, PorteBlindee, LevierAiguillage, EnclumeForge,
        Stalactite, BarilMine, ChainePalan
    }

    [System.Serializable]
    public sealed class PresetObjetT3
    {
        public TypeObjetT3 Type;
        public string Libelle;
        public bool Poussable;
        public float MasseKg;
        public float FrictionDynamique;
        public float FrictionStatique;
        public float Rebond;
        public float AmortissementLineaire;
        public float AmortissementAngulaire;
        public bool Inflammable;
        public float PointsDeVie;
        public float VolumeDeplaceM3;
        public float HauteurM;
        public float PriseAuVentM2;
        public string ColliderConseille;
        public float DistanceLodM;
        public string Note;
    }

    public static class CatalogueObjetsPhysiquesT3
    {
        static readonly PresetObjetT3[] Presets =
        {
            P(TypeObjetT3.WagonnetVide, "Wagonnet vide", true, 180f, 0.08f, 0.12f,
                0f, 0.05f, 0.4f, false, 400f, 0.35f, 0.9f, 0.4f,
                "Boite composee (caisse + 4 roues sur rails)", 60f,
                "Sur rails seulement (WagonnetRailsT3) ; a la main on le " +
                "pousse lentement, hors rails il ne bouge pas (logique)."),
            P(TypeObjetT3.WagonnetCharge, "Wagonnet charge de minerai", true,
                450f, 0.08f, 0.12f, 0f, 0.05f, 0.4f, false, 400f, 0.35f, 1.1f,
                0.4f, "Boite composee", 60f,
                "450 kg : poussee 300 N = 0,67 m/s2 ; en pente 4 deg il " +
                "part seul (0,53 m/s2 net) : frein obligatoire, degats " +
                "d'impact par hook combat selon vitesse reelle."),
            P(TypeObjetT3.RocherEboulis, "Rocher d'eboulis de galerie", true,
                120f, 0.75f, 0.9f, 0.08f, 0.05f, 0.25f, false, 999f, 0.08f,
                0.7f, 0.08f, "Sphere/capsule convexe ; rock_07 CC0", 55f,
                "Chute 6 m = 10,8 m/s, ~3,5 kJ : on esquive, on ne " +
                "bloque pas. Non poussable a la main (> 90 kg)."),
            P(TypeObjetT3.BlocMinerai, "Bloc de minerai detachable", true,
                65f, 0.8f, 0.9f, 0.02f, 0.1f, 0.5f, false, 120f, 0.025f,
                0.45f, 0.05f, "Boite/capsule convexe", 45f,
                "Poussable lentement ; peut caler un wagonnet ou boucher " +
                "un passage d'eboulis (physique reelle, pas un script)."),
            P(TypeObjetT3.CristalRecoltable, "Cristal recoltable", false,
                0f, 0.15f, 0.25f, 0.05f, 0f, 0f, false, 60f, 0f, 0.8f, 0f,
                "Capsule (limite lumineuse naturelle)", 50f,
                "Statique, recolte par RecolteFilonT3 ; eclats ejectes " +
                "en Rigidbody, glissent sur cristal lisse (friction 0,15)."),
            P(TypeObjetT3.CaisseMine, "Caisse de mine", true, 22f, 0.6f, 0.7f,
                0.03f, 0.15f, 0.6f, true, 35f, 0.06f, 0.55f, 0.3f,
                "Boite ; wooden_crate_01 CC0", 45f,
                "Flotte haut (22 kg / 0,06 m3), brule sec, casse aux chutes."),
            P(TypeObjetT3.SacMinerai, "Sac de minerai", true, 35f, 0.85f,
                0.95f, 0f, 0.3f, 0.9f, true, 25f, 0.04f, 0.4f, 0.15f,
                "Capsule molle (ne roule pas loin)", 40f,
                "Lourd et mou : absorbe, coule lentement, butin a porter."),
            P(TypeObjetT3.PoutreEtai, "Poutre d'etai de galerie", false, 0f,
                0.7f, 0.85f, 0f, 0f, 0f, true, 90f, 0f, 2.6f, 0.2f,
                "Cylindre/boite statique", 55f,
                "Soutient le plafond en scene ; si elle brule/casse, " +
                "l'eboulis associe se declenche (EboulisMinesT3, hook)."),
            P(TypeObjetT3.GrilleBossGate, "Grille de boss-gate", false, 0f,
                0.4f, 0.5f, 0f, 0f, 0f, false, 999f, 0f, 3f, 0.3f,
                "Boite cinematique (PorteBossGateT3)", 60f,
                "Cinematique : aucun wagonnet/rocher ne la force ; " +
                "s'ouvre seulement boss vaincu, collider coupe a la fin."),
            P(TypeObjetT3.PorteBlindee, "Porte blindee de galerie", false, 0f,
                0.4f, 0.5f, 0f, 0f, 0f, false, 999f, 0f, 2.4f, 0.2f,
                "Boite cinematique sur charniere/rail", 50f,
                "PorteBatimentT1 en version lourde verrouillable ; " +
                "grincement = silencieux nomme, repli ui_porte."),
            P(TypeObjetT3.LevierAiguillage, "Levier d'aiguillage / frein", false,
                0f, 0.5f, 0.6f, 0f, 0f, 0f, false, 200f, 0f, 1f, 0.05f,
                "Capsule fine, zone d'interaction", 35f,
                "Declenche aiguillage/frein wagonnet ou ascenseur ; " +
                "clic metal = silencieux nomme, repli ui_clic."),
            P(TypeObjetT3.EnclumeForge, "Enclume de forge de mine", false, 0f,
                0.5f, 0.6f, 0f, 0f, 0f, false, 999f, 0f, 0.8f, 0.1f,
                "Boite statique", 40f,
                "Coup de forge = cbt_enclume REEL (ldezem CC0) + " +
                "amb_forge en emetteur ; jamais un son d'epee deguise."),
            P(TypeObjetT3.Stalactite, "Stalactite tombante", true, 45f, 0.7f,
                0.85f, 0.05f, 0.02f, 0.3f, false, 80f, 0.03f, 1.2f, 0.05f,
                "Capsule pointe en bas, cinematique jusqu'au declenchement",
                50f, "Tombe droit (gravite reelle), se brise au sol ; " +
                "ombre/visuel d'alerte = art de scene, pas ici."),
            P(TypeObjetT3.BarilMine, "Baril de mine", true, 40f, 0.55f, 0.65f,
                0.04f, 0.12f, 0.5f, true, 30f, 0.09f, 0.8f, 0.25f,
                "Cylindre ; wine_barrel_01 CC0", 45f,
                "Roule, flotte bas plein (40/0,09), brule sec. Aucune " +
                "explosion scriptee : si poudre un jour, physique + hook."),
            P(TypeObjetT3.ChainePalan, "Chaine et palan d'ascenseur", false, 0f,
                0.3f, 0.4f, 0f, 0f, 0f, false, 999f, 0f, 3f, 0.05f,
                "Aucun collider joueur (visuel de scene)", 55f,
                "AscenseurPhysiqueMinesT3 porte la physique ; chaine = visuel " +
                "anime par la scene, son chaine = silencieux nomme."),
        };

        static PresetObjetT3 P(TypeObjetT3 type, string libelle, bool poussable,
            float masse, float frictionDyn, float frictionStat, float rebond,
            float amortLin, float amortAng, bool inflammable, float pv,
            float volume, float hauteur, float priseVent, string collider,
            float lod, string note)
            => new PresetObjetT3
            {
                Type = type, Libelle = libelle, Poussable = poussable,
                MasseKg = masse, FrictionDynamique = frictionDyn,
                FrictionStatique = frictionStat, Rebond = rebond,
                AmortissementLineaire = amortLin,
                AmortissementAngulaire = amortAng, Inflammable = inflammable,
                PointsDeVie = pv, VolumeDeplaceM3 = volume, HauteurM = hauteur,
                PriseAuVentM2 = priseVent, ColliderConseille = collider,
                DistanceLodM = lod, Note = note,
            };

        public static IReadOnlyList<PresetObjetT3> Tous => Presets;

        public static PresetObjetT3 De(TypeObjetT3 type)
        {
            foreach (var p in Presets) if (p.Type == type) return p;
            return Presets[0];
        }

        static readonly Dictionary<TypeObjetT3, PhysicsMaterial> Materiaux =
            new Dictionary<TypeObjetT3, PhysicsMaterial>();

        public static PhysicsMaterial MateriauPhysique(TypeObjetT3 type)
        {
            if (Materiaux.TryGetValue(type, out var m) && m != null) return m;
            var p = De(type);
            m = new PhysicsMaterial("ObjetT3_" + type)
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

        /// <summary>Meme contrat T1/T2 : modele deja pose, aucun visuel cree.</summary>
        public static List<string> AppliquerPreset(GameObject objet, TypeObjetT3 type)
        {
            var problemes = new List<string>();
            if (objet == null) { problemes.Add("objet null"); return problemes; }
            var p = De(type);
            var collider = objet.GetComponentInChildren<Collider>();
            if (collider == null)
            {
                problemes.Add(objet.name + " : aucun collider (conseille : " +
                              p.ColliderConseille + ").");
                return problemes;
            }
            collider.sharedMaterial = MateriauPhysique(type);
            collider.isTrigger = false;

            var rb = objet.GetComponent<Rigidbody>();
            if (!p.Poussable)
            {
                if (rb != null && !rb.isKinematic)
                    problemes.Add(objet.name + " : preset statique mais Rigidbody " +
                                  "dynamique (rendre kinematic, choix de scene).");
                return problemes;
            }
            if (rb == null) rb = objet.AddComponent<Rigidbody>();
            rb.mass = p.MasseKg;
            rb.linearDamping = p.AmortissementLineaire;
            rb.angularDamping = p.AmortissementAngulaire;
            rb.sleepThreshold = 0.08f;
            rb.maxAngularVelocity = 7f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = p.MasseKg <= 65f
                ? CollisionDetectionMode.ContinuousDynamic
                : CollisionDetectionMode.Continuous;
            rb.useGravity = true;

            var reaction = objet.GetComponent<ReactionPhysiqueObjetAubelia>();
            if (reaction == null) reaction = objet.AddComponent<ReactionPhysiqueObjetAubelia>();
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
            return problemes;
        }
    }
}
