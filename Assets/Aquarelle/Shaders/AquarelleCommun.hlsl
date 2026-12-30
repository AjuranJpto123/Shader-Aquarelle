#ifndef AQUARELLE_COMMUN_INCLUDED
#define AQUARELLE_COMMUN_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// ---------------------------------------------------------------------------
// Reglages globaux, envoyes par les scripts. Tous valent 0 quand le script
// correspondant est absent : 0 veut donc toujours dire "ne rien changer".
// ---------------------------------------------------------------------------

// AquarelleScene.cs
float4 _AquaCentre;      // xyz : centre de la zone peinte
float  _AquaRayon;       // 0 = monde entierement peint, < 0 = seulement les zones
float  _AquaDouceur;     // largeur du bord de la zone peinte
float  _AquaDesactive;   // 1 = rendu 3D ordinaire, pour comparer
float4 _AquaVent;        // xy : direction (x et z) multipliee par la force, z : vitesse
float  _AquaPluie;       // 0 a 1

// PaletteAquarelle (envoyee par AquarelleScene.cs)
float4 _PalTeinte;       // rgb : lavis pose sur toute la scene, a : force
float4 _PalVegetation;   // rgb : couleur qui remplace les verts, a : force
float4 _PalOmbre;        // rgb : teinte des ombres, a : force
float4 _PalPapier;       // rgb : teinte du papier, a : force
float  _PalDensite;      // pigment en plus (> 0) ou en moins (< 0)
float  _PalDelave;       // 1 = le decor a perdu ses couleurs

// ZoneAquarelle.cs
#define AQUA_ZONES 8
float4 _AquaZones[AQUA_ZONES];       // xyz : centre, w : rayon
float4 _AquaZonesForme[AQUA_ZONES];  // xy : demi-taille (0 = rond), zw : cosinus et sinus de l'angle
float  _AquaZonesNombre;

// LumierePigment.cs
#define AQUA_LUMIERES 8
float4 _AquaLumPos[AQUA_LUMIERES];   // xyz : position, w : portee
float4 _AquaLumCoul[AQUA_LUMIERES];  // rgb : couleur, a : force
float  _AquaLumNombre;

// TachesFluides.cs
TEXTURE2D(_AquaTaches);
SAMPLER(sampler_AquaTaches);
float4 _AquaTachesZone;  // xy : centre (x et z), z : cote en metres, w : 1 si actif

// Texture de bruit (repetable) :
// R = grands lavis, G = ondulations, B = granulation du pigment, A = relief du papier.
TEXTURE2D(_BruitTex);
SAMPLER(sampler_BruitTex);

float4 Bruit(float2 uv) { return SAMPLE_TEXTURE2D(_BruitTex, sampler_BruitTex, uv); }

// Position projetee sur le plan de l'ecran, en unites du monde.
// Le motif a la meme taille partout a l'ecran mais reste colle au monde :
// il ne "glisse" pas quand la camera se deplace (tant qu'elle ne tourne pas).
float2 PlanEcran(float3 positionWS)
{
    return float2(dot(positionWS, UNITY_MATRIX_V[0].xyz),
                  dot(positionWS, UNITY_MATRIX_V[1].xyz));
}

// Modele de densite de pigment (loi de Beer-Lambert) : d = 1 ne change rien,
// d > 1 ajoute du pigment (plus sombre ET plus sature), d < 1 dilue vers le papier.
float3 Densite(float3 c, float d)
{
    return pow(max(c, 0.0001), d);
}

// ---------------------------------------------------------------------------
// Zone peinte : 0 ou moins = papier nu, 1 ou plus = peint.
// ---------------------------------------------------------------------------
float ResteDeZone(float3 positionWS)
{
    if (_AquaRayon == 0.0) return 10.0;

    float2 plan = PlanEcran(positionWS);
    float tache = Bruit(plan * 0.045).r * 0.75 + Bruit(plan * 0.16).g * 0.25 - 0.5;

    float reste = -1000.0;
    if (_AquaRayon > 0.0)
        reste = _AquaRayon - distance(positionWS.xz, _AquaCentre.xz) - tache * _AquaRayon * 0.5;

    for (int n = 0; n < (int)_AquaZonesNombre; n++)
    {
        float2 q = positionWS.xz - _AquaZones[n].xz;
        float2 cs = _AquaZonesForme[n].zw;
        q = abs(float2(q.x * cs.x - q.y * cs.y, q.x * cs.y + q.y * cs.x)) - _AquaZonesForme[n].xy;
        float bord = length(max(q, 0.0)) + min(max(q.x, q.y), 0.0);
        reste = max(reste, _AquaZones[n].w - bord - tache * 3.0);
    }
    return reste / max(_AquaDouceur, 0.01);
}

