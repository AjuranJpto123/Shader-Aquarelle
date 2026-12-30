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
    float  _Souplesse;
    float  _PoidsVent;
    float  _Disparait;
    // Gouache seulement
    float4 _CouleurCerne;
    float4 _CouleurCachee;
    float4 _CouleurEncre;
    float  _Cerne;
    float  _Impact;
    float  _Encre;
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
    // Pivot de l'objet. Il vient du vertex shader : avec l'instanciation, lire la matrice
    // dans le fragment shader donnerait celle d'un autre objet.
    nointerpolation float3 pied : TEXCOORD3;
    float4 color      : COLOR;
};

// Position dans le monde, vent compris. rafale : 0 a 1.
float3 PositionMonde(Attributes v, out float rafale)
{
    float3 p = TransformObjectToWorld(v.positionOS.xyz);
    rafale = 0.0;
    if (_Souplesse <= 0.0) return p;

    // Un arbre plie plus en haut qu'en bas ; pour l'herbe, c'est l'alpha des sommets qui le dit.
    float poids = _PoidsVent > 0.5 ? 1.0 - v.color.a : saturate((v.positionOS.y - 0.6) * 0.3);
    float4 vent = Vent(p, poids * _Souplesse);
    p += vent.xyz;
    rafale = vent.w * poids * _Souplesse;

    // L'herbe s'ecarte sous les pas.
    if (_PoidsVent > 0.5 && _AquaCentre.w > 0.5)
    {
        float3 ecart = p - _AquaCentre.xyz;
        float pres = saturate(1.0 - length(ecart) / 0.9) * poids;
        p.xz += normalize(ecart.xz + 0.001) * pres * 0.4;
        p.y  -= pres * 0.22;
    }
    return p;
}

Varyings Vert(Attributes v)
{
    UNITY_SETUP_INSTANCE_ID(v);
    Varyings o;
    float rafale;
    o.positionWS = PositionMonde(v, rafale);
    o.positionCS = TransformWorldToHClip(o.positionWS);
    o.normalWS   = TransformObjectToWorldNormal(v.normalOS);
    o.pied       = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    o.uv         = TRANSFORM_TEX(v.uv, _BaseMap);
    o.color      = float4(v.color.rgb, rafale);
    return o;
}

// Les motifs suivent le monde (decor) ou l'objet (personnages).
float2 PlanMotif(float3 positionWS, float3 pied)
{
    return PlanEcran(positionWS - pied * _AncrageObjet);
}

// Silhouette dechiquetee, comme un feuillage pose au pinceau.
void DecouperBord(float3 normalWS, float2 plan)
{
    if (_Effrange <= 0.0) return;
    float face = saturate(dot(normalWS, UNITY_MATRIX_V[2].xyz));
    clip(face - _Effrange * Bruit(plan * _EchelleBord * 2.0).g);
}

// Au bord du monde, un objet laisse voir le decor derriere lui au lieu de devenir
// une silhouette blanche. Renvoie la part peinte (0 a 1).
// _Disparait : 0 = palit seulement (sol, eau) ; 1 = s'arrete pixel par pixel (herbe, cloture) ;
//              2 = se peint d'un bloc, du pied vers le haut (arbre, maison, personnage).
float BordDuMonde(float3 positionWS, float3 pied, float grain, out float reste)
{
    reste = ResteDeZone(positionWS);
    float peint = smoothstep(0.0, 1.0, reste + (grain - 0.5) * 0.2);
    if (_Disparait > 1.5)
    {
        float3 local = positionWS - pied;
        float montee = ResteDeZone(pied) * 2.6 - 0.5 - local.y * 0.38 + (Bruit(PlanEcran(local) * 0.16).g - 0.5) * 0.6;
        clip(montee);
        peint = smoothstep(-0.08, 0.05, montee + (grain - 0.5) * 0.15);
    }
    else if (_Disparait > 0.5)
    {
        clip(reste - 0.45 - (Bruit(PlanEcran(positionWS) * 0.5).g - 0.5) * 0.9);
        peint = smoothstep(0.1, 0.9, reste + (grain - 0.5) * 0.3);
    }
    return peint;
}

float3 CouleurDeBase(Varyings i)
{
    float3 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
    return base * lerp(float3(1, 1, 1), i.color.rgb, _CouleursSommets);
}

Light Soleil(float3 positionWS)
{
#if defined(AQUA_APERCU)
    // Vue Scene d'un projet 2D : pas de lumiere principale 3D disponible.
    Light l = (Light)0;
    l.direction = normalize(float3(-0.35, 0.8, -0.25));
    l.shadowAttenuation = 1.0;
    return l;
#else
    return GetMainLight(TransformWorldToShadowCoord(positionWS));
#endif
}

