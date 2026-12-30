using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Demonstration jouable : ennemis d'encre, sorts de pigment, palettes, pluie, dechirure.
/// Montre comment appeler chaque effet ; ce n'est pas un systeme de combat.
/// </summary>
public class DemoFerme : MonoBehaviour
{
    class Ennemi { public Transform corps; public PeintureVivante peinture; public int vie; public float phase; public Vector3 recul; }
    class Sort { public Transform corps; public Ennemi cible; public Color couleur; public float prochaine; }

    public Transform joueur;
    public AquarelleScene scene;
    public QualiteAquarelle qualite;
    public Dechirure dechirure;
    public GameObject modeleEnnemi, modeleSort;
    public PaletteAquarelle[] palettes;
    public PaletteAquarelle paletteNuit;
    [Tooltip("Lumieres allumees seulement avec la palette de nuit.")]
    public LumierePigment[] lanternes;
    [Range(0, 12)] public int nombreEnnemis = 4;
    public float vitesseEnnemis = 1.3f;
    public Color[] couleursSorts = { new(0.93f, 0.42f, 0.20f), new(0.16f, 0.52f, 0.80f), new(0.95f, 0.76f, 0.18f), new(0.72f, 0.22f, 0.50f) };

    readonly List<Ennemi> ennemis = new();
    readonly List<Sort> sorts = new();
    float[] forces;
    float prochainEnnemi, pluieVoulue;
    int prochaineCouleur;

    void Start()
    {
        forces = new float[lanternes.Length];
        for (int i = 0; i < forces.Length; i++) { forces[i] = lanternes[i].force; lanternes[i].force = 0; }
        prochainEnnemi = Time.time + 4;
        pluieVoulue = scene.pluie;
    }

    void Update()
    {
        Touches();
        scene.pluie = Mathf.MoveTowards(scene.pluie, pluieVoulue, Time.deltaTime * 0.6f);
        bool nuit = scene.palette && scene.palette == paletteNuit;
        for (int i = 0; i < lanternes.Length; i++)
            lanternes[i].force = Mathf.MoveTowards(lanternes[i].force, nuit ? forces[i] : 0, Time.deltaTime * 0.6f);

        if (ennemis.Count < nombreEnnemis && Time.time > prochainEnnemi) Apparaitre(joueur.position + Direction() * Random.Range(4.5f, 6.5f));
        for (int i = ennemis.Count - 1; i >= 0; i--) Avancer(ennemis[i]);
        for (int i = sorts.Count - 1; i >= 0; i--) Voler(sorts[i], i);
    }

    void Touches()
    {
        var k = Keyboard.current;
        if (k == null) return;
        if (k.spaceKey.wasPressedThisFrame) Lancer();
        if (k.eKey.wasPressedThisFrame) Explosion();
        if (k.fKey.wasPressedThisFrame) { if (dechirure.ouverture > 0.5f) dechirure.Fermer(); else dechirure.Ouvrir(); }
        if (k.pKey.wasPressedThisFrame) Pleuvoir(pluieVoulue < 0.5f);
        if (k.kKey.wasPressedThisFrame) qualite.Choisir((NiveauAquarelle)(((int)qualite.niveau + 2) % 3));
        for (int i = 0; i < 6; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) ChoisirPalette(i);
    }

    static Vector3 Direction()
    {
        float a = Random.Range(0, Mathf.PI * 2);
        return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
    }

    public void Pleuvoir(bool oui) => pluieVoulue = oui ? 1 : 0;

    /// 0 = couleurs des materiaux ; ensuite, la liste des palettes.
    public void ChoisirPalette(int i)
    {
        if (i <= palettes.Length) scene.palette = i == 0 ? null : palettes[i - 1];
    }

    // ----------------------------------------------------------- Ennemis

    static bool AuSol(Vector3 p, out Vector3 sol)
    {
        sol = p;
        foreach (var t in Physics.RaycastAll(p + Vector3.up * 10, Vector3.down, 30))
            if (t.collider.name == "Terrain") { sol = t.point; return true; }
        return false;
    }

    /// Un ennemi sort d'une flaque d'encre.
    public void Apparaitre(Vector3 p)
    {
        prochainEnnemi = Time.time + 1.5f;
        if (!AuSol(p, out p) || p.y < -0.35f) return;   // pas dans la riviere
        var o = Instantiate(modeleEnnemi, p, Quaternion.Euler(0, 225, 0));
        o.SetActive(true);
        var e = new Ennemi { corps = o.transform, peinture = o.GetComponent<PeintureVivante>(), vie = 3, phase = Random.value * 6 };
        ennemis.Add(e);
        TachesFluides.Tacher(p, e.peinture.couleurEncre, 0.8f, 0.8f);
        EffetsAquarelle.Fumee(p + Vector3.up * 0.3f, e.peinture.couleurEncre, 0.7f);
    }