// ---------------------------------------------------------------------------
// Lumieres ponctuelles en taches de pigment.
// rgb : glacis colore a multiplier, a : part de lumiere (0 a 1).
// ---------------------------------------------------------------------------
float4 LumieresPigment(float3 positionWS, float3 N, float ondulation)
{
    float3 glacis = 1.0;
    float total = 0.0;
    for (int n = 0; n < (int)_AquaLumNombre; n++)
    {
        float3 vers = _AquaLumPos[n].xyz - positionWS;
        float brut = length(vers);
        float d = brut / _AquaLumPos[n].w;
        if (d > 1.3) continue;
        float face = dot(N, vers / max(brut, 0.001)) * 0.5 + 0.5;
        d += (ondulation - 0.5) * 0.28;
        // Trois lavis superposes, du plus large au plus intense, chacun avec un bord net.
        float a = smoothstep(1.0, 0.90, d) * 0.35
                + smoothstep(0.66, 0.56, d) * 0.35
                + smoothstep(0.34, 0.22, d) * 0.30;
        float e = (d - 0.94) / 0.05;
        a = saturate(a * (0.4 + 0.6 * face) + exp(-e * e) * 0.12) * _AquaLumCoul[n].a;
        glacis *= lerp(float3(1, 1, 1), _AquaLumCoul[n].rgb, saturate(a));
        total += a;
    }
    return float4(glacis, saturate(total));
}

// La lumiere dilue le pigment (le papier transparait), puis le teinte.
float3 Eclairer(float3 c, float4 lumieres)
{
    return lerp(c, float3(1, 1, 1), lumieres.a * 0.22) * lumieres.rgb;
}

// ---------------------------------------------------------------------------
// Palettes
// ---------------------------------------------------------------------------
float3 PaletteVegetation(float3 c)
{
    float vert = smoothstep(-0.07, 0.09, (c.g - c.r) / (c.g + c.r + 0.001)) * step(c.b * 1.05, c.g);
    float clarte = dot(c, float3(0.3, 0.6, 0.1));
    return lerp(c, _PalVegetation.rgb * (0.35 + clarte * 1.6), vert * _PalVegetation.a);
}

// Le lavis general de la palette. Une lumiere l'efface, comme une reserve de papier.
float3 LavisAmbiant(float3 c, float lumiere, float part)
{
    return c * lerp(float3(1, 1, 1), _PalTeinte.rgb, _PalTeinte.a * part * (1.0 - lumiere));
}

// ---------------------------------------------------------------------------
// Taches de pigment : rgb = absorption (les couleurs se melangent comme de la
// vraie peinture : jaune + bleu = vert), a = humidite.
// ---------------------------------------------------------------------------
float4 LireTaches(float3 positionWS)
{
    if (_AquaTachesZone.w < 0.5) return 0.0;
    float2 loin = abs(positionWS.xz - _AquaTachesZone.xy) / _AquaTachesZone.z;
    float dedans = step(max(loin.x, loin.y), 0.47);
    return SAMPLE_TEXTURE2D_LOD(_AquaTaches, sampler_AquaTaches, positionWS.xz / _AquaTachesZone.z, 0) * dedans;
}

// Pose les taches sur une couleur. L'eau souleve d'abord un peu la peinture du
// dessous ; sans cela, un rouge sur de l'herbe serait toujours marron.
float3 PoserTaches(float3 c, float3 absorption, float variation)
{
    float couvert = 1.0 - exp(-dot(absorption, 0.8));
    c = lerp(c, float3(1, 1, 1), couvert * 0.75);
    return c * exp(-absorption * variation);
}

// ---------------------------------------------------------------------------
// Pluie : anneaux qui s'elargissent, un par case, a un endroit different a chaque goutte.
// ---------------------------------------------------------------------------
float2 Hasard(float3 p)
{
    p = frac(p * float3(0.1031, 0.1030, 0.0973));
    p += dot(p, p.yzx + 33.33);
    return frac((p.xx + p.yz) * p.zy);
}

float AnneauxPluie(float2 p)
{
    float r = 0.0;
    for (int k = 0; k < 2; k++)
    {
        float2 q = p * 1.4 + k * float2(0.37, 0.71);
        float2 c = floor(q);
        float t = _Time.y * 0.9 + Hasard(float3(c, k * 7.0 + 1.0)).x;
        float2 h = Hasard(float3(c, floor(t) + k * 13.0));
        t = frac(t);
        float d = length(frac(q) - 0.5 - (h - 0.5) * 0.4);
        r = max(r, smoothstep(0.045, 0.0, abs(d - t * 0.30)) * (1.0 - t) * step(h.x, 0.75));
    }
    return r * _AquaPluie;
}

// ---------------------------------------------------------------------------
// Vent : deplacement d'un sommet. xyz : decalage, w : rafale (0 a 1).
// ---------------------------------------------------------------------------
float4 Vent(float3 positionWS, float poids)
{
    float force = length(_AquaVent.xy);
    if (poids <= 0.0 || force <= 0.0) return 0.0;
    float2 dir = _AquaVent.xy / force;
    float t = _Time.y * _AquaVent.z;
    float rafale = SAMPLE_TEXTURE2D_LOD(_BruitTex, sampler_BruitTex, positionWS.xz * 0.035 - dir * t * 0.05, 0).r;
    rafale = smoothstep(0.3, 0.75, rafale);
    float fremit = sin(t * 3.1 + positionWS.x * 1.7 + positionWS.z * 2.3) * 0.25;
    float a = (0.15 + rafale + fremit * (0.3 + rafale)) * force * poids;
    return float4(dir.x * a, -abs(a) * 0.3, dir.y * a, rafale);
}

#endif
