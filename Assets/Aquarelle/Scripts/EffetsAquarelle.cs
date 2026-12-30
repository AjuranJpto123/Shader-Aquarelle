using UnityEngine;

/// <summary>
/// Eclaboussures, fumee, gouttes. Un seul par scene ; s'appelle depuis n'importe quel script :
/// EffetsAquarelle.Eclabousser(position, couleur, force);
/// Les gouttes laissent aussi du pigment au sol si la scene contient TachesFluides.
/// </summary>
public class EffetsAquarelle : MonoBehaviour
{
    static EffetsAquarelle actuel;

    [Tooltip("Materiau avec le shader Aquarelle/Effet.")]
    public Material materiau;
    [Range(32, 1000)] public int particulesMax = 300;

    ParticleSystem gouttes, fumee;

    void OnEnable()
    {
        actuel = this;
        if (gouttes) return;
        gouttes = Creer("Gouttes", 1.6f);
        fumee = Creer("Fumee", -0.06f);
    }

    void OnDisable()
    {
        if (actuel == this) actuel = null;
    }

    ParticleSystem Creer(string nom, float gravite)
    {
        var o = new GameObject(nom) { hideFlags = HideFlags.DontSave };
        o.transform.SetParent(transform, false);
        var ps = o.AddComponent<ParticleSystem>();
        ps.Stop();
        var m = ps.main;
        m.loop = false; m.playOnAwake = false; m.maxParticles = particulesMax;
        m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = gravite;
        var e = ps.emission; e.enabled = false;
        var s = ps.shape; s.enabled = false;
        var taille = ps.sizeOverLifetime; taille.enabled = true;
        taille.size = new ParticleSystem.MinMaxCurve(1, gravite > 0
            ? AnimationCurve.Linear(0, 1, 1, 0.55f)
            : new AnimationCurve(new Keyframe(0, 0.35f, 0, 3), new Keyframe(1, 1)));
        if (gravite <= 0)
        {
            var frein = ps.limitVelocityOverLifetime; frein.enabled = true; frein.limit = 0.35f; frein.dampen = 0.12f;
        }
        var r = o.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = materiau;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        r.SetActiveVertexStreams(new System.Collections.Generic.List<ParticleSystemVertexStream>
        {
            ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV,
            ParticleSystemVertexStream.StableRandomX, ParticleSystemVertexStream.AgePercent
        });
        return ps;
    }

    /// Impact d'un coup : gouttes qui volent et tache au sol. elan : direction du coup.
    public static void Eclabousser(Vector3 position, Color couleur, float force = 1f, Vector3 elan = default)
    {
        if (actuel)
        {
            int n = Mathf.RoundToInt(7 + 9 * force);
            for (int i = 0; i < n; i++)
            {
                Vector3 v = Random.insideUnitSphere * (2.2f * force) + Vector3.up * Random.Range(1.2f, 3.2f) + elan * Random.Range(0.2f, 0.7f);
                actuel.gouttes.Emit(new ParticleSystem.EmitParams
                {
                    position = position + v * 0.03f, velocity = v, startColor = Varier(couleur),
                    startSize = Random.Range(0.12f, 0.42f) * (0.7f + force * 0.5f), startLifetime = Random.Range(0.35f, 0.7f),
                    rotation = Random.Range(0f, 360f), randomSeed = (uint)Random.Range(1, int.MaxValue)
                }, 1);
            }
        }
        TachesFluides.Tacher(position, couleur, 0.45f + 0.45f * force, 0.8f, elan * 0.8f, Random.Range(-2f, 2f) * force);
        for (int i = 0; i < 2 + 2 * force; i++)
        {
            Vector2 d = Random.insideUnitCircle * (0.7f + force) * 1.3f;
            TachesFluides.Tacher(position + new Vector3(d.x, 0, d.y) + elan * 0.12f, couleur, Random.Range(0.12f, 0.3f), 0.8f);
        }
    }

    /// Bouffee qui s'ouvre et se vide : fumee, poussiere, brume.
    public static void Fumee(Vector3 position, Color couleur, float force = 1f)
    {
        if (!actuel) return;
        int n = Mathf.RoundToInt(3 + 5 * force);
        for (int i = 0; i < n; i++)
        {
            Vector3 v = Random.insideUnitSphere * (1.5f * force); v.y = Mathf.Abs(v.y) * 0.8f + 0.2f;
            actuel.fumee.Emit(new ParticleSystem.EmitParams
            {
                position = position + v * 0.12f, velocity = v, startColor = Varier(couleur),
                startSize = Random.Range(0.7f, 1.4f) * (0.5f + force * 0.6f), startLifetime = Random.Range(0.8f, 1.7f),
                rotation = Random.Range(0f, 360f), randomSeed = (uint)Random.Range(1, int.MaxValue)
            }, 1);
        }
    }

    static Color Varier(Color c)
    {
        Color.RGBToHSV(c, out float h, out float s, out float v);
        Color r = Color.HSVToRGB(Mathf.Repeat(h + Random.Range(-0.03f, 0.03f), 1), Mathf.Clamp01(s * Random.Range(0.75f, 1.1f)), Mathf.Clamp01(v * Random.Range(0.8f, 1.15f)));
        r.a = c.a;
        return r;
    }
}
