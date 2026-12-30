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
