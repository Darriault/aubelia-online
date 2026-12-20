using System;
using UnityEngine;

/// <summary>
/// Réglages du joueur Aubelia, sauvegardés entre les sessions (PlayerPrefs).
///
/// Décision de Dave (2026-12-15) : « On y va avec la basse mais on ajoutera
/// l'option de choisir au joueur dans les paramètres, ça ferait un bon
/// compromis, mais de base ça va être basse direct. »
/// Donc : caméra basse MMORPG par défaut, et le joueur peut choisir
/// isométrique / basse / intermédiaire dans les paramètres (Échap en jeu,
/// ou bouton Options du menu d'accueil). Le choix est sauvegardé et
/// réappliqué à chaque démarrage.
/// </summary>
public static class ReglagesAubelia
{
    public const int CameraIso = 0;
    public const int CameraBasse = 1;
    public const int CameraIntermediaire = 2;

    /// <summary>Caméra MMORPG normale, seul choix (Dave,
    /// 2026-12-19 : « caméra MMORPG normale départ seulement,
    /// enlever autres choix menus paramètres »).</summary>
    public const int CameraParDefaut = CameraBasse;

    const string CleCamera = "Aubelia.Reglages.CameraPreset.v2";
    const string CleSculptes = "Aubelia.Reglages.PersonnagesSculptes";
    const string CleQueteSelectionnee =
        "Aubelia.Guidage.QueteSelectionnee";
    const string CleSuiviVisible = "Aubelia.Reglages.SuiviQuetesVisible";
    const string CleMinimapVisible = "Aubelia.Reglages.MinimapVisible";
    const string CleVolumeGeneral = "Aubelia.Reglages.VolumeGeneral";
    const string CleVolumeMusique = "Aubelia.Reglages.VolumeMusique";
    const string CleVolumeEffets = "Aubelia.Reglages.VolumeEffets";
    const string CleVolumeInterface = "Aubelia.Reglages.VolumeInterface";
    const string CleVolumeAmbiance = "Aubelia.Reglages.VolumeAmbiance";

    public static readonly string[] NomsCamera =
    {
        "Top-Down ARPG (Lost Ark)",
        "Basse (MMORPG)",
        "Intermédiaire"
    };

    public static readonly string[] DescriptionsCamera =
    {
        "Vue du dessus façon Lost Ark (~51° fixe) : grande lisibilité des zones " +
        "et des packs, transparence auto des arbres/toits, visée souris et zoom molette.",
        "Vue basse MMORPG classique : horizon visible, caméra orbitale libre, " +
        "bâtiments et personnage plus présents.",
        "Compromis entre les deux : plus de recul que la basse, " +
        "plus d'horizon que le top-down."
    };

    /// <summary>Déclenché quand le joueur change de caméra (paramètres ou F1/F2/F3/V).</summary>
    public static event Action<int> CameraChangee;

    /// <summary>Preset en vigueur : toujours la caméra MMORPG
    /// normale (ancien choix sauvegardé ignoré).</summary>
    public static int PresetCamera => CameraBasse;

    /// <summary>Vrai si le joueur a déjà fait un choix explicite.</summary>
    public static bool CameraChoisieParJoueur => PlayerPrefs.HasKey(CleCamera);

    /// <summary>Vrai si le mode actif est la caméra Top-Down (Lost Ark).</summary>
    public static bool EstTopDown => PresetCamera == CameraIso;

    /// <summary>Enregistre le choix du joueur et prévient la caméra en jeu.</summary>
    public static void DefinirPresetCamera(int preset)
    {
        // Seule la caméra MMORPG normale existe (Dave).
        preset = CameraBasse;
        bool change = !PlayerPrefs.HasKey(CleCamera) ||
                      PlayerPrefs.GetInt(CleCamera) != preset;
        PlayerPrefs.SetInt(CleCamera, preset);
        PlayerPrefs.Save();
        if (change) CameraChangee?.Invoke(preset);
    }

    // --- Personnages sculptes (direction validee par Dave 2026-12-16) ---
    // Defaut : active. La bascule reste progressive et sure : un prefab
    // ou un clip absent retombe automatiquement sur le sprite
    // (PresentationSculptee), ce reglage est le filet de securite global
    // pour revenir aux sprites partout sans reconstruire la scene.
    // PlayerPrefs seulement : la sauvegarde de partie n'est pas touchee.

    /// <summary>Declenche quand le joueur bascule sculptes / sprites.</summary>
    public static event Action<bool> PersonnagesSculptesChange;

    /// <summary>Vrai si les personnages sculptes sont autorises (defaut).</summary>
    public static bool PersonnagesSculptes =>
        PlayerPrefs.GetInt(CleSculptes, 1) != 0;

