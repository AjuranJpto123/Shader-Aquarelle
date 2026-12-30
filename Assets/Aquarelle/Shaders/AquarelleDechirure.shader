// Une dechirure dans la feuille : bord de papier arrache, et un autre lavis qui coule dessous.
// A poser sur un simple Quad ; Dechirure.cs pilote l'ouverture.
Shader "Aquarelle/Dechirure"
{
    Properties
    {
        [NoScaleOffset] _BruitTex ("Texture de bruit", 2D) = "gray" {}
        _Ouverture ("Ouverture", Range(0,1)) = 1
        _Largeur ("Largeur maximale", Range(0.05,1)) = 0.6
        _Papier ("Largeur du papier arrache", Range(0,0.3)) = 0.11
        _CouleurPapier ("Couleur du papier", Color) = (0.99,0.97,0.92,1)

        [Header(Le monde dessous)]
        _CouleurA ("Lavis clair", Color) = (0.98,0.72,0.42,1)
        _CouleurB ("Lavis moyen", Color) = (0.86,0.34,0.50,1)
        _CouleurC ("Lavis profond", Color) = (0.30,0.24,0.58,1)
        _Vitesse ("Vitesse du lavis", Range(0,1)) = 0.12
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" }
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
                float4 _CouleurPapier, _CouleurA, _CouleurB, _CouleurC;
                float _Ouverture, _Largeur, _Papier, _Vitesse;
            CBUFFER_END

            struct Entree { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Sortie { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Sortie Vert(Entree v)
            {
                Sortie o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                return o;
            }

            // Demi-largeur de la fente a cette hauteur, bord arrache compris.
            float Fente(float y, float cote, float finesse)
            {
                float fuseau = sqrt(saturate(1.0 - y * y / max(_Ouverture * _Ouverture, 0.0001)));
                float dent = Bruit(float2(y * 0.11 + cote * 0.31, cote * 0.5 + 0.13)).g - 0.5;
                float fibre = Bruit(float2(y * 0.5 + cote * 0.17, 0.71)).b - 0.5;
                return fuseau * (_Largeur * _Ouverture + (dent * 0.42 + fibre * 0.10 * finesse) * saturate(_Ouverture * 2.0));
            }

            float4 Frag(Sortie i) : SV_Target
            {
                clip(_Ouverture - 0.01);
                float2 p = i.uv * 2.0 - 1.0;
                p.x += (Bruit(float2(0.37, p.y * 0.07)).r - 0.5) * 0.5;      // la fente serpente
                float cote = p.x < 0.0 ? 0.0 : 1.0;
                float x = abs(p.x);
                float trou = Fente(p.y, cote, 1.0);
                float papier = trou + _Papier * smoothstep(0.0, 0.25, trou) * (0.5 + Bruit(p * 0.21 + 0.4).g);
                float peint = smoothstep(0.1, 0.5, ResteDeZone(i.positionWS));

                // Ombre portee du papier souleve sur le decor.
                if (x > papier) return float4(0.12, 0.10, 0.22, smoothstep(0.10, 0.0, x - papier) * 0.35 * step(0.01, trou) * peint);

                if (x > trou)
                {
                    float fibres = Bruit(float2(p.y * 1.3, x * 0.6)).b;
                    float k = saturate((x - trou) / max(papier - trou, 0.001));
                    return float4(_CouleurPapier.rgb * (0.86 + 0.14 * k + (fibres - 0.5) * 0.12), peint);
                }

                // Dessous : trois lavis qui se tordent, plus sombres vers le fond.
                float t = _Time.y * _Vitesse;
                float2 q = p * float2(0.16, 0.24);
                float2 onde = Bruit(q * 0.8 + float2(0, -t * 0.5)).rg - 0.5;
                float a = Bruit(q + onde * 0.35 + float2(t * 0.1, -t)).r;
                float b = Bruit(q * 1.9 - onde * 0.3 + float2(0, t * 0.6)).g;
                float fond = saturate((trou - x) / max(trou, 0.001));
                float3 c = lerp(_CouleurA.rgb, _CouleurB.rgb, smoothstep(0.35, 0.62, a + fond * 0.15));
                c = lerp(c, _CouleurC.rgb, smoothstep(0.42, 0.75, b * 0.6 + fond * 0.55));
                float lisere = smoothstep(0.09, 0.0, trou - x);
                c = Densite(c, 0.75 + (a - 0.5) * 1.2 + lisere * 1.3);
                c = lerp(c, 1.0, smoothstep(0.66, 0.72, b) * 0.6);
                return float4(c, peint);
            }
            ENDHLSL
        }
    }
}
