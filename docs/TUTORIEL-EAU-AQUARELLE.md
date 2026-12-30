# Coder une vraie eau aquarelle dans Unity

> **Dans ce dépôt, l'eau est déjà terminée** : `AquarelleEau.shader`, `OndesEau.cs` et `ReflexionEau.cs` contiennent l'étape 6, plus la pluie, les palettes et les taches de pigment. Le tutoriel sert à la refaire soi-même, depuis zéro. Le code des étapes est donc plus court que celui du dépôt.

18 décembre 2026

## Ce que vous allez construire

Vous allez remplacer la bande bleue de la Prairie par une rivière qui connaît sa profondeur, blanchit au bord, coule dans ses virages et reflète le décor. Il y a un shader et trois scripts à écrire, en une étape de préparation et six étapes de shader. Chacune de ces six étapes se termine par une image à comparer avec la vôtre.

À gauche, la rivière actuelle. À droite, celle que vous aurez à la fin.

![Rivière avant et après](images-eau/avant-apres.jpg)

En aquarelle, l’eau se peint avec quatre signes, pas avec de la physique :

| Signe | Étape | Idée technique |
| --- | --- | --- |
| Le bleu se charge au milieu | 1 et 2 | Mesurer la profondeur, puis doser le pigment |
| Le papier reste blanc au bord | 3 | Repérer les endroits où la profondeur est presque nulle |
| Des traits suivent le courant | 4 | Étirer un bruit le long de la rivière et le faire glisser |
| Les reflets sont verticaux et flous | 5 | Filmer la scène à l’envers, en petite résolution |

L’étape 6 rend l’eau indépendante de cette scène, pour la réutiliser ailleurs. Si vous visez un téléphone modeste, ne faites pas tourner la caméra miroir de l’étape 5 : c’est la partie la plus chère.

## Avant de commencer

Travaillez sur une copie de la scène : l’ancienne rivière reste ainsi disponible pour comparer.

1. Ouvrez `Aquarelle-Prairie`, puis **File > Save As** et nommez la copie `Aquarelle-Eau`.
2. Sélectionnez `Assets/Aquarelle/Generes/RenduAquarelle`. Dans l’Inspector, mettez **Depth Texture Mode** sur **After Opaques**.
3. Dans la Hierarchy, ouvrez `Decor`, sélectionnez `Riviere` et décochez la case à côté de son nom.

**Pourquoi le point 2 est indispensable.** L’eau va lire la profondeur du décor. Par défaut, ce Renderer copie la profondeur après les objets transparents, donc trop tard pour l’eau. Sans ce réglage, la rivière reste entièrement blanche à l’étape 1. Il s’applique à toutes les scènes qui utilisent ce Renderer.

## Étape 0 : le ruban de la rivière

L’ancienne rivière ne sait pas dans quel sens elle coule. Ce script fabrique un ruban dont chaque sommet connaît sa position en travers et la distance parcourue depuis la source. C’est ce qui fera tourner le courant dans les virages.

Créez `Assets/Aquarelle/Scripts/RiviereMesh.cs` :

```csharp
using System.Collections.Generic;
using UnityEngine;

/// <summary>Fabrique le ruban d'eau le long de quelques points.</summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class RiviereMesh : MonoBehaviour
{
    [Tooltip("Points de passage, de la source vers l'aval. La hauteur vient de l'objet.")]
    public List<Vector3> points = new();
    public float largeur = 4.6f;
    [Range(1, 20)] public int finesse = 8;

    Mesh mesh;

    void OnEnable() => Construire();

    void OnDisable()
    {
        if (mesh) DestroyImmediate(mesh);
    }

    [ContextMenu("Mettre les points de la Prairie")]
    void PointsPrairie()
    {
        points.Clear();
        for (float z = 24; z >= -24; z -= 3)
            points.Add(new Vector3(4.2f + Mathf.Sin(z * 0.33f) * 1.6f, 0, z));
        Construire();
    }

    [ContextMenu("Reconstruire")]
    public void Construire()
    {
        if (points.Count < 2) return;

        // 1. Une courbe lisse qui passe par tous les points.
        var courbe = new List<Vector3>();
        for (int i = 0; i < points.Count - 1; i++)
            for (int k = 0; k < finesse; k++)
                courbe.Add(Courbe(i, k / (float)finesse));
        courbe.Add(points[points.Count - 1]);

        // 2. Deux sommets par point : rive gauche, rive droite.
        var sommets = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        float parcouru = 0;
        for (int i = 0; i < courbe.Count; i++)
        {
            Vector3 avant = courbe[Mathf.Min(i + 1, courbe.Count - 1)] - courbe[Mathf.Max(i - 1, 0)];
            Vector3 droite = Vector3.Cross(Vector3.up, avant).normalized * (largeur / 2);
            if (i > 0) parcouru += Vector3.Distance(courbe[i], courbe[i - 1]);

            sommets.Add(courbe[i] - droite); uvs.Add(new Vector2(-largeur / 2, parcouru));
            sommets.Add(courbe[i] + droite); uvs.Add(new Vector2(largeur / 2, parcouru));

            // 3. Deux triangles entre ce rang et le precedent.
            if (i == 0) continue;
            int n = i * 2;
            triangles.AddRange(new[] { n - 2, n, n - 1, n - 1, n, n + 1 });
        }

        if (!mesh) mesh = new Mesh { name = "Riviere", hideFlags = HideFlags.DontSave };
        mesh.Clear();
        mesh.SetVertices(sommets);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // Catmull-Rom : la courbe passe par les points, les voisins donnent la direction.
    Vector3 Courbe(int i, float t)
    {
        Vector3 a = points[Mathf.Max(i - 1, 0)], b = points[i];
        Vector3 c = points[i + 1], d = points[Mathf.Min(i + 2, points.Count - 1)];
        return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
    }
}
```

