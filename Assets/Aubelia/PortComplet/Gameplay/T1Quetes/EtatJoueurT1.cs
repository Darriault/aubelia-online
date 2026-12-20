// État du personnage T1 — logique pure (aucun MonoBehaviour), branchée sur
// l'existant : EtatInventaireEquipement (sac/11 slots/or), ForgeAubelia
// (+10 échec doux, accordages), Caracteristiques (for/dex/end/int).
// Courbe d'exp dérivée de la règle de la trame (« zéro grind forcé : l'XP
// de la quête suffit à atteindre le niveau de la suivante ») : seuils
// cumulés = somme des XP des quêtes précédentes. L'exp de combat avance
// plus vite, jamais l'inverse.
using System;
using System.Collections.Generic;
using Aubelia.PortComplet.InterfaceEquipement;

namespace Aubelia.PortComplet.Gameplay.T1Quetes
{
    public sealed class EtatJoueurT1
    {
        public string Nom = "Voyageur";
        public string Apparence = "heros";      // heros | heroine (lot Personnage)
        public string Cheveux = "defaut";       // personnalisation cheveux seulement
        public string ClasseId = "sans_classe"; // -> ecuyer/chasseur/runiste/pelerin (q05)
        public string EvolutionId = "";         // q10
        public string ElementChoisi = "";       // q08 (accordage posé dès que possible)
        public int Niveau = 1;
        public int Experience;                  // cumulée totale
        public float Vie, Mana, Endurance;      // courants (max calculés)
        // Naissance (Dave, 2026-12-17) : un nouveau personnage
        // commence DANS LA VILLE, sur la place face à la fontaine
        // (ancrage spawn_joueur, DonneesAncragesT1.Ville), jamais
        // en forêt. Source unique : création, défauts de sauvegarde
        // et replis de position invalide lisent ces constantes.
        // Un personnage existant chargé garde sa zone/position
        // sauvées : rien ici ne le déplace.
        public const string ZoneNaissance = "zone_auberge";
        public const float PosNaissanceX = 0.5f;
        public const float PosNaissanceY = 0.2f;
        public const float PosNaissanceZ = -4.5f;
        public const float RotationNaissance = 0f;
        public string ZoneId = ZoneNaissance;
        public float PosX = PosNaissanceX, PosY = PosNaissanceY,
                     PosZ = PosNaissanceZ, RotationY = RotationNaissance;

        /// <summary>Pose zone/position de naissance ville (création
        /// et replis premier placement seulement).</summary>
        public void PlacerNaissance()
        {
            ZoneId = ZoneNaissance;
            PosX = PosNaissanceX; PosY = PosNaissanceY;
            PosZ = PosNaissanceZ; RotationY = RotationNaissance;
        }

        /// <summary>Position sauvée inutilisable (origine, NaN,
        /// infini) : aucun personnage réel n'y est garé, c'est
        /// l'ancien défaut « pos 0 » des créations d'avant le
        /// 2026-12-17. Une vraie position, même en forêt, n'est
        /// jamais invalide ici et reste respectée.</summary>
        public static bool PositionInvalide(float x, float y, float z) =>
            float.IsNaN(x) || float.IsNaN(y) || float.IsNaN(z)
            || float.IsInfinity(x) || float.IsInfinity(y)
            || float.IsInfinity(z)
            || x * x + y * y + z * z <= 1f;

        /// <summary>Zones de la scène ville (ids quêtes T1 et id
        /// normalisé T2) : naissance et replis y retombent.</summary>
        public static bool EstZoneVille(string zoneId) =>
            string.IsNullOrEmpty(zoneId)
            || zoneId == "ville" || zoneId == ZoneNaissance
            || zoneId == "zone_fontaine" || zoneId == "zone_marche"
            || zoneId == "zone_forge";
        public string Essence = "feu";          // touche R (Runiste)
        public readonly string[] BarreSorts = new string[5]; // slugs touches 1-5
        public readonly Dictionary<string, int> NiveauxSorts = new();
        public readonly HashSet<string> Deblocages = new();  // ids catalogue
        public readonly List<string> ObjetsQuete = new();    // marteau_apprenti, carnet_noe…

        public readonly EtatInventaireEquipement Inventaire = new();
        public readonly ForgeAubelia Forge;
        public readonly Caracteristiques Carac = new();

        public event Action Change;             // HUD/interface se rafraîchissent
        public event Action<int> NiveauGagne;   // nouveau niveau

        public EtatJoueurT1() { Forge = new ForgeAubelia(Inventaire); }

        // Seuils cumulés 1..11 (somme XP trame) puis +550 +60/niveau au-delà
        // (T2+ à équilibrer, défaut nommé — la trame T1 s'arrête au 10).
        static readonly int[] Seuils =
            { 0, 0, 100, 220, 370, 550, 770, 1030, 1330, 1680, 2080, 2580 };
        public static int XpPourNiveau(int niveau)
        {
            if (niveau <= 1) return 0;
            if (niveau < Seuils.Length) return Seuils[niveau];
            int xp = Seuils[Seuils.Length - 1];
            for (int n = Seuils.Length; n <= niveau; n++) xp += 550 + (n - 11) * 60;
            return xp;
        }
        // Plafond de la trame : éveil au niveau 50 (catalogue). Sans ce
        // plafond, l'XP de kills/contrats après 50 montait le niveau à
        // 51+ (PV/points de compétence au-delà du barème 56).
        public const int NiveauMax = 50;
        public int XpDansNiveau => Experience - XpPourNiveau(Niveau);
        public int XpProchainNiveau => Niveau >= NiveauMax ? 0
            : XpPourNiveau(Niveau + 1) - XpPourNiveau(Niveau);
        public float FractionExp => Niveau >= NiveauMax || XpProchainNiveau <= 0 ? 1f
            : Math.Max(0f, Math.Min(1f, (float)XpDansNiveau / XpProchainNiveau));

