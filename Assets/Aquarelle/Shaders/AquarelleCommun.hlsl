#ifndef AQUARELLE_COMMUN_INCLUDED
#define AQUARELLE_COMMUN_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Reglages globaux envoyes par AquarelleScene.cs.
// Sans ce composant ils valent 0 : l'effet reste actif et rien n'est efface.
float4 _AquaCentre;      // xyz : centre de la zone peinte
float  _AquaRayon;       // 0 = monde entierement peint
float  _AquaDouceur;     // largeur du bord de la zone peinte
float  _AquaDesactive;   // 1 = rendu 3D ordinaire, pour comparer

// Texture de bruit (repetable) :
// R = grands lavis, G = ondulations, B = granulation du pigment, A = relief du papier.
TEXTURE2D(_BruitTex);
SAMPLER(sampler_BruitTex);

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

#endif