// Aubelia Online — Port complet T2, lot Physique/Elements/Son.
// Objets physiques foret / falaises / crypte : tronc flottant qui derive
// au courant, rocher d'eboulis qui devale, couvercle de sarcophage
// poussable lourd, urne cassable, grille de crypte sur charniere, torche
// murale, ruche qui tombe, pierre runique. Meme principe T1 : aucun mesh
// ni materiau visuel cree, seulement masse/friction/reactions sur des
// modeles poses par les scenes (PolyHaven CC0 rock_07 / wine_barrel_01 /
// wooden_crate_01 deja integres pour rocher/tonneau/caisse).
// Flottabilite verifiee (Archimede) : tronc 55 kg / 0,28 m3 = flotte 20 %
// immerge et derive ; rocher 180 kg / 0,12 = coule ; urne 6 kg / 0,02 =
// flotte 30 % (argile creuse, logique) mais casse a l'impact.
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.PortComplet.PhysiqueAudio.T2
{
    public enum TypeObjetT2
    {
        TroncFlottant, Souche, RocherEboulis, BuissonRonces, Ruche,
        PierreRunique, CouvercleSarcophage, UrneArgile, GrilleCrypte,
        TorcheMurale, ChaineCrypte, EchelleBois, PontCorde, CristalCrypte
    }

    [System.Serializable]
    public sealed class PresetObjetT2
    {
        public TypeObjetT2 Type;
        public string Libelle;
        public string Zone;             // foret / falaises / crypte
        public bool Poussable;
        public float MasseKg;
        public float FrictionDynamique;
        public float FrictionStatique;
        public float Rebond;
        public float AmortissementLineaire;
        public float AmortissementAngulaire;
        public bool Inflammable;
        public float PointsDeVie;       // feu/chute/impact (cassable si bas)
        public float VolumeDeplaceM3;
        public float HauteurM;
        public float PriseAuVentM2;
        public string ColliderConseille;
        public float DistanceLodM;
        public string Note;
    }

    public static class CatalogueObjetsPhysiquesT2
    {
        static readonly PresetObjetT2[] Presets =
        {
            new PresetObjetT2 { Type = TypeObjetT2.TroncFlottant,
                Libelle = "Tronc mort flottant", Zone = "foret",
                Poussable = true, MasseKg = 55f, FrictionDynamique = 0.6f,
                FrictionStatique = 0.7f, Rebond = 0.02f,
                AmortissementLineaire = 0.2f, AmortissementAngulaire = 0.8f,
                Inflammable = true, PointsDeVie = 70f, VolumeDeplaceM3 = 0.28f,
                HauteurM = 0.45f, PriseAuVentM2 = 0.5f,
                ColliderConseille = "Capsule couchee (roule/flotte sur le flanc)",
                DistanceLodM = 55f,
                Note = "Flotte 20 % immerge, derive au courant, pont de fortune " +
                       "instable ; sec il brule, mouille non." },
            new PresetObjetT2 { Type = TypeObjetT2.Souche,
                Libelle = "Souche / racine", Zone = "foret",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.85f,
                FrictionStatique = 0.95f, Rebond = 0f,
                AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = true, PointsDeVie = 90f, VolumeDeplaceM3 = 0f,
                HauteurM = 0.6f, PriseAuVentM2 = 0f,
                ColliderConseille = "Cylindre court (on monte dessus)",
                DistanceLodM = 45f, Note = "Limite naturelle, jamais dans le chemin." },
            new PresetObjetT2 { Type = TypeObjetT2.RocherEboulis,
                Libelle = "Rocher d'eboulis", Zone = "falaises",
                Poussable = true, MasseKg = 180f, FrictionDynamique = 0.75f,
                FrictionStatique = 0.9f, Rebond = 0.08f,
                AmortissementLineaire = 0.05f, AmortissementAngulaire = 0.25f,
                Inflammable = false, PointsDeVie = 999f, VolumeDeplaceM3 = 0.12f,
                HauteurM = 0.9f, PriseAuVentM2 = 0.1f,
                ColliderConseille = "Sphere/capsule convexe (doit rouler) ; rock_07 CC0",
                DistanceLodM = 70f,
                Note = "Non poussable a la main (> 90 kg, PousseurObjetsT1) : " +
                       "libere par FalaisesT2.LibererEboulis, coule dans l'eau, " +
                       "impacts lourds reels. Degats aux personnages = lot combat " +
                       "sur evenement Degats de ReactionPhysiqueObjet." },
            new PresetObjetT2 { Type = TypeObjetT2.BuissonRonces,
                Libelle = "Buisson de ronces", Zone = "foret",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.8f,
                FrictionStatique = 0.9f, Rebond = 0f,
                AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = true, PointsDeVie = 25f, VolumeDeplaceM3 = 0f,
                HauteurM = 1.1f, PriseAuVentM2 = 0f,
                ColliderConseille = "BoxCollider (bloque, saut 1,35 m passe par-dessus)",
                DistanceLodM = 40f,
                Note = "Brule sec (torche/braise), repousse = scene. Version " +
                       "gate = GatesElementairesT2 ronces." },
            new PresetObjetT2 { Type = TypeObjetT2.Ruche,
                Libelle = "Ruche suspendue", Zone = "foret",
                Poussable = true, MasseKg = 7f, FrictionDynamique = 0.5f,
                FrictionStatique = 0.6f, Rebond = 0.1f,
                AmortissementLineaire = 0.15f, AmortissementAngulaire = 0.5f,
                Inflammable = true, PointsDeVie = 12f, VolumeDeplaceM3 = 0.04f,
                HauteurM = 0.5f, PriseAuVentM2 = 0.3f,
                ColliderConseille = "Sphere (tombe/rebondit) ; kinematic tant que suspendue",
                DistanceLodM = 35f,
                Note = "Tombee = evenement Detruit/impact reel ; abeilles = lot " +
                       "monstres, aucun son d'abeille reel = silencieux nomme." },
            new PresetObjetT2 { Type = TypeObjetT2.PierreRunique,
                Libelle = "Pierre runique (gate brume)", Zone = "foret",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.9f,
                FrictionStatique = 1f, Rebond = 0f,
                AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = false, PointsDeVie = 999f, VolumeDeplaceM3 = 0f,
                HauteurM = 1.6f, PriseAuVentM2 = 0f,
                ColliderConseille = "BoxCollider (revelée par la gate brume)",
                DistanceLodM = 55f, Note = "Interaction quete = autre lot." },
            new PresetObjetT2 { Type = TypeObjetT2.CouvercleSarcophage,
                Libelle = "Couvercle de sarcophage", Zone = "crypte",
                Poussable = true, MasseKg = 85f, FrictionDynamique = 0.7f,
                FrictionStatique = 0.85f, Rebond = 0f,
                AmortissementLineaire = 0.35f, AmortissementAngulaire = 1.4f,
                Inflammable = false, PointsDeVie = 300f, VolumeDeplaceM3 = 0.09f,
                HauteurM = 0.25f, PriseAuVentM2 = 0.05f,
                ColliderConseille = "BoxCollider plat (glisse, ne roule pas)",
                DistanceLodM = 40f,
                Note = "85 kg : poussable lentement + endurance (PousseurObjetsT1), " +
                       "revelation du contenu = quete/butin." },
            new PresetObjetT2 { Type = TypeObjetT2.UrneArgile,
                Libelle = "Urne d'argile cassable", Zone = "crypte",
                Poussable = true, MasseKg = 6f, FrictionDynamique = 0.55f,
                FrictionStatique = 0.65f, Rebond = 0.05f,
                AmortissementLineaire = 0.15f, AmortissementAngulaire = 0.6f,
                Inflammable = false, PointsDeVie = 8f, VolumeDeplaceM3 = 0.02f,
                HauteurM = 0.55f, PriseAuVentM2 = 0.15f,
                ColliderConseille = "Capsule (casse : Detruit -> debris en art de scene)",
                DistanceLodM = 35f,
                Note = "Chute/impact = casse reelle (PV bas), butin possible ; " +
                       "son = impact reel, pas de ceramique dediee (repli nomme)." },
            new PresetObjetT2 { Type = TypeObjetT2.GrilleCrypte,
                Libelle = "Grille de crypte (charniere)", Zone = "crypte",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.6f,
                FrictionStatique = 0.7f, Rebond = 0f,
                AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = false, PointsDeVie = 999f, VolumeDeplaceM3 = 0f,
                HauteurM = 2.2f, PriseAuVentM2 = 0f,
                ColliderConseille = "BoxCollider battant + PorteBatimentT1 (HingeJoint)",
                DistanceLodM = 50f,
                Note = "Reutilise PorteBatimentT1 : poussee reelle, verrou, " +
                       "son ui_porte reel (grincement dedie manquant, nomme)." },
            new PresetObjetT2 { Type = TypeObjetT2.TorcheMurale,
                Libelle = "Torche murale", Zone = "crypte",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.6f,
                FrictionStatique = 0.7f, Rebond = 0f,
                AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = false, PointsDeVie = 999f, VolumeDeplaceM3 = 0f,
                HauteurM = 0.7f, PriseAuVentM2 = 0f,
                ColliderConseille = "Petit cylindre + BraisesCrypteT2 reduite si brule",
                DistanceLodM = 40f,
                Note = "Emetteur amb_feu reel a faible portee (DirecteurAudioT2) ; " +
                       "lumiere = budget crypte, jamais une torche = une ombre." },
            new PresetObjetT2 { Type = TypeObjetT2.ChaineCrypte,
                Libelle = "Chaine / levier de crypte", Zone = "crypte",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.6f,
                FrictionStatique = 0.7f, Rebond = 0f,
                AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = false, PointsDeVie = 999f, VolumeDeplaceM3 = 0f,
                HauteurM = 1.2f, PriseAuVentM2 = 0f,
                ColliderConseille = "Capsule fine (interaction E = interface)",
                DistanceLodM = 40f,
                Note = "Declenche grille/eboulis via evenements des lots ; son " +
                       "levier = repli ui_clic (carte), mecanisme reel manquant." },
            new PresetObjetT2 { Type = TypeObjetT2.EchelleBois,
                Libelle = "Echelle de bois", Zone = "falaises",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.7f,
                FrictionStatique = 0.8f, Rebond = 0f,
                AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = true, PointsDeVie = 60f, VolumeDeplaceM3 = 0f,
                HauteurM = 4f, PriseAuVentM2 = 0f,
                ColliderConseille = "BoxCollider incline (montee = pente marchable " +
                                   "ou interaction, choix scene) + pas bois",
                DistanceLodM = 55f,
                Note = "Alternative logique aux chutes : descendre sans degats." },
            new PresetObjetT2 { Type = TypeObjetT2.PontCorde,
                Libelle = "Pont de corde", Zone = "falaises",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.55f,
                FrictionStatique = 0.65f, Rebond = 0.04f,
                AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = true, PointsDeVie = 120f, VolumeDeplaceM3 = 0f,
                HauteurM = 0.15f, PriseAuVentM2 = 0f,
                ColliderConseille = "BoxCollider planches + SurfaceT2.BoisPontCorde",
                DistanceLodM = 65f,
                Note = "Vent FalaisesT2 dessus = derive reelle ; balancement " +
                       "visuel = animation de scene, collider stable (jouable)." },
            new PresetObjetT2 { Type = TypeObjetT2.CristalCrypte,
                Libelle = "Cristal de crypte", Zone = "crypte",
                Poussable = false, MasseKg = 0f, FrictionDynamique = 0.4f,
                FrictionStatique = 0.5f, Rebond = 0.05f,
                AmortissementLineaire = 0f, AmortissementAngulaire = 0f,
                Inflammable = false, PointsDeVie = 999f, VolumeDeplaceM3 = 0f,
                HauteurM = 1.1f, PriseAuVentM2 = 0f,
                ColliderConseille = "Capsule (limite naturelle lumineuse)",
                DistanceLodM = 50f, Note = "Recolte = quetes ; aucun son de cristal reel." },
        };

        public static IReadOnlyList<PresetObjetT2> Tous => Presets;

        public static PresetObjetT2 De(TypeObjetT2 type)
        {
            foreach (var p in Presets) if (p.Type == type) return p;
            return Presets[0];
        }

        static readonly Dictionary<TypeObjetT2, PhysicsMaterial> Materiaux =
            new Dictionary<TypeObjetT2, PhysicsMaterial>();

        public static PhysicsMaterial MateriauPhysique(TypeObjetT2 type)
        {
            if (Materiaux.TryGetValue(type, out var m) && m != null) return m;
            var p = De(type);
            m = new PhysicsMaterial("PhysiqueT2_" + type)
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

        /// <summary>Meme contrat T1 : modele deja pose, aucun visuel cree.</summary>
        public static List<string> AppliquerPreset(GameObject objet, TypeObjetT2 type)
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
            // Pont de glace : materiauGlace assigne par la scene si l'objet
            // peut finir sur la glace (friction 0,02, SurfaceT2.PontGlace).
            return problemes;
        }
    }
}
