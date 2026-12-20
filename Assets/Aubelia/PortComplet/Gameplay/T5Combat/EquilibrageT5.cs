using System;
using UnityEngine;

namespace Aubelia.PortComplet.Gameplay.T5Combat
{
    /// <summary>
    /// Audit d'équilibrage 20-50 (PLAN T5, défaut nommé côté
    /// Godot) : les formules réelles T1-T4 relues et mises en
    /// chiffres, sans rien modifier en silence. Sources :
    ///  - monstre élémentaire : courbe _stats_for Godot via
    ///    CatalogueElementaireT4.StatsPour (PV 240+(niv-15)x30,
    ///    dégâts 11+(niv-15)x0,5, XP 39+(niv-15)x11 ; élite PV
    ///    x2,2, dégâts +2, XP x2,6) ;
    ///  - joueur : VieMax EtatJoueurT1 90+(niv-1)x12 (hors
    ///    caractéristiques/équipement), SP ExtensionJoueurT3
    ///    60+(niv-10)x6, unité de dégâts des sorts T2/T3
    ///    12x(1+0,02x(niv-1)) (DegatsSort/DegatsTick), attaque de
    ///    base JoueurT1 ~12 de moyenne même échelle, 0,9 s/coup,
    ///    critique 18 % x1,5 ;
    ///  - XP : seuils EtatJoueurT1 (cumul 70 830 au niveau 50).
    /// Modèle de DPS "rotation" documenté et volontairement
    /// simple : attaque de base + 1 sort à cible (multiple ~2,6
    /// au niveau 5, recharge ~6 s) + ticks de zone (~0,35 unité/s),
    /// hors faiblesse élémentaire (+50 %), spécialisation et
    /// éveil. C'est une fourchette de lecture, pas une mesure
    /// moteur : le verdict se fait en Play sur le PC de Dave.
    /// </summary>
    public static class EquilibrageT5
    {
        public struct LigneAudit
        {
            public int Niveau;
            public int MonstrePv, MonstreDegats, MonstreXp, ElitePv;
            public int JoueurVieMax, JoueurSpMax;
            public float UniteDegats, DpsBase, DpsRotation;
            public float TempsKillRotation, TempsKillBase;
            public int CoupsPourMourir;   // VieMax / dégâts monstre
            public int XpNiveauSuivant;
            public float KillsParNiveau;  // hors quêtes
            public float MultCorrectionProposee;
            public float TempsKillCorrige;
        }

        static int ArrondirGodot(float v) => Mathf.FloorToInt(v + 0.5f);

        // Seuils EtatJoueurT1.XpPourNiveau, recopiés pour l'audit
        // (le lot quêtes garde la source de vérité).
        static int XpPourNiveau(int niveau)
        {
            int[] seuils = { 0, 0, 100, 220, 370, 550, 770, 1030,
                1330, 1680, 2080, 2580 };
            if (niveau <= 1) return 0;
            if (niveau < seuils.Length) return seuils[niveau];
            int xp = seuils[seuils.Length - 1];
            for (int n = seuils.Length; n <= niveau; n++)
                xp += 550 + (n - 11) * 60;
            return xp;
        }

        /// <summary>
        /// Correction proposée à Dave (non appliquée aux lots
        /// T1-T4) : multiplicateur de dégâts joueur de rattrapage,
        /// 1,0 au niveau 20 -> 1,9 au niveau 50, linéaire. Raison :
        /// les PV monstres font x3,3 de 20 à 50 (390 -> 1290)
        /// pendant que l'unité de dégâts joueur fait x1,43
        /// (16,6 -> 23,8) : le temps de kill d'un monstre normal
        /// passe de ~12 s à ~27 s en rotation, ~45 s en attaque de
        /// base seule, et un boss de 16 000 PV demande ~5 min 40
        /// en solo. Avec x1,9 au 50 : ~14 s le monstre normal
        /// (~9-10 s avec la faiblesse élémentaire, le rythme
        /// packs Ragnarok visé), ~3 min le boss solo.
        /// </summary>
        public static float MultCorrectionProposee(int niveau) =>
            1f + 0.9f * Mathf.Clamp01((niveau - 20) / 30f);

