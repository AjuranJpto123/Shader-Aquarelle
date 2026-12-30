using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

/// <summary>Menu Aquarelle : construit le bruit, les materiaux, le rendu 3D et la scene Prairie.</summary>
public static partial class AquarelleBuilder
{
    const string Racine = "Assets/Aquarelle/";
    const string Gen = Racine + "Generes/";
    const string CheminScene = Racine + "Scenes/Aquarelle-Prairie.unity";

    static Color Hex(string h) => Maillage.Hex(h);

    // ------------------------------------------------------------------ Menu

    [MenuItem("Aquarelle/Ouvrir la scene Prairie")]
    static void Ouvrir()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(CheminScene);
    }

    [MenuItem("Aquarelle/Reconstruire Prairie et Ferme (remet les reglages d'origine)")]
    static void Reconstruire()
    {
        if (!EditorUtility.DisplayDialog("Aquarelle", "Reconstruire les scènes Prairie et Ferme ? Vos réglages de matériaux et vos modifications de ces scènes seront remplacés.", "Reconstruire", "Annuler")) return;
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) ToutConstruire();
    }

    /// Ligne de commande : construit, puis enregistre des images dans le dossier donne par -aquaSortie.
    public static void ConstruireEtPhotographier() { Construire(); Photographier(); }

    public static void Photographier()
    {
        string[] args = System.Environment.GetCommandLineArgs();
        string dossier = args[System.Array.IndexOf(args, "-aquaSortie") + 1];
        EditorSceneManager.OpenScene(CheminScene);
        var cam = Camera.main;
        var regl = Object.FindFirstObjectByType<AquarelleScene>();
        regl.Appliquer(); Photo(cam, dossier + "/avec.png");
        regl.effetActif = false; regl.Appliquer(); Photo(cam, dossier + "/sans.png");
        regl.effetActif = true; regl.Appliquer();
        Vector3 depart = cam.transform.position;
        cam.transform.position += cam.transform.right * 1.5f; Photo(cam, dossier + "/decale.png");
        cam.transform.position = depart;
        float taille = cam.orthographicSize;
        cam.orthographicSize = taille * 0.45f; Photo(cam, dossier + "/pres.png");
        cam.orthographicSize = taille;
        cam.GetUniversalAdditionalCameraData().SetRenderer(0); Photo(cam, dossier + "/vue2d.png");
    }

    static void Photo(Camera cam, string chemin)
    {
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        cam.targetTexture = rt; cam.Render(); cam.Render();
        RenderTexture.active = rt;
        var t = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        t.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); t.Apply();
        File.WriteAllBytes(chemin, t.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
    }

    /// Remplace le contenu d'un asset en gardant son identifiant.
    static T Enregistrer<T>(T objet, string chemin) where T : Object
    {
        var ancien = AssetDatabase.LoadAssetAtPath<T>(chemin);
        if (!ancien) { AssetDatabase.CreateAsset(objet, chemin); return objet; }
        EditorUtility.CopySerialized(objet, ancien);
        ancien.name = Path.GetFileNameWithoutExtension(chemin);
        EditorUtility.SetDirty(ancien);
        return ancien;
    }

    // ----------------------------------------------------------------- Bruit

    static float Grad(int x, int y, int periode, int graine, float fx, float fy)
    {
        x = (x % periode + periode) % periode; y = (y % periode + periode) % periode;
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + graine * 982451653);
            h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16;
            float a = (h & 0xffff) / 65535f * Mathf.PI * 2;
            return Mathf.Cos(a) * fx + Mathf.Sin(a) * fy;
        }
    }

    static float Perlin(float u, float v, int p, int g)
    {
        float x = u * p, y = v * p; int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        float sx = fx * fx * fx * (fx * (fx * 6 - 15) + 10), sy = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
        return Mathf.Lerp(Mathf.Lerp(Grad(xi, yi, p, g, fx, fy), Grad(xi + 1, yi, p, g, fx - 1, fy), sx),
                          Mathf.Lerp(Grad(xi, yi + 1, p, g, fx, fy - 1), Grad(xi + 1, yi + 1, p, g, fx - 1, fy - 1), sx), sy);
    }

    static float[] Couche(int n, int periode, int octaves, float gain, int graine)
    {
        var r = new float[n * n]; float min = 9, max = -9;
        for (int i = 0; i < r.Length; i++)
        {
            float u = (i % n) / (float)n, v = (i / n) / (float)n, s = 0, a = 1; int p = periode;
            for (int o = 0; o < octaves; o++) { s += Perlin(u, v, p, graine + o) * a; a *= gain; p *= 2; }
            r[i] = s; min = Mathf.Min(min, s); max = Mathf.Max(max, s);
        }
        for (int i = 0; i < r.Length; i++) r[i] = Mathf.InverseLerp(min, max, r[i]);
        return r;
    }

    static Texture2D Bruit()
    {
        const int n = 512; string chemin = Gen + "Bruit.png";
        float[] r = Couche(n, 4, 5, 0.5f, 1), g = Couche(n, 8, 4, 0.5f, 20), b = Couche(n, 40, 3, 0.7f, 40), a = Couche(n, 48, 3, 0.6f, 60);
        var px = new Color[n * n];
        for (int i = 0; i < px.Length; i++) px[i] = new Color(r[i], g[i], b[i], a[i]);
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false, true); t.SetPixels(px);
        File.WriteAllBytes(chemin, t.EncodeToPNG());
        AssetDatabase.ImportAsset(chemin);
        var imp = (TextureImporter)AssetImporter.GetAtPath(chemin);
        imp.textureType = TextureImporterType.Default;
        imp.sRGBTexture = false; imp.wrapMode = TextureWrapMode.Repeat; imp.mipmapEnabled = true;
        imp.alphaIsTransparency = false; imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(chemin);
    }

    // ------------------------------------------------------------- Materiaux

    static Texture2D bruit;

    static Material Mat(string nom, string ombre, string voisin, params (string, float)[] reglages) => MatShader("Aquarelle/Objet", nom, ombre, voisin, reglages);

    static Material MatShader(string shader, string nom, string ombre, string voisin, params (string, float)[] reglages)
    {
        var m = new Material(Shader.Find(shader)) { name = nom, enableInstancing = true };
        m.SetTexture("_BruitTex", bruit); m.SetFloat("_CouleursSommets", 1);
        m.SetColor("_CouleurOmbre", Hex(ombre)); m.SetColor("_CouleurVoisine", Hex(voisin));
        foreach (var (p, v) in reglages) m.SetFloat(p, v);
        return Enregistrer(m, Gen + nom + ".mat");
    }

    static void Materiaux(out Material sol, out Material bati, out Material feuillage, out Material herbe, out Material eau, out Material perso, out Material papier)
    {
        sol = Mat("Sol", "BDC4EA", "8C8A55", ("_VariationLavis", 0.75f), ("_Dilution", 0.25f), ("_SeuilLumiere", 0.93f), ("_MelangeVoisine", 0.7f));
        bati = Mat("Bati", "BDB8E2", "8A7F80", ("_VariationLavis", 0.45f), ("_EchelleLavis", 0.16f), ("_Lisere", 0.3f), ("_IrregulariteBord", 0.2f), ("_Disparait", 2));
        feuillage = Mat("Feuillage", "9DB4D2", "90904A", ("_Effrange", 0.75f), ("_VariationLavis", 0.9f), ("_EchelleLavis", 0.14f), ("_SeuilOmbre", 0.52f), ("_SeuilLumiere", 0.8f), ("_IrregulariteBord", 0.55f), ("_Dilution", 0.45f), ("_Lisere", 0.5f), ("_Disparait", 2), ("_Souplesse", 0.3f));
        // Meme matiere pour ce qui est etale sur toute la scene en un seul modele (cloture, fleurs).
        Mat("BatiEtale", "BDB8E2", "8A7F80", ("_VariationLavis", 0.45f), ("_EchelleLavis", 0.16f), ("_Lisere", 0.3f), ("_IrregulariteBord", 0.2f), ("_Disparait", 1));
        herbe = Mat("Herbe", "B5C4E4", "8C8A55", ("_VariationLavis", 0.8f), ("_Disparait", 1), ("_Souplesse", 0.7f), ("_PoidsVent", 1));
        eau = Mat("Eau", "B4C8F0", "70909A", ("_VariationLavis", 1.1f), ("_EchelleLavis", 0.12f), ("_EchelleBord", 0.2f), ("_Courant", 0.02f), ("_SeuilLumiere", 0.92f), ("_Dilution", 0.2f));
        perso = MatShader("Aquarelle/Gouache", "MatPersonnage", "A79BD6", "808080");
        papier = new Material(Shader.Find("Aquarelle/Papier")) { name = "Papier" };
        papier.SetTexture("_BruitTex", bruit); papier.EnableKeyword("_TRAIT");
        papier = Enregistrer(papier, Gen + "Papier.mat");
    }

    static Material Etale => AssetDatabase.LoadAssetAtPath<Material>(Gen + "BatiEtale.mat");

    // ------------------------------------------------------------ Rendu URP

    /// Ajoute un rendu 3D "aquarelle" a la suite des rendus existants. Le rendu par defaut ne change pas.
    static int PreparerRendu(Material papier)
    {
        string chemin = Gen + "RenduAquarelle.asset";
        var rendu = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(chemin);
        if (!rendu)
        {
            rendu = ScriptableObject.CreateInstance<UniversalRendererData>();
            rendu.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
            AssetDatabase.CreateAsset(rendu, chemin);
            var passe = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            passe.name = "Papier aquarelle";
            AssetDatabase.AddObjectToAsset(passe, rendu);
            rendu.rendererFeatures.Add(passe);
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(passe, out _, out long id);
            var so = new SerializedObject(rendu); so.Update();
            var carte = so.FindProperty("m_RendererFeatureMap");
            carte.arraySize = 1; carte.GetArrayElementAtIndex(0).longValue = id;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        var f = (FullScreenPassRendererFeature)rendu.rendererFeatures[0];
        f.passMaterial = papier; f.passIndex = 0; f.fetchColorBuffer = true;
        f.requirements = ScriptableRenderPassInput.Depth;
        f.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
        EditorUtility.SetDirty(f); EditorUtility.SetDirty(rendu); AssetDatabase.SaveAssets();

        var urp = (UniversalRenderPipelineAsset)(QualitySettings.renderPipeline ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline);
        var s = new SerializedObject(urp); var liste = s.FindProperty("m_RendererDataList");
        for (int i = 0; i < liste.arraySize; i++) if (liste.GetArrayElementAtIndex(i).objectReferenceValue == rendu) return i;
        int k = liste.arraySize++; liste.GetArrayElementAtIndex(k).objectReferenceValue = rendu;
        s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(urp); AssetDatabase.SaveAssets();
        return k;
    }

    // --------------------------------------------------------------- Terrain

    static float Riviere(float z) => 4.2f + Mathf.Sin(z * 0.33f) * 1.6f;
    static float Chemin(float x) => -1.2f + Mathf.Sin(x * 0.42f) * 0.9f;
    static float Lisse(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

    static float Hauteur(float x, float z)
    {
        float h = Mathf.Sin(x * 0.35f + 1) * 0.25f + Mathf.Sin(z * 0.28f + x * 0.12f) * 0.35f;
        h += Lisse(6, 20, z) * 1.8f + Lisse(8, 20, x) * 1.2f;
        h *= Mathf.Lerp(0.25f, 1, Lisse(0.6f, 2.5f, Mathf.Abs(z - Chemin(x))));                           // chemin aplani
        h *= Mathf.Lerp(0.1f, 1, Lisse(1.6f, 4f, new Vector2(x + 4.5f, z - 3.6f).magnitude - 1));         // sous la maison
        float r = Mathf.Abs(x - Riviere(z));
        return Mathf.Lerp(-0.75f, h, Lisse(0.5f, 2.3f, r));
    }

    static Vector3 Sol(float x, float z) => new(x, Hauteur(x, z), z);

    static Mesh Terrain()
    {
        var m = new Maillage(); const int n = 180; const float cote = 46;
        Color clair = Hex("C9D36A"), vert = Hex("7FAE4E"), terre = Hex("DDBB84"), berge = Hex("A98F5C");
        for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++)
        {
            float x = (i / (float)n - 0.5f) * cote, z = (j / (float)n - 0.5f) * cote;
            float b = Mathf.PerlinNoise(x * 0.22f + 40, z * 0.22f + 40), fin = Mathf.PerlinNoise(x * 0.9f + 40, z * 0.9f + 40);
            Color c = Color.Lerp(clair, vert, Lisse(0.3f, 0.7f, b));
            c = Color.Lerp(terre, c, Lisse(0.45f, 1.0f, Mathf.Abs(z - Chemin(x)) + (fin - 0.5f) * 0.6f));
            // Petit sentier de la porte jusqu'au chemin.
            if (z > Chemin(x) && z < 2.3f) c = Color.Lerp(terre, c, Lisse(0.25f, 0.7f, Mathf.Abs(x + 4.5f) + (fin - 0.5f) * 0.4f));
            c = Color.Lerp(berge, c, Lisse(1.0f, 1.7f, Mathf.Abs(x - Riviere(z)) + (fin - 0.5f) * 0.6f));
            m.Sommet(Sol(x, z), Vector3.up, c);
        }
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
        {
            int a = j * (n + 1) + i, b = a + n + 1;
            m.Triangle(a, b, a + 1); m.Triangle(a + 1, b, b + 1);
        }
        return m.Creer("Terrain", true);
    }

    static Mesh Eau()
    {
        var m = new Maillage(); Color bleu = Hex("8CC3DC"), bleu2 = Hex("79B2D3"); const float w = 2.1f;
        for (int i = 0; i < 92; i++)
        {
            float z0 = i * 0.5f - 23, z1 = z0 + 0.5f, r0 = Riviere(z0), r1 = Riviere(z1);
            m.Quad(new Vector3(r0 - w, 0, z0), new Vector3(r1 - w, 0, z1), new Vector3(r1, 0, z1), new Vector3(r0, 0, z0), bleu);
            m.Quad(new Vector3(r0, 0, z0), new Vector3(r1, 0, z1), new Vector3(r1 + w, 0, z1), new Vector3(r0 + w, 0, z0), bleu2);
        }
        return m.Creer("Riviere");
    }

    // ---------------------------------------------------------------- Objets

    static Mesh Maison()
    {
        var m = new Maillage(); var q = Quaternion.identity;
        Color mur = Hex("F3E3C3"), bois = Hex("7A5238"), toit = Hex("B5573C"), toit2 = Hex("8F4433"), pierre = Hex("A9A39A"), vitre = Hex("6C93AD");
        m.Boite(new Vector3(0, 0.15f, 0), new Vector3(3.5f, 0.5f, 2.7f), q, pierre);
        m.Boite(new Vector3(0, 1.2f, 0), new Vector3(3.2f, 1.9f, 2.4f), q, mur);
        foreach (int s in new[] { -1, 1 }) // pignons
        {
            Vector3 a = new(1.6f * s, 2.15f, -1.2f), b = new(1.6f * s, 2.15f, 1.2f), h = new(1.6f * s, 3.5f, 0);
            if (s > 0) m.Tri(a, h, b, mur); else m.Tri(a, b, h, mur);
        }
        for (int s = -1; s <= 1; s += 2) // toit a deux pans, par rangees de tuiles
            for (int k = 0; k < 6; k++)
            {
                float t = k / 6f + 0.08f;
                m.Boite(new Vector3(0, Mathf.Lerp(1.78f, 3.55f, t), Mathf.Lerp(1.62f, 0.12f, t) * s),
                        new Vector3(3.85f, 0.11f, 0.46f), Quaternion.Euler(49 * s, 0, 0), k % 2 == 0 ? toit : toit2);
            }
        m.Boite(new Vector3(0, 3.62f, 0), new Vector3(3.9f, 0.14f, 0.2f), q, toit2);
        m.Boite(new Vector3(0.9f, 3.5f, 0.5f), new Vector3(0.5f, 1.3f, 0.5f), q, pierre);

        // Colombages : facade (z negatif, vers la camera) et pignon gauche
        const float f = -1.22f, g = -1.62f;
        foreach (float x in new[] { -1.55f, -0.55f, 0.55f, 1.55f }) m.Boite(new Vector3(x, 1.2f, f), new Vector3(0.12f, 1.9f, 0.08f), q, bois);
        foreach (float y in new[] { 0.45f, 2.1f }) m.Boite(new Vector3(0, y, f), new Vector3(3.2f, 0.12f, 0.08f), q, bois);
        m.Boite(new Vector3(-1.05f, 0.82f, f), new Vector3(0.1f, 1.0f, 0.06f), Quaternion.Euler(0, 0, 50), bois);
        m.Boite(new Vector3(1.05f, 0.82f, f), new Vector3(0.1f, 1.0f, 0.06f), Quaternion.Euler(0, 0, -50), bois);
        foreach (float z in new[] { -1.15f, 0, 1.15f }) m.Boite(new Vector3(g, 1.2f, z), new Vector3(0.08f, 1.9f, 0.12f), q, bois);
        m.Boite(new Vector3(g, 2.15f, 0), new Vector3(0.08f, 0.12f, 2.4f), q, bois);
        m.Boite(new Vector3(g, 2.8f, 0), new Vector3(0.08f, 1.2f, 0.1f), q, bois);

        m.Boite(new Vector3(0, 1.0f, f), new Vector3(0.8f, 1.35f, 0.12f), q, Hex("4F7A6B"));
        foreach (float x in new[] { -1.05f, 1.05f })
        {
            m.Boite(new Vector3(x, 1.55f, f), new Vector3(0.6f, 0.62f, 0.1f), q, vitre);
            m.Boite(new Vector3(x, 1.2f, f - 0.1f), new Vector3(0.74f, 0.14f, 0.2f), q, bois);
            for (int i = 0; i < 4; i++)
                m.Boule(new Vector3(x - 0.27f + i * 0.18f, 1.33f, f - 0.14f), Vector3.one * 0.1f, 1, 0.2f, Hex("C8455A"), Hex("F0879A"));
        }
        m.Boite(new Vector3(g, 1.4f, -0.55f), new Vector3(0.1f, 0.6f, 0.6f), q, vitre);
        return m.Creer("Maison");
    }

    static Mesh Arbre(int graine, string sombre, string clair)
    {
        Random.InitState(graine); var m = new Maillage(); Color tronc = Hex("8A6A4F");
        Vector3 haut = new(0.15f, 1.7f, 0.05f);
        m.Cone(new Vector3(0, -0.3f, 0), haut, 0.24f, 0.12f, 8, tronc);
        m.Cone(haut - Vector3.up * 0.5f, new Vector3(-0.7f, 2.3f, 0.2f), 0.09f, 0.04f, 6, tronc);
        m.Cone(haut - Vector3.up * 0.4f, new Vector3(0.8f, 2.2f, -0.2f), 0.09f, 0.04f, 6, tronc);
        for (int i = 0; i < 8; i++)
        {
            float a = i * 2.4f, r = i == 0 ? 0 : Random.Range(0.55f, 0.95f);
            Vector3 c = new(Mathf.Cos(a) * r, 2.5f + Random.Range(-0.35f, 0.75f), Mathf.Sin(a) * r);
            float t = Random.Range(0.55f, 0.85f), nuance = Random.Range(0f, 0.45f);
            m.Boule(c, new Vector3(t, t * 0.8f, t), 3, 0.16f, Hex(sombre), Color.Lerp(Hex(clair), Hex(sombre), nuance));
        }
        return m.Creer("Arbre" + graine);
    }

    static Mesh Sapin()
    {
        var m = new Maillage(); m.Cone(new Vector3(0, -0.3f, 0), new Vector3(0, 0.8f, 0), 0.14f, 0.1f, 7, Hex("7A5A44"));
        for (int i = 0; i < 4; i++)
            m.Boule(new Vector3(0, 0.95f + i * 0.72f, 0), new Vector3(1.0f - i * 0.22f, 0.62f, 1.0f - i * 0.22f), 3, 0.2f, Hex("3F6B5C"), Hex("6F9C72"));
        return m.Creer("Sapin");
    }

    static Mesh Pont()
    {
        var m = new Maillage(); Color p = Hex("C2B59E"), p2 = Hex("A4967F"); const int n = 12; const float l = 2.7f, larg = 0.85f;
        float Y(float t) => 0.12f + Mathf.Sin(t * Mathf.PI) * 0.62f;
        for (int i = 0; i < n; i++)
        {
            float t0 = i / (float)n, t1 = (i + 1f) / n, x0 = Mathf.Lerp(-l, l, t0), x1 = Mathf.Lerp(-l, l, t1), y0 = Y(t0), y1 = Y(t1);
            float xm = (x0 + x1) / 2, ym = (y0 + y1) / 2;
            m.Quad(new Vector3(x0, y0, -larg), new Vector3(x0, y0, larg), new Vector3(x1, y1, larg), new Vector3(x1, y1, -larg), i % 2 == 0 ? p : Color.Lerp(p, p2, 0.35f));
            foreach (int s in new[] { -1, 1 })
            {
                var q = Quaternion.Euler(0, 0, Mathf.Atan2(y1 - y0, x1 - x0) * Mathf.Rad2Deg);
                m.Boite(new Vector3(xm, ym + 0.17f, larg * s), new Vector3(0.5f, 0.42f, 0.16f), q, i % 2 == 0 ? p2 : p);
                // Arche : le mur descend moins bas au milieu.
                float bas = Mathf.Abs((t0 + t1) / 2 - 0.5f) < 0.3f ? ym - 0.3f : -0.7f, h = ym - bas;
                m.Boite(new Vector3(xm, bas + h / 2, larg * s), new Vector3(0.46f, h, 0.14f), Quaternion.identity, p2);
            }
        }
        return m.Creer("Pont");
    }

    static Mesh Rocher(int g)
    {
        Random.InitState(g); var m = new Maillage();
        for (int i = 0; i < 3; i++)
            m.Boule(new Vector3(Random.Range(-0.4f, 0.4f), 0.05f, Random.Range(-0.3f, 0.3f)),
                    new Vector3(Random.Range(0.25f, 0.5f), Random.Range(0.2f, 0.4f), Random.Range(0.25f, 0.45f)), 2, 0.25f, Hex("8E8A93"), Hex("C9C2BA"));
        return m.Creer("Rocher" + g);
    }

    static Vector3 Poteau(int i) { float x = -11f + i * 0.95f; return Sol(x, Chemin(x) + 1.05f); }

    static Mesh Cloture()
    {
        var m = new Maillage(); Color b = Hex("9C7B5B"); Random.InitState(5);
        for (int i = 0; i < 6; i++)
        {
            Vector3 p = Poteau(i);
            m.Boite(p + Vector3.up * 0.3f, new Vector3(0.11f, 1.05f, 0.11f), Quaternion.Euler(Random.Range(-5, 5), Random.Range(0, 30), Random.Range(-5, 5)), b);
            if (i == 5) break;
            Vector3 d = Poteau(i + 1) - p; var q = Quaternion.LookRotation(d);
            foreach (float y in new[] { 0.35f, 0.65f }) m.Boite(p + d / 2 + Vector3.up * y, new Vector3(0.06f, 0.09f, d.magnitude + 0.1f), q, b);
        }
        return m.Creer("Cloture");
    }

    /// Vrai si l'endroit n'est ni sur le chemin, ni dans l'eau, ni dans la maison.
    static bool Libre(float x, float z, float marge) =>
        Mathf.Abs(z - Chemin(x)) > 0.7f + marge && Mathf.Abs(x - Riviere(z)) > 1.6f + marge &&
        !(Mathf.Abs(x + 4.5f) < 2f + marge && Mathf.Abs(z - 3.6f) < 1.6f + marge) && !(Mathf.Abs(x + 4.5f) < 0.7f && z < 3 && z > -1.5f);

    static Mesh Herbes()
    {
        Random.InitState(11); var m = new Maillage();
        for (int k = 0; k < 520; k++)
        {
            float x = Random.Range(-17f, 17f), z = Random.Range(-17f, 17f);
            if (!Libre(x, z, 0.1f) || Mathf.PerlinNoise(x * 0.3f + 45, z * 0.3f + 45) < 0.45f) continue;
            Color c = Color.Lerp(Hex("6E9E45"), Hex("B7C65A"), Random.value), pointe = new Color(c.r, c.g, c.b, 0);   // alpha 0 = plie au vent
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = Sol(x + Random.Range(-0.16f, 0.16f), z + Random.Range(-0.16f, 0.16f));
                Vector3 l = Quaternion.Euler(0, Random.Range(-20f, 110f), 0) * Vector3.right * 0.045f;
                Vector3 h = p + new Vector3(Random.Range(-0.14f, 0.14f), Random.Range(0.25f, 0.5f), Random.Range(-0.14f, 0.14f));
                // Deux faces avec la meme normale : l'herbe s'eclaire comme le sol.
                int a = m.Sommet(p - l, Vector3.up, c); m.Sommet(h, Vector3.up, pointe); m.Sommet(p + l, Vector3.up, c);
                m.Triangle(a, a + 1, a + 2);
                a = m.Sommet(p - l, Vector3.up, c); m.Sommet(h, Vector3.up, pointe); m.Sommet(p + l, Vector3.up, c);
                m.Triangle(a, a + 2, a + 1);
            }
        }
        return m.Creer("Herbes");
    }

    static Mesh Fleurs()
    {
        Random.InitState(23); var m = new Maillage();
        string[] teintes = { "E4576B", "F2B43C", "FFFFFF", "B07CC6", "F08AA5" };
        for (int k = 0; k < 420; k++)
        {
            float x = Random.Range(-15f, 15f), z = Random.Range(-15f, 15f);
            if (!Libre(x, z, 0) || Mathf.PerlinNoise(x * 0.35f + 70, z * 0.35f + 70) < 0.58f) continue;
            Color c = Hex(teintes[Random.Range(0, teintes.Length)]);
            m.Boule(Sol(x, z) + Vector3.up * Random.Range(0.15f, 0.32f), new Vector3(0.085f, 0.06f, 0.085f), 1, 0, c, c);
        }
        return m.Creer("Fleurs");
    }

    static Mesh Personnage()
    {
        var m = new Maillage(); Color peau = Hex("F4CBA8"), robe = Hex("D2495A"), paille = Hex("EFB56A"), cheveux = Hex("2E2A3A");
        foreach (int s in new[] { -1, 1 })
        {
            m.Cone(new Vector3(0.09f * s, 0, 0), new Vector3(0.08f * s, 0.35f, 0), 0.055f, 0.05f, 7, peau);
            m.Cone(new Vector3(0.13f * s, 0.8f, 0), new Vector3(0.3f * s, 0.5f, 0.08f), 0.05f, 0.04f, 6, peau);
        }
        m.Cone(new Vector3(0, 0.26f, 0), new Vector3(0, 0.85f, 0), 0.33f, 0.13f, 14, robe);
        m.Boule(new Vector3(0, 1.02f, 0.02f), Vector3.one * 0.21f, 2, 0, peau, peau);
        m.Boule(new Vector3(0, 1.0f, -0.07f), new Vector3(0.24f, 0.26f, 0.2f), 2, 0.05f, cheveux, cheveux);
        m.Cone(new Vector3(0, 0.95f, -0.16f), new Vector3(0, 0.45f, -0.24f), 0.14f, 0.03f, 8, cheveux);
        m.Cone(new Vector3(0, 1.1f, 0), new Vector3(0, 1.2f, 0), 0.5f, 0.2f, 18, paille, true);
        m.Cone(new Vector3(0, 1.17f, 0), new Vector3(0, 1.24f, 0), 0.225f, 0.215f, 14, Hex("C63F4B"));
        m.Boule(new Vector3(0, 1.22f, 0), new Vector3(0.21f, 0.17f, 0.21f), 2, 0, paille, paille);
        return m.Creer("Personnage");
    }

    static Mesh Corbeau()
    {
        var m = new Maillage(); Color n = Hex("34324A"), n2 = Hex("55557A"), bec = Hex("E0A23C");
        m.Boule(new Vector3(0, 0.3f, 0), new Vector3(0.2f, 0.22f, 0.32f), 2, 0.05f, n, n2);
        m.Boule(new Vector3(0, 0.56f, 0.2f), Vector3.one * 0.16f, 2, 0, n, n2);
        m.Cone(new Vector3(0, 0.55f, 0.32f), new Vector3(0, 0.5f, 0.58f), 0.07f, 0.01f, 7, bec);
        m.Cone(new Vector3(0, 0.3f, -0.22f), new Vector3(0, 0.2f, -0.62f), 0.12f, 0.07f, 7, n, true);
        foreach (int s in new[] { -1, 1 })
        {
            m.Boule(new Vector3(0.17f * s, 0.32f, -0.05f), new Vector3(0.06f, 0.15f, 0.3f), 2, 0.08f, n, n);
            m.Cone(new Vector3(0.07f * s, 0, 0.02f), new Vector3(0.07f * s, 0.15f, 0), 0.02f, 0.02f, 5, bec);
        }
        // Le fromage de la fable
        m.Boite(new Vector3(0, 0.46f, 0.6f), new Vector3(0.13f, 0.1f, 0.16f), Quaternion.Euler(0, 25, 0), Hex("F5D25E"));
        return m.Creer("Corbeau");
    }

    // ----------------------------------------------------------------- Scene

    static GameObject Poser(string nom, Mesh mesh, Material mat, Vector3 p, float angle = 0, float taille = 1, Transform parent = null, bool ombre = true)
    {
        var o = new GameObject(nom, typeof(MeshFilter), typeof(MeshRenderer));
        o.GetComponent<MeshFilter>().sharedMesh = mesh;
        var r = o.GetComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = ombre ? ShadowCastingMode.On : ShadowCastingMode.Off;
        o.transform.SetParent(parent);
        o.transform.SetPositionAndRotation(p, Quaternion.Euler(0, angle, 0));
        o.transform.localScale = Vector3.one * taille;
        return o;
    }

    static Mesh Garder(Mesh m) => Enregistrer(m, Gen + m.name + ".asset");

    public static void Construire()
    {
        // Une nouvelle scene decharge les assets non references : on la cree en premier.
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        bruit = Bruit();
        Materiaux(out var sol, out var bati, out var feuillage, out var herbe, out var eau, out var perso, out var papier);
        int rendu = PreparerRendu(papier);

        RenderSettings.skybox = null; RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.white;

        var soleil = new GameObject("Soleil").AddComponent<Light>();
        soleil.type = LightType.Directional; soleil.shadows = LightShadows.Hard; soleil.intensity = 1;
        soleil.transform.rotation = Quaternion.Euler(48, 60, 0);

        var decor = new GameObject("Decor").transform;
        Poser("Terrain", Garder(Terrain()), sol, Vector3.zero, 0, 1, decor).AddComponent<MeshCollider>();
        Poser("Riviere", Garder(Eau()), eau, Vector3.up * -0.38f, 0, 1, decor, false);

        var maison = Poser("Maison", Garder(Maison()), bati, new Vector3(-4.5f, 0.05f, 3.6f), 0, 1, decor);
        var bm = maison.AddComponent<BoxCollider>(); bm.center = new Vector3(0, 1.2f, 0); bm.size = new Vector3(3.4f, 2.4f, 2.6f);
        float xp = Riviere(-1);
        Poser("Pont", Garder(Pont()), bati, new Vector3(xp, -0.02f, Chemin(xp)), -8, 1, decor).AddComponent<MeshCollider>();
        Poser("Cloture", Garder(Cloture()), Etale, Vector3.zero, 0, 1, decor);

        var rochers = new[] { Garder(Rocher(1)), Garder(Rocher(2)) };
        int nr = 0;
        foreach (var (z, cote) in new[] { (-6f, 1f), (-4f, -1f), (2.2f, 1f), (4.5f, -1f), (7f, 1f), (-8.5f, -1f) })
            Poser("Rocher", rochers[nr++ % 2], bati, new Vector3(Riviere(z) + cote * 1.25f, -0.4f, z), nr * 70, 1.1f, decor);

        var arbres = new[] { Garder(Arbre(1, "5C8B49", "B4C95B")), Garder(Arbre(2, "4C7F55", "94BD62")), Garder(Arbre(3, "C9602F", "F2B04A")), Garder(Sapin()) };
        var plants = new (float x, float z, int type, float t)[] {
            (-8.2f, 4.6f, 0, 1.25f), (-7.4f, 7.2f, 1, 1.4f), (-1.2f, 6.0f, 1, 1.2f), (0.8f, 8.4f, 0, 1.35f), (-3.6f, 8.4f, 3, 1.3f),
            (-10.8f, 1.8f, 3, 1.1f), (8.0f, 2.2f, 2, 1.3f), (9.6f, -2.8f, 0, 1.2f), (8.2f, 6.4f, 3, 1.35f), (10.4f, 4.4f, 3, 1.1f),
            (0.6f, -6.6f, 2, 1.05f), (-7.2f, -6.4f, 0, 1.05f), (7.4f, -7.4f, 3, 1.0f), (9.6f, -5.6f, 1, 1.1f) };
        foreach (var (x, z, type, t) in plants)
        {
            var cc = Poser(type == 3 ? "Sapin" : "Arbre", arbres[type], feuillage, Sol(x, z), x * 53, t, decor).AddComponent<CapsuleCollider>();
            cc.radius = 0.35f; cc.height = 3; cc.center = Vector3.up * 1.5f;
        }
        Poser("Herbes", Garder(Herbes()), herbe, Vector3.zero, 0, 1, decor, false);
        Poser("Fleurs", Garder(Fleurs()), Etale, Vector3.zero, 0, 1, decor, false);
        Poser("Corbeau", Garder(Corbeau()), perso, Poteau(4) + Vector3.up * 0.8f, 160, 1, decor);

        var heros = Poser("Promeneuse", Garder(Personnage()), perso, Sol(-0.4f, Chemin(-0.4f)), 215, 1.1f);

        var cam = new GameObject("Camera isometrique") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.gameObject.AddComponent<AudioListener>();
        cam.orthographic = true; cam.orthographicSize = 6.2f; cam.nearClipPlane = 1; cam.farClipPlane = 70;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.white;
        cam.transform.rotation = Quaternion.Euler(32, 45, 0);
        cam.transform.position = new Vector3(-0.6f, 0.8f, 1.2f) - cam.transform.forward * 26;
        var donnees = cam.GetUniversalAdditionalCameraData();
        donnees.SetRenderer(rendu); donnees.renderPostProcessing = false; donnees.requiresDepthOption = CameraOverrideOption.On;

        heros.AddComponent<PromeneurIso>().cam = cam;
        var regl = new GameObject("Aquarelle (reglages)").AddComponent<AquarelleScene>();
        regl.centre = heros.transform; regl.rayonPeint = 13; regl.Appliquer();

        EditorSceneManager.SaveScene(scene, CheminScene); AssetDatabase.SaveAssets();
        Debug.Log("[Aquarelle] Scene construite, rendu URP numero " + rendu);
    }
}
