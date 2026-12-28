#ifndef AQUARELLE_OBJET_PASSES_INCLUDED
#define AQUARELLE_OBJET_PASSES_INCLUDED

#include "AquarelleCommun.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

TEXTURE2D(_BaseMap);
SAMPLER(sampler_BaseMap);

CBUFFER_START(UnityPerMaterial)
    float4 _BaseMap_ST;
    float4 _BruitTex_ST;
    float4 _BaseColor;
    float4 _CouleurOmbre;
    float4 _CouleurVoisine;
    float  _CouleursSommets;
    float  _MelangeVoisine;
    float  _SeuilOmbre;
    float  _SeuilLumiere;
    float  _Fondu;
    float  _DensiteOmbre;
    float  _Dilution;
    float  _EchelleLavis;
    float  _VariationLavis;
    float  _EchelleBord;
    float  _IrregulariteBord;
    float  _Lisere;
    float  _Granulation;
    float  _Effrange;
    float  _Courant;
    float  _AncrageObjet;
    float  _Cull;
CBUFFER_END

float3 _LightDirection;

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 color      : COLOR;
    float2 uv         : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS   : TEXCOORD1;
    float2 uv         : TEXCOORD2;
    float4 color      : COLOR;
};

Varyings Vert(Attributes v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    Varyings o;
    o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS   = TransformObjectToWorldNormal(v.normalOS);
    o.uv         = TRANSFORM_TEX(v.uv, _BaseMap);
    o.color      = v.color;
    return o;
}

// Les motifs suivent le monde (decor) ou l'objet (personnages).
float2 PlanMotif(float3 positionWS)
{
    float3 origine = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    return PlanEcran(positionWS - origine * _AncrageObjet);
}

float4 Bruit(float2 uv) { return SAMPLE_TEXTURE2D(_BruitTex, sampler_BruitTex, uv); }

// Silhouette dechiquetee, comme un feuillage pose au pinceau.
void DecouperBord(float3 normalWS, float2 plan)
{
    if (_Effrange <= 0.0) return;
    float face = saturate(dot(normalWS, UNITY_MATRIX_V[2].xyz));
    clip(face - _Effrange * Bruit(plan * _EchelleBord * 2.0).g);
}

float4 FragAquarelle(Varyings i, bool avant : SV_IsFrontFace) : SV_Target
{
    float3 N = normalize(i.normalWS) * (avant ? 1.0 : -1.0);
    float2 plan = PlanMotif(i.positionWS);
    if (_AquaDesactive < 0.5) DecouperBord(N, plan);

    float3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
    base *= lerp(float3(1, 1, 1), i.color.rgb, _CouleursSommets);

    // Deux couches qui se croisent donnent le mouvement de l'eau.
    float2 courant = float2(_Time.y, _Time.y * 0.6) * _Courant;
    float4 lavis = Bruit(plan * _EchelleLavis + courant);
    float4 bord  = Bruit(plan * _EchelleBord  - courant);
    float  grand = lavis.r - 0.5;
    float2 onde  = bord.rg - 0.5;

#if defined(AQUA_APERCU)
    // Vue Scene d'un projet 2D : pas de lumiere principale 3D disponible.
    float3 L = normalize(float3(-0.35, 0.8, -0.25));
    float ombrePortee = 1.0;
#else
    // Les ombres portees sont lues un peu a cote : leur contour ondule.
    float3 decal = UNITY_MATRIX_V[0].xyz * onde.x + UNITY_MATRIX_V[1].xyz * onde.y;
    decal -= N * dot(decal, N);
    float actif = 1.0 - _AquaDesactive;
    Light soleil = GetMainLight(TransformWorldToShadowCoord(
        i.positionWS + decal * _IrregulariteBord * 1.6 * actif));
    float3 L = soleil.direction;
    float ombrePortee = soleil.shadowAttenuation;
#endif

    float demi = dot(N, L) * 0.5 + 0.5;

    if (_AquaDesactive > 0.5)
        return float4(base * (0.28 + 0.85 * saturate(dot(N, L)) * ombrePortee), 1);

    // --- Lavis superposes : lumiere, ton local, ombre ---
    float t = min(demi, lerp(_SeuilOmbre - 0.2, 1.0, ombrePortee));
    t += onde.y * _IrregulariteBord;
    float horsOmbre = smoothstep(_SeuilOmbre - _Fondu, _SeuilOmbre + _Fondu, t);
    float eclaire   = smoothstep(_SeuilLumiere - _Fondu * 2, _SeuilLumiere + _Fondu * 2, t + grand * 0.2);

    // --- Couleur : pigments voisins qui se melangent, ombre teintee ---
    float melange = smoothstep(0.35, 0.8, lavis.g) * _MelangeVoisine;
    float3 c = lerp(base, base * _CouleurVoisine.rgb * 2.0, melange);
    c = lerp(c * _CouleurOmbre.rgb, c, horsOmbre);

    // --- Densite de pigment ---
    float d = 1.0;
    d += (1.0 - horsOmbre) * _DensiteOmbre;
    d -= eclaire * _Dilution;
    d += grand * 2.0 * _VariationLavis;
    d += (bord.b - 0.5) * _Granulation * (1.6 - horsOmbre);
    // Lisere : le pigment s'accumule au bord du lavis d'ombre en sechant.
    float ecart = (t - _SeuilOmbre + _Fondu) / max(_Fondu * 1.5, 0.001);
    d += exp(-ecart * ecart) * _Lisere;

    // --- Le monde s'efface dans le papier ---
    float peint = 1.0;
    if (_AquaRayon > 0.0)
    {
        float2 planMonde = PlanEcran(i.positionWS);
        float tache = Bruit(planMonde * 0.045).r * 0.75 + Bruit(planMonde * 0.16).g * 0.25;
        float dist = distance(i.positionWS.xz, _AquaCentre.xz) + (tache - 0.5) * _AquaRayon * 0.5;
        float reste = (_AquaRayon - dist) / max(_AquaDouceur, 0.01);
        peint = smoothstep(0.0, 1.0, reste + (bord.b - 0.5) * 0.2);
        d += exp(-pow((reste - 0.75) * 3.0, 2.0)) * 0.25;
    }

    c = Densite(c, clamp(d, 0.0, 1.8));
    // Dilue : on voit le papier (blanc ici, teinte ensuite par la passe papier).
    c = lerp(c, float3(1, 1, 1), saturate(1.0 - d) * 0.35);
    c = lerp(float3(1, 1, 1), c, peint);
    return float4(c, 1);
}

// --- Passes techniques ---
float4 VertOmbre(Attributes v) : SV_POSITION
{
    UNITY_SETUP_INSTANCE_ID(v);
    float3 p = TransformObjectToWorld(v.positionOS.xyz);
    float3 n = TransformObjectToWorldNormal(v.normalOS);
    float4 cs = TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection));
    return ApplyShadowClamping(cs);
}
float4 FragVide() : SV_Target { return 0; }

float4 FragProfondeur(Varyings i, bool avant : SV_IsFrontFace) : SV_Target
{
    DecouperBord(normalize(i.normalWS) * (avant ? 1.0 : -1.0), PlanMotif(i.positionWS));
    return i.positionCS.z;
}

#endif