    void Avancer(Ennemi e)
    {
        Vector3 vers = joueur.position - e.corps.position; vers.y = 0;
        e.phase += Time.deltaTime * 5.5f;
        float saut = Mathf.Max(0, Mathf.Sin(e.phase));
        Vector3 pas = e.recul;
        if (vers.magnitude > 1.3f) pas += vers.normalized * (vitesseEnnemis * saut * 1.6f);
        foreach (var autre in ennemis)   // ils ne se marchent pas dessus
        {
            Vector3 d = e.corps.position - autre.corps.position; d.y = 0;
            if (autre != e && d.magnitude < 1.1f) pas += d.normalized * 0.8f;
        }
        e.recul = Vector3.MoveTowards(e.recul, Vector3.zero, 14 * Time.deltaTime);
        if (AuSol(e.corps.position + pas * Time.deltaTime, out var sol) && sol.y > -0.35f)
            e.corps.position = sol + Vector3.up * (saut * 0.28f);
        e.corps.localScale = new Vector3(1 - saut * 0.12f, 1 + saut * 0.2f, 1 - saut * 0.12f);
        if (vers.sqrMagnitude > 0.01f) e.corps.rotation = Quaternion.Slerp(e.corps.rotation, Quaternion.LookRotation(vers), 6 * Time.deltaTime);
    }

    void Blesser(Ennemi e, Color couleur, Vector3 elan, int degats)
    {
        Vector3 p = e.corps.position + Vector3.up * 0.45f;
        EffetsAquarelle.Eclabousser(p, couleur, 0.7f, elan);
        e.peinture.Toucher();
        e.recul = elan * 1.4f;
        e.vie -= degats;
        if (e.vie > 0) return;
        ennemis.Remove(e);
        e.peinture.Fondre();
        prochainEnnemi = Time.time + 2.5f;
    }

    // ------------------------------------------------------------- Sorts

    Ennemi PlusProche()
    {
        Ennemi m = null; float min = 9 * 9;
        foreach (var e in ennemis)
        {
            float d = (e.corps.position - joueur.position).sqrMagnitude;
            if (d < min) { min = d; m = e; }
        }
        return m;
    }

    /// Un trait de pigment vers l'ennemi le plus proche.
    public void Lancer()
    {
        var cible = PlusProche();
        Color c = couleursSorts[prochaineCouleur++ % couleursSorts.Length];
        var o = Instantiate(modeleSort, joueur.position + Vector3.up * 0.8f, joueur.rotation);
        o.SetActive(true);
        var bloc = new MaterialPropertyBlock(); bloc.SetColor("_BaseColor", c);
        o.GetComponent<Renderer>().SetPropertyBlock(bloc);
        o.GetComponent<LumierePigment>().couleur = Color.Lerp(c, Color.white, 0.25f);
        if (cible != null) joueur.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(cible.corps.position - joueur.position, Vector3.up));
        sorts.Add(new Sort { corps = o.transform, cible = cible, couleur = c });
        Destroy(o, 2);
    }

    void Voler(Sort s, int i)
    {
        if (!s.corps) { sorts.RemoveAt(i); return; }
        Vector3 vers = s.cible != null && s.cible.corps ? s.cible.corps.position + Vector3.up * 0.45f - s.corps.position : joueur.forward * 4;
        Vector3 v = vers.normalized * 9;
        s.corps.position += v * Time.deltaTime;
        if (Time.time > s.prochaine)
        {
            s.prochaine = Time.time + 0.05f;
            TachesFluides.Tacher(s.corps.position, s.couleur, 0.2f, 0.45f, v * 0.25f);
        }
        if (s.cible == null || vers.magnitude > 0.45f) return;
        if (ennemis.Contains(s.cible)) Blesser(s.cible, s.couleur, v.normalized * 3.5f, 1);
        Destroy(s.corps.gameObject);
        sorts.RemoveAt(i);
    }

    /// Une couronne de couleurs qui tourne et se melange autour du joueur.
    public void Explosion()
    {
        Vector3 c = joueur.position;
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.PI / 4;
            Vector3 d = new(Mathf.Cos(a), 0, Mathf.Sin(a));
            Color teinte = couleursSorts[k % couleursSorts.Length];
            TachesFluides.Tacher(c + d * 1.2f, teinte, 0.75f, 0.9f, d * 2.5f + new Vector3(-d.z, 0, d.x) * 4f, 2.5f);
            EffetsAquarelle.Fumee(c + d * 0.9f + Vector3.up * 0.3f, teinte, 0.5f);
        }
        for (int i = ennemis.Count - 1; i >= 0; i--)
        {
            Vector3 d = ennemis[i].corps.position - c; d.y = 0;
            if (d.magnitude < 3.2f) Blesser(ennemis[i], couleursSorts[i % couleursSorts.Length], d.normalized * 5, 2);
        }
    }
}
