using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>Deplacement simple en vue isometrique ; la camera suit.</summary>
public class PromeneurIso : MonoBehaviour
{
    public Camera cam;
    public float vitesse = 3.5f;
    [Tooltip("Hauteur maximale franchie d'un pas ; au-dela, c'est un obstacle.")]
    public float marche = 0.4f;

    Vector3 decalageCamera;

    void Start()
    {
        if (cam) decalageCamera = cam.transform.position - transform.position;
    }

    void Update()
    {
        var k = Keyboard.current;
        if (k == null || !cam) return;

        // wKey/aKey designent l'emplacement physique : Z et Q sur un clavier AZERTY.
        float x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
        float y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);

        Vector3 droite = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
        Vector3 avant = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
        Vector3 dir = Vector3.ClampMagnitude(droite * x + avant * y, 1);
        if (dir.sqrMagnitude < 0.01f) return;

        Vector3 cible = transform.position + dir * (vitesse * Time.deltaTime);
        if (Physics.Raycast(cible + Vector3.up * 10, Vector3.down, out var sol, 30) &&
            sol.point.y - transform.position.y < marche)
            transform.position = sol.point;

        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 12 * Time.deltaTime);
    }

    void LateUpdate()
    {
        if (cam) cam.transform.position = Vector3.Lerp(cam.transform.position, transform.position + decalageCamera,
            1 - Mathf.Exp(-5 * Time.deltaTime));
    }
}