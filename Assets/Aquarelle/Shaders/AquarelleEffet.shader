// Particules : chaque carre devient une goutte ou une bouffee de lavis au bord dechiquete.
// Demande les flux de sommets Position, Color, UV, StableRandomX, AgePercent (EffetsAquarelle.cs les regle).
Shader "Aquarelle/Effet"
{
    Properties
    {
        [NoScaleOffset] _BruitTex ("Texture de bruit", 2D) = "gray" {}
        _Dechire ("Bord dechiquete", Range(0,2)) = 1.1
        _EchelleForme ("Finesse du bord", Range(0.02,0.6)) = 0.16
        _Lisere ("Lisere fonce", Range(0,2)) = 0.8
        _Variation ("Variation du lavis", Range(0,2)) = 1.0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "AquarelleCommun.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Dechire, _EchelleForme, _Lisere, _Variation;
            CBUFFER_END

            struct Entree { float4 positionOS : POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; };
            struct Sortie { float4 positionCS : SV_POSITION; float4 color : COLOR; float4 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Sortie Vert(Entree v)
            {
                Sortie o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = v.color; o.uv = v.uv;
                return o;
            }

            float4 Frag(Sortie i) : SV_Target
            {
                float2 p = i.uv.xy * 2.0 - 1.0;
                float hasard = i.uv.z, age = i.uv.w;
                float4 n = Bruit(p * _EchelleForme + hasard * float2(7.3, 3.1));
                float4 m = Bruit(p * _EchelleForme * 0.45 + hasard * float2(1.7, 5.9) + age * 0.05);

                // En vieillissant, la tache se vide par endroits au lieu de devenir transparente.
                float d = length(p) + (n.g - 0.5) * _Dechire + age * age * (0.35 + m.r * 0.6);
                float forme = 1.0 - smoothstep(0.62, 0.66, d);
                clip(forme - 0.01);
                if (_AquaDesactive > 0.5) return float4(i.color.rgb, i.color.a * forme * 0.6);

                float bord = smoothstep(0.42, 0.62, d);
                float3 c = PaletteVegetation(i.color.rgb);
                c = Densite(c, max(0.15, 1.0 + (m.r - 0.5) * 2.0 * _Variation + bord * _Lisere - age * 0.35));
                float4 lumieres = LumieresPigment(i.positionWS, float3(0, 1, 0), n.g);
                c = LavisAmbiant(c, lumieres.a, 0.6);
                float peint = smoothstep(0.1, 0.6, ResteDeZone(i.positionWS));
                return float4(c, forme * i.color.a * (0.75 + bord * 0.25) * peint);
            }
            ENDHLSL
        }
    }
}
