// Accessibilité T5 — réglages persistés (PlayerPrefs, globaux) +
// hooks pour les autres lots. Contraste : le mode Doux est la palette
// Aubelia validée par Dave (crème doux sur charbon chaud, jamais noir
// dur sur blanc dur) ; Renforcé / Très renforcé relèvent l'écart pour
// les joueurs qui en ont besoin, sans jamais passer au noir/blanc pur.
// Taille des dégâts : échelle lue par le présentateur de nombres via
// TailleDegats(base, critique) — hook, le lot combat branche son
// appel (aucun fichier combat modifié ici). Rebinding : catalogue des
// actions existantes (touches réelles du jeu), conflits détectés et
// refusés avec message, touches réservées refusées, réinitialisation.
// Depuis la passe totale 2026-12-16, TOUTES les fenêtres UI lisent
// Appuyee(action) (inventaire, journal, carte, forge, villages,
// spécialisation, compétences, éveil, paramètres, accessibilité) :
// le rebind a un effet réel partout, plus seulement en endgame.
// Échelle d'interface : appliquée aux CanvasScaler (voir
// AppliquerEchelleInterface). Réduction des flashs : lue par les
// fondus de cinématique ; VFX/caméra restent à brancher (nommé).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Aubelia.PortComplet.Gameplay.T5Quetes
{
    public enum ContrasteT5 { Doux, Renforce, TresRenforce }

    /// <summary>Palette effective selon le mode de contraste. Le mode
    /// Doux reprend exactement AubeliaPalette (obsidienne/or doux).</summary>
    public struct PaletteAccessibiliteT5
    {
        public Color Fond, FondProfond, Texte, TexteSecondaire, Or, Bordure;
    }

    public sealed class ActionRebindableT5
    {
        public string Id, Libelle;
        public Key Defaut;
        public ActionRebindableT5(string id, string libelle, Key defaut)
        { Id = id; Libelle = libelle; Defaut = defaut; }
    }

    public static class AccessibiliteT5
    {
        const string Prefixe = "Aubelia.Accessibilite.";
        const string CleContraste = Prefixe + "Contraste";
        const string CleEchelleDegats = Prefixe + "EchelleDegats";
        const string CleEchelleInterface = Prefixe + "EchelleInterface";
        const string CleReduireFlashs = Prefixe + "ReduireFlashs";
        const string CleTouche = Prefixe + "Touche.";

        public const float EchelleDegatsMin = 0.8f;
        public const float EchelleDegatsMax = 2.0f;
        public const float EchelleInterfaceMin = 0.85f;
        public const float EchelleInterfaceMax = 1.3f;

        /// <summary>Actions rebindables = touches réelles du jeu
        /// (vérifiées dans le code T1-T4 + accessibilité T5).</summary>
        public static readonly ActionRebindableT5[] Actions =
        {
            new ActionRebindableT5("interagir", "Interagir / parler", Key.E),
            new ActionRebindableT5("journal", "Journal de quêtes", Key.L),
            new ActionRebindableT5("carte", "Carte du monde", Key.M),
            new ActionRebindableT5("inventaire", "Inventaire", Key.I),
            new ActionRebindableT5("forge", "Forge / marchands", Key.F),
            new ActionRebindableT5("villages", "Villages / services", Key.V),
            new ActionRebindableT5("specialisation", "Spécialisation", Key.K),
            new ActionRebindableT5("competences", "Compétences", Key.N),
            new ActionRebindableT5("sauvegarde", "Sauvegarde rapide", Key.F5),
            new ActionRebindableT5("accessibilite", "Accessibilité", Key.O),
            new ActionRebindableT5("eveil", "Éveil / contrats", Key.U),
            new ActionRebindableT5("parametres", "Paramètres", Key.P),
        };

        /// <summary>Touches du jeu hors catalogue, jamais assignables :
        /// déplacement, saut, sorts 1-5, cible, essence, caméra,
        /// capture, alias sac (B) et suivi (J). Sans cette liste on
        /// pouvait assigner W ou Espace à une fenêtre et casser le
        /// déplacement en silence (audit D-04).</summary>
        static readonly Key[] Reservees =
        {
            Key.W, Key.A, Key.S, Key.D, Key.Space, Key.Tab, Key.R,
            Key.B, Key.J, Key.Q,
            Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5,
            Key.F1, Key.F2, Key.F3, Key.F9, Key.LeftShift, Key.RightShift,
            Key.LeftArrow, Key.RightArrow, Key.UpArrow, Key.DownArrow,
        };

        /// <summary>Vrai pendant la capture d'une nouvelle touche
        /// (fenêtre Accessibilité) : aucun raccourci ne réagit à la
        /// touche pressée pour l'assignation (avant : assigner I au
        /// journal ouvrait l'inventaire dans la même frame).</summary>
        public static bool CaptureEnCours { get; set; }

        public static event Action ReglagesChanges;
        public static event Action<string, Key> ToucheChangee; // action, touche

        // ---- Contraste ----
        public static ContrasteT5 Contraste
        {
            get => (ContrasteT5)Mathf.Clamp(
                PlayerPrefs.GetInt(CleContraste, (int)ContrasteT5.Doux),
                0, 2);
            set
            {
                PlayerPrefs.SetInt(CleContraste, (int)value);
                PlayerPrefs.Save();
                ReglagesChanges?.Invoke();
            }
        }

        public static PaletteAccessibiliteT5 Palette =>
            Contraste switch
            {
                // Doux = palette Aubelia validée, inchangée.
                ContrasteT5.Doux => new PaletteAccessibiliteT5
                {
                    Fond = Hex("3A302A"), FondProfond = Hex("322A26"),
                    Texte = Hex("F0E4CC"), TexteSecondaire = Hex("CBBFA6"),
                    Or = Hex("C9A35C"),
                    Bordure = new Color(0.68f, 0.53f, 0.34f, 0.38f),
                },
                ContrasteT5.Renforce => new PaletteAccessibiliteT5
                {
                    Fond = Hex("2E2620"), FondProfond = Hex("241D18"),
                    Texte = Hex("FAF0D8"), TexteSecondaire = Hex("E0D2B4"),
                    Or = Hex("E3C078"),
                    Bordure = new Color(0.85f, 0.68f, 0.42f, 0.65f),
                },
                _ => new PaletteAccessibiliteT5
                {
                    Fond = Hex("201914"), FondProfond = Hex("171210"),
                    Texte = Hex("FFF6E0"), TexteSecondaire = Hex("F0E2C4"),
                    Or = Hex("F2D38A"),
                    Bordure = new Color(0.95f, 0.80f, 0.52f, 0.9f),
                },
            };

        // ---- Taille des dégâts (hook présentateur de nombres) ----
        public static float EchelleDegats
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(CleEchelleDegats, 1f),
                               EchelleDegatsMin, EchelleDegatsMax);
            set
            {
                PlayerPrefs.SetFloat(CleEchelleDegats, Mathf.Clamp(
                    value, EchelleDegatsMin, EchelleDegatsMax));
                PlayerPrefs.Save();
                ReglagesChanges?.Invoke();
            }
        }

        /// <summary>Taille de police effective d'un nombre de dégâts.
        /// Le critique reste plus gros (règle RO3/Torebia), l'échelle
        /// joueur s'applique par-dessus. Hook pour PresentateurVfx.</summary>
        public static int TailleDegats(int tailleBase, bool critique) =>
            Mathf.Max(10, Mathf.RoundToInt(
                tailleBase * EchelleDegats * (critique ? 1.35f : 1f)));

        // ---- Échelle d'interface + flashs (hooks UI/VFX/caméra) ----
        public static float EchelleInterface
        {
            get => Mathf.Clamp(
                PlayerPrefs.GetFloat(CleEchelleInterface, 1f),
                EchelleInterfaceMin, EchelleInterfaceMax);
            set
            {
                PlayerPrefs.SetFloat(CleEchelleInterface, Mathf.Clamp(
                    value, EchelleInterfaceMin, EchelleInterfaceMax));
                PlayerPrefs.Save();
                AppliquerEchelleInterface();
                ReglagesChanges?.Invoke();
            }
        }

        // Résolutions de référence d'origine par CanvasScaler : on
        // divise par l'échelle, jamais en cascade (appliquer deux
        // fois ne rapetisse pas deux fois). Entrées mortes purgées.
        static readonly Dictionary<int, (CanvasScaler scaler, Vector2 refRes)>
            _scalersOrigine = new Dictionary<int, (CanvasScaler, Vector2)>();

        /// <summary>Applique l'échelle d'interface à tous les canvas
        /// UI ScaleWithScreenSize présents (HUD, fenêtres, cartes,
        /// menus) : referenceResolution / échelle. Avant la passe
        /// totale, ce réglage n'avait AUCUN consommateur (audit
        /// D-09) : le curseur ne changeait rien à l'écran. À rappeler
        /// après création de nouveaux canvas (la fenêtre
        /// Accessibilité le fait périodiquement quand échelle != 1).</summary>
        public static void AppliquerEchelleInterface()
        {
            float echelle = EchelleInterface;
            var morts = new List<int>();
            foreach (var kv in _scalersOrigine)
                if (kv.Value.scaler == null) morts.Add(kv.Key);
            foreach (int id in morts) _scalersOrigine.Remove(id);
            foreach (var scaler in UnityEngine.Object
                         .FindObjectsByType<CanvasScaler>(
                         FindObjectsSortMode.None))
            {
                if (scaler.uiScaleMode
                    != CanvasScaler.ScaleMode.ScaleWithScreenSize)
                    continue;
                int id = scaler.GetInstanceID();
                if (!_scalersOrigine.TryGetValue(id, out var origine)
                    || origine.scaler != scaler)
                {
                    origine = (scaler, scaler.referenceResolution);
                    _scalersOrigine[id] = origine;
                }
                scaler.referenceResolution = origine.refRes / echelle;
            }
        }

        public static bool ReduireFlashs
        {
            get => PlayerPrefs.GetInt(CleReduireFlashs, 0) != 0;
            set
            {
                PlayerPrefs.SetInt(CleReduireFlashs, value ? 1 : 0);
                PlayerPrefs.Save();
                ReglagesChanges?.Invoke();
            }
        }

        // ---- Rebinding ----
        public static ActionRebindableT5 ActionParId(string id)
        {
            foreach (var a in Actions) if (a.Id == id) return a;
            return null;
        }

        /// <summary>Touche effective d'une action (choix joueur sinon
        /// défaut du catalogue).</summary>
        public static Key Touche(string actionId)
        {
            var action = ActionParId(actionId);
            if (action == null) return Key.None;
            int stockee = PlayerPrefs.GetInt(CleTouche + actionId, -1);
            return stockee >= 0 && Enum.IsDefined(typeof(Key), stockee)
                ? (Key)stockee : action.Defaut;
        }

        public static bool Appuyee(string actionId)
        {
            if (CaptureEnCours || SaisieTexteEnCours()) return false;
            return Keyboard.current != null
                && Keyboard.current[Touche(actionId)].wasPressedThisFrame;
        }

        // Même garde que UiFactory.KeyPressed (recherche inventaire,
        // nom de personnage) : les lettres tapées ne déclenchent pas
        // les fenêtres rebindées.
        static bool SaisieTexteEnCours()
        {
            var es = EventSystem.current;
            var sel = es != null ? es.currentSelectedGameObject : null;
            if (sel == null) return false;
            var champ = sel.GetComponent<InputField>();
            return champ != null && champ.isFocused;
        }

        /// <summary>Assigne une touche. Refus explicite si la touche est
        /// déjà prise par une autre action (aucun échange silencieux).</summary>
        public static string DefinirTouche(string actionId, Key touche)
        {
            var action = ActionParId(actionId);
            if (action == null) return "Action inconnue : " + actionId;
            if (touche == Key.None || touche == Key.Escape)
                return "Touche refusée (Échap ferme les fenêtres).";
            if (Array.IndexOf(Reservees, touche) >= 0)
                return $"Touche {touche} réservée au jeu " +
                       "(déplacement, saut, sorts, caméra…) : " +
                       "choisis-en une autre.";
            foreach (var autre in Actions)
                if (autre.Id != actionId && Touche(autre.Id) == touche)
                    return $"Touche {touche} déjà assignée à " +
                           $"« {autre.Libelle} » : libère-la d'abord.";
            PlayerPrefs.SetInt(CleTouche + actionId, (int)touche);
            PlayerPrefs.Save();
            ToucheChangee?.Invoke(actionId, touche);
            ReglagesChanges?.Invoke();
            return $"{action.Libelle} : touche {touche}.";
        }

        public static void ReinitialiserTouches()
        {
            foreach (var a in Actions)
                PlayerPrefs.DeleteKey(CleTouche + a.Id);
            PlayerPrefs.Save();
            ReglagesChanges?.Invoke();
        }

        public static void ReinitialiserTout()
        {
            PlayerPrefs.DeleteKey(CleContraste);
            PlayerPrefs.DeleteKey(CleEchelleDegats);
            PlayerPrefs.DeleteKey(CleEchelleInterface);
            PlayerPrefs.DeleteKey(CleReduireFlashs);
            ReinitialiserTouches();
        }

        // ---- Snapshot sauvegarde v5 (par personnage) ----
        [Serializable]
        public sealed class InstantaneAccessibiliteT5
        {
            public int contraste;
            public float echelleDegats = 1f;
            public float echelleInterface = 1f;
            public bool reduireFlashs;
            public string[] touchesCles = Array.Empty<string>();
            public int[] touchesValeurs = Array.Empty<int>();
        }

        public static InstantaneAccessibiliteT5 Capturer()
        {
            var cles = new List<string>(); var vals = new List<int>();
            foreach (var a in Actions)
                if (PlayerPrefs.HasKey(CleTouche + a.Id))
                {
                    cles.Add(a.Id);
                    vals.Add(PlayerPrefs.GetInt(CleTouche + a.Id));
                }
            return new InstantaneAccessibiliteT5
            {
                contraste = (int)Contraste,
                echelleDegats = EchelleDegats,
                echelleInterface = EchelleInterface,
                reduireFlashs = ReduireFlashs,
                touchesCles = cles.ToArray(),
                touchesValeurs = vals.ToArray(),
            };
        }

        /// <summary>Restaure depuis la sauvegarde v5 du personnage
        /// chargé (les réglages suivent le personnage ; PlayerPrefs
        /// reste le cache global entre sessions).</summary>
        public static void Restaurer(InstantaneAccessibiliteT5 s)
        {
            if (s == null) return;
            Contraste = (ContrasteT5)Mathf.Clamp(s.contraste, 0, 2);
            EchelleDegats = s.echelleDegats;
            EchelleInterface = s.echelleInterface;
            ReduireFlashs = s.reduireFlashs;
            ReinitialiserTouches();
            var cles = s.touchesCles ?? Array.Empty<string>();
            var vals = s.touchesValeurs ?? Array.Empty<int>();
            for (int i = 0; i < Math.Min(cles.Length, vals.Length); i++)
                if (ActionParId(cles[i]) != null
                    && Enum.IsDefined(typeof(Key), vals[i]))
                    PlayerPrefs.SetInt(CleTouche + cles[i], vals[i]);
            PlayerPrefs.Save();
            ReglagesChanges?.Invoke();
        }

        static Color Hex(string h)
        {
            ColorUtility.TryParseHtmlString("#" + h, out var c);
            return c;
        }
    }
}
