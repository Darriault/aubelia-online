// Aubelia Online — Port complet T5 FINAL, lot Physique/Elements/Son.
// Objets physiques endgame et donjons : 4 donjons multi-elements T4
// (Tombe du Tailleur, Carriere d'Adamantite, Fournaise Ancienne,
// Champs de Cendre), boss-gates des mines, sanctuaire du Coeur,
// contrats repetables. Meme contrat T1-T4 : aucun mesh ni materiau
// visuel cree (aucun design par code), masse/friction/reactions sur
// des modeles poses par les scenes Monde/Art au niveau des
// references (rock_07 / wooden_crate_01 / wine_barrel_01 CC0 deja
// integres). Vraie physique : flottabilite logique (pierre/metal
// coulent, bois flotte), glace qui glisse, feu qui brule, blocs qui
// tiennent les plaques par leur vrai poids, rochers non poussables.
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T5
{
    public enum TypeObjetT5
    {
        BlocSanctuaire, DalleTombe, CoffreContrat, UrneCendre,
        TonneauHuile, BarilPoudreNoire, BlocAdamantite, EclatCristal,
        ChainePontLevis, GrilleHerse, DardPiege, RocherChute,
        TorcheMurale, BraseroDonjon, AutelEveil, StelaContrats,
        CaisseRavitaillement, SacButin
    }

    [System.Serializable]
    public sealed class PresetObjetT5
    {
        public TypeObjetT5 Type;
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

    public static class CatalogueObjetsPhysiquesT5
    {
        static readonly PresetObjetT5[] Presets =
        {
            P(TypeObjetT5.BlocSanctuaire, "Bloc du Sanctuaire des Sept", true,
                80f, 0.8f, 0.9f, 0.02f, 0.1f, 0.5f, false, 300f, 0.03f, 0.6f,
                0.05f, "Boite/capsule convexe ; rock_07 CC0", 50f,
                "80 kg = ~785 N : tient seul une plaque de donjon, pousse " +
                "lente + endurance, coule, ininflammable."),
            P(TypeObjetT5.DalleTombe, "Dalle de tombe (Tailleur)", true,
                120f, 0.85f, 0.95f, 0.01f, 0.15f, 0.7f, false, 400f, 0.05f,
                0.25f, 0.1f, "Boite plate convexe", 45f,
                "Non poussable a la main (> 90 kg) : levier/chaine ou " +
                "eboulis seulement, jamais deplacee par un clic."),
            P(TypeObjetT5.CoffreContrat, "Coffre de contrat", true,
                35f, 0.6f, 0.7f, 0.03f, 0.15f, 0.6f, true, 80f, 0.09f, 0.5f,
                0.2f, "Boite ; wooden_crate_01 CC0", 45f,
                "Flotte bas plein, brule sec ; ouverture = pieces reelles " +
                "(ui_pieces), jamais un son synthetise."),
            P(TypeObjetT5.UrneCendre, "Urne de cendre (Champs de Cendre)", true,
                8f, 0.5f, 0.6f, 0.05f, 0.1f, 0.4f, false, 15f, 0.02f, 0.45f,
                0.08f, "Capsule convexe", 40f,
                "Casse aux chutes/impacts reels, coule ; cendre = surface " +
                "chaude T4 si renversee (hook scene)."),
            P(TypeObjetT5.TonneauHuile, "Tonneau d'huile (Fournaise)", true,
                48f, 0.55f, 0.65f, 0.03f, 0.15f, 0.5f, true, 30f, 0.12f,
                0.85f, 0.3f, "Cylindre ; wine_barrel_01 CC0", 50f,
                "Inflammable : pres d'un brasero il prend feu (reaction " +
                "reelle), flotte bas, roule lentement."),
            P(TypeObjetT5.BarilPoudreNoire, "Baril de poudre noire", true,
                30f, 0.55f, 0.65f, 0.03f, 0.15f, 0.5f, true, 12f, 0.1f,
                0.7f, 0.25f, "Cylindre ; wine_barrel_01 CC0", 50f,
                "Explosion = impulsion physique reelle sur les corps " +
                "proches (hook combat), degats par distance/vitesse ; " +
                "aucun son d'explosion reel = silencieux nomme P1."),
            P(TypeObjetT5.BlocAdamantite, "Bloc d'adamantite (Carriere)", true,
                95f, 0.75f, 0.85f, 0.02f, 0.1f, 0.5f, false, 600f, 0.02f,
                0.5f, 0.05f, "Boite convexe ; rock_07 CC0", 50f,
                "95 kg : non poussable a la main, wagonnet/levier ; " +
                "materiau T5 jamais en vente (recolte/boss/contrats)."),
            P(TypeObjetT5.EclatCristal, "Eclat de cristal royal", true,
                4f, 0.35f, 0.45f, 0.08f, 0.05f, 0.3f, false, 60f, 0.004f,
                0.35f, 0.03f, "Capsule convexe", 40f,
                "Glisse sur glace, coule, aucun son de cristal reel " +
                "(silencieux nomme), lueur = art de scene."),
            P(TypeObjetT5.ChainePontLevis, "Chaine de pont-levis", false,
                0f, 0.5f, 0.6f, 0f, 0f, 0f, false, 999f, 0f, 2.2f, 0.05f,
                "Capsule statique + joint pose en scene", 55f,
                "Tension reelle par joint Rigidbody de scene ; aucun son " +
                "de chaine reel (silencieux nomme)."),
            P(TypeObjetT5.GrilleHerse, "Grille / herse de donjon", false,
                0f, 0.6f, 0.7f, 0.01f, 0f, 0f, false, 999f, 0f, 2.6f, 0.4f,
                "Boite statique/kinematic (descente reelle)", 55f,
                "Descente kinematic a vitesse reelle, ecrase = hook combat " +
                "sur contact ; repli porte reelle, grincement absent."),
            P(TypeObjetT5.DardPiege, "Dard de piege (projectile)", true,
                0.4f, 0.3f, 0.4f, 0.05f, 0.02f, 0.2f, false, 5f, 0.001f,
                0.25f, 0.01f, "Capsule fine, ContinuousDynamic", 35f,
                "Projectile Rigidbody reel : trajectoire/gravite reelles, " +
                "degats par vitesse d'impact, jamais hitscan invisible."),
            P(TypeObjetT5.RocherChute, "Rocher de chute (piege/eboulis)", true,
                200f, 0.75f, 0.9f, 0.08f, 0.05f, 0.25f, false, 999f, 0.14f,
                0.95f, 0.08f, "Sphere/capsule convexe ; rock_07 CC0", 60f,
                "Tombe en gravite reelle apres telegraphe visible ; " +
                "impacts lourds reels, degats par vitesse reelle."),
            P(TypeObjetT5.TorcheMurale, "Torche murale de donjon", false,
                0f, 0.5f, 0.6f, 0f, 0f, 0f, true, 20f, 0f, 0.5f, 0.05f,
                "Capsule fine statique", 40f,
                "Source de feu reelle : allume huile/ronces, emetteur " +
                "amb_feu 3D, lumiere sans ombre budgetee."),
            P(TypeObjetT5.BraseroDonjon, "Brasero de donjon/boss", false,
                0f, 0.5f, 0.6f, 0f, 0f, 0f, false, 200f, 0f, 1f, 0.25f,
                "Boite statique", 50f,
                "Fond la glace proche, rallume les ronces seches, " +
                "emetteur amb_feu reel ; arene boss 1-2 ombres max."),
            P(TypeObjetT5.AutelEveil, "Autel d'eveil (niveau 50)", false,
                0f, 0.8f, 0.9f, 0.01f, 0f, 0f, false, 999f, 0f, 1.1f, 0.3f,
                "Boite statique", 55f,
                "Eveil : confirmation reelle en repli, fanfare absente " +
                "(P1) ; aucun effet sonore synthetise sur l'autel."),
            P(TypeObjetT5.StelaContrats, "Stele des contrats", false,
                0f, 0.8f, 0.9f, 0.01f, 0f, 0f, false, 999f, 0f, 1.7f, 0.2f,
                "Boite statique", 50f,
                "Contrats repetables : livre/page + confirmation + pieces " +
                "reels branches ; jamais un clic deguise en fanfare."),
            P(TypeObjetT5.CaisseRavitaillement, "Caisse de ravitaillement", true,
                24f, 0.6f, 0.7f, 0.03f, 0.15f, 0.6f, true, 40f, 0.07f,
                0.55f, 0.3f, "Boite ; wooden_crate_01 CC0", 45f,
                "Flotte haut, brule sec, casse aux chutes reelles."),
            P(TypeObjetT5.SacButin, "Sac de butin endgame", true,
                10f, 0.85f, 0.95f, 0f, 0.3f, 0.9f, true, 25f, 0.03f, 0.4f,
                0.15f, "Capsule molle", 40f,
                "Ramassage cuir reel + pieces reelles ; coule lentement, " +
                "ne roule pas loin (friction haute)."),
        };

        static PresetObjetT5 P(TypeObjetT5 type, string libelle, bool poussable,
            float masse, float frictionDyn, float frictionStat, float rebond,
            float amortLin, float amortAng, bool inflammable, float pv,
            float volume, float hauteur, float priseVent, string collider,
            float lod, string note)
            => new PresetObjetT5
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

        public static IReadOnlyList<PresetObjetT5> Tous => Presets;

        public static PresetObjetT5 De(TypeObjetT5 type)
        {
            foreach (var p in Presets) if (p.Type == type) return p;
            return Presets[0];
        }

        static readonly Dictionary<TypeObjetT5, PhysicsMaterial> Materiaux =
            new Dictionary<TypeObjetT5, PhysicsMaterial>();

        public static PhysicsMaterial MateriauPhysique(TypeObjetT5 type)
        {
            if (Materiaux.TryGetValue(type, out var m) && m != null) return m;
            var p = De(type);
            m = new PhysicsMaterial("ObjetT5_" + type)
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

        /// <summary>Meme contrat T1-T4 : modele deja pose, aucun visuel cree.</summary>
        public static List<string> AppliquerPreset(GameObject objet, TypeObjetT5 type)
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
                    problemes.Add(objet.name + " : preset statique mais " +
                        "Rigidbody dynamique (rendre kinematic, choix de scene).");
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

        /// <summary>Logique physique des presets (flottabilite, masses).</summary>
        public static List<string> VerifierCatalogue()
        {
            var problemes = new List<string>();
            foreach (var p in Presets)
            {
                if (p.Poussable && p.MasseKg <= 0f)
                    problemes.Add(p.Libelle + " : masse poussable nulle.");
                if (p.FrictionDynamique < 0f || p.FrictionDynamique > 1f)
                    problemes.Add(p.Libelle + " : friction hors 0..1.");
                if (p.Rebond > 0.15f)
                    problemes.Add(p.Libelle + " : rebond trop eleve.");
            }
            if (De(TypeObjetT5.BlocSanctuaire).MasseKg < 40f)
                problemes.Add("Bloc sanctuaire trop leger pour les plaques.");
            if (De(TypeObjetT5.DalleTombe).MasseKg <= 90f ||
                De(TypeObjetT5.BlocAdamantite).MasseKg <= 90f ||
                De(TypeObjetT5.RocherChute).MasseKg <= 90f)
                problemes.Add("Objet endgame lourd poussable a la main (illogique).");
            if (De(TypeObjetT5.CaisseRavitaillement).MasseKg >
                1000f * De(TypeObjetT5.CaisseRavitaillement).VolumeDeplaceM3)
                problemes.Add("Caisse de ravitaillement coule (illogique).");
            if (De(TypeObjetT5.BlocAdamantite).MasseKg <
                1000f * De(TypeObjetT5.BlocAdamantite).VolumeDeplaceM3)
                problemes.Add("Adamantite flotte (illogique).");
            return problemes;
        }
    }
}
