using UnityEngine;

/// <summary>Fait tourner un objet : roue de moulin, ailes, enseigne.</summary>
public class Tourner : MonoBehaviour
{
    public Vector3 axe = Vector3.right;
    [Tooltip("Degres par seconde.")]
    public float vitesse = 25;

    void Update() => transform.Rotate(axe, vitesse * Time.deltaTime, Space.Self);
}
