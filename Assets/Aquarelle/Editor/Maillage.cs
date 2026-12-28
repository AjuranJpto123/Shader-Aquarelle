using System.Collections.Generic;
using UnityEngine;

/// <summary>Petit constructeur de maillages colores par sommet.</summary>
class Maillage
{
    readonly List<Vector3> pos = new(), nor = new();
    readonly List<Color> col = new();
    readonly List<int> tri = new();

    public static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

    public int Sommet(Vector3 p, Vector3 n, Color c)
    {
        pos.Add(p); nor.Add(n.normalized); col.Add(c.linear);
        return pos.Count - 1;
    }

    public void Triangle(int a, int b, int c) { tri.Add(a); tri.Add(b); tri.Add(c); }

    /// Quadrilatere a b c d, dans le sens horaire vu de face.
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color couleur)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        int i = Sommet(a, n, couleur); Sommet(b, n, couleur); Sommet(c, n, couleur); Sommet(d, n, couleur);
        Triangle(i, i + 1, i + 2); Triangle(i, i + 2, i + 3);
    }

    public void Tri(Vector3 a, Vector3 b, Vector3 c, Color couleur)
    {
        Vector3 n = Vector3.Cross(b - a, c - a);
        int i = Sommet(a, n, couleur); Sommet(b, n, couleur); Sommet(c, n, couleur);
        Triangle(i, i + 1, i + 2);
    }

    public void Boite(Vector3 centre, Vector3 taille, Quaternion q, Color c)
    {
        Vector3 x = q * Vector3.right * taille.x / 2, y = q * Vector3.up * taille.y / 2, z = q * Vector3.forward * taille.z / 2;
        Face(centre, x, y, z, c); Face(centre, x, y, -z, c);
        Face(centre, z, y, x, c); Face(centre, z, y, -x, c);
        Face(centre, x, z, y, c); Face(centre, x, z, -y, c);
    }

    void Face(Vector3 o, Vector3 u, Vector3 v, Vector3 n, Color c)
    {
        Vector3 a = o + n - u - v, b = o + n - u + v, d = o + n + u - v, e = o + n + u + v;
        // On choisit l'ordre qui donne une normale sortante.
        if (Vector3.Dot(Vector3.Cross(b - a, e - a), n) > 0) Quad(a, b, e, d, c); else Quad(a, d, e, b, c);
    }

    /// Triangle oriente pour que sa face avant regarde du cote de ses normales.
    void TriOriente(int a, int b, int c)
    {
        Vector3 n = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]);
        if (Vector3.Dot(n, nor[a] + nor[b] + nor[c]) >= 0) Triangle(a, b, c); else Triangle(a, c, b);
    }

    /// Tronc de cone (rayon haut 0 = cone) entre deux points.
    public void Cone(Vector3 bas, Vector3 haut, float rBas, float rHaut, int cotes, Color c, bool fermer = false)
    {
        Vector3 axe = (haut - bas).normalized;
        Vector3 u = Vector3.Cross(axe, Mathf.Abs(axe.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
        Vector3 v = Vector3.Cross(axe, u);
        float pente = (rBas - rHaut) / Mathf.Max(0.001f, (haut - bas).magnitude);
        int depart = pos.Count;
        for (int i = 0; i <= cotes; i++)
        {
            float a = i * Mathf.PI * 2 / cotes;
            Vector3 d = u * Mathf.Cos(a) + v * Mathf.Sin(a);
            Sommet(bas + d * rBas, d + axe * pente, c);
            Sommet(haut + d * rHaut, d + axe * pente, c);
        }
        for (int i = 0; i < cotes; i++)
        {
            int k = depart + i * 2;
            TriOriente(k, k + 2, k + 1); TriOriente(k + 1, k + 2, k + 3);
        }
        if (!fermer) return;
        int m = Sommet(haut, axe, c);
        for (int i = 0; i <= cotes; i++)
        {
            float a = i * Mathf.PI * 2 / cotes;
            Sommet(haut + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * rHaut, axe, c);
            if (i > 0) TriOriente(m, m + i, m + i + 1);
        }
    }

    static readonly Vector3[] icoP;
    static readonly int[] icoT = { 0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                                   3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1 };
    static Maillage()
    {
        float t = (1 + Mathf.Sqrt(5)) / 2;
        icoP = new[] { new Vector3(-1,t,0), new Vector3(1,t,0), new Vector3(-1,-t,0), new Vector3(1,-t,0),
                       new Vector3(0,-1,t), new Vector3(0,1,t), new Vector3(0,-1,-t), new Vector3(0,1,-t),
                       new Vector3(t,0,-1), new Vector3(t,0,1), new Vector3(-t,0,-1), new Vector3(-t,0,1) };
    }

    /// Boule bosselee. Les normales restent arrondies : l'ombre est une grande tache.
    public void Boule(Vector3 centre, Vector3 rayon, int detail, float bosses, Color bas, Color haut)
    {
        var p = new List<Vector3>(); foreach (var q in icoP) p.Add(q.normalized);
        var t = new List<int>(icoT);
        for (int s = 0; s < detail; s++)
        {
            var milieu = new Dictionary<(int, int), int>(); var nt = new List<int>();
            int Mil(int a, int b)
            {
                var cle = a < b ? (a, b) : (b, a);
                if (!milieu.TryGetValue(cle, out int m)) { m = p.Count; p.Add((p[a] + p[b]).normalized); milieu[cle] = m; }
                return m;
            }
            for (int i = 0; i < t.Count; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2], ab = Mil(a, b), bc = Mil(b, c), ca = Mil(c, a);
                nt.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
            }
            t = nt;
        }
        int depart = pos.Count;
        foreach (var d in p)
        {
            Vector3 g = centre * 1.7f + d * 3.1f;
            float b = 1 + bosses * (Mathf.Sin(g.x * 2.1f + g.y) + Mathf.Sin(g.y * 2.7f + g.z * 1.3f) + Mathf.Sin(g.z * 2.3f - g.x)) / 3f;
            Sommet(centre + Vector3.Scale(d, rayon) * b,
                   new Vector3(d.x / rayon.x, d.y / rayon.y, d.z / rayon.z), Color.Lerp(bas, haut, d.y * 0.5f + 0.5f));
        }
        for (int i = 0; i < t.Count; i += 3) TriOriente(depart + t[i], depart + t[i + 1], depart + t[i + 2]);
    }

    public Mesh Creer(string nom, bool recalculerNormales = false)
    {
        var m = new Mesh { name = nom };
        if (pos.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(pos); m.SetNormals(nor); m.SetColors(col); m.SetTriangles(tri, 0);
        if (recalculerNormales) m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }
}