**À comprendre**

- `uv.x` va d’une rive à l’autre, `uv.y` suit la longueur. Les deux sont en mètres : un motif garde donc la même taille partout.
- Le ruban est plus large que le lit. C’est voulu : le terrain cache ce qui dépasse et dessine lui-même la berge.
- `Vector3.Cross(up, avant)` donne la direction perpendiculaire à la marche, donc la rive droite.

**Dans Unity**

1. Créez un objet vide `RiviereEau`, à la position `(0, -0.38, 0)`, rotation 0, échelle 1.
2. Ajoutez le composant `RiviereMesh`.
3. Clic droit sur le titre du composant, puis **Mettre les points de la Prairie**.
4. Dans le Mesh Renderer, mettez **Cast Shadows** sur **Off**.

Un ruban rose suit maintenant le lit de la rivière. Le rose est normal : il n’a pas encore de matériau.

## Étape 1 : la profondeur

On mesure, pour chaque pixel d’eau, la distance entre la surface et le fond. On l’affiche d’abord en noir et blanc, car une erreur ici fausserait tout le reste.

Créez `Assets/Aquarelle/Shaders/AquarelleEau.shader`. Pour cela, faites un clic droit dans le dossier (**Create > Shader > Unlit Shader**), effacez tout le contenu du fichier et écrivez :

```hlsl
Shader "Aquarelle/Eau"
{
    Properties
    {
        [NoScaleOffset] _BruitTex ("Texture de bruit", 2D) = "gray" {}

        [Header(Profondeur)]
        _ProfondeurMax ("Profondeur de l'eau foncee", Range(0.05,3)) = 0.4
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
            CBUFFER_END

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

            float4 Frag(Sortie i) : SV_Target
            {
                // --- 1. Profondeur ---
                float2 ecran = GetNormalizedScreenSpaceUV(i.positionCS);
                float fond = Distance(SampleSceneDepth(ecran));
                float surface = Distance(i.positionCS.z);
                float profondeur = (fond - surface) * UNITY_MATRIX_V[2].y;
                float eau = saturate(profondeur / _ProfondeurMax);
                return float4(eau.xxx, 1);
            }
            ENDHLSL
        }
    }
}
```

**À comprendre**

- `Queue = Transparent` dessine l’eau après le décor opaque. La profondeur du fond est alors déjà connue.
- `SampleSceneDepth` lit la distance du décor derrière l’eau. `i.positionCS.z` donne celle de l’eau.
- `Distance` convertit une valeur de 0 à 1 en mètres. Elle suppose une caméra **orthographique** ; avec une caméra en perspective, il faudrait utiliser `LinearEyeDepth`.
- `UNITY_MATRIX_V[2].y` vaut le sinus de l’inclinaison de la caméra. Il transforme une distance mesurée le long du regard en vraie profondeur verticale.

**Dans Unity**

1. Clic droit sur le shader, **Create > Material**. Nommez-le `EauVraie`.
2. Glissez `Generes/Bruit.png` dans **Texture de bruit**.
3. Mettez ce matériau sur `RiviereEau`.

**Vous devez voir** une rivière blanche au milieu et noire près des berges et des rochers.

![Étape 1](images-eau/etape1-profondeur.jpg)

## Étape 2 : la couleur

La profondeur dose maintenant le pigment : dilué au bord, chargé au milieu. On réutilise la fonction `Densite` du shader des objets, donc l’eau garde le même style que le reste.

**A. Les propriétés.** À la fin du bloc `Properties`, après `_ProfondeurMax` :

