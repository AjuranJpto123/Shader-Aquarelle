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

        [Header(Adaptation)]
        _Echelle ("Echelle du monde", Float) = 1
        [Toggle] _MotifMonde ("Eau sans ruban (lac, plan)", Float) = 0
        _Contraste ("Contraste des reflets", Range(1,4)) = 2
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
                float _Echelle, _MotifMonde, _Contraste;
            CBUFFER_END

            #define EAU_MAX 8
            float4 _EauObjets[EAU_MAX];   // xyz : pieds de l'objet, w : rayon de ses ronds
            float _EauNombre;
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

            // Position dans le monde du decor visible derriere l'eau.
            float3 PointDuFond(float2 ecran)
            {
                float z = SampleSceneDepth(ecran);
                #if !UNITY_REVERSED_Z
                    z = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, z);
                #endif
                return ComputeWorldSpacePosition(ecran, z, UNITY_MATRIX_I_VP);
            }

            float4 Frag(Sortie i) : SV_Target
            {
                // --- 1. Profondeur ---
                float2 ecran = GetNormalizedScreenSpaceUV(i.positionCS);
                float echelle = max(_Echelle, 0.001);
                float profondeur = (i.positionWS.y - PointDuFond(ecran).y) / echelle;
                float eau = saturate(profondeur / _ProfondeurMax);
                // --- 2. Couleur ---
                float2 motif = (_MotifMonde > 0.5 ? i.positionWS.xz : i.uv) / echelle;
                motif.y -= _Time.y * _Vitesse;      // 4. le motif descend la riviere
                float4 lavis = Bruit(motif * float2(1.0, 0.45) * _EchelleLavis);
                float ombre = GetMainLight(TransformWorldToShadowCoord(i.positionWS)).shadowAttenuation;

                // Touche C : une eau 3D ordinaire, pour comparer.
                if (_AquaDesactive > 0.5) return float4(_CouleurEau.rgb * (0.35 + 0.65 * ombre), 0.8);

                float d = lerp(_DensiteBord, _DensiteFond, eau);
                d += (lavis.r - 0.5) * 2.0 * _Variation;
                d += (1.0 - ombre) * _DensiteOmbre;
                float alpha = lerp(_OpaciteBord, 1.0, eau);
                float blanc = 0.0;
                // --- 3. Berges ---
                float tremble = (Bruit(i.positionWS.xz / echelle * 0.35).g - 0.5) * _Irregularite;
                float p = profondeur + tremble;
                blanc = 1.0 - smoothstep(_LargeurBlanc * 0.6, _LargeurBlanc, p);
                float ecart = (p - _LargeurBlanc * 1.5) / max(_LargeurBlanc * 0.6, 0.001);
                d += exp(-ecart * ecart) * _Lisere;

                // --- 4. Courant ---
                float trait = Bruit(motif * float2(0.55, 0.07)).g;
                trait = smoothstep(0.60, 0.68, trait) * eau;
                blanc = max(blanc, trait * _ForceTraits);

                for (int n = 0; n < (int)_EauNombre; n++)
                {
                    float4 o = _EauObjets[n];
                    float r = distance(i.positionWS.xz, o.xz) / o.w + tremble * 1.4;   // 0 au centre, 1 au bord
                    float h = (i.positionWS.y - o.y) / o.w;                            // hauteur d'eau au-dessus des pieds
                    float onde = smoothstep(0.55, 0.85, sin(r * 20.0 - _Time.y * 5.0));
                    onde *= smoothstep(1.0, 0.3, r) * smoothstep(0.0, 0.1, h) * step(h, 2.0);
                    blanc = max(blanc, onde * _ForceOndes);
                }
                blanc = max(blanc, AnneauxPluie(i.positionWS.xz / echelle) * eau * 0.85);

                float3 couleur = lerp(_CouleurEau.rgb, dot(_CouleurEau.rgb, float3(0.3, 0.55, 0.15)), _PalDelave * 0.8);
                float3 c = Densite(couleur, max(d + _PalDensite, 0.05));

                // --- 5. Reflets ---
                float2 q = float2(ecran.x, 1.0 - ecran.y);   // l'image de la camera miroir est retournee
                q.x += (lavis.g - 0.5) * 0.02;
                float3 reflet = 0;
                for (int k = -2; k <= 2; k++)
                    reflet += SAMPLE_TEXTURE2D(_RefletTex, sampler_RefletTex, q + float2(0, k * 0.5 * _EtirementReflet)).rgb;
                reflet /= 5.0;
                reflet = pow(saturate(reflet), _Contraste);
                float part = _ForceReflet * _RefletActif * eau;
                c *= lerp(float3(1, 1, 1), reflet, part);
                blanc *= lerp(1.0, dot(reflet, 0.333), part);   // moins de traits blancs dans un reflet sombre

                // --- 6. Pigment verse dans l'eau, lumieres et palette ---
                float4 taches = LireTaches(i.positionWS);
                c = PoserTaches(c, taches.rgb, 0.8);
                alpha = max(alpha, saturate(dot(taches.rgb, 0.5)));
                float4 lumieres = LumieresPigment(i.positionWS, float3(0, 1, 0), lavis.g);

                // --- Melange final : le blanc du papier passe par-dessus tout ---
                c = lerp(c, float3(1, 1, 1), blanc);
                c = Eclairer(LavisAmbiant(c, lumieres.a, 1.0), lumieres);
                alpha = max(alpha, blanc);
                float peint = smoothstep(0.0, 1.0, ResteDeZone(i.positionWS));
                return float4(lerp(float3(1, 1, 1), c, peint), lerp(1.0, alpha, peint));

            }
            ENDHLSL
        }
    }
}
