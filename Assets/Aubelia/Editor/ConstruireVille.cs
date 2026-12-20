using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
using System.IO;
// Menu : Aubelia > (ancien, ne pas utiliser) Construire la place de la fontaine (URP) — legacy pré-port complet, remplacé par les builders T1-T5.
// Pose les images existantes d'Aubelia (aucun design par code : le code place/éclaire seulement),
// ville vaste et espacée, caméra FOV 20° / 43°, personnage adulte (modèle homme-1, ancre aubergiste).
public static class ConstruireVille {
  static Texture2D Tex(string n){ var t=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Aubelia/Textures/"+n);
    if(t==null) Debug.LogWarning("Texture manquante: "+n); return t; }
  static Material MatImage(string n,bool sol=false){
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
    m.SetTexture("_BaseMap",Tex(n)); m.SetFloat("_Smoothness",0.05f);
    if(!sol){ m.SetFloat("_AlphaClip",1f); m.SetFloat("_Cutoff",0.35f);
      m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Surface",0f); }
    m.SetFloat("_Cull",0f); // double face
    Directory.CreateDirectory("Assets/Aubelia/Materiaux");
    AssetDatabase.CreateAsset(m,"Assets/Aubelia/Materiaux/"+Path.GetFileNameWithoutExtension(n)+".mat");
    return m; }
  // Quad vertical planté au sol : bas de l'image à y=0, hauteur en mètres, largeur selon ratio.
  static GameObject Pose(string nom,string tex,Vector3 pos,float hauteur,bool billboard=false,bool ombre=true){
    var t=Tex(tex); float ratio=t?(float)t.width/t.height:1f;
    var go=GameObject.CreatePrimitive(PrimitiveType.Quad); go.name=nom;
    Object.DestroyImmediate(go.GetComponent<Collider>());
    go.transform.position=pos+Vector3.up*(hauteur/2f);
    go.transform.localScale=new Vector3(hauteur*ratio,hauteur,1f);
    var r=go.GetComponent<MeshRenderer>(); r.sharedMaterial=MatImage(tex);
    r.shadowCastingMode=ombre?ShadowCastingMode.On:ShadowCastingMode.Off; r.receiveShadows=true;
    if(billboard) go.AddComponent<BillboardVertical>();
    return go; }
  [MenuItem("Aubelia/(ancien, ne pas utiliser) Construire la place de la fontaine (URP)")]
  public static void Construire(){
    // --- URP : asset + renderer, ombres douces haute résolution, HDR, MSAA ---
    Directory.CreateDirectory("Assets/Aubelia/URP");
    var renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
    AssetDatabase.CreateAsset(renderer,"Assets/Aubelia/URP/AubeliaRenderer.asset");
    var urp=UniversalRenderPipelineAsset.Create(renderer);
    urp.shadowDistance=90f; urp.shadowCascadeCount=4;
    urp.mainLightShadowmapResolution=4096; urp.supportsHDR=true; urp.msaaSampleCount=4;
    urp.colorGradingMode=ColorGradingMode.HighDynamicRange;
    AssetDatabase.CreateAsset(urp,"Assets/Aubelia/URP/AubeliaURP.asset");
    GraphicsSettings.defaultRenderPipeline=urp;
    QualitySettings.renderPipeline=urp;
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    // --- Environnement : ciel chaud, brume légère, lumière ambiante ---
    RenderSettings.ambientMode=AmbientMode.Trilight;
    RenderSettings.ambientSkyColor=new Color(0.62f,0.74f,0.92f);
    RenderSettings.ambientEquatorColor=new Color(0.85f,0.78f,0.62f);
    RenderSettings.ambientGroundColor=new Color(0.45f,0.40f,0.30f);
    RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
    RenderSettings.fogColor=new Color(0.78f,0.84f,0.92f);
    RenderSettings.fogStartDistance=70f; RenderSettings.fogEndDistance=180f;
    // --- Soleil chaud, ombres douces portées ---
    var soleil=new GameObject("Soleil"); var l=soleil.AddComponent<Light>();
    l.type=LightType.Directional; l.color=new Color(1f,0.90f,0.76f); l.intensity=2.6f;
    l.shadows=LightShadows.Soft; l.shadowStrength=0.75f; l.shadowBias=0.02f; l.shadowNormalBias=0.4f;
    soleil.transform.rotation=Quaternion.Euler(48f,-32f,0f);
    // --- Sol peint existant (image sol_ville), grande place vaste 56x56 m ---
    var sol=GameObject.CreatePrimitive(PrimitiveType.Plane); sol.name="Sol ville (image existante)";
    sol.transform.localScale=new Vector3(5.6f,1f,5.6f);
    var rs=sol.GetComponent<MeshRenderer>(); rs.sharedMaterial=MatImage("sol_ville.png",true);
    rs.receiveShadows=true; rs.shadowCastingMode=ShadowCastingMode.Off;
    // --- Place de la fontaine : fontaine au centre, bâtiments espacés en bordure, cours libres ---
    Pose("Fontaine","fontaine.png",new Vector3(2.6f,0,-2.8f),5.0f);
    Pose("Auberge","auberge.png",new Vector3(-16.8f,0,7.8f),9.5f);
    Pose("Mairie","maire.png",new Vector3(-7.8f,0,19f),10f);
    Pose("Taverne","taverne.png",new Vector3(16f,0,12.3f),9f);
    Pose("Maison 1","maison1.png",new Vector3(-20.7f,0,16.8f),8.5f);
    Pose("Marché","marche.png",new Vector3(17.9f,0,0f),8f);
    Pose("Maison 2","maison2.png",new Vector3(-19f,0,-13f),8.5f);
    Pose("Maison 3","maison1.png",new Vector3(14f,0,-16f),8.5f);
    // Arbres volumétriques Prontera, décor en bordures, centre dégagé
    Pose("Chêne","arbre_chene.png",new Vector3(-10,0,11),7.5f,true);
    Pose("Parasol","arbre_parasol.png",new Vector3(11,0,10),8f,true);
    Pose("Peuplier","arbre_peuplier.png",new Vector3(-12,0,-3),8.5f,true);
    Pose("Chêne 2","arbre_chene.png",new Vector3(13,0,-5),7f,true);
    Pose("Parasol 2","arbre_parasol.png",new Vector3(-7,0,20),7.5f,true);
    Pose("Peuplier 2","arbre_peuplier.png",new Vector3(8,0,21),8.5f,true);
    // Mobilier sobre + lampadaires (point lights chaudes, prêtes pour le soir)
    foreach(var p in new[]{new Vector3(-1.5f,0,-3),new Vector3(9.5f,0,-3),new Vector3(-1.5f,0,4.5f),new Vector3(9.5f,0,4.5f)}){
      Pose("Banc sobre","banc.png",p,1.05f,true);
      var lamp=Pose("Lampadaire","lampadaire.png",p+new Vector3(p.x<0?-2.2f:2.2f,0,0),3.6f,true);
      var pl=new GameObject("Lumière lampadaire"); pl.transform.position=lamp.transform.position+Vector3.up*1.4f;
      var li=pl.AddComponent<Light>(); li.type=LightType.Point; li.color=new Color(1f,0.72f,0.42f);
      li.intensity=6f; li.range=9f; li.shadows=LightShadows.None; }
    Pose("Tonneaux","tonneaux.png",new Vector3(-11,0,14),1.6f,true);
    Pose("Tonneaux 2","tonneaux.png",new Vector3(13,0,14),1.6f,true);
    Pose("Buisson","buisson.png",new Vector3(-8,0,-7),1.1f,true);
    Pose("Buisson 2","buisson.png",new Vector3(9,0,-8),1.1f,true);
    // --- Joueur adulte (homme-1, 1,8 m) + aubergiste ancre de style, même échelle ---
    var joueur=Pose("Joueur (adulte)","joueur_dos.png",new Vector3(6.3f,0,-8f),1.8f,true);
    joueur.AddComponent<JoueurAubelia>();
    Pose("Aubergiste (ancre)","aubergiste.png",new Vector3(-12.5f,0,13),1.75f,true);
    // --- Caméra FOV 20° / 43° + post-traitement URP ---
    var camGo=new GameObject("Caméra Aubelia"); var cam=camGo.AddComponent<Camera>();
    cam.fieldOfView=20f; cam.clearFlags=CameraClearFlags.SolidColor;
    cam.backgroundColor=new Color(0.66f,0.79f,0.94f);
    camGo.tag="MainCamera"; camGo.AddComponent<AudioListener>();
    var rig=camGo.AddComponent<CameraAubelia>(); rig.cible=joueur.transform; rig.distance=42f;
    camGo.AddComponent<CaptureAubelia>();
    var camData=camGo.AddComponent<UniversalAdditionalCameraData>();
    camData.renderPostProcessing=true; camData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    var volGo=new GameObject("Post-traitement (Volume global)");
    var vol=volGo.AddComponent<Volume>(); vol.isGlobal=true; vol.priority=1;
    var prof=ScriptableObject.CreateInstance<VolumeProfile>();
    var bloom=prof.Add<Bloom>(); bloom.intensity.Override(0.35f); bloom.threshold.Override(1.05f);
    var vig=prof.Add<Vignette>(); vig.intensity.Override(0.22f); vig.smoothness.Override(0.55f);
    var col=prof.Add<ColorAdjustments>(); col.postExposure.Override(0.12f);
    col.contrast.Override(6f); col.saturation.Override(10f);
    col.colorFilter.Override(new Color(1f,0.96f,0.90f));
    var tone=prof.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
    AssetDatabase.CreateAsset(prof,"Assets/Aubelia/URP/VolumePlaceFontaine.asset");
    vol.profile=prof;
    Directory.CreateDirectory("Assets/Scenes");
    EditorSceneManager.SaveScene(scene,"Assets/Scenes/PlaceFontaine.unity");
    AssetDatabase.SaveAssets();
    Debug.Log("Aubelia : place de la fontaine construite (URP, FOV 20°, 43°). Play = WASD, F9 = capture.");
  }
  // Batchmode : Unity -batchmode -quit -executeMethod ConstruireVille.Construire
}