```hlsl
        [Header(Couleur)]
        _CouleurEau ("Couleur de l'eau", Color) = (0.36,0.62,0.78,1)
        _DensiteBord ("Densite au bord", Range(0,1)) = 0.35
        _DensiteFond ("Densite au milieu", Range(0.5,3)) = 1.5
        _OpaciteBord ("Opacite au bord", Range(0,1)) = 0.35
        _DensiteOmbre ("Densite dans l'ombre", Range(0,2)) = 0.5

        [Header(Lavis)]
        _EchelleLavis ("Echelle des taches", Range(0.01,1)) = 0.12
        _Variation ("Variation des taches", Range(0,2)) = 0.8
```

**B. Les variables.** Juste avant `CBUFFER_END` :

```hlsl
                float4 _CouleurEau;
                float _DensiteBord, _DensiteFond, _OpaciteBord, _DensiteOmbre;
                float _EchelleLavis, _Variation;
```

**C. Le bord du monde.** Juste avant `float4 Frag` :

```hlsl
            // Le meme bord de monde que dans AquarelleObjetPasses.hlsl.
            float ZonePeinte(float3 positionWS)
            {
                if (_AquaRayon <= 0.0) return 1.0;
                float2 plan = PlanEcran(positionWS);
                float tache = Bruit(plan * 0.045).r * 0.75 + Bruit(plan * 0.16).g * 0.25;
                float dist = distance(positionWS.xz, _AquaCentre.xz) + (tache - 0.5) * _AquaRayon * 0.5;
                return smoothstep(0.0, 1.0, (_AquaRayon - dist) / max(_AquaDouceur, 0.01));
            }
```

**D. Le calcul.** Dans `Frag`, supprimez la ligne `return float4(eau.xxx, 1);` et écrivez à sa place :

```hlsl
                // --- 2. Couleur ---
                float2 motif = i.uv;
                float4 lavis = Bruit(motif * float2(1.0, 0.45) * _EchelleLavis);
                float ombre = GetMainLight(TransformWorldToShadowCoord(i.positionWS)).shadowAttenuation;

                float d = lerp(_DensiteBord, _DensiteFond, eau);
                d += (lavis.r - 0.5) * 2.0 * _Variation;
                d += (1.0 - ombre) * _DensiteOmbre;
                float alpha = lerp(_OpaciteBord, 1.0, eau);
                float blanc = 0.0;

                float3 c = Densite(_CouleurEau.rgb, max(d, 0.05));

                // --- Melange final : le blanc du papier passe par-dessus tout ---
                c = lerp(c, float3(1, 1, 1), blanc);
                alpha = max(alpha, blanc);
                float peint = ZonePeinte(i.positionWS);
                return float4(lerp(float3(1, 1, 1), c, peint), lerp(1.0, alpha, peint));
```

**À comprendre**

- `d` est la quantité de pigment. Tout ce qui assombrit l’eau s’ajoute à `d`, jamais à la couleur : le bleu fonce en restant vif, sans virer au gris.
- `float2(1.0, 0.45)` étire les taches dans le sens de la rivière.
- `alpha` laisse voir le fond près du bord, puis le cache au milieu.
- `blanc` ne sert pas encore. Les étapes 3 et 4 vont le remplir.
- `ZonePeinte` efface la rivière au bord de la zone peinte, comme le reste du décor.

**Vous devez voir** une eau bleue, transparente au bord, plus foncée au milieu et dans l’ombre du pont.

![Étape 2](images-eau/etape2-couleur.jpg)

## Étape 3 : les berges

Là où la profondeur est presque nulle, on laisse le papier blanc, puis on pose un fin trait foncé. Comme tout part de la profondeur, les rochers et le personnage reçoivent leur liseré sans code en plus.

**A. Les propriétés**, à la fin de `Properties` :

```hlsl
        [Header(Berges)]
        _LargeurBlanc ("Largeur du blanc", Range(0,0.3)) = 0.05
        _Irregularite ("Irregularite du bord", Range(0,0.3)) = 0.08
        _Lisere ("Lisere fonce", Range(0,2)) = 0.7
```

**B. Les variables**, juste avant `CBUFFER_END` :

```hlsl
                float _LargeurBlanc, _Irregularite, _Lisere;
```

**C. Le calcul**, dans `Frag`, entre `float blanc = 0.0;` et `float3 c = Densite(...)` :

```hlsl
                // --- 3. Berges ---
                float tremble = (Bruit(PlanEcran(i.positionWS) * 0.35).g - 0.5) * _Irregularite;
                float p = profondeur + tremble;
                blanc = 1.0 - smoothstep(_LargeurBlanc * 0.6, _LargeurBlanc, p);
                float ecart = (p - _LargeurBlanc * 1.5) / max(_LargeurBlanc * 0.6, 0.001);
                d += exp(-ecart * ecart) * _Lisere;
```

**À comprendre**

- `tremble` fausse un peu la profondeur avec du bruit. Le bord cesse d’être une ligne parfaite.
- `smoothstep` fait passer le blanc de 1 à 0 sur une bande étroite, pour un bord net comme un coup de pinceau.
- `exp(-ecart * ecart)` dessine une bosse : elle vaut 1 juste après le blanc et 0 ailleurs. C’est le pigment qui s’accumule en séchant.

