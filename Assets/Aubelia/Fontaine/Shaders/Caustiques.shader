Shader "Aubelia/Caustiques"
{
    // Caustiques animees projetees sur le fond du bassin (disque juste au-dessus du fond).
    Properties
    {
        _CaustiquesMap ("Caustiques", 2D) = "black" {}
        _Intensite ("Intensite", Float) = 0.55
        _Vitesse ("Vitesse", Float) = 0.35
        _Echelle ("Echelle", Float) = 0.55
        _Couleur ("Couleur", Color) = (0.75, 0.95, 1.0, 1)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent-1" "RenderPipeline"="UniversalPipeline" }
        Blend One One
        ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _CaustiquesMap_ST, _Couleur;
                float _Intensite, _Vitesse, _Echelle;
            CBUFFER_END
            TEXTURE2D(_CaustiquesMap); SAMPLER(sampler_CaustiquesMap);
            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Varyings Vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionWS = TransformObjectToWorld(IN.positionOS.xyz);
                OUT.positionCS = TransformWorldToHClip(OUT.positionWS);
                return OUT;
            }
            half4 Frag(Varyings IN) : SV_Target
            {
                float t = _Time.y * _Vitesse;
                float2 xz = IN.positionWS.xz * _Echelle;
                float a = SAMPLE_TEXTURE2D(_CaustiquesMap, sampler_CaustiquesMap, xz + float2(t*0.05, t*0.03)).r;
                float b = SAMPLE_TEXTURE2D(_CaustiquesMap, sampler_CaustiquesMap, xz * 1.35 - float2(t*0.04, -t*0.06)).r;
                float c = pow(saturate(a * b * 2.2), 1.6);
                return half4(_Couleur.rgb * c * _Intensite, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
