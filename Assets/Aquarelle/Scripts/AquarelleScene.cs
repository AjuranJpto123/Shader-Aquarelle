using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Reglages de la scene aquarelle : zone peinte du monde, et touches de test.
/// C : comparer avec / sans effet. R : repeindre le monde.
/// </summary>
[ExecuteAlways]
public class AquarelleScene : MonoBehaviour
{
    static readonly int Centre = Shader.PropertyToID("_AquaCentre");
    static readonly int Rayon = Shader.PropertyToID("_AquaRayon");
    static readonly int Douceur = Shader.PropertyToID("_AquaDouceur");
    static readonly int Desactive = Shader.PropertyToID("_AquaDesactive");

    [Tooltip("Centre de la zone peinte. Mettez le personnage pour que la peinture le suive.")]
    public Transform centre;
    [Tooltip("0 = tout le monde est peint, sans bord blanc.")]
    [Range(0, 40)] public float rayonPeint = 14f;
    [Range(0.1f, 10)] public float douceurDuBord = 3f;
    public bool effetActif = true;
    [Tooltip("Duree de l'apparition du monde en mode Play. 0 = immediat.")]
    [Range(0, 10)] public float dureeApparition = 3.5f;

    float debut;

    void OnEnable() => debut = Time.time;

    void OnDisable()
    {
        // Les valeurs sont globales : on ne laisse rien derriere soi.
        Shader.SetGlobalFloat(Rayon, 0);
        Shader.SetGlobalFloat(Desactive, 0);
    }

    void Update()
    {
        if (Application.isPlaying && Keyboard.current != null)
        {
            if (Keyboard.current.cKey.wasPressedThisFrame) effetActif = !effetActif;
            if (Keyboard.current.rKey.wasPressedThisFrame) debut = Time.time;
        }
        Appliquer();
    }

    public void Appliquer()
    {
        float avance = 1f;
        if (Application.isPlaying && dureeApparition > 0)
            avance = Mathf.SmoothStep(0, 1, (Time.time - debut) / dureeApparition);

        Shader.SetGlobalVector(Centre, centre ? centre.position : transform.position);
        Shader.SetGlobalFloat(Rayon, rayonPeint <= 0 ? 0 : Mathf.Max(0.01f, rayonPeint * avance));
        Shader.SetGlobalFloat(Douceur, douceurDuBord);
        Shader.SetGlobalFloat(Desactive, effetActif ? 0 : 1);
    }

    void OnGUI()
    {
        if (!Application.isPlaying) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 16, normal = { textColor = new Color(0.25f, 0.22f, 0.3f) } };
        GUI.Label(new Rect(16, 12, 900, 30), "ZQSD / flèches : marcher     C : avec / sans aquarelle     R : repeindre le monde", style);
    }
}