`_LargeurBlanc` est une **profondeur** en mètres, pas une largeur à l’écran. Une berge en pente douce aura donc un blanc plus large qu’une berge abrupte.

**Vous devez voir** une ligne blanche irrégulière le long des rives et au pied des rochers.

![Étape 3](images-eau/etape3-berges.jpg)

## Étape 4 : le courant et les ronds dans l’eau

Le motif glisse le long de `uv.y`, donc il suit les virages. Un petit script indique au shader où se trouve le personnage, pour dessiner les ronds autour de lui.

**A. Les propriétés**, à la fin de `Properties` :

```hlsl
        [Header(Courant)]
        _Vitesse ("Vitesse du courant", Range(0,3)) = 0.5
        _ForceTraits ("Force des traits", Range(0,1)) = 0.5
        _ForceOndes ("Ronds autour du personnage", Range(0,1)) = 0.8
```

**B. Les variables**, juste avant `CBUFFER_END` :

```hlsl
                float _Vitesse, _ForceTraits, _ForceOndes;
```

**C. La position du personnage**, juste **après** `CBUFFER_END` :

```hlsl
            float4 _EauJoueur;   // xyz : position du personnage, w : 1 s'il est dans l'eau
```

**D. Le défilement**, dans `Frag`, juste après `float2 motif = i.uv;` :

```hlsl
                motif.y -= _Time.y * _Vitesse;      // 4. le motif descend la riviere
```

**E. Les traits et les ronds**, après le bloc des berges et avant `float3 c = Densite(...)` :

```hlsl
                // --- 4. Courant ---
                float trait = Bruit(motif * float2(0.55, 0.07)).g;
                trait = smoothstep(0.60, 0.68, trait) * eau;
                blanc = max(blanc, trait * _ForceTraits);

                float rayon = distance(i.positionWS.xz, _EauJoueur.xz) + tremble * 2.0;
                float onde = sin(rayon * 14.0 - _Time.y * 5.0);
                onde = smoothstep(0.55, 0.85, onde) * smoothstep(1.4, 0.4, rayon) * _EauJoueur.w;
                blanc = max(blanc, onde * _ForceOndes);
```

**F. Le script.** Créez `Assets/Aquarelle/Scripts/OndesEau.cs` :

```csharp
using UnityEngine;

/// <summary>A poser sur le personnage : dit au shader ou il est et s'il touche l'eau.</summary>
[ExecuteAlways]
public class OndesEau : MonoBehaviour
{
    static readonly int EauJoueur = Shader.PropertyToID("_EauJoueur");

    [Tooltip("Hauteur (Y) de la surface de l'eau.")]
    public float niveauEau = -0.38f;

    void LateUpdate()
    {
        Vector3 p = transform.position;
        float dansEau = p.y < niveauEau ? 1 : 0;
        Shader.SetGlobalVector(EauJoueur, new Vector4(p.x, p.y, p.z, dansEau));
    }

    void OnDisable() => Shader.SetGlobalVector(EauJoueur, Vector4.zero);
}
```

**Dans Unity, ne sautez pas ce point :** sélectionnez `Promeneuse`, puis **Add Component > OndesEau**. Écrire le script ne suffit pas : tant qu’il n’est posé sur aucun objet, aucun rond n’apparaît. Pour tester sans lancer le jeu, placez-la en `(3.67, -0.75, -8.5)`. Remettez-la ensuite à sa place avec **Ctrl+Z**.

**À comprendre**

- `float2(0.55, 0.07)` lit le bruit 8 fois moins vite en longueur qu’en largeur. Les taches rondes deviennent de longs traits.
- `sin(rayon * 14 - temps * 5)` crée des cercles qui s’éloignent : 14 règle leur nombre, 5 leur vitesse.
- `_EauJoueur` est en dehors du `CBUFFER` parce que c’est une valeur **globale**, envoyée par un script. Le `CBUFFER` est réservé aux réglages du matériau.

**Vous devez voir** des traits clairs qui suivent la rivière, et des ronds autour de la promeneuse. Dans la vue Scene, l’eau ne bouge que si **Always Refresh** est coché dans le menu des effets.

![Étape 4](images-eau/etape4-courant.jpg)

## Étape 5 : les reflets peints

Une seconde caméra, placée sous la surface, filme le décor à l’envers dans une petite image. L’eau multiplie ensuite sa couleur par cette image, étirée verticalement.

**A. Les propriétés**, à la fin de `Properties` :

```hlsl
        [Header(Reflets)]
        _ForceReflet ("Force des reflets", Range(0,1)) = 0.6
        _EtirementReflet ("Etirement vertical", Range(0,0.1)) = 0.03
```

**B. Les variables**, juste avant `CBUFFER_END` :

