// Aubelia Online — Port complet T4, lot Physique/Elements/Son.
// Objets physiques des villages et camps elementaires (Givreval,
// Racinebasse, Cendrefour, Voilebas, Taillebasse, Seuil du Coeur +
// 12 camps) : tonneau d'eau qui eteint, sac de sable qui etouffe,
// bloc de glace qui fond, rocher/bloc poussable sur plaque, tronc
// flottant, charrette, meule, brasero, lanterne de brume, pierre
// runique, enclume de village (accordages), banc sobre. Meme contrat
// T1/T2/T3 : aucun mesh ni materiau visuel cree, masse/friction/
// reactions sur des modeles poses par les scenes (rock_07 /
// wooden_crate_01 / wine_barrel_01 CC0 deja integres + art Monde/Art
// au niveau des references). Flottabilite logique : pierre/metal
// coulent, bois vide flotte, tonneau plein flotte bas.
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T4
{
    public enum TypeObjetT4
    {
        TonneauEau, SacSable, BlocGlace, BlocPierrePoussable,
        RocherEboulis, TroncFlottant, CaisseVillage, Charrette,
        MeulePierre, Brasero, LanterneBrume, PierreRunique,
        EnclumeVillage, BancVillage, SoucheRacines, SeauPuits
    }

    [System.Serializable]
    public sealed class PresetObjetT4
    {
        public TypeObjetT4 Type;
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

    public static class CatalogueObjetsPhysiquesT4
    {
        static readonly PresetObjetT4[] Presets =
        {
            P(TypeObjetT4.TonneauEau, "Tonneau d'eau de village", true, 55f, 0.55f, 0.65f,
                0.03f, 0.15f, 0.5f, false, 35f, 0.12f, 0.85f, 0.3f,
                "Cylindre ; wine_barrel_01 CC0", 50f,
                "Plein : roule lentement, flotte bas (55/0,12), verse sur braises/lave = extinction/vapeur reelles (hook scene). Vide il brule sec."),
            P(TypeObjetT4.SacSable, "Sac de sable (Cendrefour)", true, 25f, 0.85f, 0.95f,
                0f, 0.3f, 0.9f, false, 20f, 0.03f, 0.4f, 0.15f,
                "Capsule molle", 40f,
                "Etouffe un feu de ronces/braises en le couvrant (physique, pas un sort) ; coule, ne roule pas loin."),
            P(TypeObjetT4.BlocGlace, "Bloc de glace de Givreval", true, 45f, 0.05f, 0.08f,
                0.02f, 0.05f, 0.3f, false, 40f, 0.05f, 0.6f, 0.2f,
                "Boite/capsule convexe", 45f,
                "Glisse sur glace (friction 0,05), fond pres d'un brasero (hook scene, puis eau peu profonde), flotte haut."),
            P(TypeObjetT4.BlocPierrePoussable, "Bloc de pierre poussable (plaques)", true, 65f, 0.8f, 0.9f,
                0.02f, 0.1f, 0.5f, false, 160f, 0.025f, 0.5f, 0.05f,
                "Boite/capsule convexe ; rock_07 CC0", 50f,
                "65 kg = ~638 N : enfonce les plaques PlaquePressionT4, pousse lente + endurance, cale un passage, coule."),
            P(TypeObjetT4.RocherEboulis, "Rocher d'eboulis de cime", true, 180f, 0.75f, 0.9f,
                0.08f, 0.05f, 0.25f, false, 999f, 0.12f, 0.9f, 0.08f,
                "Sphere/capsule convexe ; rock_07 CC0", 60f,
                "Non poussable a la main (> 90 kg), devale en eboulis (EnvironnementsElementairesT4), impacts reels."),
            P(TypeObjetT4.TroncFlottant, "Tronc flottant (foret profonde)", true, 55f, 0.6f, 0.7f,
                0.03f, 0.2f, 0.6f, true, 60f, 0.35f, 0.5f, 0.4f,
                "Capsule longue", 55f,
                "Flotte ~20 % immerge, derive au courant, pont instable possible ; brule sec, eteint mouille."),
            P(TypeObjetT4.CaisseVillage, "Caisse de village/camp", true, 22f, 0.6f, 0.7f,
                0.03f, 0.15f, 0.6f, true, 35f, 0.06f, 0.55f, 0.3f,
                "Boite ; wooden_crate_01 CC0", 45f,
                "Flotte haut, brule sec, casse aux chutes ; sur glace elle file (friction sol 0,02)."),
            P(TypeObjetT4.Charrette, "Charrette de village", true, 140f, 0.35f, 0.45f,
                0.02f, 0.1f, 0.5f, true, 120f, 0.4f, 1.1f, 0.8f,
                "Boite composee (caisse + roues)", 60f,
                "Lourde, prise au vent reelle en cime ; ne monte pas les marches, logique de village."),
            P(TypeObjetT4.MeulePierre, "Meule de pierre (Taillebasse)", true, 90f, 0.7f, 0.85f,
                0.02f, 0.08f, 0.2f, false, 300f, 0.04f, 0.9f, 0.15f,
                "Cylindre sur chant", 50f,
                "Roule droit et loin en pente, dangereux en eboulis ; coule, ininflammable."),
            P(TypeObjetT4.Brasero, "Brasero de village/camp", false, 0f, 0.5f, 0.6f,
                0f, 0f, 0f, false, 150f, 0f, 0.9f, 0.2f,
                "Boite statique", 45f,
                "Source de feu reelle : fond la glace proche, rallume les ronces seches, emetteur amb_feu 3D."),
            P(TypeObjetT4.LanterneBrume, "Lanterne de brume (Voilebas)", false, 0f, 0.4f, 0.5f,
                0f, 0f, 0f, false, 40f, 0f, 1.6f, 0.1f,
                "Capsule fine statique", 45f,
                "Revele localement la brume (hook Revelation), lumiere sans ombre budgetee."),
            P(TypeObjetT4.PierreRunique, "Pierre runique revelee", false, 0f, 0.8f, 0.9f,
                0.02f, 0f, 0f, false, 999f, 0f, 1.8f, 0.2f,
                "Boite statique", 55f,
                "Revelee par gate brume / puzzle ; aucun son de cristal reel (silencieux nomme)."),
            P(TypeObjetT4.EnclumeVillage, "Enclume de forge de village", false, 0f, 0.5f, 0.6f,
                0f, 0f, 0f, false, 999f, 0f, 0.8f, 0.1f,
                "Boite statique", 40f,
                "Accordages braise/rosee/brume/pierre : coup cbt_enclume REEL + amb_forge, jamais un son d'epee."),
            P(TypeObjetT4.BancVillage, "Banc sobre de village", false, 0f, 0.6f, 0.7f,
                0.02f, 0f, 0f, true, 60f, 0f, 0.55f, 0.3f,
                "Boite statique", 40f,
                "Bois simple sans volutes (regle Dave), ombre douce de scene, jamais un tas noir."),
            P(TypeObjetT4.SoucheRacines, "Souche / racines (Racinebasse)", false, 0f, 0.85f, 0.95f,
                0f, 0f, 0f, true, 90f, 0f, 0.7f, 0.3f,
                "Capsule statique", 45f,
                "Inflammable sec, tient mouillee ; marche naturelle, pas un mur invisible."),
            P(TypeObjetT4.SeauPuits, "Seau de puits", true, 12f, 0.5f, 0.6f,
                0.04f, 0.15f, 0.6f, false, 25f, 0.02f, 0.35f, 0.08f,
                "Cylindre", 35f,
                "Plein d'eau : eteint braises/brulure (hook), flotte bas ; vide il roule et tinte (silencieux nomme)."),
        };

        static PresetObjetT4 P(TypeObjetT4 type, string libelle, bool poussable,
            float masse, float frictionDyn, float frictionStat, float rebond,
            float amortLin, float amortAng, bool inflammable, float pv,
            float volume, float hauteur, float priseVent, string collider,
            float lod, string note)
            => new PresetObjetT4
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

        public static IReadOnlyList<PresetObjetT4> Tous => Presets;

        public static PresetObjetT4 De(TypeObjetT4 type)
        {
            foreach (var p in Presets) if (p.Type == type) return p;
            return Presets[0];
        }

        static readonly Dictionary<TypeObjetT4, PhysicsMaterial> Materiaux =
            new Dictionary<TypeObjetT4, PhysicsMaterial>();

        public static PhysicsMaterial MateriauPhysique(TypeObjetT4 type)
        {
            if (Materiaux.TryGetValue(type, out var m) && m != null) return m;
            var p = De(type);
            m = new PhysicsMaterial("ObjetT4_" + type)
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
        public static List<string> AppliquerPreset(GameObject objet, TypeObjetT4 type)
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
            return problemes;
        }
    }
}
