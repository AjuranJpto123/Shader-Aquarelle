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