```hlsl
                float _ForceReflet, _EtirementReflet;
```

**C. L’image du miroir**, sous la ligne `float4 _EauJoueur;` :

```hlsl
            TEXTURE2D(_RefletTex);
            SAMPLER(sampler_RefletTex);
            float _RefletActif;  // 1 quand ReflexionEau.cs tourne
```

**D. Le calcul**, dans `Frag`, juste après `float3 c = Densite(...)` :

```hlsl
                // --- 5. Reflets ---
                float2 q = float2(ecran.x, 1.0 - ecran.y);   // l'image de la camera miroir est retournee
                q.x += (lavis.g - 0.5) * 0.02;
                float3 reflet = 0;
                for (int k = -2; k <= 2; k++)
                    reflet += SAMPLE_TEXTURE2D(_RefletTex, sampler_RefletTex, q + float2(0, k * 0.5 * _EtirementReflet)).rgb;
                reflet /= 5.0;
                c *= lerp(float3(1, 1, 1), reflet, _ForceReflet * _RefletActif * eau);
```

**E. Le script.** Créez `Assets/Aquarelle/Scripts/ReflexionEau.cs` :

```csharp
using UnityEngine;

/// <summary>A poser sur la camera miroir : elle filme la scene depuis dessous la surface.</summary>
[ExecuteAlways, RequireComponent(typeof(Camera))]
public class ReflexionEau : MonoBehaviour
{
    static readonly int RefletTex = Shader.PropertyToID("_RefletTex");
    static readonly int RefletActif = Shader.PropertyToID("_RefletActif");

    public Camera principale;
    public float niveauEau = -0.38f;
    [Tooltip("Hauteur de l'image en pixels. Petit = flou et leger.")]
    [Range(64, 720)] public int resolution = 270;

    Camera miroir;
    RenderTexture image;

    void OnEnable() => miroir = GetComponent<Camera>();

    public void LateUpdate()
    {
        if (!principale) return;

        int largeur = Mathf.Max(1, Mathf.RoundToInt(resolution * principale.aspect));
        if (!image || image.width != largeur || image.height != resolution)
        {
            Liberer();
            image = new RenderTexture(largeur, resolution, 24) { hideFlags = HideFlags.DontSave };
            miroir.targetTexture = image;
        }

        // Position et direction retournees par rapport a la surface.
        Vector3 p = principale.transform.position, f = principale.transform.forward, h = principale.transform.up;
        transform.position = new Vector3(p.x, 2 * niveauEau - p.y, p.z);
        transform.rotation = Quaternion.LookRotation(new Vector3(f.x, -f.y, f.z), new Vector3(-h.x, h.y, -h.z));

        miroir.orthographic = true;
        miroir.orthographicSize = principale.orthographicSize;
        miroir.aspect = principale.aspect;
        miroir.depth = principale.depth - 1;   // se dessine avant la camera principale

        Shader.SetGlobalTexture(RefletTex, image);
        Shader.SetGlobalFloat(RefletActif, 1);
    }

    void OnDisable()
    {
        Shader.SetGlobalFloat(RefletActif, 0);
        Liberer();
    }

    void Liberer()
    {
        if (!image) return;
        miroir.targetTexture = null;
        image.Release();
        DestroyImmediate(image);
    }
}
```

**Dans Unity**

1. Dupliquez `Camera isometrique` (**Ctrl+D**) et nommez la copie `Camera miroir`.
2. Sur la copie, supprimez **Audio Listener** et mettez le **Tag** sur **Untagged**. Sinon Unity peut la prendre pour la caméra principale.
3. Ajoutez `ReflexionEau` et glissez `Camera isometrique` dans **Principale**.

**À comprendre**

- Imaginez un miroir posé à plat. Pour savoir ce qu’il montre, on place un second œil sous la surface, à la même distance que la vraie caméra, et on regarde vers le haut. Ce que cet œil voit, c’est le reflet.
- Le terrain n’apparaît pas dans le miroir : vu de dessous, ses faces sont de dos et ne sont pas dessinées. Le fond reste donc blanc.
- Multiplier par du blanc ne change rien. Seuls les arbres, le pont et les rochers teintent l’eau.
- `1.0 - ecran.y` remet l’image à l’endroit, car la caméra miroir la produit retournée.
- La boucle fait la moyenne de 5 lectures décalées en hauteur : c’est le flou vertical.

**Vous devez voir** une teinte sombre devant le pont. À 0,6, elle se confond presque avec le bleu : montez **Force des reflets** à 1 sur le matériau `EauVraie`. Pour la voir seule, mettez aussi **Variation des taches** et **Force des traits** à 0.

Cette tache sombre est le reflet du pont, pas son ombre. L’ombre du soleil tombe de l’autre côté du pont, qui la cache à la caméra.

À gauche, les réglages normaux. À droite, le réglage de vérification.

