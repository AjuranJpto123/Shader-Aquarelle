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
