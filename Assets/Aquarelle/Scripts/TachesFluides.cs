using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pigment mouille qui coule sur le sol, se melange, puis seche. Un seul par scene.
/// Depuis n'importe quel script : TachesFluides.Tacher(position, couleur, rayon);
/// Methode de Jos Stam (GDC 2003), calculee par la carte graphique.
/// </summary>
public class TachesFluides : MonoBehaviour
{
    struct Jet { public Vector3 position, vitesse; public Vector4 absorption; public float rayon, quantite, tourbillon; }

    const int Max = 8;           // le meme nombre que dans AquarelleFluide.shader
    const float Pas = 1 / 30f;   // la simulation tourne a 30 images par seconde
    static readonly int Taches = Shader.PropertyToID("_AquaTaches"), ZoneGlobale = Shader.PropertyToID("_AquaTachesZone");
    static TachesFluides actuel;

    [Tooltip("Shader Hidden/Aquarelle/Fluide.")]
    public Shader shader;
    public Texture bruit;
    [Tooltip("La zone simulee suit cet objet. Vide = celui-ci.")]
    public Transform centre;
    [Tooltip("Cote de la zone simulee, en metres.")]
    [Range(8, 60)] public float cote = 26f;
    [Tooltip("Finesse des taches. Le courant est calcule deux fois moins fin.")]
    [Range(64, 1024)] public int resolution = 512;
    [Tooltip("Plus = tourbillons plus justes, mais plus cher.")]
    [Range(2, 20)] public int iterations = 10;

    [Header("Peinture")]
    [Tooltip("Force avec laquelle l'eau pousse le pigment vers le papier sec.")]
    [Range(0, 3)] public float etalement = 0.9f;
    [Range(0.1f, 10)] public float dureeSechage = 2.2f;
    [Tooltip("Apres le sechage, temps pour que la tache palisse.")]
    [Range(1, 120)] public float dureeTache = 14f;
    [Range(0, 3)] public float lisere = 0.9f;
    [Range(0.1f, 5)] public float frottement = 1.3f;

    readonly Queue<Jet> attente = new();
    readonly Vector4[] jets = new Vector4[Max], couleurs = new Vector4[Max], vitesses = new Vector4[Max];
    RenderTexture vitA, vitB, pigA, pigB, presA, presB, div;
    Material mat;
    float reste, reveil;

    /// Verse du pigment. vitesse : elan de la peinture (metres par seconde). tourbillon : rotation.
    public static void Tacher(Vector3 position, Color couleur, float rayon = 0.8f, float quantite = 1f, Vector3 vitesse = default, float tourbillon = 0f)
    {
        if (!actuel || actuel.attente.Count > 64) return;
        Color c = couleur.linear;
        // Loi de Beer-Lambert : on garde l'absorption, les couleurs s'additionnent comme de la peinture.
        var a = new Vector4(-Mathf.Log(Mathf.Max(c.r, 0.02f)), -Mathf.Log(Mathf.Max(c.g, 0.02f)), -Mathf.Log(Mathf.Max(c.b, 0.02f)));
        actuel.attente.Enqueue(new Jet { position = position, vitesse = vitesse, absorption = a, rayon = Mathf.Max(0.05f, rayon), quantite = quantite, tourbillon = tourbillon });
    }

    /// Retire toutes les taches (changement de salle).
    public static void Nettoyer()
    {
        if (actuel) actuel.Liberer();
    }

    void OnEnable() => actuel = this;

    void OnDisable()
    {
        if (actuel == this) actuel = null;
        Liberer();
        if (mat) Destroy(mat);
    }

    void Liberer()
    {
        Shader.SetGlobalVector(ZoneGlobale, Vector4.zero);
        foreach (var t in new[] { vitA, vitB, pigA, pigB, presA, presB, div }) if (t) { t.Release(); Destroy(t); }
        vitA = vitB = pigA = pigB = presA = presB = div = null;
        attente.Clear();
        reveil = 0;
    }