![Étape 5](images-eau/etape5-reflets.jpg)

## Étape 6 : une eau qui marche dans n’importe quel projet

Jusqu’ici, l’eau dépend encore de la Prairie. Cette étape supprime ces dépendances, pour que vous puissiez partager le shader.

| Ce qui était figé | Ce qui le remplace |
| --- | --- |
| Hauteur de l’eau `-0.38`, écrite dans deux scripts | La hauteur réelle de l’objet eau |
| Caméra orthographique obligatoire | Un calcul valable aussi en perspective |
| Un seul personnage | Jusqu’à 8 objets, chacun avec son rayon |
| Pivot du personnage aux pieds | Le bas du modèle, trouvé tout seul |
| Motifs à la taille de la Prairie | Un réglage **Échelle du monde** |
| Ruban `RiviereMesh` obligatoire | Une case pour un lac ou un simple plan |

**A. Les propriétés**, à la fin de `Properties` :

```hlsl
        [Header(Adaptation)]
        _Echelle ("Echelle du monde", Float) = 1
        [Toggle] _MotifMonde ("Eau sans ruban (lac, plan)", Float) = 0
        _Contraste ("Contraste des reflets", Range(1,4)) = 2
```

**B. Les variables**, juste avant `CBUFFER_END` :

```hlsl
                float _Echelle, _MotifMonde, _Contraste;
```

**C. Plusieurs objets dans l’eau.** Remplacez la ligne `float4 _EauJoueur;` par :

```hlsl
            #define EAU_MAX 8
            float4 _EauObjets[EAU_MAX];   // xyz : pieds de l'objet, w : rayon de ses ronds
            float _EauNombre;
```

**D. La position du fond.** Remplacez toute la fonction `Distance`, avec son commentaire, par :

```hlsl
            // Position dans le monde du decor visible derriere l'eau.
            float3 PointDuFond(float2 ecran)
            {
                float z = SampleSceneDepth(ecran);
                #if !UNITY_REVERSED_Z
                    z = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, z);
                #endif
                return ComputeWorldSpacePosition(ecran, z, UNITY_MATRIX_I_VP);
            }
```

**E. La profondeur.** Dans `Frag`, remplacez les trois lignes `float fond`, `float surface` et `float profondeur` par :

```hlsl
                float echelle = max(_Echelle, 0.001);
                float profondeur = (i.positionWS.y - PointDuFond(ecran).y) / echelle;
```

**F. Le motif.** Remplacez `float2 motif = i.uv;` par :

```hlsl
                float2 motif = (_MotifMonde > 0.5 ? i.positionWS.xz : i.uv) / echelle;
```

**G. Le tremblé.** Remplacez la ligne `float tremble` par :

```hlsl
                float tremble = (Bruit(i.positionWS.xz / echelle * 0.35).g - 0.5) * _Irregularite;
```

**H. Les ronds.** Remplacez les quatre lignes qui vont de `float rayon` à `blanc = max(blanc, onde * _ForceOndes);` par :

```hlsl
                for (int n = 0; n < (int)_EauNombre; n++)
                {
                    float4 o = _EauObjets[n];
                    float r = distance(i.positionWS.xz, o.xz) / o.w + tremble * 1.4;   // 0 au centre, 1 au bord
                    float h = (i.positionWS.y - o.y) / o.w;                            // hauteur d'eau au-dessus des pieds
                    float onde = smoothstep(0.55, 0.85, sin(r * 20.0 - _Time.y * 5.0));
                    onde *= smoothstep(1.0, 0.3, r) * smoothstep(0.0, 0.1, h) * step(h, 2.0);
                    blanc = max(blanc, onde * _ForceOndes);
                }
```

**I. Les reflets.** Remplacez la ligne `c *= lerp(float3(1, 1, 1), reflet, ...)` par :

```hlsl
                reflet = pow(saturate(reflet), _Contraste);
                float part = _ForceReflet * _RefletActif * eau;
                c *= lerp(float3(1, 1, 1), reflet, part);
                blanc *= lerp(1.0, dot(reflet, 0.333), part);   // moins de traits blancs dans un reflet sombre
```

**J. Le script des ronds.** Remplacez tout le contenu de `OndesEau.cs` :

