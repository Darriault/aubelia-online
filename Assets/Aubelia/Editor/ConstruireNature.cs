using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
using System.IO;
using Aubelia.UI; // palette unique AubeliaPalette (fusion 2026-12-15)
// Menu : Aubelia > (ancien, ne pas utiliser) Construire la clairière nature peinte (URP) — legacy pré-port complet, remplacé par les builders T1-T5.
// Direction artistique 2026-12-15 : nature réaliste mais peinte, style dessiné
// et palette originale Aubelia conservés (obsidienne/or/crème/charbon chaud).
// Aucun design par code : les visuels sont les images de NaturePeinte/Textures
// (planche + sols générés en image, découpés par Tools/preparer_nature_peinte.py)
// et le personnage original inchangé (joueur_dos + aubergiste ancre de style).
// Le code place, éclaire et intègre seulement.
public static class ConstruireNature {
  const string TEX = "Assets/Aubelia/NaturePeinte/Textures/";
  const string MAT = "Assets/Aubelia/NaturePeinte/Materiaux/";
  static Texture2D Tex(string chemin){ var t=AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    if(t==null) Debug.LogWarning("Texture manquante: "+chemin); return t; }
  static System.Collections.Generic.Dictionary<string,Material> cache=
    new System.Collections.Generic.Dictionary<string,Material>();
  static Material Mat(string nom,string cheminTex,bool alphaClip,Vector2 tuile){
    if(cache.ContainsKey(nom)) return cache[nom];
    Directory.CreateDirectory(MAT);
    string chemin = MAT+nom+".mat";
    AssetDatabase.DeleteAsset(chemin);
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
    m.SetTexture("_BaseMap",Tex(cheminTex));
    m.SetTextureScale("_BaseMap",tuile);
    m.SetFloat("_Smoothness",0.04f); m.SetFloat("_Cull",0f);
    if(alphaClip){ m.SetFloat("_AlphaClip",1f); m.SetFloat("_Cutoff",0.4f);
      m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Surface",0f); }
    AssetDatabase.CreateAsset(m,chemin);
    cache[nom]=m;
    return m; }
  // Quad vertical planté au sol : bas de l'image à y=0 (pivot parent au sol,
  // pour le vent ancré), hauteur en mètres, largeur selon le ratio de l'image.
  static GameObject Pose(string nom,string tex,Vector3 pos,float hauteur,
                         bool billboard=false,bool vent=false,float yaw=0f){
    string cheminTex=tex.StartsWith("Textures/")?"Assets/Aubelia/"+tex:TEX+tex;
    var t=Tex(cheminTex); float ratio=t?(float)t.width/t.height:1f;
    var parent=new GameObject(nom); parent.transform.position=pos;
    parent.transform.rotation=Quaternion.Euler(0f,yaw,0f);
    var go=GameObject.CreatePrimitive(PrimitiveType.Quad); go.name=nom+" (image)";
    Object.DestroyImmediate(go.GetComponent<Collider>());
    go.transform.SetParent(parent.transform,false);
    go.transform.localPosition=Vector3.up*(hauteur/2f);
    go.transform.localScale=new Vector3(hauteur*ratio,hauteur,1f);
    var r=go.GetComponent<MeshRenderer>();
    r.sharedMaterial=Mat(Path.GetFileNameWithoutExtension(tex),cheminTex,true,Vector2.one);
    r.shadowCastingMode=ShadowCastingMode.On; r.receiveShadows=true;
    if(billboard) parent.AddComponent<BillboardVertical>();
    if(vent) parent.AddComponent<VentNature>();
    return parent; }
  // Arbre volumétrique : 3 plans croisés de la même image peinte (volume lu
  // en 3/4 comme RO3, sans régénérer ni déformer l'art), vent ancré au sol.
  static void Arbre(string nom,string tex,Vector3 pos,float hauteur){
    var racine=new GameObject(nom); racine.transform.position=pos;
    racine.AddComponent<VentNature>();
    for(int i=0;i<3;i++){
      var p=Pose(nom+" plan "+i,tex,Vector3.zero,hauteur,false,false,i*60f);
      p.transform.SetParent(racine.transform,false); }
    var col=racine.AddComponent<CapsuleCollider>();
    col.radius=0.45f; col.height=hauteur*0.55f; col.center=Vector3.up*(hauteur*0.27f); }
  // Parterre fleuri : décalque plat au sol (l'image est déjà en vue plongeante).
  static void Parterre(string tex,Vector3 pos,float largeur,float yaw){
    var t=Tex(TEX+tex); float ratio=t?(float)t.height/t.width:0.55f;
    var go=GameObject.CreatePrimitive(PrimitiveType.Quad); go.name="Parterre "+tex;
    Object.DestroyImmediate(go.GetComponent<Collider>());
    go.transform.position=pos+Vector3.up*0.03f;
    go.transform.rotation=Quaternion.Euler(90f,yaw,0f);
    go.transform.localScale=new Vector3(largeur,largeur*ratio,1f);
    var r=go.GetComponent<MeshRenderer>();
    r.sharedMaterial=Mat(Path.GetFileNameWithoutExtension(tex),TEX+tex,true,Vector2.one);
    r.shadowCastingMode=ShadowCastingMode.Off; r.receiveShadows=true; }

  [MenuItem("Aubelia/(ancien, ne pas utiliser) Construire la clairière nature peinte (URP)")]
  public static void Construire(){
    // --- URP : réutilise l'asset ville s'il existe, sinon crée le sien ---
    var urp=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(
      "Assets/Aubelia/URP/AubeliaURP.asset");
    if(urp==null){
      Directory.CreateDirectory("Assets/Aubelia/URP");
      var renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
      AssetDatabase.CreateAsset(renderer,"Assets/Aubelia/URP/AubeliaRenderer.asset");
      urp=UniversalRenderPipelineAsset.Create(renderer);
      urp.shadowDistance=90f; urp.shadowCascadeCount=4;
      urp.mainLightShadowmapResolution=4096; urp.supportsHDR=true; urp.msaaSampleCount=4;
      urp.colorGradingMode=ColorGradingMode.HighDynamicRange;
      AssetDatabase.CreateAsset(urp,"Assets/Aubelia/URP/AubeliaURP.asset"); }
    GraphicsSettings.defaultRenderPipeline=urp;
    QualitySettings.renderPipeline=urp;
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);

    // --- Lumière nature peinte : soleil or/crème, ambiante palette, brume douce ---
    RenderSettings.ambientMode=AmbientMode.Trilight;
    RenderSettings.ambientSkyColor=AubeliaPalette.CielCreme;
    RenderSettings.ambientEquatorColor=AubeliaPalette.Creme;
    RenderSettings.ambientGroundColor=AubeliaPalette.CharbonChaud;
    RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
    RenderSettings.fogColor=new Color(0.86f,0.88f,0.80f); // brume crème-verte
    RenderSettings.fogStartDistance=55f; RenderSettings.fogEndDistance=150f;
    var soleil=new GameObject("Soleil or (fin d'après-midi)");
    var l=soleil.AddComponent<Light>();
    l.type=LightType.Directional; l.color=AubeliaPalette.Soleil; l.intensity=2.7f;
    l.shadows=LightShadows.Soft; l.shadowStrength=0.72f; // ombres charbon, pas noires
    l.shadowBias=0.02f; l.shadowNormalBias=0.4f;
    soleil.transform.rotation=Quaternion.Euler(46f,-38f,0f);

    // --- Sol d'herbe peinte répétable, grande clairière 72x72 m, centre dégagé ---
    var sol=GameObject.CreatePrimitive(PrimitiveType.Plane); sol.name="Sol herbe peinte";
    sol.transform.localScale=new Vector3(7.2f,1f,7.2f);
    var rs=sol.GetComponent<MeshRenderer>();
    rs.sharedMaterial=Mat("sol_herbe_peinte",TEX+"sol_herbe_peinte.png",false,new Vector2(11f,11f));
    rs.receiveShadows=true; rs.shadowCastingMode=ShadowCastingMode.Off;

    // --- Chemin de terre organique large : ruban de segments courbes,
    //     ornières dans le sens de la marche, bords fondus par les parterres ---
    var matChemin=Mat("sol_chemin_peint",TEX+"sol_chemin_peint.png",false,new Vector2(1f,1.6f));
    Vector3[] courbe={ new Vector3(-34,0,10), new Vector3(-18,0,5), new Vector3(-4,0,7),
                       new Vector3(10,0,3), new Vector3(24,0,-2), new Vector3(36,0,-6) };
    for(int i=0;i<courbe.Length-1;i++){
      var a=courbe[i]; var b=courbe[i+1]; var milieu=(a+b)/2f;
      float longueur=Vector3.Distance(a,b)+1.5f;
      float angle=Mathf.Atan2(b.x-a.x,b.z-a.z)*Mathf.Rad2Deg;
      var seg=GameObject.CreatePrimitive(PrimitiveType.Quad); seg.name="Chemin segment "+i;
      Object.DestroyImmediate(seg.GetComponent<Collider>());
      seg.transform.position=milieu+Vector3.up*0.02f;
      seg.transform.rotation=Quaternion.Euler(90f,angle,0f);
      seg.transform.localScale=new Vector3(5.2f,longueur,1f);
      var r=seg.GetComponent<MeshRenderer>(); r.sharedMaterial=matChemin;
      r.shadowCastingMode=ShadowCastingMode.Off; r.receiveShadows=true; }

    // --- Nature en bordures seulement (règle RO3 : centre libre pour combattre) ---
    Arbre("Chêne peint","chene_peint.png",new Vector3(-16,0,16),9.5f);
    Arbre("Chêne peint 2","chene_peint.png",new Vector3(18,0,15),8.5f);
    Arbre("Pin parasol","pin_parasol_peint.png",new Vector3(-24,0,-6),8f);
    Arbre("Pin parasol 2","pin_parasol_peint.png",new Vector3(13,0,-16),7.5f);
    Arbre("Peuplier","peuplier_peint.png",new Vector3(-8,0,24),10f);
    Arbre("Peuplier 2","peuplier_peint.png",new Vector3(26,0,8),9f);
    Arbre("Peuplier 3","peuplier_peint.png",new Vector3(-27,0,14),9.5f);
    Pose("Arbre fruitier","arbre_fruitier.png",new Vector3(-13,0,-13),4.6f,true,true);
    Pose("Arbre fruitier 2","arbre_fruitier.png",new Vector3(22,0,-11),4.2f,true,true);
    Pose("Buisson fleuri","buisson_fleuri.png",new Vector3(-11,0,12),1.5f,true,true);
    Pose("Buisson fleuri 2","buisson_fleuri.png",new Vector3(9,0,13),1.3f,true,true);
    Pose("Buisson fleuri 3","buisson_fleuri.png",new Vector3(16,0,-8),1.4f,true,true);
    Pose("Souche champignons","souche_champignons.png",new Vector3(-19,0,2),1.7f,true,false);
    Pose("Souche champignons 2","souche_champignons.png",new Vector3(6,0,-14),1.5f,true,false);
    // Parterres fleuris : bord de chemin + pieds d'arbres, jamais dans le passage
    Parterre("parterre_fleuri_1.png",new Vector3(-9,0,10.5f),7f,15f);
    Parterre("parterre_fleuri_2.png",new Vector3(4,0,-0.5f),6.5f,-20f);
    Parterre("parterre_fleuri_3.png",new Vector3(15,0,7.5f),7f,40f);
    Parterre("parterre_fleuri_1.png",new Vector3(-16,0,13f),8f,-35f);
    Parterre("parterre_fleuri_2.png",new Vector3(18,0,12f),7.5f,70f);
    Parterre("parterre_fleuri_3.png",new Vector3(-5,0,-11f),6f,10f);

    // --- Personnage dessiné ORIGINAL inchangé (adulte 1,8 m) + aubergiste ancre ---
    var joueur=Pose("Joueur (dessin original)","Textures/joueur_dos.png",
                    new Vector3(2,0,-4),1.8f,true,false);
    joueur.AddComponent<JoueurAubelia>();
    Pose("Aubergiste (ancre de style)","Textures/aubergiste.png",
         new Vector3(-4,0,-6),1.75f,true,false);

    // --- Caméra validée FOV 20° / 43° + post palette Aubelia ---
    var camGo=new GameObject("Caméra Aubelia"); var cam=camGo.AddComponent<Camera>();
    cam.fieldOfView=20f; cam.clearFlags=CameraClearFlags.SolidColor;
    cam.backgroundColor=AubeliaPalette.CielCreme;
    camGo.tag="MainCamera"; camGo.AddComponent<AudioListener>();
    var rig=camGo.AddComponent<CameraAubelia>(); rig.cible=joueur.transform; rig.distance=42f;
    camGo.AddComponent<CaptureAubelia>();
    var camData=camGo.AddComponent<UniversalAdditionalCameraData>();
    camData.renderPostProcessing=true;
    camData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    var volGo=new GameObject("Post-traitement nature peinte (Volume global)");
    var vol=volGo.AddComponent<Volume>(); vol.isGlobal=true; vol.priority=1;
    var prof=ScriptableObject.CreateInstance<VolumeProfile>();
    var bloom=prof.Add<Bloom>(); bloom.intensity.Override(0.28f); bloom.threshold.Override(1.1f);
    var vig=prof.Add<Vignette>(); vig.intensity.Override(0.18f); vig.smoothness.Override(0.6f);
    vig.color.Override(AubeliaPalette.CharbonChaud);
    var col=prof.Add<ColorAdjustments>(); col.postExposure.Override(0.1f);
    col.contrast.Override(4f); col.saturation.Override(8f); // contraste doux (Dave)
    col.colorFilter.Override(new Color(1f,0.96f,0.89f));    // voile crème/or
    var tone=prof.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
    AssetDatabase.DeleteAsset("Assets/Aubelia/URP/VolumeNaturePeinte.asset");
    AssetDatabase.CreateAsset(prof,"Assets/Aubelia/URP/VolumeNaturePeinte.asset");
    vol.profile=prof;
    Directory.CreateDirectory("Assets/Scenes");
    EditorSceneManager.SaveScene(scene,"Assets/Scenes/ClairiereNature.unity");
    AssetDatabase.SaveAssets();
    Debug.Log("Aubelia : clairière nature peinte construite (URP, FOV 20°, 43°). Play = WASD, F9 = capture.");
  }
  // Batchmode : Unity -batchmode -quit -executeMethod ConstruireNature.Construire
}
