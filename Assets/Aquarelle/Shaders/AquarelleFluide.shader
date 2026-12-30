// Simulation de pigment mouille, vue de dessus. Pilotee par TachesFluides.cs.
// Methode "stable fluids" (Jos Stam, Real-Time Fluid Dynamics for Games, GDC 2003),
// calculee sur la carte graphique : advection en remontant le courant, puis
// projection pour que l'eau tourbillonne au lieu de se comprimer.
// Les textures se repetent : chaque point du monde garde toujours le meme texel.
Shader "Hidden/Aquarelle/Fluide"
{
    Properties { _MainTex ("", 2D) = "black" {} }

    HLSLINCLUDE
    #include "UnityCG.cginc"
    #define JETS 8

    sampler2D _MainTex, _VitesseTex, _PressionTex, _BruitTex;
    float4 _MainTex_TexelSize, _VitesseTex_TexelSize;
    float4 _Zone;            // xy : centre (x et z), z : cote
    float  _Dt, _Amorti, _Etalement, _Sechage, _Effacement, _Lisere;
    float4 _Jets[JETS];      // xy : position, z : rayon, w : quantite
    float4 _JetsCouleur[JETS];
    float4 _JetsVitesse[JETS];
    float  _JetsNombre;

    // Ce qui sort de la zone est efface : la bande qui arrive en face est donc propre.
    float Dedans(float2 uv)
    {
        float2 e = abs(frac(uv - _Zone.xy / _Zone.z + 0.5) - 0.5);
        return smoothstep(0.485, 0.47, max(e.x, e.y));
    }

    // Vecteur (en metres) du jet n vers ce texel, a travers le bord repete.
    float2 Ecart(float2 uv, int n)
    {
        return (frac(uv - _Jets[n].xy / _Zone.z + 0.5) - 0.5) * _Zone.z;
    }

    float2 GradientEau(sampler2D t, float2 uv, float2 px)
    {
        return float2(tex2D(t, uv + float2(px.x, 0)).a - tex2D(t, uv - float2(px.x, 0)).a,
                      tex2D(t, uv + float2(0, px.y)).a - tex2D(t, uv - float2(0, px.y)).a);
    }
    ENDHLSL

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass // 0 : la vitesse se transporte elle-meme, freine, et recoit les jets
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            float4 Frag(v2f_img i) : SV_Target
            {
                float2 v = tex2D(_VitesseTex, i.uv - tex2D(_VitesseTex, i.uv).xy * _Dt / _Zone.z).xy;
                v *= exp(-_Dt * _Amorti);
                for (int n = 0; n < (int)_JetsNombre; n++)
                {
                    float2 e = Ecart(i.uv, n);
                    float f = exp(-dot(e, e) / (_Jets[n].z * _Jets[n].z));
                    v += (_JetsVitesse[n].xy + float2(-e.y, e.x) / _Jets[n].z * _JetsVitesse[n].z) * f;
                }
                return float4(v * Dedans(i.uv), 0, 0);
            }
            ENDHLSL
        }

        Pass // 1 : divergence
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            float4 Frag(v2f_img i) : SV_Target
            {
                float2 p = _VitesseTex_TexelSize.xy;
                return 0.5 * (tex2D(_VitesseTex, i.uv + float2(p.x, 0)).x - tex2D(_VitesseTex, i.uv - float2(p.x, 0)).x
                            + tex2D(_VitesseTex, i.uv + float2(0, p.y)).y - tex2D(_VitesseTex, i.uv - float2(0, p.y)).y);
            }
            ENDHLSL
        }

        Pass // 2 : une iteration de pression (_MainTex : pression, _VitesseTex : divergence)
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            float4 Frag(v2f_img i) : SV_Target
            {
                float2 p = _VitesseTex_TexelSize.xy;
                return (tex2D(_MainTex, i.uv + float2(p.x, 0)).x + tex2D(_MainTex, i.uv - float2(p.x, 0)).x
                      + tex2D(_MainTex, i.uv + float2(0, p.y)).x + tex2D(_MainTex, i.uv - float2(0, p.y)).x
                      - tex2D(_VitesseTex, i.uv).x) * 0.25;
            }
            ENDHLSL
        }

        Pass // 3 : on retire le gradient de pression
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            float4 Frag(v2f_img i) : SV_Target
            {
                float2 p = _VitesseTex_TexelSize.xy;
                float2 g = 0.5 * float2(tex2D(_PressionTex, i.uv + float2(p.x, 0)).x - tex2D(_PressionTex, i.uv - float2(p.x, 0)).x,
                                        tex2D(_PressionTex, i.uv + float2(0, p.y)).x - tex2D(_PressionTex, i.uv - float2(0, p.y)).x);
                return float4(tex2D(_VitesseTex, i.uv).xy - g, 0, 0);
            }
            ENDHLSL
        }

        Pass // 4 : le pigment est transporte, s'etale, seche, et recoit les jets
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            float4 Frag(v2f_img i) : SV_Target
            {
                float2 px = _MainTex_TexelSize.xy;
                float2 grad = GradientEau(_MainTex, i.uv, px * 2.0);
                float papier = tex2D(_BruitTex, i.uv * 3.0).g;

                // L'eau pousse le pigment vers le papier sec, plus ou moins selon la fibre.
                float2 v = tex2D(_VitesseTex, i.uv).xy - grad * _Etalement * smoothstep(0.25, 0.6, papier);
                float4 c = tex2D(_MainTex, i.uv - v * _Dt / _Zone.z);

                // En sechant, il s'accumule au bord : le lisere fonce de l'aquarelle.
                c.rgb *= 1.0 + saturate(length(grad) * 1.5) * _Lisere * _Dt * step(0.02, c.a);
                c.a = max(0.0, c.a - _Dt * _Sechage);
                c.rgb *= exp(-_Dt * _Effacement * (1.0 - saturate(c.a * 4.0)));

                for (int n = 0; n < (int)_JetsNombre; n++)
                {
                    float2 e = Ecart(i.uv, n) / _Jets[n].z;
                    float2 b = _Jets[n].xy * 0.37 + n * 0.21;
                    float bruit = tex2D(_BruitTex, e * 0.16 + b).g * 0.65 + tex2D(_BruitTex, e * 0.42 + b).b * 0.35;
                    float f = smoothstep(1.0, 0.86, length(e) + (bruit - 0.5) * 1.7);
                    float3 verse = _JetsCouleur[n].rgb * f * _Jets[n].w * (0.65 + bruit * 0.7);
                    // Au-dela d'une certaine epaisseur, la peinture fraiche remplace l'ancienne : pas de boue noire.
                    float total = dot(c.rgb + verse, 0.333);
                    c.rgb = c.rgb * lerp(1.0, saturate(1.1 / max(total, 1.1)) * 0.55, f * step(1.1, total)) + verse;
                    c.a = max(c.a, f);
                }
                return min(c, 4.0) * Dedans(i.uv);
            }
            ENDHLSL
        }
    }
}
