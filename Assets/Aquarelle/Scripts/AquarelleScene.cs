using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Reglages de la scene aquarelle : zone peinte du monde, palette, vent, pluie, et touches de test.
/// C : comparer avec / sans effet. R : repeindre le monde.
/// </summary>
[ExecuteAlways]
public class AquarelleScene : MonoBehaviour
{
    static readonly int Centre = Shader.PropertyToID("_AquaCentre");
    static readonly int Rayon = Shader.PropertyToID("_AquaRayon");
    static readonly int Douceur = Shader.PropertyToID("_AquaDouceur");
    static readonly int Desactive = Shader.PropertyToID("_AquaDesactive");
    static readonly int Vent = Shader.PropertyToID("_AquaVent");
    static readonly int Pluie = Shader.PropertyToID("_AquaPluie");
    static readonly int[] Palette =
    {
        Shader.PropertyToID("_PalTeinte"), Shader.PropertyToID("_PalVegetation"),
        Shader.PropertyToID("_PalOmbre"), Shader.PropertyToID("_PalPapier")
    };
    static readonly int PalDensite = Shader.PropertyToID("_PalDensite"), PalDelave = Shader.PropertyToID("_PalDelave");

    [Header("Zone peinte")]
    [Tooltip("Centre de la zone peinte. Mettez le personnage pour que la peinture le suive.")]
    public Transform centre;
    [Tooltip("0 = tout le monde est peint, sans bord blanc.")]
    [Range(0, 40)] public float rayonPeint = 14f;
    [Range(0.1f, 10)] public float douceurDuBord = 3f;
    [Tooltip("Ignorer le cercle : seules les ZoneAquarelle ouvertes sont peintes (jeu par salles).")]
    public bool zonesSeulement;
    public bool effetActif = true;
    [Tooltip("Duree de l'apparition du monde en mode Play. 0 = immediat.")]
    [Range(0, 10)] public float dureeApparition = 3.5f;

    [Header("Ambiance")]
    [Tooltip("Vide = les couleurs des materiaux, sans changement.")]
    public PaletteAquarelle palette;
    [Tooltip("Duree du passage d'une palette a l'autre, en mode Play.")]
    [Range(0, 10)] public float dureePalette = 2.5f;
    [Range(0, 1)] public float pluie;

    [Header("Vent")]
    [Range(0, 1.5f)] public float forceVent = 0.35f;
    [Range(0, 5)] public float vitesseVent = 1.2f;
    [Range(0, 360)] public float directionVent = 60f;

    [Header("Touches de test")]
    public string aide = "ZQSD / flèches : marcher     C : avec / sans aquarelle     R : repeindre le monde";

    float debut;
    readonly Color[] couleurs = new Color[4];
    float densite, delave;

    void OnEnable()
    {
        debut = Time.time;
        LirePalette(1);
    }

    void OnDisable()
    {
        // Les valeurs sont globales : on ne laisse rien derriere soi.
        foreach (int id in new[] { Rayon, Desactive, Pluie, PalDensite, PalDelave }) Shader.SetGlobalFloat(id, 0);
        Shader.SetGlobalVector(Vent, Vector4.zero);
        foreach (int id in Palette) Shader.SetGlobalVector(id, Vector4.zero);
    }

    void Update()
    {
        if (Application.isPlaying && Keyboard.current != null)
        {
            if (Keyboard.current.cKey.wasPressedThisFrame) effetActif = !effetActif;
            if (Keyboard.current.rKey.wasPressedThisFrame) Repeindre();
        }
        Appliquer();
    }

    /// Le monde redevient une page blanche, puis se peint de nouveau.
    public void Repeindre() => debut = Time.time;

    public void Appliquer()
    {
        float avance = 1f;
        if (Application.isPlaying && dureeApparition > 0)
            avance = Mathf.SmoothStep(0, 1, (Time.time - debut) / dureeApparition);

        Vector3 p = centre ? centre.position : transform.position;
        Shader.SetGlobalVector(Centre, new Vector4(p.x, p.y, p.z, centre ? 1 : 0));
        Shader.SetGlobalFloat(Rayon, zonesSeulement ? -1 : rayonPeint <= 0 ? 0 : Mathf.Max(0.01f, rayonPeint * avance));
        Shader.SetGlobalFloat(Douceur, douceurDuBord);
        Shader.SetGlobalFloat(Desactive, effetActif ? 0 : 1);
        Shader.SetGlobalFloat(Pluie, pluie);

        float a = directionVent * Mathf.Deg2Rad;
        Shader.SetGlobalVector(Vent, new Vector4(Mathf.Cos(a) * forceVent, Mathf.Sin(a) * forceVent, vitesseVent, 0));

        LirePalette(Application.isPlaying && dureePalette > 0 ? 1 - Mathf.Exp(-3 * Time.deltaTime / dureePalette) : 1);
        for (int i = 0; i < 4; i++) Shader.SetGlobalVector(Palette[i], couleurs[i]);
        Shader.SetGlobalFloat(PalDensite, densite);
        Shader.SetGlobalFloat(PalDelave, delave);
    }

    // Rapproche les couleurs envoyees de la palette choisie. part = 1 : tout de suite.
    void LirePalette(float part)
    {
        for (int i = 0; i < 4; i++)
        {
            Color but = couleurs[i];
            but.a = 0;
            if (palette) but = i == 0 ? palette.lavis : i == 1 ? palette.vegetation : i == 2 ? palette.ombres : palette.papier;
            Color lineaire = palette ? but.linear : but;
            if (couleurs[i].a < 0.001f) couleurs[i] = new Color(lineaire.r, lineaire.g, lineaire.b, couleurs[i].a);
            couleurs[i] = Color.Lerp(couleurs[i], lineaire, part);
        }
        densite = Mathf.Lerp(densite, palette ? palette.densite : 0, part);
        delave = Mathf.Lerp(delave, palette ? palette.delave : 0, part);
    }

    void OnGUI()
    {
        if (!Application.isPlaying || string.IsNullOrEmpty(aide)) return;
        var style = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, normal = { textColor = new Color(0.25f, 0.22f, 0.3f) } };
        GUI.Label(new Rect(16, 12, Screen.width - 32, 60), aide, style);
    }
}
