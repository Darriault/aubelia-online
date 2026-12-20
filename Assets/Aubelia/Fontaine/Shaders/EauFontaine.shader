Shader "Aubelia/EauFontaine"
{
    // Eau realiste URP : normales animees 2 couches, ondulations interactives
    // (texture de hauteur simulee par FontaineEau : jets, pieds, saut dans le bassin),
    // Fresnel ciel, reflets soleil, mousse de bord + cretes + ecume aux points
    // d'impact reels des jets (4 arcs vasque r=2,05 m, 8 bornes r=2,62 m),
    // fondu de profondeur (les bottes restent visibles sous l'eau, jamais coupees net).
    // Correctif 2026-12-15 soir (Play : bleu plat) : l'ancienne eau_normal.png
    // etait quasi plate (ecart-type 2,4/255) -> aucune normale, aucun reflet.
    // Nouvelle image eau_normal_ripples.png (ripples generes en image, convertis
    // en normale) + mousse_eau.png (dentelle d'ecume generee en image) +
    // couleurs turquoise clair de la cible (plus de bleu profond sature),
    // Fresnel renforce a la camera basse, scintillement soleil plus large.
    Properties
    {
        _CouleurProfonde ("Couleur profonde", Color) = (0.05, 0.32, 0.40, 1)
        _CouleurClaire ("Couleur claire", Color) = (0.30, 0.62, 0.68, 1)
        _CouleurCiel ("Reflet ciel", Color) = (0.66, 0.80, 0.92, 1)
        _NormalMap ("Normales eau", 2D) = "bump" {}
        _MousseMap ("Mousse", 2D) = "white" {}
        _Ondulations ("Hauteur ondulations (simulee)", 2D) = "black" {}
        _Vitesse ("Vitesse vagues", Float) = 0.7
        _EchelleNormale ("Echelle normales", Float) = 2.6
        _ForceNormale ("Force normales", Range(0,2)) = 1.6
        _AmplitudeOndulation ("Amplitude ondulations (m)", Float) = 0.07
        _Transparence ("Transparence", Range(0,1)) = 0.78
        _FonduProfondeur ("Fondu profondeur (m)", Float) = 0.7
        _RayonBassin ("Rayon bassin (m, mousse de bord)", Float) = 2.92
        _CentreMonde ("Centre monde XZ + rayon sim", Vector) = (0,0,3.1,0)
        _Speculaire ("Reflet soleil", Float) = 1.8
        _EcumeImpacts ("Ecume aux impacts des jets", Range(0,1)) = 0.85
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            Name "Eau"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _CouleurProfonde, _CouleurClaire, _CouleurCiel;
                float4 _NormalMap_ST, _MousseMap_ST;
                float _Vitesse, _EchelleNormale, _ForceNormale, _AmplitudeOndulation;
                float _Transparence, _FonduProfondeur, _RayonBassin, _Speculaire;
                float _EcumeImpacts;
                float4 _CentreMonde;
            CBUFFER_END
            TEXTURE2D(_NormalMap); SAMPLER(sampler_NormalMap);
            TEXTURE2D(_MousseMap); SAMPLER(sampler_MousseMap);
            TEXTURE2D(_Ondulations); SAMPLER(sampler_Ondulations);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
            };

            float HauteurSim(float2 xz)
            {
                float2 uv = (xz - _CentreMonde.xy) / (2.0 * _CentreMonde.z) + 0.5;
                return SAMPLE_TEXTURE2D_LOD(_Ondulations, sampler_Ondulations, uv, 0).r;
            }

            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                float3 posWS = TransformObjectToWorld(IN.positionOS.xyz);
                // Deplacement vertical reel : la surface monte/descend avec l'onde.
                float h = HauteurSim(posWS.xz);
                posWS.y += h * _AmplitudeOndulation
                         + sin(_Time.y * 1.7 + posWS.x * 2.1 + posWS.z * 1.6) * 0.006;
                OUT.positionWS = posWS;
                OUT.positionCS = TransformWorldToHClip(posWS);
                OUT.uv = IN.uv;
                OUT.screenPos = ComputeScreenPos(OUT.positionCS);
                return OUT;
            }

            half4 Frag(Varyings IN) : SV_Target
            {
                float2 xz = IN.positionWS.xz;
                float t = _Time.y * _Vitesse;
                // Normales : 2 couches qui derivent en sens opposes (eau vivante)
                float3 n1 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap,
                    xz * _EchelleNormale * 0.35 + float2(t * 0.06, t * 0.045)));
                float3 n2 = UnpackNormal(SAMPLE_TEXTURE2D(_NormalMap, sampler_NormalMap,
                    xz * _EchelleNormale * 0.9 - float2(t * 0.05, -t * 0.07)));
                float3 nTS = normalize(float3(n1.xy + n2.xy, n1.z * n2.z));
                // Pente de l'onde simulee -> la lumiere suit l'ondulation du saut
                float e = 0.09;
                float hC = HauteurSim(xz);
                float2 grad = float2(HauteurSim(xz + float2(e,0)) - HauteurSim(xz - float2(e,0)),
                                     HauteurSim(xz + float2(0,e)) - HauteurSim(xz - float2(0,e))) / (2*e);
                float3 N = normalize(float3(
                    nTS.x * _ForceNormale - grad.x * _AmplitudeOndulation * 2.4,
                    1.0,
                    nTS.y * _ForceNormale - grad.y * _AmplitudeOndulation * 2.4));

                float3 V = normalize(_WorldSpaceCameraPos - IN.positionWS);
                // Camera basse (pitch 29 deg) : angle rasant, le reflet du
                // ciel doit porter la surface, pas la couleur profonde.
                float fresnel = pow(1.0 - saturate(dot(N, V)), 2.2);
                fresnel = lerp(0.20, 1.0, fresnel);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(IN.positionWS));
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);
                float ndh = saturate(dot(N, H));
                float spec = pow(ndh, 180.0) * _Speculaire;
                float glitter = pow(ndh, 36.0) * 0.5;
                // Scintillement fin des ripples sous le soleil rasant.
                float sparkle = pow(ndh, 90.0) * saturate(nTS.x * 3.0 + 0.5) * 0.5;

                // Profondeur reelle derriere la surface (fond, bottes du personnage)
                float2 screenUV = IN.screenPos.xy / IN.screenPos.w;
                float sceneZ = LinearEyeDepth(SampleSceneDepth(screenUV), _ZBufferParams);
                float surfZ = IN.screenPos.w;   // profondeur oeil de la surface
                float depth = max(sceneZ - surfZ, 0.0);
                float shallow = saturate(depth / max(_FonduProfondeur, 0.01));

                float3 col = lerp(_CouleurClaire.rgb, _CouleurProfonde.rgb, shallow * 0.8);
                col = lerp(col, _CouleurCiel.rgb, fresnel * 0.72);
                col += mainLight.color * (spec + glitter + sparkle)
                     * mainLight.shadowAttenuation;

                // Mousse : bord du bassin + cretes des ondulations +
                // ecume la ou les jets retombent pour de vrai (memes
                // positions que FontaineEau.ImpactsDesJets / BoucleJets :
                // 4 arcs a r=2,05 m angles 45/135/225/315, 8 bornes a
                // r=2,62 m), dentelle animee qui tourne lentement.
                float2 local = xz - _CentreMonde.xy;
                float r = length(local);
                float edge = smoothstep(_RayonBassin - 0.34, _RayonBassin - 0.04, r);
                float crest = smoothstep(0.45, 1.05, abs(hC));
                float foamNoise = SAMPLE_TEXTURE2D(_MousseMap, sampler_MousseMap,
                    xz * 1.15 + float2(t * 0.045, -t * 0.035)).a;
                float foamNoise2 = SAMPLE_TEXTURE2D(_MousseMap, sampler_MousseMap,
                    xz * 2.6 - float2(t * 0.06, t * 0.05)).a;
                float impacts = 0.0;
                if (_RayonBassin > 1.5) // bassin seulement, pas la vasque
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 1.5708 + 0.7854;
                        float d = length(local - float2(cos(a), sin(a)) * 2.05);
                        impacts = max(impacts, smoothstep(0.55, 0.12, d));
                    }
                    for (int j = 0; j < 8; j++)
                    {
                        float a = 0.3927 + j * 0.7854;
                        float d = length(local - float2(cos(a), sin(a)) * 2.62);
                        impacts = max(impacts, smoothstep(0.34, 0.08, d) * 0.8);
                    }
                    // Anneau d'ecume pulse autour du piedestal.
                    impacts = max(impacts,
                        smoothstep(0.30, 0.05, abs(r - 1.12)) * 0.55);
                }
                float pulsation = 0.82 + 0.18 * sin(_Time.y * 2.6 + r * 4.0);
                float foam = saturate(
                    (edge * 0.9 + crest * 0.95
                     + impacts * _EcumeImpacts * pulsation)
                    * smoothstep(0.12, 0.62,
                        foamNoise * 0.75 + foamNoise2 * 0.45
                        + edge * 0.30 + impacts * 0.35));
                col = lerp(col, float3(0.97, 0.99, 1.0), foam * 0.92);

                float alpha = saturate(lerp(0.25, _Transparence, shallow) + fresnel * 0.25 + foam * 0.6);
                // Fondu doux au contact des solides (margelle, jambes) : pas de ligne dure
                alpha *= smoothstep(0.0, 0.10, depth);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
