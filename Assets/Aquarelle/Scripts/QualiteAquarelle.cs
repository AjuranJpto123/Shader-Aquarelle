using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public enum NiveauAquarelle { Basse, Moyenne, Haute }

/// <summary>
/// Trois niveaux de qualite, du telephone modeste au PC. En automatique, descend d'un niveau
/// quand le jeu ne tient pas la cadence visee. Remet l'asset URP comme avant en s'arretant.
/// </summary>
public class QualiteAquarelle : MonoBehaviour
{
    public NiveauAquarelle niveau = NiveauAquarelle.Haute;
    [Tooltip("Descendre tout seul si la cadence n'est pas tenue. Sans effet dans l'editeur.")]
    public bool automatique = true;
    [Range(20, 120)] public int imagesParSeconde = 60;

    [Header("Ce qui change (facultatif)")]
    public ReflexionEau reflexion;
    public TachesFluides taches;

    UniversalRenderPipelineAsset urp;
    float echelleAvant, cumul;
    int images;

    void OnEnable()
    {
        urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp) echelleAvant = urp.renderScale;
        // Un telephone bride a 30 images par seconde si on ne demande rien.
        if (Application.isMobilePlatform) Application.targetFrameRate = imagesParSeconde;
        Choisir(niveau);
    }

    void OnDisable()
    {
        if (urp) urp.renderScale = echelleAvant;
        Shader.DisableKeyword("AQUA_LEGER");
    }

    public void Choisir(NiveauAquarelle n)
    {
        niveau = n;
        int i = (int)n;
        if (urp) urp.renderScale = new[] { 0.7f, 0.85f, 1f }[i];
        if (i == 0) Shader.EnableKeyword("AQUA_LEGER"); else Shader.DisableKeyword("AQUA_LEGER");
        if (reflexion)
        {
            reflexion.gameObject.SetActive(i > 0);   // la camera miroir s'arrete avec son objet
            reflexion.resolution = i == 1 ? 144 : 270;
        }
        if (taches)
        {
            taches.resolution = new[] { 128, 256, 512 }[i];
            taches.iterations = new[] { 3, 6, 10 }[i];
        }
        cumul = 0; images = 0;
    }

    void Update()
    {
        if (!automatique || Application.isEditor || niveau == NiveauAquarelle.Basse || Time.captureFramerate > 0) return;
        // Une moyenne sur deux secondes, sans compter les a-coups de chargement.
        if (Time.unscaledDeltaTime > 0.25f) return;
        cumul += Time.unscaledDeltaTime; images++;
        if (cumul < 2) return;
        if (images / cumul < imagesParSeconde * 0.8f) Choisir(niveau - 1);
        cumul = 0; images = 0;
    }
}