```csharp
using System.Collections.Generic;
using UnityEngine;

/// <summary>A poser sur tout ce qui entre dans l'eau : personnage, ennemi, objet.</summary>
[ExecuteAlways]
public class OndesEau : MonoBehaviour
{
    const int Max = 8;   // le meme nombre que dans le shader
    static readonly int Objets = Shader.PropertyToID("_EauObjets");
    static readonly int Nombre = Shader.PropertyToID("_EauNombre");
    static readonly List<OndesEau> tous = new();
    static readonly Vector4[] valeurs = new Vector4[Max];

    [Tooltip("Rayon des ronds, en unites du monde.")]
    public float rayon = 1.4f;

    Renderer corps;

    void OnEnable()
    {
        corps = GetComponentInChildren<Renderer>();
        tous.Add(this);
    }

    void OnDisable()
    {
        tous.Remove(this);
        if (tous.Count == 0) Shader.SetGlobalFloat(Nombre, 0);
    }

    void LateUpdate()
    {
        if (tous[0] != this) return;   // un seul envoi par image, pour tout le monde

        int n = Mathf.Min(tous.Count, Max);
        for (int i = 0; i < n; i++)
        {
            Vector3 p = tous[i].transform.position;
            // Le bas du modele, meme si son pivot est au milieu du corps.
            float pieds = tous[i].corps ? tous[i].corps.bounds.min.y : p.y;
            valeurs[i] = new Vector4(p.x, pieds, p.z, Mathf.Max(0.01f, tous[i].rayon));
        }
        Shader.SetGlobalVectorArray(Objets, valeurs);
        Shader.SetGlobalFloat(Nombre, n);
    }
}
```

**K. Le script du miroir.** Remplacez tout le contenu de `ReflexionEau.cs` :

```csharp
using UnityEngine;

/// <summary>A poser sur la camera miroir : elle filme la scene depuis dessous la surface.</summary>
[ExecuteAlways, RequireComponent(typeof(Camera)), DefaultExecutionOrder(100)]
public class ReflexionEau : MonoBehaviour
{
    static readonly int RefletTex = Shader.PropertyToID("_RefletTex");
    static readonly int RefletActif = Shader.PropertyToID("_RefletActif");

    [Tooltip("Vide = la camera taguee MainCamera.")]
    public Camera principale;
    [Tooltip("L'objet eau : sa hauteur donne le niveau de la surface.")]
    public Transform surface;
    [Tooltip("Hauteur de l'image en pixels. Petit = flou et leger.")]
    [Range(64, 720)] public int resolution = 270;

    Camera miroir;
    RenderTexture image;

    void OnEnable() => miroir = GetComponent<Camera>();

    public void LateUpdate()
    {
        Camera cam = principale ? principale : Camera.main;
        if (!cam || !surface) { Shader.SetGlobalFloat(RefletActif, 0); return; }

        int largeur = Mathf.Max(1, Mathf.RoundToInt(resolution * cam.aspect));
        if (!image || image.width != largeur || image.height != resolution)
        {
            Liberer();
            image = new RenderTexture(largeur, resolution, 24) { hideFlags = HideFlags.DontSave };
            miroir.targetTexture = image;
        }

        // 1. Les memes reglages que la camera principale.
        miroir.orthographic = cam.orthographic;
        miroir.orthographicSize = cam.orthographicSize;
        miroir.fieldOfView = cam.fieldOfView;
        miroir.nearClipPlane = cam.nearClipPlane;
        miroir.farClipPlane = cam.farClipPlane;
        miroir.aspect = cam.aspect;
        miroir.depth = cam.depth - 1;   // se dessine avant la camera principale
        miroir.clearFlags = CameraClearFlags.SolidColor;
        miroir.backgroundColor = Color.white;   // blanc = rien a refleter

        // 2. Position et direction retournees par rapport a la surface.
        float niveau = surface.position.y;
        Vector3 p = cam.transform.position, f = cam.transform.forward, h = cam.transform.up;
        transform.position = new Vector3(p.x, 2 * niveau - p.y, p.z);
        transform.rotation = Quaternion.LookRotation(new Vector3(f.x, -f.y, f.z), new Vector3(-h.x, h.y, -h.z));

        // 3. Le plan de coupe est pose sur l'eau : ce qui est dessous n'est pas filme.
        miroir.ResetProjectionMatrix();
        Matrix4x4 vue = miroir.worldToCameraMatrix;
        Vector3 point = vue.MultiplyPoint(new Vector3(p.x, niveau, p.z));
        Vector3 normale = vue.MultiplyVector(Vector3.up).normalized;
        miroir.projectionMatrix = miroir.CalculateObliqueMatrix(
            new Vector4(normale.x, normale.y, normale.z, -Vector3.Dot(point, normale)));

        Shader.SetGlobalTexture(RefletTex, image);
        Shader.SetGlobalFloat(RefletActif, 1);
    }

    void OnDisable()
    {
        Shader.SetGlobalFloat(RefletActif, 0);
        Liberer();
    }

    void Liberer()
    {
        if (!image) return;
        miroir.targetTexture = null;
        image.Release();
        DestroyImmediate(image);
    }
}
```

**Dans Unity**

1. Vérifiez que `Promeneuse` porte bien le composant `OndesEau`.
2. Sur `Camera miroir`, glissez `RiviereEau` dans le nouveau champ **Surface**. S’il reste vide, il n’y a pas de reflet.
3. Sur le matériau `EauVraie`, mettez **Force des reflets** à 1, puis baissez à votre goût.

