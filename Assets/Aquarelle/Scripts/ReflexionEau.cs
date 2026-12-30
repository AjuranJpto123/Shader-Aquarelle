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
