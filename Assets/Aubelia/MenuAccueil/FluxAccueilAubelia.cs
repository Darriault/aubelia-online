using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Video;

// Flux d'ouverture Aubelia : cinématique -> menu d'accueil (Entrer) ->
// sélection de personnage simpliste (design Aubelia obsidienne/or doux,
// contraste doux crème sur charbon chaud) -> monde.
// Transitions en fondu enchaîné entre chaque écran (demande Dave :
// meilleurs fondus entre les scènes, intro gardée telle quelle).
// Les visuels sont des images générées (Assets/Aubelia/MenuAccueil/*.webp),
// aucun design par code : ce script ne fait que brancher les écrans.
public class FluxAccueilAubelia : MonoBehaviour
{
    public string sceneMonde = "CombatPrototype";
    VideoPlayer video;
    GameObject ecranVideo, ecranAccueil, ecranSelection;
    bool enTransition;

    void Start()
    {
        var canvas = new GameObject("CanvasAccueil", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        ecranVideo = Ecran(canvas.transform, "Cinematique");
        var rt = new RenderTexture(1280, 720, 0);
        var img = ecranVideo.AddComponent<RawImage>(); img.texture = rt; PleinEcran(img.rectTransform);
        video = ecranVideo.AddComponent<VideoPlayer>();
        video.source = VideoSource.Url;
        video.url = Path.Combine(Application.streamingAssetsPath, "aubelia-cinematique-ouverture.mp4");
        video.targetTexture = rt;
        // Piste AAC generee du mp4 : jamais entendue (regle Dave,
        // sons reels seulement). Ce flux legacy est remplace par
        // CinematiqueOuvertureT5 + bande-son reelle ; ne pas poser
        // les deux dans la meme scene.
        video.SetDirectAudioMute(0, true);
        video.loopPointReached += _ => MontrerAccueil();
        Bouton(ecranVideo.transform, "Passer la cinématique", new Vector2(0.86f, 0.06f), MontrerAccueil);
        video.Play();

        ecranAccueil = EcranImage(canvas.transform, "MenuAccueil", "MenuAccueil/menu-accueil");
        Bouton(ecranAccueil.transform, "ENTRER DANS LE JEU", new Vector2(0.5f, 0.16f), MontrerSelection, grand: true);
        // Options = paramètres du joueur (caméra basse par défaut, choix
        // isométrique / basse / intermédiaire sauvegardé — décision Dave).
        Bouton(ecranAccueil.transform, "Options", new Vector2(0.39f, 0.055f),
               () => Aubelia.UI.MenuParametresAubelia.Ouvrir());
        Bouton(ecranAccueil.transform, "Quitter", new Vector2(0.61f, 0.055f), Application.Quit);
        ecranAccueil.SetActive(false);

        // Sélection simpliste : l'image laisse une bande sombre propre en bas,
        // les boutons du jeu vivent là, aucun bouton dessiné en double.
        ecranSelection = EcranImage(canvas.transform, "SelectionPersonnage", "MenuAccueil/selection-personnage");
        Bouton(ecranSelection.transform, "ENTRER DANS LE MONDE", new Vector2(0.14f, 0.055f), () => SceneManager.LoadScene(sceneMonde), grand: true);
        Bouton(ecranSelection.transform, "CRÉER UN PERSONNAGE", new Vector2(0.38f, 0.055f), () => Debug.Log("Création"));
        Bouton(ecranSelection.transform, "SUPPRIMER", new Vector2(0.62f, 0.055f), () => Debug.Log("Supprimer"));
        Bouton(ecranSelection.transform, "RETOUR", new Vector2(0.86f, 0.055f), MontrerAccueil);
        ecranSelection.SetActive(false);
    }

    void MontrerAccueil()
    {
        if (enTransition) return;
        var actuel = ecranVideo.activeSelf ? ecranVideo : ecranSelection;
        StartCoroutine(FonduVers(actuel, ecranAccueil, () => { if (video.isPlaying) video.Stop(); }));
    }
    void MontrerSelection()
    {
        if (enTransition) return;
        StartCoroutine(FonduVers(ecranAccueil, ecranSelection, null));
    }

    // Fondu enchaîné doux : l'écran sortant s'efface pendant que l'entrant
    // apparaît par-dessus, aucun flash, aucun écran noir dur entre les deux.
    IEnumerator FonduVers(GameObject sortant, GameObject entrant, System.Action apres)
    {
        enTransition = true;
        var cgSortant = Groupe(sortant);
        var cgEntrant = Groupe(entrant);
        entrant.SetActive(true);
        entrant.transform.SetAsLastSibling();
        cgEntrant.alpha = 0f; cgEntrant.interactable = false; cgEntrant.blocksRaycasts = false;
        cgSortant.interactable = false; cgSortant.blocksRaycasts = false;
        const float duree = 0.8f;
        for (float t = 0f; t < duree; t += Time.unscaledDeltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / duree);
            cgEntrant.alpha = k;
            cgSortant.alpha = 1f - k;
            yield return null;
        }
        cgEntrant.alpha = 1f; cgEntrant.interactable = true; cgEntrant.blocksRaycasts = true;
        cgSortant.alpha = 1f; cgSortant.interactable = true; cgSortant.blocksRaycasts = true;
        sortant.SetActive(false);
        apres?.Invoke();
        enTransition = false;
    }
    CanvasGroup Groupe(GameObject go)
    {
        var cg = go.GetComponent<CanvasGroup>();
        return cg != null ? cg : go.AddComponent<CanvasGroup>();
    }

    GameObject Ecran(Transform parent, string nom)
    {
        var go = new GameObject(nom, typeof(RectTransform));
        go.transform.SetParent(parent, false); PleinEcran(go.GetComponent<RectTransform>()); return go;
    }
    GameObject EcranImage(Transform parent, string nom, string ressource)
    {
        var go = Ecran(parent, nom);
        var img = go.AddComponent<Image>();
        var tex = Resources.Load<Texture2D>(ressource);
        if (tex != null) img.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f);
        img.preserveAspect = false; return go;
    }
    void Bouton(Transform parent, string texte, Vector2 ancre, UnityEngine.Events.UnityAction action, bool grand = false)
    {
        var go = new GameObject(texte, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = ancre; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = grand ? new Vector2(460, 84) : new Vector2(300, 64);
        go.GetComponent<Image>().color = new Color(0.24f, 0.19f, 0.14f, 0.90f); // charbon chaud, contraste doux
        var label = new GameObject("Texte", typeof(RectTransform), typeof(Text));
        label.transform.SetParent(go.transform, false);
        var lrt = label.GetComponent<RectTransform>();
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(16, 4); lrt.offsetMax = new Vector2(-16, -4);
        var t = label.GetComponent<Text>();
        t.text = texte; t.alignment = TextAnchor.MiddleCenter;
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = grand ? 30 : 24; t.color = new Color(0.96f, 0.90f, 0.78f); // crème doux
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 14; t.resizeTextMaxSize = t.fontSize;
        go.GetComponent<Button>().onClick.AddListener(action);
    }
    void PleinEcran(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }
}