        // ---- Vitalité (formules T1 simples, stats d'équipement incluses) ----
        public int VieMax => 90 + (Niveau - 1) * 12 + Carac.Valeurs["end"] * 4
                             + Inventaire.StatEquipement("hp");
        public int ManaMax => 40 + (Niveau - 1) * 6 + Carac.Valeurs["int"] * 3
                              + Inventaire.StatEquipement("sp");
        public int EnduranceMax => 100 + Carac.Valeurs["end"] * 2;

        public void RestaurerTout()
        { Vie = VieMax; Mana = ManaMax; Endurance = EnduranceMax; Change?.Invoke(); }

        public void BornerVitalite()
        {
            Vie = Math.Max(0f, Math.Min(VieMax, Vie));
            Mana = Math.Max(0f, Math.Min(ManaMax, Mana));
            Endurance = Math.Max(0f, Math.Min(EnduranceMax, Endurance));
        }

        /// <summary>Régénération douce hors combat (appelée par le coordinateur).
        /// La vraie endurance de course/saut/nage reste au lot Physique, qui
        /// écrit Endurance via DepenserEndurance/Regenerer.</summary>
        public void Regenerer(float dt, bool enCombat)
        {
            float f = enCombat ? 0.25f : 1f;
            Vie = Math.Min(VieMax, Vie + VieMax * 0.01f * f * dt);
            Mana = Math.Min(ManaMax, Mana + ManaMax * 0.02f * f * dt);
            Endurance = Math.Min(EnduranceMax, Endurance + 18f * dt);
        }
        public bool DepenserMana(float cout)
        { if (cout < 0f || Mana < cout) return false; Mana -= cout; Change?.Invoke(); return true; }
        public bool DepenserEndurance(float cout)
        { if (cout < 0f || Endurance < cout) return false; Endurance -= cout; return true; }
        public void RecevoirDegats(float montant)
        { if (montant <= 0f) return; Vie = Math.Max(0f, Vie - montant); Change?.Invoke(); }
        public void Soigner(float montant)
        { if (montant <= 0f) return; Vie = Math.Min(VieMax, Vie + montant); Change?.Invoke(); }

        /// <summary>Exp (quête ou combat) -> niveaux gagnés. Chaque niveau
        /// restaure la vitalité (minute récupérée, rythme T1).</summary>
        public int GagnerExperience(int montant)
        {
            if (montant <= 0) return 0;
            Experience += montant;
            int gains = 0;
            while (Niveau < NiveauMax
                   && Experience >= XpPourNiveau(Niveau + 1))
            {
                Niveau++; gains++;
                Inventaire.Niveau = Niveau;
                RestaurerTout();
                NiveauGagne?.Invoke(Niveau);
            }
            Change?.Invoke();
            return gains;
        }

        public bool ADeblocage(string id) => Deblocages.Contains(id);

        /// <summary>Applique un déblocage aux systèmes existants (forge...).
        /// Idempotent. Retourne true si nouveau.</summary>
        public bool AppliquerDeblocage(string id)
        {
            if (string.IsNullOrEmpty(id) || !Deblocages.Add(id)) return false;
            switch (id)
            {
                case "forge": Forge.ForgeDebloquee = true; break;
                case "ameliorations": Forge.AmeliorationsDebloquees = true; break;
                case "accordage": Forge.AccordageDebloque = true; break;
            }
            Change?.Invoke();
            return true;
        }

        /// <summary>Réapplique les drapeaux forge après chargement.</summary>
        public void ReappliquerDeblocages()
        {
            Forge.ForgeDebloquee = ADeblocage("forge");
            Forge.AmeliorationsDebloquees = ADeblocage("ameliorations");
            Forge.AccordageDebloque = ADeblocage("accordage");
            Inventaire.Niveau = Niveau;
            BornerVitalite();
        }

        /// <summary>Kit de départ T1 : pièces Voyageur niveau 1 du catalogue
        /// existant (66 équipements), équipées, + 2 potions. Aucun objet
        /// inventé hors catalogue/consommables existants.</summary>
        public void KitDepart()
        {
            Inventaire.Or = 30;
            foreach (var id in new[]
                     { "chapeau_voyageur", "masque_bois", "armure_cuir",
                       "cape_voyageur", "bottes_cuir", "bouclier_bois",
                       "gants_cuir", "epee_fer" })
            { Inventaire.Ajouter(id); Inventaire.Equiper(id); }
            Inventaire.Ajouter("potion_sante", 2);
            Inventaire.Ajouter("repas_auberge", 1);
            RestaurerTout();
        }

        public void NotifierChange() => Change?.Invoke();
    }
}