    static RenderTexture Creer(int n, RenderTextureFormat format)
    {
        var t = new RenderTexture(n, n, 0, format, RenderTextureReadWrite.Linear)
            { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave, name = "Taches fluides" };
        t.Create();
        var avant = RenderTexture.active;
        RenderTexture.active = t; GL.Clear(false, true, Color.clear);
        RenderTexture.active = avant;
        return t;
    }

    void Preparer()
    {
        if (!mat) mat = new Material(shader) { hideFlags = HideFlags.DontSave };
        if (pigA && pigA.width == resolution) return;
        var garde = attente.ToArray();
        Liberer();
        foreach (var j in garde) attente.Enqueue(j);
        int n = resolution / 2;
        vitA = Creer(n, RenderTextureFormat.RGHalf); vitB = Creer(n, RenderTextureFormat.RGHalf);
        presA = Creer(n, RenderTextureFormat.RHalf); presB = Creer(n, RenderTextureFormat.RHalf); div = Creer(n, RenderTextureFormat.RHalf);
        pigA = Creer(resolution, RenderTextureFormat.ARGBHalf); pigB = Creer(resolution, RenderTextureFormat.ARGBHalf);
    }

    void LateUpdate()
    {
        // Rien a couler et rien qui seche : aucun cout.
        if (attente.Count > 0) reveil = Time.time + dureeSechage + dureeTache * 3;
        if (!shader || Time.time > reveil)
        {
            if (pigA) Liberer();
            return;
        }

        Preparer();
        Vector3 c = centre ? centre.position : transform.position;
        Shader.SetGlobalVector(ZoneGlobale, new Vector4(c.x, c.z, cote, 1));

        reste = Mathf.Min(reste + Time.deltaTime, Pas * 2);
        while (reste >= Pas) { Avancer(c); reste -= Pas; }
        Shader.SetGlobalTexture(Taches, pigA);
    }

    void Avancer(Vector3 c)
    {
        int n = 0;
        while (n < Max && attente.Count > 0)
        {
            Jet j = attente.Dequeue();
            jets[n] = new Vector4(j.position.x, j.position.z, j.rayon, j.quantite);
            couleurs[n] = j.absorption;
            vitesses[n] = new Vector4(j.vitesse.x, j.vitesse.z, j.tourbillon, 0);
            n++;
        }
        mat.SetVectorArray("_Jets", jets); mat.SetVectorArray("_JetsCouleur", couleurs); mat.SetVectorArray("_JetsVitesse", vitesses);
        mat.SetFloat("_JetsNombre", n);
        mat.SetVector("_Zone", new Vector4(c.x, c.z, cote, 0));
        mat.SetFloat("_Dt", Pas); mat.SetFloat("_Amorti", frottement); mat.SetFloat("_Etalement", etalement);
        mat.SetFloat("_Sechage", 1 / dureeSechage); mat.SetFloat("_Effacement", 1 / dureeTache); mat.SetFloat("_Lisere", lisere);
        mat.SetTexture("_BruitTex", bruit);

        // 1. Vitesse : transport, frottement, jets.
        mat.SetTexture("_VitesseTex", vitA);
        Graphics.Blit(null, vitB, mat, 0);
        // 2. Projection : pression, puis soustraction de son gradient.
        mat.SetTexture("_VitesseTex", vitB);
        Graphics.Blit(null, div, mat, 1);
        mat.SetTexture("_VitesseTex", div);
        for (int k = 0; k < iterations; k++)
        {
            Graphics.Blit(presA, presB, mat, 2);
            (presA, presB) = (presB, presA);
        }
        mat.SetTexture("_VitesseTex", vitB); mat.SetTexture("_PressionTex", presA);
        Graphics.Blit(null, vitA, mat, 3);
        // 3. Pigment.
        mat.SetTexture("_VitesseTex", vitA);
        Graphics.Blit(pigA, pigB, mat, 4);
        (pigA, pigB) = (pigB, pigA);
    }
}