    /// <summary>Enregistre le choix et previent les personnages en jeu.</summary>
    public static void DefinirPersonnagesSculptes(bool actif)
    {
        bool change = PersonnagesSculptes != actif;
        PlayerPrefs.SetInt(CleSculptes, actif ? 1 : 0);
        PlayerPrefs.Save();
        if (change) PersonnagesSculptesChange?.Invoke(actif);
    }

    // --- Guidage des quêtes (Dave, 2026-12-19 soir) ---
    // Plus de boussole ni d'option boussole : seule la flèche
    // haut-centre guide, et seulement quand une quête est
    // active (voir HudCombatT1.Guidage).

    // Quête sélectionnée dans le livre (Dave, 2026-12-19) :
    // cliquer une quête la suit et la flèche de guidage
    // la montre en priorité. PlayerPrefs seulement.
    public static string QueteSelectionneeGuidage =>
        PlayerPrefs.GetString(CleQueteSelectionnee, "");

    public static void DefinirQueteSelectionneeGuidage(string id)
    {
        PlayerPrefs.SetString(CleQueteSelectionnee, id ?? "");
        PlayerPrefs.Save();
    }

    // Interface (menu complet, Dave 2026-12-19) : suivi des
    // quêtes et minimap affichés ou masqués, choix PlayerPrefs.
    public static event Action InterfaceChangee;

    public static bool SuiviQuetesVisible =>
        PlayerPrefs.GetInt(CleSuiviVisible, 1) != 0;

    public static void DefinirSuiviQuetesVisible(bool visible)
    {
        PlayerPrefs.SetInt(CleSuiviVisible, visible ? 1 : 0);
        PlayerPrefs.Save();
        InterfaceChangee?.Invoke();
    }

    public static bool MinimapVisible =>
        PlayerPrefs.GetInt(CleMinimapVisible, 1) != 0;

    public static void DefinirMinimapVisible(bool visible)
    {
        PlayerPrefs.SetInt(CleMinimapVisible, visible ? 1 : 0);
        PlayerPrefs.Save();
        InterfaceChangee?.Invoke();
    }

    // --- Volumes audio (passe totale 2026-12-16) ---
    // Multiplicateurs 0..1 persistés, défaut 1 = niveaux actuels du
    // jeu (aucun changement audible tant que le joueur ne touche à
    // rien). Source unique PlayerPrefs, comme la caméra : les champs
    // volumeMusique/volumeEffets de DonneesReglagesT1 sont morts
    // (jamais lus) et ne doivent pas redevenir une 2e source.
    // L'écran Paramètres (lot interface) branche curseurs/boutons
    // sur ces propriétés ; le moteur audio écoute VolumesChanges.

    /// <summary>Déclenché quand un volume change (moteur audio).</summary>
    public static event Action VolumesChanges;

    static float LireVolume(string cle)
    {
        float v = PlayerPrefs.GetFloat(cle, 1f);
        // NaN/Infini (PlayerPrefs corrompu) = retour au défaut, jamais
        // un volume NaN qui rendrait tout le jeu muet sans raison.
        if (float.IsNaN(v) || float.IsInfinity(v)) return 1f;
        return Mathf.Clamp01(v);
    }

    static void EcrireVolume(string cle, float valeur)
    {
        if (float.IsNaN(valeur) || float.IsInfinity(valeur))
            valeur = 1f;
        valeur = Mathf.Clamp01(valeur);
        bool change = !PlayerPrefs.HasKey(cle)
                      || Mathf.Abs(LireVolume(cle) - valeur) > 0.0001f;
        PlayerPrefs.SetFloat(cle, valeur);
        PlayerPrefs.Save();
        if (change) VolumesChanges?.Invoke();
    }

    /// <summary>Volume général (AudioListener) : couvre aussi les
    /// émetteurs des directeurs T1-T5 et la fontaine.</summary>
    public static float VolumeGeneral
    {
        get => LireVolume(CleVolumeGeneral);
        set => EcrireVolume(CleVolumeGeneral, value);
    }

    public static float VolumeMusique
    {
        get => LireVolume(CleVolumeMusique);
        set => EcrireVolume(CleVolumeMusique, value);
    }

    /// <summary>Effets 3D (pas, armes, impacts, sorts).</summary>
    public static float VolumeEffets
    {
        get => LireVolume(CleVolumeEffets);
        set => EcrireVolume(CleVolumeEffets, value);
    }

    public static float VolumeInterface
    {
        get => LireVolume(CleVolumeInterface);
        set => EcrireVolume(CleVolumeInterface, value);
    }

    /// <summary>Nappes d'ambiance (vent, oiseaux, grillons, pluie).</summary>
    public static float VolumeAmbiance
    {
        get => LireVolume(CleVolumeAmbiance);
        set => EcrireVolume(CleVolumeAmbiance, value);
    }
}
