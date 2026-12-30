// Peinture opaque et cernee, pour les personnages, les ennemis et ce qui compte dans l'action.
Shader "Aquarelle/Gouache"
{
    Properties
    {
        [Header(Couleur)]
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Couleur", Color) = (1,1,1,1)
        _CouleursSommets ("Utiliser les couleurs de sommets", Range(0,1)) = 0
        [HideInInspector] _CouleurVoisine ("Pigment voisin (gris = neutre)", Color) = (0.5,0.5,0.5,1)
        [HideInInspector] _MelangeVoisine ("Melange du pigment voisin", Range(0,1)) = 0.5

        [Header(Lumiere en lavis)]
        _CouleurOmbre ("Teinte des ombres", Color) = (0.55,0.6,0.85,1)
        _SeuilOmbre ("Seuil ombre", Range(0,1)) = 0.5
        _SeuilLumiere ("Seuil lumiere", Range(0,1)) = 0.88
        _Fondu ("Fondu (humide) / net (sec)", Range(0.005,0.3)) = 0.012
        [HideInInspector] _DensiteOmbre ("Densite de pigment dans l'ombre", Range(0,2)) = 0.2
        _Dilution ("Touches de lumiere", Range(0,1)) = 0.6

        [Header(Matiere)]
        [NoScaleOffset] _BruitTex ("Texture de bruit", 2D) = "gray" {}
        [HideInInspector] _EchelleLavis ("Echelle des grands lavis", Range(0.01,1)) = 0.09
        _VariationLavis ("Traces du pinceau", Range(0,2)) = 0.5
        _EchelleBord ("Echelle des ondulations", Range(0.02,2)) = 0.7
        _IrregulariteBord ("Irregularite des bords d'ombre", Range(0,1)) = 0.12
        [HideInInspector] _Lisere ("Lisere de sechage", Range(0,2)) = 0.4
        [HideInInspector] _Granulation ("Granulation", Range(0,2)) = 0.4

        [Header(Cas particuliers)]
        [HideInInspector] _Effrange ("Silhouette effrangee (feuillage)", Range(0,1)) = 0
        [HideInInspector] _Courant ("Courant (eau)", Range(0,0.2)) = 0
        [Toggle] _AncrageObjet ("Motif colle a l'objet (personnages)", Float) = 1
        [Enum(Palit (sol),0,Par pixel (herbe),1,D un bloc (arbre maison),2)] _Disparait ("Au bord du monde", Float) = 2
        _Souplesse ("Souplesse au vent", Range(0,1)) = 0
        [Enum(Hauteur de l objet,0,Alpha des sommets,1)] _PoidsVent ("Ce qui plie", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Faces cachees", Float) = 2

        [Header(Lisibilite)]
        _CouleurCerne ("Couleur du cerne", Color) = (0.13,0.10,0.20,1)
        _Cerne ("Epaisseur du cerne", Range(0,0.01)) = 0.0024
        _CouleurCachee ("Hachures quand le decor le cache (alpha = force)", Color) = (0.20,0.14,0.36,0.75)

        [Header(Pilote par PeintureVivante)]
        _CouleurEncre ("Couleur de l'encre", Color) = (0.08,0.06,0.14,1)
        _Impact ("Coup recu", Range(0,1)) = 0
        _Encre ("Fond en encre", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+50" }
        Cull [_Cull]

        Pass
        {
            Name "Gouache"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragGouache
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #include "AquarelleObjetPasses.hlsl"
            ENDHLSL
        }

        // Dessinee avant le personnage : seulement la ou le decor est devant lui.
        Pass
        {
            Name "Cachee"
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest Greater ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            Stencil { Ref 64 ReadMask 64 WriteMask 64 Comp NotEqual Pass Replace }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragCachee
            #pragma multi_compile_instancing
            #include "AquarelleObjetPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "Cerne"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Front
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertCerne
            #pragma fragment FragCerne
            #pragma multi_compile_instancing
            #include "AquarelleObjetPasses.hlsl"
            ENDHLSL
        }

        // Pour la vue Scene d'un projet dont le rendu par defaut est 2D.
        Pass
        {
            Name "Apercu2D"
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragGouache
            #define AQUA_APERCU
            #include "AquarelleObjetPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex VertOmbre
            #pragma fragment FragVide
            #pragma multi_compile_instancing
            #include "AquarelleObjetPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragProfondeur
            #pragma multi_compile_instancing
            #include "AquarelleObjetPasses.hlsl"
            ENDHLSL
        }
    }
}
