using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aubelia.Quetes
{
    /// <summary>Type d'objectif direct (règle Dave : combat, objet sur place, ou personnage — jamais un aller-retour).</summary>
    public enum QuestObjectiveType { Combat, Objet, Personnage, Choix }

    /// <summary>Déblocages gagnés par la trame, aux niveaux décidés par Dave (2026-12-15).</summary>
    public enum QuestUnlock
    {
        Aucun,
        Caracteristiques, // niveau 2
        Forge,            // niveau 3
        Classe,           // niveau 5 — Écuyer / Chasseur / Runiste / Pèlerin
        ForgePlus10,      // niveau 6
        Elements,         // niveau 8 — accordages Braise / Rosée / Brume / Pierre
        Evolution,        // niveau 10
        Eprouve,          // niveau 17 (acte suivant)
        Specialisation,   // niveau 30 (acte suivant)
        Eveil             // niveau 50 (acte suivant)
    }

    [Serializable]
    public class QuestObjectiveData
    {
        public string type;      // Combat | Objet | Personnage | Choix
        public string cibleId;   // id stable rapporté par le gameplay (monstre, objet, PNJ, choix)
        public string label;     // libellé HUD court
        public int quantite = 1;

        public QuestObjectiveType Type =>
            Enum.TryParse(type, out QuestObjectiveType t) ? t : QuestObjectiveType.Combat;
    }

    [Serializable]
    public class QuestData
    {
        public string id;
        public string titre;
        public string chapitre;
        public int niveau;
        public string lieuDepart;   // = lieuFin de la quête précédente (chaîne en avant, zéro chemin inutile)
        public string lieuFin;
        public string donneur;
        public string[] dialogueIntro; // 2 lignes max, 110 caractères max chacune
        public string[] dialogueFin;   // 1 ligne
        public QuestObjectiveData[] objectifs;
        public int xp;
        public int or;
        public string deblocage;    // nom de QuestUnlock
        public string recompenseObjet;
        public string accroche;     // 1 ligne qui donne envie de continuer

        public QuestUnlock Deblocage =>
            Enum.TryParse(deblocage, out QuestUnlock u) ? u : QuestUnlock.Aucun;
    }

    [Serializable]
    public class QuestCatalogData
    {
        public string arc;
        public string pitch;
        public string[] regles;
        public QuestData[] quetes;
    }

    /// <summary>Charge la trame depuis Resources/Quetes/quetes.json (données éditables sans recompiler).</summary>
    public static class QuestCatalog
    {
        static QuestCatalogData _cache;

        public static QuestCatalogData Load()
        {
            if (_cache != null) return _cache;
            var asset = Resources.Load<TextAsset>("Quetes/quetes");
            if (asset == null)
            {
                Debug.LogError("[Aubelia] Quetes/quetes.json introuvable dans Resources.");
                _cache = new QuestCatalogData { quetes = Array.Empty<QuestData>() };
                return _cache;
            }
            _cache = JsonUtility.FromJson<QuestCatalogData>(asset.text);
            Validate(_cache);
            return _cache;
        }

        /// <summary>Garde-fous de Dave, vérifiés au chargement : dialogues courts, chaîne en avant, déblocages aux bons niveaux.</summary>
        public static void Validate(QuestCatalogData data)
        {
            var niveauxDeblocage = new Dictionary<QuestUnlock, int>
            {
                { QuestUnlock.Caracteristiques, 2 }, { QuestUnlock.Forge, 3 },
                { QuestUnlock.Classe, 5 }, { QuestUnlock.ForgePlus10, 6 },
                { QuestUnlock.Elements, 8 }, { QuestUnlock.Evolution, 10 },
                { QuestUnlock.Eprouve, 17 }, { QuestUnlock.Specialisation, 30 },
                { QuestUnlock.Eveil, 50 },
            };
            for (int i = 0; i < data.quetes.Length; i++)
            {
                var q = data.quetes[i];
                if (q.dialogueIntro == null || q.dialogueIntro.Length > 2)
                    Debug.LogWarning($"[Aubelia] {q.id} : dialogue d'ouverture > 2 lignes.");
                if (q.dialogueFin == null || q.dialogueFin.Length > 1)
                    Debug.LogWarning($"[Aubelia] {q.id} : dialogue de fin > 1 ligne.");
                foreach (var ligne in q.dialogueIntro ?? Array.Empty<string>())
                    if (ligne.Length > 110) Debug.LogWarning($"[Aubelia] {q.id} : ligne trop longue ({ligne.Length}).");
                foreach (var ligne in q.dialogueFin ?? Array.Empty<string>())
                    if (ligne.Length > 110) Debug.LogWarning($"[Aubelia] {q.id} : ligne trop longue ({ligne.Length}).");
                if (i > 0 && q.lieuDepart != data.quetes[i - 1].lieuFin)
                    Debug.LogWarning($"[Aubelia] {q.id} : départ '{q.lieuDepart}' != fin précédente '{data.quetes[i - 1].lieuFin}' (chemin inutile ?).");
                if (q.Deblocage != QuestUnlock.Aucun &&
                    niveauxDeblocage.TryGetValue(q.Deblocage, out int attendu) && q.niveau != attendu)
                    Debug.LogWarning($"[Aubelia] {q.id} : déblocage {q.Deblocage} au niveau {q.niveau}, attendu {attendu}.");
            }
        }
    }
}
