using UnityEngine;

/// <summary>Ouvre et ferme une dechirure du papier (Quad avec le shader Aquarelle/Dechirure).</summary>
[ExecuteAlways, RequireComponent(typeof(Renderer))]
public class Dechirure : MonoBehaviour
{
    static readonly int Ouverture = Shader.PropertyToID("_Ouverture");

    [Range(0, 1)] public float ouverture = 1f;
    [Range(0.1f, 20)] public float duree = 2.5f;
    [Tooltip("Tourne le Quad vers la camera.")]
    public bool faceCamera = true;
    [Tooltip("Lumiere peinte qui s'allume avec l'ouverture (facultatif).")]
    public LumierePigment lumiere;
    public Color[] projections = { new(0.95f, 0.55f, 0.35f), new(0.85f, 0.3f, 0.5f), new(0.35f, 0.3f, 0.65f) };

    Renderer rendu;
    MaterialPropertyBlock bloc;
    float but = -1, forceLumiere, prochaine;

    public bool Ouverte => ouverture >= 1;

    void OnEnable()
    {
        rendu = GetComponent<Renderer>();
        bloc = new MaterialPropertyBlock();
        forceLumiere = lumiere ? lumiere.force : 0;
    }

    void OnDisable()
    {
        if (lumiere) lumiere.force = forceLumiere;
    }

    public void Ouvrir() => but = 1;
    public void Fermer() => but = 0;

    void LateUpdate()
    {
        if (Application.isPlaying && but >= 0)
        {
            bool bouge = !Mathf.Approximately(ouverture, but);
            ouverture = Mathf.MoveTowards(ouverture, but, Time.deltaTime / duree);
            if (bouge && but > 0 && Time.time > prochaine && projections.Length > 0)
            {
                prochaine = Time.time + 0.16f;
                Vector2 d = Random.insideUnitCircle.normalized;
                Vector3 sol = transform.position - Vector3.up * (transform.lossyScale.y * 0.45f);
                TachesFluides.Tacher(sol + new Vector3(d.x, 0, d.y) * Random.Range(0.2f, 1.3f), projections[Random.Range(0, projections.Length)],
                    Random.Range(0.3f, 0.8f), 0.8f, new Vector3(d.x, 0, d.y) * 2.5f, Random.Range(-4f, 4f));
            }
        }
        if (faceCamera && Camera.main) transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up));
        if (lumiere && Application.isPlaying) lumiere.force = forceLumiere * ouverture;

        rendu.GetPropertyBlock(bloc);
        bloc.SetFloat(Ouverture, ouverture);
        rendu.SetPropertyBlock(bloc);
    }
}
