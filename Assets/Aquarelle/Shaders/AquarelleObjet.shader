Shader "Aquarelle/Objet"
{
    Properties
    {
        [Header(Couleur)]
        _BaseMap ("Texture", 2D) = "white" {}
        _BaseColor ("Couleur", Color) = (1,1,1,1)
        _CouleursSommets ("Utiliser les couleurs de sommets", Range(0,1)) = 0
        _CouleurVoisine ("Pigment voisin (gris = neutre)", Color) = (0.5,0.5,0.5,1)
        _MelangeVoisine ("Melange du pigment voisin", Range(0,1)) = 0.5

        [Header(Lumiere en lavis)]
        _CouleurOmbre ("Teinte des ombres", Color) = (0.55,0.6,0.85,1)
        _SeuilOmbre ("Seuil ombre", Range(0,1)) = 0.5
        _SeuilLumiere ("Seuil lumiere", Range(0,1)) = 0.85
        _Fondu ("Fondu (humide) / net (sec)", Range(0.005,0.3)) = 0.04
        _DensiteOmbre ("Densite de pigment dans l'ombre", Range(0,2)) = 0.2
        _Dilution ("Dilution en pleine lumiere", Range(0,1)) = 0.3

        [Header(Matiere)]
        [NoScaleOffset] _BruitTex ("Texture de bruit", 2D) = "gray" {}
        _EchelleLavis ("Echelle des grands lavis", Range(0.01,1)) = 0.09
        _VariationLavis ("Variation des lavis", Range(0,2)) = 0.6
        _EchelleBord ("Echelle des ondulations", Range(0.02,2)) = 0.3
        _IrregulariteBord ("Irregularite des bords d'ombre", Range(0,1)) = 0.3
        _Lisere ("Lisere de sechage", Range(0,2)) = 0.4
        _Granulation ("Granulation", Range(0,2)) = 0.4

        [Header(Cas particuliers)]
        _Effrange ("Silhouette effrangee (feuillage)", Range(0,1)) = 0
        _Courant ("Courant (eau)", Range(0,0.2)) = 0
        [Toggle] _AncrageObjet ("Motif colle a l'objet (personnages)", Float) = 0
        [Enum(Palit (sol),0,Par pixel (herbe),1,D un bloc (arbre maison),2)] _Disparait ("Au bord du monde", Float) = 0
        _Souplesse ("Souplesse au vent", Range(0,1)) = 0
        [Enum(Hauteur de l objet,0,Alpha des sommets,1)] _PoidsVent ("Ce qui plie", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Faces cachees", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        Cull [_Cull]

        Pass
        {
            Name "Aquarelle"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment FragAquarelle
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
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
            #pragma fragment FragAquarelle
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
