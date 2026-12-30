using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

/// <summary>Scene Ferme : champs de ble, moulin a eau, pont, ennemis d'encre, dechirure, palettes.</summary>
public static partial class AquarelleBuilder
{
    const string CheminFerme = Racine + "Scenes/Aquarelle-Ferme.unity";
    const float NiveauEau = -0.38f;
    static readonly Rect Champ = new(-14.5f, 1.8f, 9.5f, 9.5f), Champ2 = new(-13f, -12.5f, 8f, 6.5f);

    [MenuItem("Aquarelle/Ouvrir la scene Ferme")]
    static void OuvrirFerme()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(CheminFerme);
    }

    // Les scenes d'un paquet installe par lien Git sont en lecture seule.
    [MenuItem("Aquarelle/Ouvrir la scene Ferme", true), MenuItem("Aquarelle/Ouvrir la scene Prairie", true), MenuItem("Aquarelle/Reconstruire Prairie et Ferme (remet les reglages d'origine)", true)]
    static bool DansLeProjet() => AssetDatabase.IsValidFolder(Racine.TrimEnd('/'));

    /// Ajoute le rendu aquarelle a l'asset URP du projet (utile apres une installation par le Package Manager).
    [MenuItem("Aquarelle/Installer le rendu dans ce projet")]
    public static void Installer()
    {
        var urp = (QualitySettings.renderPipeline ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
        if (!urp) { Debug.LogError("[Aquarelle] Ce projet n'utilise pas URP."); return; }
        string[] trouves = AssetDatabase.FindAssets("RenduAquarelle t:UniversalRendererData");
        if (trouves.Length == 0) { Debug.LogError("[Aquarelle] RenduAquarelle.asset est introuvable."); return; }
        var rendu = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(AssetDatabase.GUIDToAssetPath(trouves[0]));

        var s = new SerializedObject(urp); var liste = s.FindProperty("m_RendererDataList");
        int numero = -1;
        for (int i = 0; i < liste.arraySize; i++) if (liste.GetArrayElementAtIndex(i).objectReferenceValue == rendu) numero = i;
        if (numero < 0)
        {
            numero = liste.arraySize++;
            liste.GetArrayElementAtIndex(numero).objectReferenceValue = rendu;
        }
        s.FindProperty("m_MainLightShadowsSupported").boolValue = true;
        s.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(urp); AssetDatabase.SaveAssets();
        Debug.Log("[Aquarelle] Rendu installe, numero " + numero + ". Choisissez-le dans le champ Renderer de votre camera.");
    }

    // --------------------------------------------------------------- Terrain

    static float RiviereF(float z) => 5.4f + Mathf.Sin(z * 0.27f + 0.6f) * 1.3f;
    static float CheminF(float x) => -1.4f + Mathf.Sin(x * 0.35f + 0.5f) * 0.6f;

    static float HauteurF(float x, float z)
    {
        float h = Mathf.Sin(x * 0.3f + 2) * 0.18f + Mathf.Sin(z * 0.26f + x * 0.1f) * 0.22f + Lisse(9, 22, z) * 1.6f + Lisse(10, 22, x) * 1.4f;
        h *= Mathf.Lerp(0.2f, 1, Lisse(0.7f, 2.6f, Mathf.Abs(z - CheminF(x))));
        h *= Mathf.Lerp(0.15f, 1, Lisse(2.2f, 4.5f, new Vector2(x - RiviereF(3) - 3.3f, z - 3).magnitude));   // sous le moulin
        return Mathf.Lerp(-0.8f, h, Lisse(0.7f, 2.4f, Mathf.Abs(x - RiviereF(z))));
    }

    static Vector3 SolF(float x, float z) => new(x, HauteurF(x, z), z);

    // Distance au bord d'un champ : negative dedans.
    static float Bord(Rect r, float x, float z) => Mathf.Max(Mathf.Abs(x - r.center.x) - r.width / 2, Mathf.Abs(z - r.center.y) - r.height / 2);

    static bool LibreF(float x, float z, float marge) =>
        Mathf.Abs(z - CheminF(x)) > 0.8f + marge && Mathf.Abs(x - RiviereF(z)) > 1.8f + marge && Bord(Champ, x, z) > marge && Bord(Champ2, x, z) > marge &&
        new Vector2(x - RiviereF(3) - 3.3f, z - 3).magnitude > 2.4f + marge;

    static Mesh TerrainF()
    {
        var m = new Maillage(); const int n = 180; const float cote = 48;
        Color clair = Hex("CDD673"), vert = Hex("86B255"), terre = Hex("E0C08C"), berge = Hex("A98F5C"), sillon = Hex("C99B58"), ble = Hex("DDB868");
        for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++)
        {
            float x = (i / (float)n - 0.5f) * cote, z = (j / (float)n - 0.5f) * cote;
            float b = Mathf.PerlinNoise(x * 0.2f + 60, z * 0.2f + 20), fin = Mathf.PerlinNoise(x * 0.9f + 40, z * 0.9f + 40) - 0.5f;
            Color c = Color.Lerp(clair, vert, Lisse(0.3f, 0.7f, b));
            float champ = Mathf.Min(Bord(Champ, x, z), Bord(Champ2, x, z)) + fin * 0.6f;
            c = Color.Lerp(Color.Lerp(ble, sillon, Mathf.Sin(x * 9) * 0.5f + 0.5f), c, Lisse(-0.1f, 0.35f, champ));
            c = Color.Lerp(terre, c, Lisse(0.5f, 1.1f, Mathf.Abs(z - CheminF(x)) + fin * 0.6f));
            c = Color.Lerp(berge, c, Lisse(1.2f, 1.9f, Mathf.Abs(x - RiviereF(z)) + fin * 0.6f));
            m.Sommet(SolF(x, z), Vector3.up, c);
        }
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
        {
            int a = j * (n + 1) + i, b = a + n + 1;
            m.Triangle(a, b, a + 1); m.Triangle(a + 1, b, b + 1);
        }
        return m.Creer("FermeTerrain", true);
    }

    // Une lame a deux faces, eclairee comme le sol. alpha 1 au pied, 0 a la pointe : c'est ce que le vent fait plier.
    static void Lame(Maillage m, Vector3 p, Vector3 h, float largeur, Color c)
    {
        Vector3 l = Quaternion.Euler(0, Random.Range(-20f, 110f), 0) * Vector3.right * largeur;
        Color bout = new(c.r, c.g, c.b, 0);
        for (int s = 0; s < 2; s++)
        {
            int a = m.Sommet(p - l, Vector3.up, c); m.Sommet(h, Vector3.up, bout); m.Sommet(p + l, Vector3.up, c);
            if (s == 0) m.Triangle(a, a + 1, a + 2); else m.Triangle(a, a + 2, a + 1);
        }
    }

    static Mesh Bles()
    {
        Random.InitState(31); var m = new Maillage();
        Color clair = Hex("F0CC66"), fonce = Hex("D39A3C"), epi = Hex("F5D88A");
        foreach (var champ in new[] { Champ, Champ2 })
            for (float x = champ.xMin; x < champ.xMax; x += 0.3f) for (float z = champ.yMin; z < champ.yMax; z += 0.26f)
            {
                float px = x + Random.Range(-0.1f, 0.1f), pz = z + Random.Range(-0.1f, 0.1f);
                if (Bord(champ, px, pz) > -0.15f * Random.value) continue;
                Color c = Color.Lerp(clair, fonce, Mathf.PerlinNoise(px * 0.5f + 9, pz * 0.5f + 9) * 0.8f + Random.value * 0.3f);
                for (int i = 0; i < 3; i++)
                {
                    Vector3 p = SolF(px, pz) + new Vector3(Random.Range(-0.12f, 0.12f), 0, Random.Range(-0.12f, 0.12f));
                    Vector3 h = p + new Vector3(Random.Range(-0.12f, 0.12f), Random.Range(0.6f, 0.9f), Random.Range(-0.12f, 0.12f));
                    Lame(m, p, h, 0.05f, c);
                    // L'epi : une lame large et courte, entierement souple.
                    Color e = Color.Lerp(epi, c, Random.value * 0.6f); e.a = 0.2f;
                    Lame(m, Vector3.Lerp(p, h, 0.72f), h + (h - p) * 0.12f, 0.055f, e);
                }
            }
        return m.Creer("FermeBles");
    }

    static Mesh HerbesF()
    {
        Random.InitState(12); var m = new Maillage();
        for (int k = 0; k < 620; k++)
        {
            float x = Random.Range(-18f, 18f), z = Random.Range(-18f, 18f);
            if (!LibreF(x, z, 0.1f) || Mathf.PerlinNoise(x * 0.3f + 15, z * 0.3f + 45) < 0.45f) continue;
            Color c = Color.Lerp(Hex("6E9E45"), Hex("BBCB62"), Random.value);
            for (int i = 0; i < 5; i++)
            {
                Vector3 p = SolF(x + Random.Range(-0.16f, 0.16f), z + Random.Range(-0.16f, 0.16f));
                Lame(m, p, p + new Vector3(Random.Range(-0.14f, 0.14f), Random.Range(0.25f, 0.5f), Random.Range(-0.14f, 0.14f)), 0.045f, c);
            }
        }
        return m.Creer("FermeHerbes");
    }

    static Mesh FleursF()
    {
        Random.InitState(24); var m = new Maillage();
        string[] teintes = { "E4576B", "E4576B", "F2B43C", "FFFFFF", "7D8FD0" };   // coquelicots et bleuets
        for (int k = 0; k < 520; k++)
        {
            float x = Random.Range(-16f, 16f), z = Random.Range(-16f, 16f);
            if (!LibreF(x, z, 0) || Mathf.PerlinNoise(x * 0.35f + 20, z * 0.35f + 70) < 0.56f) continue;
            Color c = Hex(teintes[Random.Range(0, teintes.Length)]);
            m.Boule(SolF(x, z) + Vector3.up * Random.Range(0.15f, 0.32f), new Vector3(0.085f, 0.06f, 0.085f), 1, 0, c, c);
        }
        return m.Creer("FermeFleurs");
    }

    // ---------------------------------------------------------------- Objets

    static Mesh Moulin()
    {
        var m = new Maillage(); var q = Quaternion.identity;
        Color pierre = Hex("B9B0A4"), pierre2 = Hex("9E958D"), mur = Hex("F1DFBE"), bois = Hex("7A5238"), toit = Hex("7C8AA0"), toit2 = Hex("62708A"), vitre = Hex("6C93AD");
        for (int k = 0; k < 4; k++) // soubassement en assises
            m.Boite(new Vector3(0, -0.45f + k * 0.42f, 0), new Vector3(3.0f + (k % 2) * 0.05f, 0.42f, 3.4f + (k % 2) * 0.05f), q, k % 2 == 0 ? pierre : pierre2);
        m.Boite(new Vector3(0, 2.0f, 0), new Vector3(2.8f, 1.7f, 3.2f), q, mur);
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 a = new(-1.4f, 2.85f, 1.6f * s), b = new(1.4f, 2.85f, 1.6f * s), h = new(0, 4.35f, 1.6f * s);
            if (s > 0) m.Tri(a, b, h, mur); else m.Tri(a, h, b, mur);
            for (int k = 0; k < 6; k++)
            {
                float t = k / 6f + 0.08f;
                m.Boite(new Vector3(Mathf.Lerp(1.75f, 0.12f, t) * s, Mathf.Lerp(2.5f, 4.4f, t), 0), new Vector3(0.5f, 0.11f, 3.8f), Quaternion.Euler(0, 0, -47 * s), k % 2 == 0 ? toit : toit2);
            }
        }
        m.Boite(new Vector3(0, 4.48f, 0), new Vector3(0.2f, 0.14f, 3.85f), q, toit2);
        const float f = -1.62f, g = -1.42f; // pignon (z negatif) et mur cote riviere (x negatif)
        foreach (float x in new[] { -1.35f, 0, 1.35f }) m.Boite(new Vector3(x, 2.0f, f), new Vector3(0.12f, 1.7f, 0.08f), q, bois);
        foreach (float y in new[] { 1.2f, 2.85f }) m.Boite(new Vector3(0, y, f), new Vector3(2.8f, 0.13f, 0.08f), q, bois);
        m.Boite(new Vector3(-0.68f, 2.0f, f), new Vector3(0.1f, 1.9f, 0.06f), Quaternion.Euler(0, 0, 35), bois);
        m.Boite(new Vector3(0.68f, 2.1f, f - 0.01f), new Vector3(0.6f, 0.65f, 0.1f), q, vitre);
        m.Boite(new Vector3(0, 3.5f, f), new Vector3(0.45f, 0.5f, 0.1f), q, vitre);
        foreach (float z in new[] { -1.55f, 1.55f }) m.Boite(new Vector3(g, 2.0f, z), new Vector3(0.08f, 1.7f, 0.12f), q, bois);
        foreach (float y in new[] { 1.2f, 2.85f }) m.Boite(new Vector3(g, y, 0), new Vector3(0.08f, 0.13f, 3.2f), q, bois);
        m.Boite(new Vector3(-1.75f, 0.85f, 0), new Vector3(0.9f, 0.16f, 0.16f), q, bois); // axe de la roue
        return m.Creer("FermeMoulin");
    }

    static Mesh Roue()
    {
        var m = new Maillage(); Color bois = Hex("8A5E3E"), bois2 = Hex("A87B52"); const float r = 1.35f; const int n = 12;
        for (int i = 0; i < n; i++)
        {
            var q = Quaternion.Euler(i * 360f / n, 0, 0); var q2 = Quaternion.Euler((i + 0.5f) * 360f / n, 0, 0);
            float corde = 2 * r * Mathf.Sin(Mathf.PI / n) + 0.06f;
            foreach (float x in new[] { -0.26f, 0.26f })
            {
                m.Boite(q2 * new Vector3(x, r * 0.97f, 0), new Vector3(0.07f, 0.13f, corde), q2, bois2);
                if (i % 2 == 0) m.Boite(q * new Vector3(x, r / 2, 0), new Vector3(0.07f, r, 0.09f), q, bois);
            }
            m.Boite(q * new Vector3(0, r + 0.05f, 0), new Vector3(0.56f, 0.32f, 0.06f), q, bois);   // pales
        }
        m.Cone(new Vector3(-0.34f, 0, 0), new Vector3(0.34f, 0, 0), 0.16f, 0.16f, 8, bois, true);
        return m.Creer("FermeRoue");
    }

    static Mesh Epouvantail()
    {
        var m = new Maillage(); Color bois = Hex("8A6A4F"), toile = Hex("E8D3A4"), chemise = Hex("6F8FB8"), paille = Hex("E9BD5C");
        m.Cone(Vector3.down * 0.2f, Vector3.up * 1.3f, 0.05f, 0.05f, 6, bois);
        m.Boite(new Vector3(0, 1.15f, 0), new Vector3(1.3f, 0.07f, 0.07f), Quaternion.Euler(0, 0, 4), bois);
        m.Cone(new Vector3(0, 0.6f, 0), new Vector3(0, 1.25f, 0), 0.3f, 0.17f, 10, chemise);
        foreach (int s in new[] { -1, 1 })
        {
            m.Cone(new Vector3(0.12f * s, 1.16f, 0), new Vector3(0.52f * s, 1.12f, 0), 0.11f, 0.13f, 8, chemise);
            m.Boule(new Vector3(0.62f * s, 1.12f, 0), new Vector3(0.12f, 0.07f, 0.07f), 1, 0.3f, paille, paille);
        }
        m.Boule(new Vector3(0, 1.45f, 0), Vector3.one * 0.19f, 2, 0.05f, toile, toile);
        m.Cone(new Vector3(0, 1.52f, 0), new Vector3(0, 1.58f, 0), 0.38f, 0.16f, 14, paille, true);
        m.Cone(new Vector3(0, 1.56f, 0), new Vector3(0.05f, 1.86f, 0), 0.17f, 0.04f, 10, paille, true);
        return m.Creer("FermeEpouvantail");
    }

    static Mesh Meule()
    {
        var m = new Maillage(); Color a = Hex("E3B954"), b = Hex("F3D88C");
        // Etages de paille qui se recouvrent, comme un toit de chaume.
        for (int i = 0; i < 6; i++)
        {
            float t = i / 6f, r = Mathf.Lerp(0.95f, 0.16f, t * t * 0.6f + t * 0.4f);
            m.Cone(new Vector3(0, -0.1f + t * 1.5f, 0), new Vector3(0, 0.28f + t * 1.5f, 0), r + 0.05f, r * 0.8f, 14, Color.Lerp(a, b, i % 2 * 0.6f + t * 0.3f), true);
        }
        m.Cone(new Vector3(0, 1.4f, 0), new Vector3(0.04f, 1.75f, 0), 0.14f, 0.02f, 8, a);
        return m.Creer("FermeMeule");
    }

    static Mesh Lanterne()
    {
        var m = new Maillage(); Color bois = Hex("6E4B35"), feu = Hex("FFD98A");
        m.Cone(Vector3.down * 0.2f, Vector3.up * 1.7f, 0.06f, 0.045f, 7, bois);
        m.Boite(new Vector3(0.18f, 1.66f, 0), new Vector3(0.45f, 0.06f, 0.06f), Quaternion.identity, bois);
        m.Boite(new Vector3(0.36f, 1.42f, 0), new Vector3(0.18f, 0.24f, 0.18f), Quaternion.identity, feu);
        m.Boite(new Vector3(0.36f, 1.57f, 0), new Vector3(0.26f, 0.06f, 0.26f), Quaternion.identity, bois);
        m.Boite(new Vector3(0.36f, 1.28f, 0), new Vector3(0.23f, 0.05f, 0.23f), Quaternion.identity, bois);
        return m.Creer("FermeLanterne");
    }

    static Mesh ClotureF()
    {
        var m = new Maillage(); Color b = Hex("9C7B5B"); Random.InitState(6);
        Vector3 P(int i) { float x = -14.5f + i * 1.0f; return SolF(x, CheminF(x) + 1.35f); }
        for (int i = 0; i < 10; i++)
        {
            m.Boite(P(i) + Vector3.up * 0.3f, new Vector3(0.11f, 1.0f, 0.11f), Quaternion.Euler(Random.Range(-5, 5), Random.Range(0, 30), Random.Range(-5, 5)), b);
            if (i == 9) break;
            Vector3 d = P(i + 1) - P(i); var q = Quaternion.LookRotation(d);
            foreach (float y in new[] { 0.35f, 0.62f }) m.Boite(P(i) + d / 2 + Vector3.up * y, new Vector3(0.06f, 0.09f, d.magnitude + 0.1f), q, b);
        }
        return m.Creer("FermeCloture");
    }

    static Mesh GoutteEncre()
    {
        var m = new Maillage(); Color bas = Hex("2A2147"), haut = Hex("5A4A92"), oeil = Hex("FFF3D6"), pupille = Hex("D8324A");
        m.Boule(new Vector3(0, 0.36f, 0), new Vector3(0.44f, 0.38f, 0.42f), 3, 0.05f, bas, haut);
        m.Cone(new Vector3(0, 0.62f, -0.02f), new Vector3(0.05f, 1.02f, -0.14f), 0.24f, 0.02f, 12, haut);
        m.Boule(new Vector3(0.06f, 1.08f, -0.17f), Vector3.one * 0.075f, 1, 0, haut, haut);
        foreach (int s in new[] { -1, 1 })
        {
            m.Boule(new Vector3(0.16f * s, 0.46f, 0.34f), new Vector3(0.11f, 0.14f, 0.07f), 2, 0, oeil, oeil);
            m.Boule(new Vector3(0.14f * s, 0.45f, 0.40f), new Vector3(0.045f, 0.07f, 0.03f), 1, 0, pupille, pupille);
            m.Boule(new Vector3(0.42f * s, 0.2f, 0.08f), new Vector3(0.14f, 0.11f, 0.15f), 2, 0.05f, bas, bas);
        }
        return m.Creer("GoutteEncre");
    }

    static Mesh BouleSort()
    {
        var m = new Maillage(); m.Boule(Vector3.zero, Vector3.one * 0.17f, 2, 0.12f, Color.white, Color.white);
        return m.Creer("BouleSort");
    }

    // ------------------------------------------------------------- Palettes

    static PaletteAquarelle Palette(string nom, (string, float) lavis, (string, float) vegetation, (string, float) ombres, (string, float) papier, float densite, float delave = 0)
    {
        static Color C((string h, float a) v) { Color c = Hex(v.h); c.a = v.a; return c; }
        if (!AssetDatabase.IsValidFolder(Gen + "Palettes")) AssetDatabase.CreateFolder(Gen.TrimEnd('/'), "Palettes");
        var p = ScriptableObject.CreateInstance<PaletteAquarelle>();
        p.name = nom; p.lavis = C(lavis); p.vegetation = C(vegetation); p.ombres = C(ombres); p.papier = C(papier); p.densite = densite; p.delave = delave;
        return Enregistrer(p, Gen + "Palettes/" + nom + ".asset");
    }

    static PaletteAquarelle[] Palettes() => new[]
    {
        Palette("Automne", ("FFE9C8", 0.6f), ("EDB65C", 0.8f), ("B08FB0", 0.6f), ("FDF6E6", 0.6f), 0.05f),
        Palette("Hiver", ("DCE8F7", 0.7f), ("CFDCE6", 0.9f), ("93A9DC", 0.8f), ("F6F9FD", 0.8f), -0.12f),
        Palette("Nuit", ("5468BC", 1), ("6F9A94", 0.6f), ("B4B2EA", 0.8f), ("E9EBF6", 0.8f), 0, 0.2f),
        Palette("Donjon", ("A792BC", 0.9f), ("8C82A6", 0.8f), ("7A68A8", 0.8f), ("F1EAE8", 0.7f), 0.15f, 0.65f),
    };

    // ----------------------------------------------------------------- Scene

    static Camera Isometrique(int rendu, Vector3 regard)
    {
        var cam = new GameObject("Camera isometrique") { tag = "MainCamera" }.AddComponent<Camera>();
        cam.gameObject.AddComponent<AudioListener>();
        cam.orthographic = true; cam.orthographicSize = 6.2f; cam.nearClipPlane = 1; cam.farClipPlane = 70;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.white;
        cam.transform.rotation = Quaternion.Euler(32, 45, 0);
        cam.transform.position = regard - cam.transform.forward * 26;
        var d = cam.GetUniversalAdditionalCameraData();
        d.SetRenderer(rendu); d.renderPostProcessing = false; d.requiresDepthOption = CameraOverrideOption.On;
        return cam;
    }

    /// Riviere complete : ruban, materiau, camera miroir.
    static ReflexionEau PoserEau(Camera cam, int rendu, System.Func<float, float> cours, float largeur)
    {
        var o = new GameObject("RiviereEau", typeof(MeshFilter), typeof(MeshRenderer));
        o.transform.position = Vector3.up * NiveauEau;
        o.GetComponent<MeshRenderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Gen + "EauVraie.mat");
        o.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        var r = o.AddComponent<RiviereMesh>(); r.largeur = largeur;
        for (float z = 24; z >= -24; z -= 3) r.points.Add(new Vector3(cours(z), 0, z));
        r.Construire();

        var miroir = new GameObject("Camera miroir").AddComponent<Camera>();
        miroir.GetUniversalAdditionalCameraData().SetRenderer(rendu);
        var reflet = miroir.gameObject.AddComponent<ReflexionEau>();
        reflet.principale = cam; reflet.surface = o.transform;
        return reflet;
    }

    static (TachesFluides, EffetsAquarelle) PoserEffets(Transform centre)
    {
        var o = new GameObject("Effets aquarelle");
        var t = o.AddComponent<TachesFluides>(); t.shader = Shader.Find("Hidden/Aquarelle/Fluide"); t.bruit = bruit; t.centre = centre;
        var mat = new Material(Shader.Find("Aquarelle/Effet")) { name = "Effet" }; mat.SetTexture("_BruitTex", bruit);
        var e = o.AddComponent<EffetsAquarelle>(); e.materiau = Enregistrer(mat, Gen + "Effet.mat");
        return (t, e);
    }

    static LumierePigment Lumiere(Transform parent, Vector3 local, Color c, float portee, float force, float vacillement)
    {
        var l = new GameObject("Lumiere peinte").AddComponent<LumierePigment>();
        l.transform.SetParent(parent, false); l.transform.localPosition = local;
        l.couleur = c; l.portee = portee; l.force = force; l.vacillement = vacillement;
        return l;
    }

    public static void ConstruireFerme()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        bruit = AssetDatabase.LoadAssetAtPath<Texture2D>(Gen + "Bruit.png");
        Materiaux(out var sol, out var bati, out var feuillage, out var herbe, out _, out var perso, out var papier);
        var ble = Mat("Ble", "D9B7B4", "B98A3C", ("_VariationLavis", 0.7f), ("_Disparait", 1), ("_Souplesse", 1), ("_PoidsVent", 1), ("_Dilution", 0.35f));
        var ennemi = MatShader("Aquarelle/Gouache", "MatEnnemi", "8C78C8", "808080", ("_Cerne", 0.003f));
        ennemi.SetColor("_CouleurCerne", Hex("140E26")); ennemi.SetColor("_CouleurCachee", new Color(0.65f, 0.08f, 0.16f, 0.8f)); EditorUtility.SetDirty(ennemi);
        var matSort = MatShader("Aquarelle/Gouache", "MatSort", "C8B4DC", "808080"); matSort.SetFloat("_CouleursSommets", 0); EditorUtility.SetDirty(matSort);
        int rendu = PreparerRendu(papier);

        RenderSettings.skybox = null; RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = Color.white;
        var soleil = new GameObject("Soleil").AddComponent<Light>();
        soleil.type = LightType.Directional; soleil.shadows = LightShadows.Hard; soleil.intensity = 1;
        soleil.transform.rotation = Quaternion.Euler(48, 60, 0);

        var decor = new GameObject("Decor").transform;
        var terrain = Poser("Terrain", Garder(TerrainF()), sol, Vector3.zero, 0, 1, decor); terrain.AddComponent<MeshCollider>();
        Poser("Bles", Garder(Bles()), ble, Vector3.zero, 0, 1, decor, false);
        Poser("Herbes", Garder(HerbesF()), herbe, Vector3.zero, 0, 1, decor, false);
        Poser("Fleurs", Garder(FleursF()), Etale, Vector3.zero, 0, 1, decor, false);
        Poser("Cloture", Garder(ClotureF()), Etale, Vector3.zero, 0, 1, decor);

        Vector3 pm = new(RiviereF(3) + 3.3f, 0.1f, 3);
        var moulin = Poser("Moulin", Garder(Moulin()), bati, pm, 0, 1, decor);
        var bm = moulin.AddComponent<BoxCollider>(); bm.center = Vector3.up * 1.2f; bm.size = new Vector3(3, 3.4f, 3.4f);
        var roue = Poser("Roue", Garder(Roue()), bati, pm + new Vector3(-1.95f, 0.85f, 0), 0, 1, decor); roue.AddComponent<Tourner>().vitesse = -28;
        float xp = RiviereF(CheminF(5.4f));
        Poser("Pont", AssetDatabase.LoadAssetAtPath<Mesh>(Gen + "Pont.asset"), bati, new Vector3(xp, -0.02f, CheminF(xp)), 0, 1.08f, decor).AddComponent<MeshCollider>();
        var maison = Poser("Maison", AssetDatabase.LoadAssetAtPath<Mesh>(Gen + "Maison.asset"), bati, SolF(-1.9f, 8.6f), 0, 1, decor);
        var bh = maison.AddComponent<BoxCollider>(); bh.center = new Vector3(0, 1.2f, 0); bh.size = new Vector3(3.4f, 2.4f, 2.6f);

        Mesh A(string n) => AssetDatabase.LoadAssetAtPath<Mesh>(Gen + n + ".asset");
        var arbres = new[] { A("Arbre1"), A("Arbre2"), A("Arbre3"), A("Sapin") };
        foreach (var (x, z, type, t) in new (float, float, int, float)[] {
            (1.9f, 8.2f, 0, 1.3f), (-4.6f, 12.6f, 1, 1.4f), (12.2f, 1.2f, 1, 1.3f), (12.8f, 6.4f, 3, 1.4f), (9.6f, 10.2f, 0, 1.3f), (11.4f, -3.8f, 2, 1.2f),
            (9.2f, -7.6f, 3, 1.1f), (1.4f, -8.4f, 0, 1.1f), (-3.2f, -9.6f, 1, 1.15f), (-15.6f, 0.4f, 3, 1.2f), (-1.4f, 14.5f, 3, 1.4f), (13.6f, -9.0f, 0, 1.2f) })
        {
            var cc = Poser(type == 3 ? "Sapin" : "Arbre", arbres[type], feuillage, SolF(x, z), x * 53, t, decor).AddComponent<CapsuleCollider>();
            cc.radius = 0.35f; cc.height = 3; cc.center = Vector3.up * 1.5f;
        }
        var rochers = new[] { A("Rocher1"), A("Rocher2") }; int nr = 0;
        foreach (var (z, cote) in new[] { (-7f, 1f), (-4.4f, -1f), (1.4f, -1f), (8.4f, -1f), (10.5f, 1f) })
            Poser("Rocher", rochers[nr++ % 2], bati, new Vector3(RiviereF(z) + cote * 1.45f, -0.4f, z), nr * 70, 1.1f, decor);
        var meule = Garder(Meule());
        foreach (var (x, z, t) in new[] { (-3.7f, 5.6f, 1.05f), (-3.4f, 3.9f, 0.8f), (-3.6f, -7.6f, 1f) })
        {
            var cc = Poser("Meule", meule, bati, SolF(x, z), x * 40, t, decor).AddComponent<CapsuleCollider>(); cc.radius = 0.7f; cc.height = 2;
        }
        Poser("Epouvantail", Garder(Epouvantail()), bati, SolF(-9.2f, 5.6f), 215, 1.15f, decor);

        var lanterne = Garder(Lanterne()); var lampes = new List<LumierePigment>();
        foreach (var (x, dz, a) in new[] { (-6.2f, 1.2f, -45f), (-0.8f, -1.3f, -45f), (2.9f, 1.2f, -45f), (9.2f, 1.3f, 135f) })
            lampes.Add(Lumiere(Poser("Lanterne", lanterne, bati, SolF(x, CheminF(x) + dz), a, 1, decor).transform, new Vector3(0.36f, 1.35f, 0), Hex("FFB648"), 4.6f, 0.95f, 0.35f));
        lampes.Add(Lumiere(moulin.transform, new Vector3(0.7f, 1.9f, -2.1f), Hex("FFB95E"), 3.2f, 0.9f, 0.2f));

        // --- Personnage, camera, eau
        float x0 = -1.2f;
        var heros = Poser("Promeneuse", A("Personnage"), perso, SolF(x0, CheminF(x0)), 215, 1.1f);
        heros.AddComponent<OndesEau>();
        var cam = Isometrique(rendu, SolF(x0, CheminF(x0)) + new Vector3(0.8f, 0.6f, 1.2f));
        heros.AddComponent<PromeneurIso>().cam = cam;
        var reflet = PoserEau(cam, rendu, RiviereF, 4.2f);
        var (taches, _) = PoserEffets(heros.transform);

        // --- Dechirure
        var quad = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(quad.GetComponent<Collider>());
        quad.name = "Dechirure"; quad.transform.position = SolF(0.9f, 4.4f) + Vector3.up * 1.9f; quad.transform.localScale = new Vector3(3.4f, 4.0f, 1);
        var md = new Material(Shader.Find("Aquarelle/Dechirure")) { name = "MatDechirure" }; md.SetTexture("_BruitTex", bruit);
        quad.GetComponent<MeshRenderer>().sharedMaterial = Enregistrer(md, Gen + "MatDechirure.mat");
        quad.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        var dech = quad.AddComponent<Dechirure>(); dech.ouverture = 0;
        var lumDech = new GameObject("Lumiere de la dechirure").AddComponent<LumierePigment>();
        lumDech.transform.position = quad.transform.position + new Vector3(-0.5f, -0.8f, -0.5f);
        lumDech.couleur = Hex("FF9FA8"); lumDech.portee = 3.6f; lumDech.force = 0.7f; lumDech.vacillement = 0.2f;
        dech.lumiere = lumDech;

        // --- Modeles des ennemis et des sorts, inactifs dans la scene
        var modeles = new GameObject("Modeles (inactifs)").transform;
        var goutte = Poser("Ennemi d'encre", Garder(GoutteEncre()), ennemi, Vector3.zero, 0, 1, modeles);
        goutte.AddComponent<PeintureVivante>().couleurEncre = Hex("3B2F6B"); goutte.SetActive(false);
        var boule = Poser("Sort", Garder(BouleSort()), matSort, Vector3.zero, 0, 1, modeles, false);
        var lb = boule.AddComponent<LumierePigment>(); lb.portee = 1.8f; lb.force = 0.7f; boule.SetActive(false);

        // --- Reglages
        var regl = new GameObject("Aquarelle (reglages)").AddComponent<AquarelleScene>();
        regl.centre = heros.transform; regl.rayonPeint = 15f; regl.forceVent = 0.5f;
        regl.aide = "ZQSD / flèches : marcher    Espace : sort    E : explosion    F : déchirure    P : pluie    1 à 5 : palettes    K : qualité    C : avec / sans    R : repeindre";
        var qual = regl.gameObject.AddComponent<QualiteAquarelle>(); qual.reflexion = reflet; qual.taches = taches;
        var pal = Palettes();
        var demo = regl.gameObject.AddComponent<DemoFerme>();
        demo.joueur = heros.transform; demo.scene = regl; demo.qualite = qual; demo.dechirure = dech; demo.modeleEnnemi = goutte; demo.modeleSort = boule;
        demo.palettes = pal; demo.paletteNuit = pal[2]; demo.lanternes = lampes.ToArray();
        regl.Appliquer();

        EditorSceneManager.SaveScene(scene, CheminFerme); AssetDatabase.SaveAssets();
        Debug.Log("[Aquarelle] Scene Ferme construite.");
    }

    /// Ligne de commande : reconstruit les deux scenes generees.
    public static void ToutConstruire() { Construire(); ConstruireFerme(); }
}
