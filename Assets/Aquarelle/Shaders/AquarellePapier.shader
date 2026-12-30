// Passe plein ecran : contours qui tremblent, pigment accumule au bord des taches,
// trait de crayon facultatif, grain et teinte du papier.
// A brancher sur un "Full Screen Pass Renderer Feature" (Fetch Color Buffer coche).
Shader "Aquarelle/Papier"
{
    Properties
    {
        [NoScaleOffset] _BruitTex ("Texture de bruit", 2D) = "gray" {}
        _TeintePapier ("Teinte du papier", Color) = (0.99,0.975,0.94,1)

        [Header(Contours)]
        _Tremblement ("Tremblement des contours", Range(0,0.02)) = 0.0035
        _EchelleTremblement ("Echelle du tremblement", Range(0.02,2)) = 0.35
        _LargeurBord ("Largeur du bord mouille", Range(0.0005,0.01)) = 0.0028
        _ForceBord ("Pigment accumule au bord", Range(0,3)) = 0.8
        _Diffusion ("Diffusion des couleurs", Range(0,1)) = 0.35

        [Header(Trait de crayon)]
        [Toggle(_TRAIT)] _Trait ("Activer (demande la profondeur)", Float) = 1
        _ForceTrait ("Force du trait", Range(0,1)) = 0.3

        [Header(Papier)]
        _EchellePapier ("Echelle du grain", Range(0.02,2)) = 0.3
        _GrainPapier ("Relief du papier", Range(0,1)) = 0.25
        _GrainPigment ("Pigment dans les creux", Range(0,2)) = 0.5
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        Pass
        {
            Name "Papier"
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma shader_feature_local_fragment _TRAIT
            // Version legere pour telephone (QualiteAquarelle.cs) : 3 lectures d'image au lieu de 10.
            #pragma multi_compile_fragment _ AQUA_LEGER

            #include "AquarelleCommun.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _TeintePapier;
                float _Tremblement, _EchelleTremblement, _LargeurBord, _ForceBord, _Diffusion;
                float _Trait, _ForceTrait;
                float _EchellePapier, _GrainPapier, _GrainPigment;
            CBUFFER_END

            float3 Lire(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, saturate(uv), 0).rgb;
            }

            // Distance a la camera, en metres.
            float Prof(float2 uv)
            {
                float z = SampleSceneDepth(saturate(uv));
                #if !UNITY_REVERSED_Z
                    z = 1.0 - z;
                #endif
                float ortho = lerp(_ProjectionParams.z, _ProjectionParams.y, z);
                return unity_OrthoParams.w > 0.5 ? ortho : LinearEyeDepth(SampleSceneDepth(saturate(uv)), _ZBufferParams);
            }

            float4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord;
                if (_AquaDesactive > 0.5) return float4(Lire(uv), 1);

                // Papier colle au monde avec une camera orthographique.
                float ratio = _ScreenParams.x / _ScreenParams.y;
                float2 plan = unity_OrthoParams.w > 0.5
                    ? (uv * 2 - 1) * unity_OrthoParams.xy + PlanEcran(_WorldSpaceCameraPos)
                    : (uv * 2 - 1) * float2(ratio, 1) * 6.5;

                float2 iso = float2(1.0 / ratio, 1.0);
                float2 n = SAMPLE_TEXTURE2D(_BruitTex, sampler_BruitTex, plan * _EchelleTremblement).rg - 0.5;
                float2 p = uv + n * 2 * _Tremblement * iso;

                float2 r = _LargeurBord * iso;
                float3 c  = Lire(p);
                #if defined(AQUA_LEGER)
                float3 moyenne = (Lire(p + r * float2(0.8, 0.8)) + Lire(p - r * float2(0.8, 0.8))) * 0.5;
                #else
                float3 c1 = Lire(p + r * float2( 1, 0.4));
                float3 c2 = Lire(p + r * float2(-1,-0.4));
                float3 c3 = Lire(p + r * float2(-0.4, 1));
                float3 c4 = Lire(p + r * float2( 0.4,-1));
                float3 moyenne = (c1 + c2 + c3 + c4) * 0.25;
                #endif

                // Seul le cote sombre d'un contour fonce : c'est le bord de la tache.
                float bord = saturate(dot(moyenne - c, float3(0.3, 0.5, 0.2)) - 0.004);
                c = lerp(c, moyenne, _Diffusion);

                float4 papier = SAMPLE_TEXTURE2D(_BruitTex, sampler_BruitTex, plan * _EchellePapier);
                float d = 1.0 + saturate(bord * 4.0) * _ForceBord;
                d += (0.5 - papier.a) * _GrainPigment;
                c = Densite(c, max(d, 0.0));

                #if defined(_TRAIT) && !defined(AQUA_LEGER)
                {
                    float2 q = r * 0.6;
                    float z = Prof(p);
                    float saut = max(max(Prof(p + float2(q.x, 0)), Prof(p - float2(q.x, 0))),
                                     max(Prof(p + float2(0, q.y)), Prof(p - float2(0, q.y)))) - z;
                    // Trait interrompu et leger ; absent la ou il n'y a que du papier.
                    float present = smoothstep(0.35, 0.7, SAMPLE_TEXTURE2D(_BruitTex, sampler_BruitTex, plan * 0.13).g);
                    float encre = 1.0 - smoothstep(0.85, 0.97, dot(c, float3(0.333, 0.333, 0.333)));
                    float trait = smoothstep(0.35, 0.8, saut) * present * encre * _ForceTrait;
                    c *= lerp(float3(1, 1, 1), float3(0.3, 0.26, 0.36), trait * (0.6 + papier.a * 0.4));
                }
                #endif

                // Pluie : traits de papier nu, en biais, plus rares dans le fond.
                if (_AquaPluie > 0.0)
                {
                    float2 g = float2(plan.x + plan.y * 0.18, plan.y);
                    float traits = 0.0;
                    for (int k = 0; k < 2; k++)
                    {
                        float col = floor(g.x * (7.0 + k * 4.0));
                        float2 h = Hasard(float3(col, k * 31.0, 3.0));
                        float y = frac(g.y * (0.16 + k * 0.05) + _Time.y * (1.5 + h.x * 0.7) + h.y);
                        float x = abs(frac(g.x * (7.0 + k * 4.0)) - 0.5);
                        traits = max(traits, smoothstep(0.10, 0.03, x) * smoothstep(0.0, 0.02, y) * smoothstep(0.13, 0.05, y) * step(h.x, 0.6));
                    }
                    float peinture = 1.0 - smoothstep(0.88, 0.98, dot(c, float3(0.333, 0.333, 0.333)));
                    c = lerp(c, float3(1, 1, 1), traits * peinture * _AquaPluie * 0.45);
                }

                // Relief du papier eclaire de biais.
                float voisin = SAMPLE_TEXTURE2D(_BruitTex, sampler_BruitTex, plan * _EchellePapier + 0.004).a;
                c *= lerp(_TeintePapier.rgb, _PalPapier.rgb, _PalPapier.a) * (1.0 + (papier.a - voisin) * _GrainPapier);
                return float4(saturate(c), 1);
            }
            ENDHLSL
        }
    }
}