float4 FragAquarelle(Varyings i, bool avant : SV_IsFrontFace) : SV_Target
{
    float3 N = normalize(i.normalWS) * (avant ? 1.0 : -1.0);
    float3 base = CouleurDeBase(i);

    if (_AquaDesactive > 0.5)
    {
        Light brut = Soleil(i.positionWS);
        return float4(base * (0.28 + 0.85 * saturate(dot(N, brut.direction)) * brut.shadowAttenuation), 1);
    }

    float2 plan = PlanMotif(i.positionWS, i.pied);
    DecouperBord(N, plan);

    // Deux couches qui se croisent donnent le mouvement de l'eau.
    float2 courant = float2(_Time.y, _Time.y * 0.6) * _Courant;
    float4 lavis = Bruit(plan * _EchelleLavis + courant);
    float4 bord  = Bruit(plan * _EchelleBord  - courant);
    float  grand = lavis.r - 0.5;
    float2 onde  = bord.rg - 0.5;

    float reste;
    float peint = BordDuMonde(i.positionWS, i.pied, bord.b, reste);

    // Les ombres portees sont lues un peu a cote : leur contour ondule.
    float3 decal = UNITY_MATRIX_V[0].xyz * onde.x + UNITY_MATRIX_V[1].xyz * onde.y;
    decal -= N * dot(decal, N);
    Light soleil = Soleil(i.positionWS + decal * _IrregulariteBord * 1.6);
    float ombrePortee = soleil.shadowAttenuation;
    float demi = dot(N, soleil.direction) * 0.5 + 0.5;

    // Taches de pigment, posees sur ce qui regarde vers le haut, pres du sol.
    float4 taches = LireTaches(i.positionWS);
    taches *= smoothstep(0.25, 0.6, N.y) * smoothstep(1.8, 0.9, abs(i.positionWS.y - _AquaCentre.y));

    // Une surface mouillee (pluie, tache fraiche) a des bords d'ombre plus fondus.
    float fondu = _Fondu * (1.0 + 2.5 * max(_AquaPluie, saturate(taches.a)));

    // --- Lavis superposes : lumiere, ton local, ombre ---
    float t = min(demi, lerp(_SeuilOmbre - 0.2, 1.0, ombrePortee));
    t += onde.y * _IrregulariteBord;
    float horsOmbre = smoothstep(_SeuilOmbre - fondu, _SeuilOmbre + fondu, t);
    float eclaire   = smoothstep(_SeuilLumiere - fondu * 2, _SeuilLumiere + fondu * 2, t + grand * 0.2);
    float4 lumieres = LumieresPigment(i.positionWS, N, bord.g);

    // --- Couleur : pigments voisins qui se melangent, ombre teintee ---
    base = PaletteVegetation(base);
    float melange = smoothstep(0.35, 0.8, lavis.g) * _MelangeVoisine;
    float3 c = lerp(base, base * _CouleurVoisine.rgb * 2.0, melange);
    float3 teinteOmbre = lerp(_CouleurOmbre.rgb, _PalOmbre.rgb, _PalOmbre.a);
    c = lerp(c * teinteOmbre, c, max(horsOmbre, lumieres.a * 0.7));

    // --- Densite de pigment ---
    c = lerp(c, dot(c, float3(0.3, 0.55, 0.15)), _PalDelave);
    float d = 1.0 + _PalDensite;
    d += (1.0 - horsOmbre) * _DensiteOmbre;
    d -= eclaire * _Dilution;
    d += grand * 2.0 * _VariationLavis;
    d += (bord.b - 0.5) * _Granulation * (1.6 - horsOmbre);
    // Lisere : le pigment s'accumule au bord du lavis d'ombre en sechant.
    float ecart = (t - _SeuilOmbre + fondu) / max(fondu * 1.5, 0.001);
    d += exp(-ecart * ecart) * _Lisere;
    d -= i.color.a * 0.45;                       // rafale : l'herbe couchee prend la lumiere
    d += _AquaPluie * 0.18 * saturate(N.y);      // sol mouille
    d -= AnneauxPluie(i.positionWS.xz) * 0.6 * step(0.7, N.y);
    float anneau = (reste - 0.75) * 3.0;
    d += exp(-anneau * anneau) * 0.25;

    c = Densite(c, clamp(d, 0.0, 1.9));
    // Dilue : on voit le papier (blanc ici, teinte ensuite par la passe papier).
    c = lerp(c, float3(1, 1, 1), saturate(1.0 - d) * 0.35);

    c = PoserTaches(c, taches.rgb, 0.85 + grand * 0.8);
    c = Eclairer(LavisAmbiant(c, lumieres.a, 1.0), lumieres);
    c = lerp(float3(1, 1, 1), c, peint);
    return float4(c, 1);
}

// ---------------------------------------------------------------------------
// Gouache : peinture opaque, aplats nets et coups de pinceau. Pour ce qui doit
// se lire d'un coup d'oeil sur le decor a l'aquarelle.
// ---------------------------------------------------------------------------

// Fonte en encre : ce qui reste avant de disparaitre (< 0 = disparu).
float ResteEncre(float3 positionWS, float3 pied)
{
    if (_Encre <= 0.0) return 1.0;
    float2 p = PlanMotif(positionWS, pied);
    float n = Bruit(p * 0.55).r * 0.6 + Bruit(p * 1.5).g * 0.4;
    return n - lerp(0.12, 0.92, _Encre);
}