        public static LigneAudit Ligne(int niveau)
        {
            int pv = 240 + (niveau - 15) * 30;
            int degats = ArrondirGodot(11f + (niveau - 15) * 0.5f);
            int xp = ArrondirGodot(39f + (niveau - 15) * 11f);
            float unite = 12f * (1f + 0.02f * (niveau - 1));
            float dpsBase = unite / 0.9f * 1.09f; // critique inclus
            float dpsRotation = dpsBase + unite * 2.6f / 6f
                + unite * 0.35f;
            int vie = 90 + (niveau - 1) * 12;
            float correction = MultCorrectionProposee(niveau);
            return new LigneAudit
            {
                Niveau = niveau,
                MonstrePv = pv, MonstreDegats = degats, MonstreXp = xp,
                ElitePv = ArrondirGodot(pv * 2.2f),
                JoueurVieMax = vie,
                JoueurSpMax = 60 + Mathf.Max(0, niveau - 10) * 6,
                UniteDegats = unite, DpsBase = dpsBase,
                DpsRotation = dpsRotation,
                TempsKillRotation = pv / dpsRotation,
                TempsKillBase = pv / dpsBase,
                CoupsPourMourir = degats > 0 ? vie / degats : 0,
                XpNiveauSuivant = XpPourNiveau(niveau + 1)
                    - XpPourNiveau(niveau),
                KillsParNiveau = xp > 0
                    ? (XpPourNiveau(niveau + 1) - XpPourNiveau(niveau))
                        / (float)xp : 0f,
                MultCorrectionProposee = correction,
                TempsKillCorrige = pv / (dpsRotation * correction),
            };
        }

        /// <summary>Table d'audit 20-50, pas de 5 niveaux.</summary>
        public static LigneAudit[] Table()
        {
            var lignes = new LigneAudit[7];
            for (int i = 0; i < lignes.Length; i++)
                lignes[i] = Ligne(20 + i * 5);
            return lignes;
        }

        /// <summary>
        /// Temps de kill estimé d'un boss en solo au niveau 50
        /// (rotation, hors faiblesse) : Gardien du Cœur 16 000 PV,
        /// Septième Gardien 18 060, Roi des profondeurs 22 000.
        /// </summary>
        public static float TempsKillBoss50(int pvBoss,
            bool avecCorrection)
        {
            var l = Ligne(50);
            float dps = l.DpsRotation
                * (avecCorrection ? l.MultCorrectionProposee : 1f);
            return pvBoss / dps;
        }

        /// <summary>Écarts nommés de l'audit, à trancher avec Dave.</summary>
        public static readonly string[] EcartsNommes =
        {
            "Dégâts joueur +2 %/niveau linéaire contre PV monstres "
                + "x3,3 de 20 à 50 : temps de kill normal ~12 s -> "
                + "~27 s, boss solo ~5-8 min. Correction proposée "
                + "x1,0 (20) -> x1,9 (50), non appliquée.",
            "L'atk/def d'équipement et de forge (+10) n'entrent "
                + "dans aucune formule de dégâts T1-T3 (seuls hp/sp "
                + "sont lus) : brancher l'atk peut remplacer une "
                + "partie de la correction proposée.",
            "Boss de branche élémentaires plus forts en PV que le "
                + "Gardien du Cœur (Tombe 16 380, Septième 18 060 "
                + "contre 16 000) : déjà nommé en T4, inchangé.",
            "Cartes élémentaires Godot niveau 20-44 reséquencées "
                + "35-50 par les quêtes T4 : à niveau égal les "
                + "monstres suivent la courbe, mais l'XP de quête "
                + "dépasse la courbe Godot.",
            "SP très large en fin de jeu (300 au niveau 50, ultime "
                + "30-36) : la ressource ne contraint plus rien, "
                + "seules les recharges comptent.",
            "Survie stable (~23 coups de monstre normal pour "
                + "mourir de 20 à 50, hors équipement) : le danger "
                + "vient des packs et des spéciales télégraphiées, "
                + "pas du coup de base, ce qui est sain.",
            "XP : ~7-12 kills de niveau égal par niveau hors "
                + "quêtes, histoire zéro grind : aucun mur, les "
                + "contrats endgame convertissent l'XP en éclats.",
            "Points de compétence : 56 au niveau 50 pour une "
                + "lignée complète à 62 : choix réel conservé, "
                + "l'éveil n'ajoute pas de points au-delà des +3 "
                + "déjà au catalogue.",
        };
    }
}
