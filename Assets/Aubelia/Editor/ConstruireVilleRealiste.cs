using UnityEngine; using UnityEditor; using UnityEditor.SceneManagement;
using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;
using System.IO; using System.Collections.Generic;
// Menu : Aubelia > (ancien, ne pas utiliser) Construire la place realiste (URP PBR) — legacy pré-port complet, remplacé par les builders T1-T5.
// Design 100 % en images (planches generees, decoupees par Tools/decoupe_et_pbr.py).
// Ce code ne designe rien : il pose, eclaire, branche les cartes PBR et les collisions.
// Camera validee par Dave : FOV 20 deg, inclinaison 43 deg, personnage adulte 1,8 m.
public static class ConstruireVilleRealiste {
  const string TR = "Assets/Aubelia/TexturesRealistes/";
  static Texture2D Tex(string chemin){ var t=AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    if(t==null) Debug.LogWarning("Texture manquante: "+chemin); return t; }
  static void ImportDonnees(){ // normales en linear, pas en sRGB
    foreach(var f in Directory.GetFiles("Assets/Aubelia/TexturesRealistes","*.png",SearchOption.AllDirectories)){
      var chemin=f.Replace('\\','/');
      if(chemin.Contains("/Sources/")) continue;
      var imp=AssetImporter.GetAtPath(chemin) as TextureImporter; if(imp==null) continue;
      bool donnees=chemin.Contains("_Normal")||chemin.Contains("_Roughness")
                ||chemin.Contains("_Occlusion")||chemin.Contains("_MetalSmooth");
      var type=chemin.Contains("_Normal")?TextureImporterType.NormalMap:TextureImporterType.Default;
      if(imp.textureType!=type||imp.sRGBTexture==donnees||!imp.alphaIsTransparency){
        imp.textureType=type; imp.sRGBTexture=!donnees; imp.alphaIsTransparency=true;
        imp.mipmapEnabled=true; imp.anisoLevel=8; imp.SaveAndReimport(); } } }
  static Material MatPBR(string nom,string dossier,bool alphaClip,Vector2 tuilage){
    var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));
    m.SetTexture("_BaseMap",Tex(dossier+nom+".png"));
    m.SetTexture("_BumpMap",Tex(dossier+nom+"_Normal.png")); m.SetFloat("_BumpScale",0.85f);
    m.EnableKeyword("_NORMALMAP");
    m.SetTexture("_MetallicGlossMap",Tex(dossier+nom+"_MetalSmooth.png"));
    m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.SetFloat("_Smoothness",1f); m.SetFloat("_Metallic",1f);
    m.SetTexture("_OcclusionMap",Tex(dossier+nom+"_Occlusion.png"));
    m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_OcclusionStrength",0.75f);
    foreach(var p in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_OcclusionMap"})
      m.SetTextureScale(p,tuilage);
    if(alphaClip){ m.SetFloat("_AlphaClip",1f); m.SetFloat("_Cutoff",0.42f);
      m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Surface",0f); }
    m.SetFloat("_Cull",0f); // double face : jamais de trou vu de dos
    Directory.CreateDirectory("Assets/Aubelia/MateriauxRealistes");
    var chemin="Assets/Aubelia/MateriauxRealistes/"+nom+".mat";
    AssetDatabase.DeleteAsset(chemin); AssetDatabase.CreateAsset(m,chemin);
    return m; }
  // Quad vertical plante au sol (bas de l'image a y=0), hauteur en metres.
  static GameObject Pose(string nom,string tex,Vector3 pos,float hauteur,
                         bool billboard=false,bool croise=false,float yaw=0f,bool collider=false){
    var t=Tex(TR+tex+".png"); float ratio=t?(float)t.width/t.height:1f;
    var parent=new GameObject(nom); parent.transform.position=pos;
    parent.transform.rotation=Quaternion.Euler(0,yaw,0);
    int n=croise?2:1;
    for(int i=0;i<n;i++){
      var go=GameObject.CreatePrimitive(PrimitiveType.Quad); go.name=nom+(croise?"_croix"+i:"");
      Object.DestroyImmediate(go.GetComponent<Collider>());
      go.transform.SetParent(parent.transform,false);
      go.transform.localPosition=Vector3.up*(hauteur/2f);
      go.transform.localRotation=Quaternion.Euler(0,i*90f,0);
      go.transform.localScale=new Vector3(hauteur*ratio,hauteur,1f);
      var r=go.GetComponent<MeshRenderer>();
      r.sharedMaterial=MatPBR(tex,TR,true,Vector2.one);
      r.shadowCastingMode=ShadowCastingMode.On; r.receiveShadows=true; }
    if(billboard) parent.AddComponent<BillboardVertical>();
    if(collider){ var bc=parent.AddComponent<BoxCollider>();
      bc.center=new Vector3(0,hauteur*0.42f,0);
      bc.size=new Vector3(hauteur*ratio*0.82f,hauteur*0.84f,hauteur*ratio*0.55f); }
    return parent; }
  static GameObject Sol(string nom,string tuile,Vector3 pos,Vector2 taille,float rep,float y,float yaw=0f){
    var go=GameObject.CreatePrimitive(PrimitiveType.Plane); go.name=nom;
    Object.DestroyImmediate(go.GetComponent<Collider>());
    go.transform.position=pos+Vector3.up*y; go.transform.rotation=Quaternion.Euler(0,yaw,0);
    go.transform.localScale=new Vector3(taille.x/10f,1f,taille.y/10f);
    var r=go.GetComponent<MeshRenderer>();
    r.sharedMaterial=MatPBR(tuile,TR+"Materiaux/",false,new Vector2(rep,rep*taille.y/taille.x));
    r.receiveShadows=true; r.shadowCastingMode=ShadowCastingMode.Off;
    return go; }
  static GameObject Disque(string nom,string tuile,Vector3 pos,float rayon,float rep,float y){
    int seg=48; var verts=new List<Vector3>{Vector3.zero}; var uv=new List<Vector2>{new Vector2(.5f,.5f)};
    var tris=new List<int>();
    for(int i=0;i<=seg;i++){ float a=i/(float)seg*Mathf.PI*2f;
      verts.Add(new Vector3(Mathf.Cos(a)*rayon,0,Mathf.Sin(a)*rayon));
      uv.Add(new Vector2(Mathf.Cos(a)*.5f+.5f,Mathf.Sin(a)*.5f+.5f)); }
    for(int i=1;i<=seg;i++){ tris.Add(0); tris.Add(i+1); tris.Add(i); }
    var mesh=new Mesh(); mesh.SetVertices(verts); mesh.SetUVs(0,uv); mesh.SetTriangles(tris,0);
    mesh.RecalculateNormals();
    var go=new GameObject(nom); go.transform.position=pos+Vector3.up*y;
    go.AddComponent<MeshFilter>().sharedMesh=mesh;
    var r=go.AddComponent<MeshRenderer>();
    r.sharedMaterial=MatPBR(tuile,TR+"Materiaux/",false,new Vector2(rep,rep));
    r.receiveShadows=true; return go; }
  [MenuItem("Aubelia/(ancien, ne pas utiliser) Construire la place realiste (URP PBR)")]
  public static void Construire(){
    AssetDatabase.Refresh(); ImportDonnees();
    // --- URP : ombres douces 4096, 4 cascades, HDR, MSAA x4 ---
    Directory.CreateDirectory("Assets/Aubelia/URP");
    AssetDatabase.DeleteAsset("Assets/Aubelia/URP/AubeliaRendererRealiste.asset");
    AssetDatabase.DeleteAsset("Assets/Aubelia/URP/AubeliaURPRealiste.asset");
    var renderer=ScriptableObject.CreateInstance<UniversalRendererData>();
    AssetDatabase.CreateAsset(renderer,"Assets/Aubelia/URP/AubeliaRendererRealiste.asset");
    var urp=UniversalRenderPipelineAsset.Create(renderer);
    urp.shadowDistance=110f; urp.shadowCascadeCount=4;
    urp.mainLightShadowmapResolution=4096; urp.supportsHDR=true; urp.msaaSampleCount=4;
    urp.colorGradingMode=ColorGradingMode.HighDynamicRange;
    AssetDatabase.CreateAsset(urp,"Assets/Aubelia/URP/AubeliaURPRealiste.asset");
    GraphicsSettings.defaultRenderPipeline=urp; QualitySettings.renderPipeline=urp;
    var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
    // --- Ciel chaud, brume legere, ambiante trilight ---
    RenderSettings.ambientMode=AmbientMode.Trilight;
    RenderSettings.ambientSkyColor=new Color(0.60f,0.72f,0.92f);
    RenderSettings.ambientEquatorColor=new Color(0.88f,0.79f,0.62f);
    RenderSettings.ambientGroundColor=new Color(0.42f,0.40f,0.28f);
    RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
    RenderSettings.fogColor=new Color(0.78f,0.84f,0.92f);
    RenderSettings.fogStartDistance=80f; RenderSettings.fogEndDistance=200f;
    var soleil=new GameObject("Soleil"); var l=soleil.AddComponent<Light>();
    l.type=LightType.Directional; l.color=new Color(1f,0.89f,0.74f); l.intensity=2.7f;
    l.shadows=LightShadows.Soft; l.shadowStrength=0.72f; l.shadowBias=0.02f; l.shadowNormalBias=0.35f;
    soleil.transform.rotation=Quaternion.Euler(47f,-34f,0f);
    var remplissage=new GameObject("Remplissage ciel"); var fl=remplissage.AddComponent<Light>();
    fl.type=LightType.Directional; fl.color=new Color(0.62f,0.74f,0.95f); fl.intensity=0.35f;
    fl.shadows=LightShadows.None; remplissage.transform.rotation=Quaternion.Euler(60f,140f,0f);
    // --- Sols PBR : prairie vaste, place pavee, chemins de terre larges ---
    Sol("Prairie","herbe_prairie",Vector3.zero,new Vector2(150,150),38f,0f);
    Disque("Place pavee","paves_place",new Vector3(0,0,8),14f,6.5f,0.04f);
    Sol("Chemin sud","chemin_terre",new Vector3(0,0,-26),new Vector2(5,38),2f,0.02f);
    Sol("Chemin est champs","chemin_terre",new Vector3(30,0,-8),new Vector2(38,5),10f,0.02f);
    // chemins de terre larges devant chaque porte, relies a la place
    Sol("Chemin mairie","chemin_terre",new Vector3(0,0,24),new Vector2(5,12),2f,0.02f);
    Sol("Chemin auberge","chemin_terre",new Vector3(-14,0,17),new Vector2(5,15),2f,0.02f,38f);
    Sol("Chemin taverne","chemin_terre",new Vector3(14,0,17),new Vector2(5,15),2f,0.02f,-38f);
    Sol("Chemin maison","chemin_terre",new Vector3(-19,0,2),new Vector2(5,14),2f,0.02f,80f);
    Sol("Chemin marche","chemin_terre",new Vector3(18,0,0),new Vector2(5,14),2f,0.02f,-80f);
    // --- Fontaine au centre, batiments espaces en bordure, cours libres ---
    Pose("Fontaine","fontaine",new Vector3(0,0,8),5.2f,collider:true);
    Pose("Mairie","mairie",new Vector3(0,0,28),14f,collider:true);
    Pose("Auberge","auberge",new Vector3(-19,0,20),12f,yaw:14f,collider:true);
    Pose("Taverne","taverne",new Vector3(19,0,20),11.5f,yaw:-14f,collider:true);
    Pose("Maison colombages","maison_colombages",new Vector3(-26,0,0),10f,yaw:22f,collider:true);
    Pose("Marche","marche",new Vector3(25,0,-1),9f,yaw:-20f,collider:true);
    Pose("Maison 2","maison_colombages",new Vector3(-22,0,-18),9.5f,yaw:28f,collider:true);
    // --- Arbres en quads croises (volume sous tous les angles), decor en bordures ---
    Pose("Chene","arbre_chene",new Vector3(-15,0,18),10f,croise:true);
    Pose("Parasol","arbre_parasol",new Vector3(16,0,17),9.5f,croise:true);
    Pose("Peuplier","arbre_peuplier",new Vector3(-19,0,-6),11f,croise:true);
    Pose("Chene 2","arbre_chene",new Vector3(20,0,-14),9f,croise:true);
    Pose("Parasol 2","arbre_parasol",new Vector3(-11,0,30),9f,croise:true);
    Pose("Peuplier 2","arbre_peuplier",new Vector3(13,0,31),11f,croise:true);
    Pose("Chene champs","arbre_chene",new Vector3(44,0,-22),11f,croise:true);
    Pose("Parasol champs","arbre_parasol",new Vector3(52,0,6),10f,croise:true);
    // --- Props : bancs sobres, lampadaires allumes, tonneaux, charrette, clotures ---
    foreach(var p in new[]{new Vector3(-8,0,0),new Vector3(8,0,0),new Vector3(-8,0,16),new Vector3(8,0,16)}){
      Pose("Banc sobre","banc",p,1.05f,billboard:true);
      var lamp=Pose("Lampadaire","lampadaire",p+new Vector3(p.x<0?-2.6f:2.6f,0,0),3.8f,billboard:true);
      var pl=new GameObject("Lumiere lampadaire");
      pl.transform.position=lamp.transform.position+Vector3.up*3.45f;
      var li=pl.AddComponent<Light>(); li.type=LightType.Point;
      li.color=new Color(1f,0.72f,0.42f); li.intensity=7f; li.range=10f; li.shadows=LightShadows.None; }
    Pose("Tonneaux auberge","tonneaux_caisses",new Vector3(-17,0,20),1.7f,billboard:true);
    Pose("Tonneaux marche","tonneaux_caisses",new Vector3(27,0,-4),1.7f,billboard:true);
    Pose("Charrette","charrette",new Vector3(14,0,-3),2.1f,billboard:true);
    Pose("Buisson","buisson_fleurs",new Vector3(-12,0,-2),1.5f,croise:true);
    Pose("Buisson 2","buisson_fleurs",new Vector3(12,0,24),1.5f,croise:true);
    for(int i=0;i<4;i++) Pose("Cloture champs","cloture",new Vector3(38+i*4.6f,0,-16),1.25f,yaw:0f);
    // --- Monstres des champs (est/sud-est) : idle vivant, ancres au sol ---
    Monstre("Slime","slime",new Vector3(30,0,-20),1.15f,0.16f,true);
    Monstre("Slime 2","slime",new Vector3(35,0,-24),0.9f,0.16f,true);
    Monstre("Lapin cornu","lapin_cornu",new Vector3(26,0,-26),0.95f,0.10f,false);
    Monstre("Lapin cornu 2","lapin_cornu",new Vector3(41,0,-13),0.85f,0.10f,false);
    Monstre("Gobelin","gobelin",new Vector3(46,0,-18),1.45f,0.05f,false);
    Monstre("Loup sylvestre","loup_sylvestre",new Vector3(50,0,-26),1.5f,0.04f,false);
    Monstre("Araignee mousse","araignee_mousse",new Vector3(56,0,-12),1.7f,0.05f,false);
    Monstre("Golem de pierre","golem_pierre",new Vector3(60,0,-24),3.4f,0.03f,false);
    // --- Joueur adulte + aubergiste (sprites existants, meme echelle) ---
    var joueur=new GameObject("Joueur (adulte)"); joueur.transform.position=new Vector3(0,0,-4);
    var jq=GameObject.CreatePrimitive(PrimitiveType.Quad);
    Object.DestroyImmediate(jq.GetComponent<Collider>());
    jq.transform.SetParent(joueur.transform,false);
    jq.transform.localPosition=Vector3.up*0.9f; jq.transform.localScale=new Vector3(1.6f,1.8f,1f);
    var jr=jq.GetComponent<MeshRenderer>();
    var jm=new Material(Shader.Find("Universal Render Pipeline/Lit"));
    jm.SetTexture("_BaseMap",Tex("Assets/Aubelia/Textures/joueur_dos.png"));
    jm.SetFloat("_AlphaClip",1f); jm.SetFloat("_Cutoff",0.4f); jm.EnableKeyword("_ALPHATEST_ON");
    jm.SetFloat("_Cull",0f); jr.sharedMaterial=jm; jr.shadowCastingMode=ShadowCastingMode.On;
    joueur.AddComponent<BillboardVertical>(); joueur.AddComponent<JoueurAubelia>();
    // --- Probes : reflets et lumiere indirecte sur la place ---
    var probeGo=new GameObject("Reflection Probe place");
    probeGo.transform.position=new Vector3(0,4,8);
    var probe=probeGo.AddComponent<ReflectionProbe>();
    probe.mode=ReflectionProbeMode.Realtime; probe.refreshMode=ReflectionProbeRefreshMode.OnAwake;
    probe.size=new Vector3(80,25,80); probe.resolution=256; probe.intensity=0.65f;
    var lpGo=new GameObject("Light Probes"); var lp=lpGo.AddComponent<LightProbeGroup>();
    var pts=new List<Vector3>();
    for(int x=-36;x<=36;x+=12) for(int z=-30;z<=36;z+=12) pts.Add(new Vector3(x,1.6f,z));
    lp.probePositions=pts.ToArray();
    // --- Camera FOV 20 / 43 + post-traitement ---
    var camGo=new GameObject("Camera Aubelia"); var cam=camGo.AddComponent<Camera>();
    cam.fieldOfView=20f; cam.clearFlags=CameraClearFlags.SolidColor;
    cam.backgroundColor=new Color(0.64f,0.78f,0.94f);
    camGo.tag="MainCamera"; camGo.AddComponent<AudioListener>();
    var rig=camGo.AddComponent<CameraAubelia>(); rig.cible=joueur.transform; rig.distance=30f;
    camGo.AddComponent<CaptureAubelia>();
    var camData=camGo.AddComponent<UniversalAdditionalCameraData>();
    camData.renderPostProcessing=true;
    camData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
    var volGo=new GameObject("Post-traitement (Volume global)");
    var vol=volGo.AddComponent<Volume>(); vol.isGlobal=true; vol.priority=1;
    var prof=ScriptableObject.CreateInstance<VolumeProfile>();
    var bloom=prof.Add<Bloom>(); bloom.intensity.Override(0.32f); bloom.threshold.Override(1.05f);
    var vig=prof.Add<Vignette>(); vig.intensity.Override(0.20f); vig.smoothness.Override(0.55f);
    var col=prof.Add<ColorAdjustments>(); col.postExposure.Override(0.10f);
    col.contrast.Override(5f); col.saturation.Override(9f);
    col.colorFilter.Override(new Color(1f,0.96f,0.90f));
    var tone=prof.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
    AssetDatabase.DeleteAsset("Assets/Aubelia/URP/VolumePlaceRealiste.asset");
    AssetDatabase.CreateAsset(prof,"Assets/Aubelia/URP/VolumePlaceRealiste.asset");
    vol.profile=prof;
    Directory.CreateDirectory("Assets/Scenes");
    EditorSceneManager.SaveScene(scene,"Assets/Scenes/PlaceRealiste.unity");
    AssetDatabase.SaveAssets();
    Debug.Log("Aubelia : place realiste construite (URP PBR, FOV 20, 43). Play = WASD, F9 = capture.");
  }
  static void Monstre(string nom,string tex,Vector3 pos,float hauteur,float rebond,bool squash){
    var go=Pose(nom,tex,pos,hauteur,billboard:true);
    var m=go.AddComponent<MonstreAubelia>(); m.rebond=rebond; m.squash=squash; }
  // Batchmode : Unity -batchmode -quit -projectPath . -executeMethod ConstruireVilleRealiste.Construire
}