float4 FragGouache(Varyings i, bool avant : SV_IsFrontFace) : SV_Target
{
    float3 N = normalize(i.normalWS) * (avant ? 1.0 : -1.0);
    float3 base = CouleurDeBase(i);
    Light soleil = Soleil(i.positionWS);
    float demi = dot(N, soleil.direction) * 0.5 + 0.5;

    float reste = ResteEncre(i.positionWS, i.pied);
    clip(reste);

    if (_AquaDesactive > 0.5)
        return float4(base * (0.28 + 0.85 * saturate(dot(N, soleil.direction)) * soleil.shadowAttenuation), 1);

    float2 plan = PlanMotif(i.positionWS, i.pied);
    float4 bord = Bruit(plan * _EchelleBord);
    float zone;
    float peint = BordDuMonde(i.positionWS, i.pied, bord.b, zone);
    // Poils du pinceau : un bruit tres etire.
    float poils = Bruit(plan * float2(0.35, 2.6) * _EchelleBord + bord.r * 0.15).g - 0.5;

    float t = min(demi, lerp(_SeuilOmbre - 0.2, 1.0, soleil.shadowAttenuation)) + poils * _IrregulariteBord;
    float horsOmbre = smoothstep(_SeuilOmbre - _Fondu, _SeuilOmbre + _Fondu, t);
    float eclaire   = smoothstep(_SeuilLumiere - _Fondu, _SeuilLumiere + _Fondu, t);
    float4 lumieres = LumieresPigment(i.positionWS, N, bord.g);

    float3 c = base * lerp(_CouleurOmbre.rgb, float3(1, 1, 1), max(horsOmbre, lumieres.a * 0.7));
    c = Densite(c, 1.0 + poils * _VariationLavis);
    c = lerp(c, 1.0 - (1.0 - c) * 0.55, eclaire * _Dilution);

    // La palette ne la touche qu'a moitie : un personnage reste lisible la nuit.
    c = LavisAmbiant(c, lumieres.a, 0.5) * lerp(float3(1, 1, 1), lumieres.rgb, 0.6);

    c = lerp(c, float3(1.0, 0.98, 0.94), _Impact * smoothstep(0.2, 0.5, bord.g + _Impact * 0.5));
    c = lerp(_CouleurEncre.rgb, c, smoothstep(0.02, 0.22, reste));
    c = lerp(float3(1, 1, 1), c, peint);
    return float4(c, 1);
}

// Cerne : la coque retournee, un peu plus grande, a largeur constante a l'ecran.
Varyings VertCerne(Attributes v)
{
    Varyings o = Vert(v);
    float2 n = TransformWorldToHClipDir(o.normalWS).xy;
    n /= max(length(n), 0.0001);
    float plein = 0.55 + 0.9 * SAMPLE_TEXTURE2D_LOD(_BruitTex, sampler_BruitTex, PlanMotif(o.positionWS, o.pied) * 0.4, 0).g;
    float2 taille = float2(_ScreenParams.y / _ScreenParams.x, 1.0) * 2.0;
    o.positionCS.xy += n * _Cerne * plein * taille * o.positionCS.w * (1.0 - _AquaDesactive);
    return o;
}

float4 FragCerne(Varyings i) : SV_Target
{
    if (_AquaDesactive > 0.5) discard;
    clip(ResteEncre(i.positionWS, i.pied));
    float zone;
    float peint = BordDuMonde(i.positionWS, i.pied, 0.5, zone);
    return float4(lerp(float3(1, 1, 1), _CouleurCerne.rgb, peint), 1);
}

// Partie cachee par le decor : hachures d'encre par-dessus.
float4 FragCachee(Varyings i) : SV_Target
{
    if (_AquaDesactive > 0.5 || _CouleurCachee.a <= 0.0) discard;
    clip(ResteEncre(i.positionWS, i.pied));
    clip(ResteDeZone(i.positionWS) - 0.6);
    float2 p = PlanEcran(i.positionWS);
    float hachure = frac((p.x + p.y) * 9.0 + (Bruit(p * 0.6).g - 0.5) * 0.9);
    return float4(_CouleurCachee.rgb, _CouleurCachee.a * (0.35 + 0.65 * step(hachure, 0.5)));
}

// --- Passes techniques ---
float4 VertOmbre(Attributes v) : SV_POSITION
{
    UNITY_SETUP_INSTANCE_ID(v);
    float rafale;
    float3 p = PositionMonde(v, rafale);
    float3 n = TransformObjectToWorldNormal(v.normalOS);
    float4 cs = TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection));
    return ApplyShadowClamping(cs);
}
float4 FragVide() : SV_Target { return 0; }

float4 FragProfondeur(Varyings i, bool avant : SV_IsFrontFace) : SV_Target
{
    if (_AquaDesactive < 0.5)
    {
        float reste;
        DecouperBord(normalize(i.normalWS) * (avant ? 1.0 : -1.0), PlanMotif(i.positionWS, i.pied));
        BordDuMonde(i.positionWS, i.pied, 0.5, reste);
    }
    clip(ResteEncre(i.positionWS, i.pied));
    return i.positionCS.z;
}

#endif