**À comprendre**

- `PointDuFond` retrouve la position dans le monde du décor situé derrière l’eau. La profondeur est alors une simple différence de hauteur, quelle que soit la caméra.
- Le shader compare la hauteur de chaque pixel d’eau à celle des pieds. Il sait donc seul si un objet trempe dans l’eau : aucun script n’a plus besoin du niveau.
- Dans les ronds, la distance est divisée par le rayon. Le dessin garde ainsi les mêmes proportions pour une souris ou pour un géant.
- Le plan de coupe oblique empêche la caméra miroir de filmer ce qui est sous l’eau.

**Vous devez voir** la même rivière, avec un reflet plus marqué sous le pont.

![Étape 6](images-eau/etape6-adaptable.jpg)

Voici le même shader dans une autre scène : caméra en perspective, eau à 12,5 de hauteur, monde trois fois plus grand, simple plan sans ruban. L’objet vert flotte au-dessus de l’eau : il a un reflet, mais pas de ronds.

![Le shader dans une autre scène](images-eau/etape6-autre-projet.jpg)

### Installer l’eau dans un autre projet

1. Copiez `AquarelleEau.shader`, `AquarelleCommun.hlsl`, `Bruit.png`, `OndesEau.cs` et `ReflexionEau.cs`, plus `RiviereMesh.cs` pour une rivière. Le projet doit utiliser URP.
2. Dans le Renderer utilisé par la caméra, mettez **Depth Texture Mode** sur **After Opaques**. Dans l’URP Asset, cochez **Depth Texture**.
3. Posez l’eau : un objet avec `RiviereMesh`, ou un **3D Object > Plane** avec la case **Eau sans ruban** cochée sur le matériau.
4. Réglez **Échelle du monde** : 1 si un personnage mesure environ 1,5 unité, 3 s’il est trois fois plus grand.
5. Réglez **Profondeur de l’eau foncée** selon la profondeur de votre lit.
6. Posez `OndesEau` sur chaque personnage et adaptez son **Rayon**.
7. Dupliquez la caméra principale pour faire le miroir, comme à l’étape 5, et remplissez **Surface**.

**Ce qui reste limité.** Une caméra miroir ne sert qu’un seul niveau d’eau, parfaitement horizontal. Au-delà de 8 objets `OndesEau`, les suivants n’ont pas de ronds. Le papier et le style des autres objets viennent du reste du dossier Aquarelle, pas de ce shader.

## Réglages, pannes et mobile

Changez un seul réglage à la fois, en commençant par **Profondeur de l’eau foncée** : c’est celui qui transforme le plus l’image.

| Envie | Réglage |
| --- | --- |
| Eau plus claire | Baisser **Densité au milieu** |
| Ruisseau très transparent | Monter **Profondeur de l’eau foncée**, baisser **Opacité au bord** |
| Torrent | Monter **Vitesse du courant** et **Force des traits** |
| Étang calme | Vitesse à 0.1, **Force des traits** à 0 |
| Bord plus dessiné | Monter **Liseré foncé** et **Irrégularité du bord** |

| Ce que vous voyez | Cause probable |
| --- | --- |
| Eau rose | Erreur dans le shader : lisez la Console |
| Eau toute blanche à l’étape 1 | **Depth Texture Mode** n’est pas sur **After Opaques** |
| Aucune eau visible | `RiviereEau` n’est pas à Y = -0.38, ou les points manquent |
| Pas de ronds | `OndesEau` n’est pas posé sur la promeneuse, ou ses pieds sont au-dessus de l’eau |
| Reflets invisibles | **Force des reflets** est trop basse : essayez 1 |
| Pas de reflets du tout | Étape 5 : **Principale** est vide. Étape 6 : **Surface** est vide |
| Reflets décalés dans la vue Scene | Normal : ils sont calculés pour la vue Game |
| L’écran de jeu filme de dessous | La caméra miroir est restée taguée **MainCamera**, ou **Principale** est vide |

**Sur mobile**, l’étape 5 redessine une partie du décor : baissez **Resolution** à 128, ou désactivez `Camera miroir`. Aucune mesure n’a été faite sur téléphone.

**Ce qui a été vérifié.** Le code de chaque étape a été compilé et rendu dans une copie du projet, avec Unity 6000.3.24f1 et URP 17.3 ; les images viennent de ces rendus. L’étape 6 a aussi été testée en mode Play, et dans une seconde scène en perspective et en orthographique. Les clics dans l’éditeur, les téléphones et OpenGL n’ont pas été testés.

## Pour aller plus loin

- [ ] Faire varier la vitesse du courant selon la largeur de la rivière
- [ ] Ajouter des traînées blanches en aval des rochers
- [ ] Cacher les petits objets à la caméra miroir avec son **Culling Mask**
