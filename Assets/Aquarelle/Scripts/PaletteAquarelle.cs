using UnityEngine;

/// <summary>
/// Une ambiance complete en un seul fichier : saison, heure, lieu.
/// Clic droit dans le Project > Create > Aquarelle > Palette.
/// L'alpha de chaque couleur est sa force ; 0 = ne change rien.
/// </summary>
[CreateAssetMenu(menuName = "Aquarelle/Palette", fileName = "Palette")]
public class PaletteAquarelle : ScriptableObject
{
    [Tooltip("Lavis pose sur toute la scene. Les lumieres pigment l'effacent.")]
    public Color lavis = new(1, 1, 1, 0);
    [Tooltip("Remplace les verts : herbe, feuillage.")]
    public Color vegetation = new(0.5f, 0.6f, 0.2f, 0);
    [Tooltip("Remplace la teinte des ombres de tous les materiaux.")]
    public Color ombres = new(0.6f, 0.65f, 0.85f, 0);
    public Color papier = new(0.99f, 0.975f, 0.94f, 0);
    [Tooltip("Pigment en plus (gouache lourde) ou en moins (lavis tres dilue).")]
    [Range(-0.6f, 0.6f)] public float densite;
    [Tooltip("1 = le decor a perdu ses couleurs. Les personnages en gouache gardent les leurs.")]
    [Range(0, 1)] public float delave;
}
