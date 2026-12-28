using System.Collections.Generic;
using UnityEngine;

/// <summary>Fabrique le ruban d'eau le long de quelques points.</summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class RiviereMesh : MonoBehaviour
{
    [Tooltip("Points de passage, de la source vers l'aval. La hauteur vient de l'objet.")]
    public List<Vector3> points = new();
    public float largeur = 4.6f;
    [Range(1, 20)] public int finesse = 8;

    Mesh mesh;

    void OnEnable() => Construire();

    void OnDisable()
    {
        if (mesh) DestroyImmediate(mesh);
    }

    [ContextMenu("Mettre les points de la Prairie")]
    void PointsPrairie()
    {
        points.Clear();
        for (float z = 24; z >= -24; z -= 3)
            points.Add(new Vector3(4.2f + Mathf.Sin(z * 0.33f) * 1.6f, 0, z));
        Construire();
    }

    [ContextMenu("Reconstruire")]
    public void Construire()
    {
        if (points.Count < 2) return;

        // 1. Une courbe lisse qui passe par tous les points.
        var courbe = new List<Vector3>();
        for (int i = 0; i < points.Count - 1; i++)
            for (int k = 0; k < finesse; k++)
                courbe.Add(Courbe(i, k / (float)finesse));
        courbe.Add(points[points.Count - 1]);

        // 2. Deux sommets par point : rive gauche, rive droite.
        var sommets = new List<Vector3>();
        var uvs = new List<Vector2>();
        var triangles = new List<int>();
        float parcouru = 0;
        for (int i = 0; i < courbe.Count; i++)
        {
            Vector3 avant = courbe[Mathf.Min(i + 1, courbe.Count - 1)] - courbe[Mathf.Max(i - 1, 0)];
            Vector3 droite = Vector3.Cross(Vector3.up, avant).normalized * (largeur / 2);
            if (i > 0) parcouru += Vector3.Distance(courbe[i], courbe[i - 1]);

            sommets.Add(courbe[i] - droite); uvs.Add(new Vector2(-largeur / 2, parcouru));
            sommets.Add(courbe[i] + droite); uvs.Add(new Vector2(largeur / 2, parcouru));

            // 3. Deux triangles entre ce rang et le precedent.
            if (i == 0) continue;
            int n = i * 2;
            triangles.AddRange(new[] { n - 2, n, n - 1, n - 1, n, n + 1 });
        }

        if (!mesh) mesh = new Mesh { name = "Riviere", hideFlags = HideFlags.DontSave };
        mesh.Clear();
        mesh.SetVertices(sommets);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    // Catmull-Rom : la courbe passe par les points, les voisins donnent la direction.
    Vector3 Courbe(int i, float t)
    {
        Vector3 a = points[Mathf.Max(i - 1, 0)], b = points[i];
        Vector3 c = points[i + 1], d = points[Mathf.Min(i + 2, points.Count - 1)];
        return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * (t * t) + (3 * b - a - 3 * c + d) * (t * t * t));
    }
}
