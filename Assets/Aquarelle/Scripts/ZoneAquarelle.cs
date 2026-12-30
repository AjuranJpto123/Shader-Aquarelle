using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Une salle ou une region du monde. Elle se peint quand elle s'ouvre et s'efface quand elle se ferme.
/// S'ajoute au cercle du personnage, ou le remplace si "Zones seulement" est coche sur AquarelleScene.
/// </summary>
[ExecuteAlways]
public class ZoneAquarelle : MonoBehaviour
{
    const int Max = 8;   // le meme nombre que dans AquarelleCommun.hlsl
    static readonly int Zones = Shader.PropertyToID("_AquaZones");
    static readonly int Formes = Shader.PropertyToID("_AquaZonesForme");
    static readonly int Nombre = Shader.PropertyToID("_AquaZonesNombre");
    static readonly List<ZoneAquarelle> toutes = new();
    static readonly Vector4[] zones = new Vector4[Max], formes = new Vector4[Max];

    [Tooltip("Rectangle (tourne avec l'objet) au lieu d'un rond.")]
    public bool rectangle = true;
    public Vector2 taille = new(10, 10);
    public bool ouverte = true;
    [Range(0, 10)] public float duree = 2.5f;

    float avance;

    void OnEnable()
    {
        avance = Application.isPlaying ? 0 : 1;
        toutes.Add(this);
    }

    void OnDisable()
    {
        toutes.Remove(this);
        if (toutes.Count == 0) Shader.SetGlobalFloat(Nombre, 0);
    }

    void Update()
    {
        float but = ouverte ? 1 : 0;
        avance = Application.isPlaying && duree > 0 ? Mathf.MoveTowards(avance, but, Time.deltaTime / duree) : but;
        if (toutes[0] != this) return;

        int n = 0;
        foreach (var z in toutes)
        {
            if (z.avance <= 0 || n == Max) continue;
            Vector3 p = z.transform.position;
            float a = z.transform.eulerAngles.y * Mathf.Deg2Rad, k = Mathf.SmoothStep(0, 1, z.avance);
            float petit = Mathf.Min(z.taille.x, z.taille.y) / 2;
            // Le rayon part d'une valeur negative : la zone grandit depuis son centre.
            zones[n] = new Vector4(p.x, p.y, p.z, z.rectangle ? Mathf.Lerp(-petit, 0, k) : Mathf.Lerp(0, petit, k));
            formes[n] = new Vector4(z.rectangle ? z.taille.x / 2 : 0, z.rectangle ? z.taille.y / 2 : 0, Mathf.Cos(a), Mathf.Sin(a));
            n++;
        }
        Shader.SetGlobalVectorArray(Zones, zones);
        Shader.SetGlobalVectorArray(Formes, formes);
        Shader.SetGlobalFloat(Nombre, n);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.5f, 0.9f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, Quaternion.Euler(0, transform.eulerAngles.y, 0), Vector3.one);
        if (rectangle) Gizmos.DrawWireCube(Vector3.zero, new Vector3(taille.x, 0.1f, taille.y));
        else Gizmos.DrawWireSphere(Vector3.zero, Mathf.Min(taille.x, taille.y) / 2);
    }
}
