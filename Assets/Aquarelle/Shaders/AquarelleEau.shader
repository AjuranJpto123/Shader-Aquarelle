Shader "Aquarelle/Eau"
{
    Properties
    {
        [NoScaleOffset] _BruitTex ("Texture de bruit", 2D) = "gray" {}

        [Header(Profondeur)]
        _ProfondeurMax ("Profondeur de l'eau foncee", Range(0.05,3)) = 0.4
                [Header(Couleur)]
        _CouleurEau ("Couleur de l'eau", Color) = (0.36,0.62,0.78,1)
        _DensiteBord ("Densite au bord", Range(0,1)) = 0.35
        _DensiteFond ("Densite au milieu", Range(0.5,3)) = 1.5
        _OpaciteBord ("Opacite au bord", Range(0,1)) = 0.35
        _DensiteOmbre ("Densite dans l'ombre", Range(0,2)) = 0.5

        [Header(Lavis)]
        _EchelleLavis ("Echelle des taches", Range(0.01,1)) = 0.12
        _Variation ("Variation des taches", Range(0,2)) = 0.8

        [Header(Berges)]
        _LargeurBlanc ("Largeur du blanc", Range(0,0.3)) = 0.05
        _Irregularite ("Irregularite du bord", Range(0,0.3)) = 0.08
        _Lisere ("Lisere fonce", Range(0,2)) = 0.7

        [Header(Courant)]
        _Vitesse ("Vitesse du courant", Range(0,3)) = 0.5
        _ForceTraits ("Force des traits", Range(0,1)) = 0.5
        _ForceOndes ("Ronds autour du personnage", Range(0,1)) = 0.8

        [Header(Reflets)]
        _ForceReflet ("Force des reflets", Range(0,1)) = 0.6
        _EtirementReflet ("Etirement vertical", Range(0,0.1)) = 0.03

    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            Name "Eau"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "AquarelleCommun.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _ProfondeurMax;
                float4 _CouleurEau;
                float _DensiteBord, _DensiteFond, _OpaciteBord, _DensiteOmbre;
                float _EchelleLavis, _Variation;
                float _LargeurBlanc, _Irregularite, _Lisere;
                float _Vitesse, _ForceTraits, _ForceOndes;
                float _ForceReflet, _EtirementReflet;

            CBUFFER_END
            float4 _EauJoueur;   // xyz : position du personnage, w : 1 s'il est dans l'eau
            TEXTURE2D(_RefletTex);
            SAMPLER(sampler_RefletTex);
            float _RefletActif;  // 1 quand ReflexionEau.cs tourne


            struct Entree
            {
                float4 positionOS : POSITION;
                float2 uv         : TEXCOORD0;   // x : en travers, y : le long (en metres)
            };

            struct Sortie
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv         : TEXCOORD1;
            };

            Sortie Vert(Entree v)
            {
                Sortie o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                return o;
            }

            float4 Bruit(float2 uv) { return SAMPLE_TEXTURE2D(_BruitTex, sampler_BruitTex, uv); }

            // Profondeur brute (0 a 1) -> metres depuis la camera orthographique.
            float Distance(float z)
            {
                #if !UNITY_REVERSED_Z
                    z = 1.0 - z;
                #endif
                return lerp(_ProjectionParams.z, _ProjectionParams.y, z);
            }

            // Le meme bord de monde que dans AquarelleObjetPasses.hlsl.
            float ZonePeinte(float3 positionWS)
            {
                if (_AquaRayon <= 0.0) return 1.0;
                float2 plan = PlanEcran(positionWS);
                float tache = Bruit(plan * 0.045).r * 0.75 + Bruit(plan * 0.16).g * 0.25;
                float dist = distance(positionWS.xz, _AquaCentre.xz) + (tache - 0.5) * _AquaRayon * 0.5;
                return smoothstep(0.0, 1.0, (_AquaRayon - dist) / max(_AquaDouceur, 0.01));
            }

            float4 Frag(Sortie i) : SV_Target
            {
                // --- 1. Profondeur ---
                float2 ecran = GetNormalizedScreenSpaceUV(i.positionCS);
                float fond = Distance(SampleSceneDepth(ecran));
                float surface = Distance(i.positionCS.z);
                float profondeur = (fond - surface) * UNITY_MATRIX_V[2].y;
                float eau = saturate(profondeur / _ProfondeurMax);
                // --- 2. Couleur ---
                float2 motif = i.uv;
                motif.y -= _Time.y * _Vitesse;      // 4. le motif descend la riviere
                float4 lavis = Bruit(motif * float2(1.0, 0.45) * _EchelleLavis);
                float ombre = GetMainLight(TransformWorldToShadowCoord(i.positionWS)).shadowAttenuation;

                float d = lerp(_DensiteBord, _DensiteFond, eau);
                d += (lavis.r - 0.5) * 2.0 * _Variation;
                d += (1.0 - ombre) * _DensiteOmbre;
                float alpha = lerp(_OpaciteBord, 1.0, eau);
                float blanc = 0.0;
                // --- 3. Berges ---
                float tremble = (Bruit(PlanEcran(i.positionWS) * 0.35).g - 0.5) * _Irregularite;
                float p = profondeur + tremble;
                blanc = 1.0 - smoothstep(_LargeurBlanc * 0.6, _LargeurBlanc, p);
                float ecart = (p - _LargeurBlanc * 1.5) / max(_LargeurBlanc * 0.6, 0.001);
                d += exp(-ecart * ecart) * _Lisere;

                // --- 4. Courant ---
                float trait = Bruit(motif * float2(0.55, 0.07)).g;
                trait = smoothstep(0.60, 0.68, trait) * eau;
                blanc = max(blanc, trait * _ForceTraits);

                float rayon = distance(i.positionWS.xz, _EauJoueur.xz) + tremble * 2.0;
                float onde = sin(rayon * 14.0 - _Time.y * 5.0);
                onde = smoothstep(0.55, 0.85, onde) * smoothstep(1.4, 0.4, rayon) * _EauJoueur.w;
                blanc = max(blanc, onde * _ForceOndes);

                float3 c = Densite(_CouleurEau.rgb, max(d, 0.05));

                // --- 5. Reflets ---
                float2 q = float2(ecran.x, 1.0 - ecran.y);   // l'image de la camera miroir est retournee
                q.x += (lavis.g - 0.5) * 0.02;
                float3 reflet = 0;
                for (int k = -2; k <= 2; k++)
                    reflet += SAMPLE_TEXTURE2D(_RefletTex, sampler_RefletTex, q + float2(0, k * 0.5 * _EtirementReflet)).rgb;
                reflet /= 5.0;
                c *= lerp(float3(1, 1, 1), reflet, _ForceReflet * _RefletActif * eau);

                // --- Melange final : le blanc du papier passe par-dessus tout ---
                c = lerp(c, float3(1, 1, 1), blanc);
                alpha = max(alpha, blanc);
                float peint = ZonePeinte(i.positionWS);
                return float4(lerp(float3(1, 1, 1), c, peint), lerp(1.0, alpha, peint));

            }
            ENDHLSL
        }
    }
}
