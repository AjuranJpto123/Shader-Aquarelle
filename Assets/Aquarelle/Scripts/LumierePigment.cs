using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Une lumiere ponctuelle peinte : sort, torche, fenetre. Trois lavis de couleur aux bords
/// irreguliers, qui effacent aussi le lavis de nuit. 8 a la fois : les plus proches du centre
/// peint gardent la priorite. N'a pas besoin de composant Light.
/// </summary>
[ExecuteAlways]
public class LumierePigment : MonoBehaviour
{
    const int Max = 8;   // le meme nombre que dans AquarelleCommun.hlsl
    static readonly int Positions = Shader.PropertyToID("_AquaLumPos");
    static readonly int Couleurs = Shader.PropertyToID("_AquaLumCoul");
    static readonly int Nombre = Shader.PropertyToID("_AquaLumNombre");
    static readonly int Centre = Shader.PropertyToID("_AquaCentre");
    static readonly List<LumierePigment> tous = new();
    static readonly Vector4[] positions = new Vector4[Max], couleurs = new Vector4[Max];
    static Vector3 centre;

    [ColorUsage(false)] public Color couleur = new(1f, 0.72f, 0.35f);
    [Range(0.1f, 20)] public float portee = 4f;
    [Range(0, 1)] public float force = 0.8f;
    [Tooltip("Tremblement d'une flamme.")]
    [Range(0, 1)] public float vacillement;

    float Portee => portee * (1 - vacillement * 0.25f * Mathf.PerlinNoise(Time.time * 7, GetInstanceID() % 97));

    void OnEnable() => tous.Add(this);

    void OnDisable()
    {
        tous.Remove(this);
        if (tous.Count == 0) Shader.SetGlobalFloat(Nombre, 0);
    }

    void LateUpdate()
    {
        if (tous[0] != this) return;   // un seul envoi par image, pour tout le monde

        if (tous.Count > Max)
        {
            centre = Shader.GetGlobalVector(Centre);
            tous.Sort((a, b) => (a.transform.position - centre).sqrMagnitude.CompareTo((b.transform.position - centre).sqrMagnitude));
        }
        int n = Mathf.Min(tous.Count, Max);
        for (int i = 0; i < n; i++)
        {
            Vector3 p = tous[i].transform.position;
            Color c = tous[i].couleur.linear;
            positions[i] = new Vector4(p.x, p.y, p.z, Mathf.Max(0.01f, tous[i].Portee));
            couleurs[i] = new Vector4(c.r, c.g, c.b, tous[i].force);
        }
        Shader.SetGlobalVectorArray(Positions, positions);
        Shader.SetGlobalVectorArray(Couleurs, couleurs);
        Shader.SetGlobalFloat(Nombre, n);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = couleur;
        Gizmos.DrawWireSphere(transform.position, portee);
    }
}
