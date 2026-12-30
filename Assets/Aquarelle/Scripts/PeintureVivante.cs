using UnityEngine;

/// <summary>
/// A poser sur un personnage peint avec Aquarelle/Gouache : eclat blanc quand il est touche,
/// et disparition en tache d'encre. Ne modifie pas le materiau partage.
/// </summary>
[ExecuteAlways]
public class PeintureVivante : MonoBehaviour
{
    static readonly int Impact = Shader.PropertyToID("_Impact"), Encre = Shader.PropertyToID("_Encre");

    public Color couleurEncre = new(0.16f, 0.12f, 0.28f);
    [Range(0.05f, 1)] public float dureeImpact = 0.18f;
    [Range(0.1f, 5)] public float dureeFonte = 1.1f;
    [Tooltip("0 = intact, 1 = entierement fondu.")]
    [Range(0, 1)] public float encre;

    Renderer[] corps;
    MaterialPropertyBlock bloc;
    float impact;
    bool fond, detruire;

    void OnEnable()
    {
        corps = GetComponentsInChildren<Renderer>();
        bloc = new MaterialPropertyBlock();
        Envoyer();
    }

    void OnValidate()
    {
        if (bloc != null) Envoyer();
    }

    /// Eclat blanc bref.
    public void Toucher() => impact = 1;

    /// Fond en encre et laisse une flaque. detruireApres : supprime l'objet a la fin.
    public void Fondre(bool detruireApres = true)
    {
        if (fond) return;
        fond = true; detruire = detruireApres;
        TachesFluides.Tacher(transform.position, couleurEncre, 0.9f, 1f, default, Random.Range(-3f, 3f));
        EffetsAquarelle.Fumee(transform.position + Vector3.up * 0.4f, couleurEncre, 0.6f);
    }

    void Update()
    {
        if (!Application.isPlaying || (impact <= 0 && !fond)) return;
        impact = Mathf.MoveTowards(impact, 0, Time.deltaTime / dureeImpact);
        if (fond)
        {
            encre = Mathf.MoveTowards(encre, 1, Time.deltaTime / dureeFonte);
            transform.localScale -= transform.localScale.y * Vector3.up * (0.6f * Time.deltaTime / dureeFonte);
            if (encre >= 1 && detruire) { Destroy(gameObject); return; }
        }
        Envoyer();
    }

    void Envoyer()
    {
        foreach (var r in corps)
        {
            if (!r) continue;
            if (impact <= 0 && encre <= 0) { r.SetPropertyBlock(null); continue; }   // sans bloc : regroupement SRP possible
            r.GetPropertyBlock(bloc);
            bloc.SetFloat(Impact, impact); bloc.SetFloat(Encre, encre);
            r.SetPropertyBlock(bloc);
        }
    }
}
