using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Spawns and animates blood splat decals (textured quads laid on surfaces).
/// Created automatically the first time it is used. Works in Built-in, URP and HDRP
/// because it only needs the "Sprites/Default" shader.
/// </summary>
public class BloodDecalManager : MonoBehaviour
{
    static BloodDecalManager instance;

    public static BloodDecalManager Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("BloodDecalManager");
                instance = go.AddComponent<BloodDecalManager>();
            }
            return instance;
        }
    }

    [Tooltip("Oldest decals are removed beyond this number.")]
    public int maxDecals = 300;
    [Tooltip("Safety limit so a particle burst can't create hundreds of decals in one frame.")]
    public int maxSpawnPerFrame = 60;

    [Header("Damaging blood pools")]
    [Tooltip("Seconds a pool keeps hurting before it 'dries'. 0 = as long as the decal exists.")]
    public float hazardDuration = 20f;
    [Tooltip("Hurt radius as a fraction of the splat size (the splat's solid core).")]
    public float hazardRadiusFactor = 0.45f;
    [Tooltip("Max height difference between pool and the player's position.")]
    public float hazardHeight = 1f;

    [Header("Drying")]
    [Tooltip("Seconds until a splat has dried up and disappeared. 0 = never.")]
    public float decalLifetime = 20f;
    [Tooltip("Seconds at the end of its life during which the splat fades out.")]
    public float fadeTime = 4f;

    class Decal
    {
        public GameObject go;
        public float start;
        public float duration;
        public float size;
        public bool started;
    }

    readonly Queue<GameObject> all = new Queue<GameObject>();
    readonly List<Decal> animating = new List<Decal>();

    class Hazard
    {
        public GameObject go;
        public Vector3 center;
        public Vector3 normal;
        public float radius;
        public float activeFrom;
        public float expire;
        public float start;
        public float duration;
    }
    readonly List<Hazard> hazards = new List<Hazard>();

    class Life
    {
        public GameObject go;
        public MeshRenderer mr;
        public float born;
        public float life;
    }
    readonly List<Life> lives = new List<Life>();
    MaterialPropertyBlock mpb;
    float tintTimer;
    Material[] materials;
    Mesh quad;
    int frame = -1;
    int spawnedThisFrame;
    int counter;

    void Init()
    {
        if (materials != null) return;
        quad = BloodFX.CreateQuad();
        Color[] shades =
        {
            new Color(0.42f, 0.02f, 0.03f, 0.95f),
            new Color(0.50f, 0.03f, 0.04f, 0.95f),
            new Color(0.34f, 0.01f, 0.02f, 0.95f),
            new Color(0.58f, 0.05f, 0.05f, 0.92f),
        };
        materials = new Material[shades.Length];
        for (int i = 0; i < shades.Length; i++)
            materials[i] = BloodFX.CreateMaterial(BloodFX.CreateSplatTexture(1000 + i * 37, shades[i]));
    }

    /// <param name="size">World size (metres) of the splat.</param>
    /// <param name="growTime">Seconds the splat takes to spread to full size.</param>
    /// <param name="delay">Seconds before it appears (use distance / speed for a shock-wave feel).</param>
    /// <param name="hazard">If true, standing in this splat hurts (see BloodPoolDamage).</param>
    public void Spawn(Vector3 point, Vector3 normal, float size, float growTime = 0.2f, float delay = 0f, bool hazard = false)
    {
        Init();

        if (Time.frameCount != frame)
        {
            frame = Time.frameCount;
            spawnedThisFrame = 0;
        }
        if (spawnedThisFrame++ >= maxSpawnPerFrame) return;

        counter++;
        Vector3 n = normal.sqrMagnitude > 0.0001f ? normal.normalized : Vector3.up;
        Vector3 up = Mathf.Abs(n.y) > 0.99f ? Vector3.forward : Vector3.up;
        // A quad is visible from -Z, so look along -n to make its face point along n.
        Quaternion rot = Quaternion.AngleAxis(Random.Range(0f, 360f), n) * Quaternion.LookRotation(-n, up);

        var go = new GameObject("BloodDecal");
        go.transform.SetParent(transform, false);
        // Tiny, varying offset per decal avoids z-fighting between overlapping splats.
        go.transform.SetPositionAndRotation(point + n * (0.005f + (counter % 40) * 0.0004f), rot);
        go.transform.localScale = Vector3.zero;

        go.AddComponent<MeshFilter>().sharedMesh = quad;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = materials[Random.Range(0, materials.Length)];
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        var d = new Decal
        {
            go = go,
            start = Time.time + Mathf.Max(0f, delay),
            duration = Mathf.Max(0.01f, growTime),
            size = size,
            started = delay <= 0f,
        };
        if (!d.started) go.SetActive(false);
        animating.Add(d);

        if (decalLifetime > 0f)
        {
            lives.Add(new Life
            {
                go = go,
                mr = mr,
                born = d.start,
                // Pools last exactly decalLifetime; small splats vary a bit so they don't all vanish at once.
                life = hazard ? decalLifetime : decalLifetime * Random.Range(0.85f, 1.15f),
            });
        }

        if (hazard)
        {
            hazards.Add(new Hazard
            {
                go = go,
                center = point,
                normal = n,
                radius = size * hazardRadiusFactor,
                activeFrom = d.start,
                start = d.start,
                duration = d.duration,
                expire = hazardDuration > 0f ? d.start + hazardDuration : float.MaxValue,
            });
        }

        all.Enqueue(go);
        while (all.Count > maxDecals)
        {
            GameObject old = all.Dequeue();
            if (old != null) Destroy(old);
        }
    }

    public void Clear()
    {
        foreach (var g in all) if (g != null) Destroy(g);
        all.Clear();
        animating.Clear();
        hazards.Clear();
        lives.Clear();
    }

    public bool HasHazards { get { return hazards.Count > 0; } }

    /// <summary>Debug text: how far the point is from the nearest damaging pool.</summary>
    public string DebugHazards(Vector3 position)
    {
        string best = "none";
        float bestFlat = float.MaxValue;
        foreach (Hazard h in hazards)
        {
            if (h.go == null) continue;
            Vector3 rel = position - h.center;
            float height = Vector3.Dot(rel, h.normal);
            float flat = (rel - h.normal * height).magnitude;
            if (flat >= bestFlat) continue;
            bestFlat = flat;
            float k = Mathf.Clamp01((Time.time - h.start) / h.duration);
            float radiusNow = h.radius * (1f - (1f - k) * (1f - k));
            best = "flat distance " + flat.ToString("0.00") + " m (hurts within " + radiusNow.ToString("0.00") +
                   " m), height " + height.ToString("0.00") + " m (max " + hazardHeight.ToString("0.00") +
                   "), dries in " + (h.expire - Time.time).ToString("0.0") + " s";
        }
        return hazards.Count + " pool(s); nearest: " + best;
    }

    /// <summary>True if the point is standing inside a damaging blood pool.</summary>
    public bool IsInHazard(Vector3 position)
    {
        bool inside = false;
        for (int i = hazards.Count - 1; i >= 0; i--)
        {
            Hazard h = hazards[i];
            if (h.go == null || Time.time > h.expire) { hazards.RemoveAt(i); continue; } // decal removed or dried
            if (Time.time < h.activeFrom) continue;

            // The hurt zone spreads together with the visible splat.
            float k = Mathf.Clamp01((Time.time - h.start) / h.duration);
            float r = h.radius * (1f - (1f - k) * (1f - k));

            Vector3 rel = position - h.center;
            float height = Vector3.Dot(rel, h.normal);
            if (Mathf.Abs(height) > hazardHeight) continue;
            Vector3 flat = rel - h.normal * height;
            if (flat.sqrMagnitude <= r * r) inside = true;
        }
        return inside;
    }

    void Update()
    {
        for (int i = animating.Count - 1; i >= 0; i--)
        {
            Decal d = animating[i];
            if (d.go == null) { animating.RemoveAt(i); continue; }

            if (!d.started)
            {
                if (Time.time < d.start) continue;
                d.started = true;
                d.go.SetActive(true);
            }

            float k = Mathf.Clamp01((Time.time - d.start) / d.duration);
            float e = 1f - (1f - k) * (1f - k); // ease-out: fast splash, slow spread
            d.go.transform.localScale = new Vector3(d.size * e, d.size * e, 1f);
            if (k >= 1f) animating.RemoveAt(i);
        }

        // Drying: blood slowly darkens to a brownish colour, fades out at the end, then is removed.
        if (lives.Count > 0)
        {
            tintTimer += Time.deltaTime;
            bool tint = tintTimer >= 0.1f;
            if (tint) tintTimer = 0f;
            if (mpb == null) mpb = new MaterialPropertyBlock();

            for (int i = lives.Count - 1; i >= 0; i--)
            {
                Life l = lives[i];
                if (l.go == null) { lives.RemoveAt(i); continue; }

                float age = Time.time - l.born;
                if (age >= l.life) { Destroy(l.go); lives.RemoveAt(i); continue; }
                if (!tint || age < 0f) continue;

                float dry = Mathf.Clamp01(age / l.life);
                Color c = Color.Lerp(Color.white, new Color(0.6f, 0.5f, 0.5f, 1f), dry);
                if (age > l.life - fadeTime)
                    c.a = Mathf.Clamp01((l.life - age) / Mathf.Max(0.01f, fadeTime));
                mpb.SetColor("_Color", c);
                l.mr.SetPropertyBlock(mpb);
            }
        }
    }
}

/// <summary>Procedural textures, materials and particle systems for the blood effect. No assets needed.</summary>
public static class BloodFX
{
    static Material particleMaterial;
    static Texture2D softTexture;

    static Shader FindShader()
    {
        string[] names =
        {
            "Sprites/Default",
            "Universal Render Pipeline/Particles/Unlit",
            "Particles/Standard Unlit",
            "Legacy Shaders/Particles/Alpha Blended",
        };
        foreach (string n in names)
        {
            Shader s = Shader.Find(n);
            if (s != null) return s;
        }
        return null;
    }

    public static Material CreateMaterial(Texture tex)
    {
        var m = new Material(FindShader());
        m.mainTexture = tex;
        return m;
    }

    public static Mesh CreateQuad()
    {
        var m = new Mesh { name = "BloodQuad" };
        m.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f),
        };
        m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) };
        m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
        m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        return m;
    }

    /// <summary>Organic splat: a metaball core, streaks radiating out and small satellite droplets.</summary>
    public static Texture2D CreateSplatTexture(int seed, Color color, int size = 128)
    {
        var rng = new System.Random(seed);
        var blobs = new List<Vector3>(); // x, y, radius (texture space -0.5..0.5)

        int core = 5 + rng.Next(4);
        for (int i = 0; i < core; i++)
        {
            double a = rng.NextDouble() * Mathf.PI * 2;
            double d = rng.NextDouble() * 0.10;
            blobs.Add(new Vector3((float)(System.Math.Cos(a) * d), (float)(System.Math.Sin(a) * d),
                                  0.11f + (float)rng.NextDouble() * 0.09f));
        }

        int arms = 6 + rng.Next(6);
        for (int i = 0; i < arms; i++)
        {
            double a = rng.NextDouble() * Mathf.PI * 2;
            float len = 0.18f + (float)rng.NextDouble() * 0.17f;
            float r0 = 0.04f + (float)rng.NextDouble() * 0.03f;
            for (int s = 1; s <= 4; s++)
            {
                float t = s / 4f;
                blobs.Add(new Vector3((float)(System.Math.Cos(a) * len * t), (float)(System.Math.Sin(a) * len * t),
                                      r0 * (1f - t * 0.75f)));
            }
        }

        int drops = 14 + rng.Next(14);
        for (int i = 0; i < drops; i++)
        {
            double a = rng.NextDouble() * Mathf.PI * 2;
            float d = 0.22f + (float)rng.NextDouble() * 0.20f;
            blobs.Add(new Vector3((float)(System.Math.Cos(a) * d), (float)(System.Math.Sin(a) * d),
                                  0.008f + (float)rng.NextDouble() * 0.022f));
        }

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size - 0.5f;
                float v = (y + 0.5f) / size - 0.5f;
                float field = 0f;
                for (int b = 0; b < blobs.Count; b++)
                {
                    float dx = u - blobs[b].x;
                    float dy = v - blobs[b].y;
                    field += blobs[b].z * blobs[b].z / (dx * dx + dy * dy + 1e-5f);
                }
                float alpha = Mathf.Clamp01((field - 0.85f) / 0.3f) * color.a;
                px[y * size + x] = new Color(color.r, color.g, color.b, alpha);
            }
        }
        tex.SetPixels(px);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.Apply(true);
        return tex;
    }

    static Texture2D SoftTexture
    {
        get
        {
            if (softTexture == null)
            {
                const int S = 32;
                softTexture = new Texture2D(S, S, TextureFormat.RGBA32, true);
                var px = new Color[S * S];
                for (int y = 0; y < S; y++)
                {
                    for (int x = 0; x < S; x++)
                    {
                        float dx = (x + 0.5f) / S * 2f - 1f;
                        float dy = (y + 0.5f) / S * 2f - 1f;
                        float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        a = a * a * (3f - 2f * a);
                        px[y * S + x] = new Color(1f, 1f, 1f, a);
                    }
                }
                softTexture.SetPixels(px);
                softTexture.wrapMode = TextureWrapMode.Clamp;
                softTexture.Apply(true);
            }
            return softTexture;
        }
    }

    static Material ParticleMaterial
    {
        get
        {
            if (particleMaterial == null) particleMaterial = CreateMaterial(SoftTexture);
            return particleMaterial;
        }
    }

    static ParticleSystem NewSystem(string name, Vector3 position, Transform parent)
    {
        var go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        go.transform.position = position;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // must be stopped to change duration
        go.GetComponent<ParticleSystemRenderer>().sharedMaterial = ParticleMaterial;
        return ps;
    }

    /// <summary>Main explosion: streaking blood droplets that leave decals where they land, plus a red mist.</summary>
    public static void SpawnBurst(Vector3 position, float scale, LayerMask collisionMask)
    {
        // --- Droplets -------------------------------------------------------------------
        ParticleSystem ps = NewSystem("BloodDroplets", position, null);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 0.5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.0f, 2.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f * scale, 14f * scale);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f * scale, 0.2f * scale);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.01f, 0.02f, 1f), new Color(0.75f, 0.04f, 0.05f, 1f));
        main.gravityModifier = 2.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 800;
        main.stopAction = ParticleSystemStopAction.Destroy;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)320) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.25f * scale;

        var collision = ps.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.dampen = 1f;
        collision.bounce = 0f;
        collision.lifetimeLoss = 1f;
        collision.collidesWith = collisionMask;
        collision.sendCollisionMessages = true;

        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.renderMode = ParticleSystemRenderMode.Stretch;
        r.velocityScale = 0.06f;
        r.lengthScale = 1.3f;

        var decal = ps.gameObject.AddComponent<BloodParticleDecal>();
        decal.chance = 0.25f;
        ps.Play();

        // --- Mist -----------------------------------------------------------------------
        ParticleSystem mist = NewSystem("BloodMist", position, null);
        var mm = mist.main;
        mm.loop = false;
        mm.playOnAwake = false;
        mm.duration = 0.3f;
        mm.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        mm.startSpeed = new ParticleSystem.MinMaxCurve(1f * scale, 5f * scale);
        mm.startSize = new ParticleSystem.MinMaxCurve(0.3f * scale, 0.9f * scale);
        mm.startColor = new ParticleSystem.MinMaxGradient(new Color(0.5f, 0.02f, 0.03f, 0.45f), new Color(0.8f, 0.05f, 0.05f, 0.6f));
        mm.gravityModifier = 0.4f;
        mm.simulationSpace = ParticleSystemSimulationSpace.World;
        mm.maxParticles = 100;
        mm.stopAction = ParticleSystemStopAction.Destroy;

        var me = mist.emission;
        me.enabled = true;
        me.rateOverTime = 0f;
        me.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)45) });

        var ms = mist.shape;
        ms.enabled = true;
        ms.shapeType = ParticleSystemShapeType.Sphere;
        ms.radius = 0.3f * scale;

        var sol = mist.sizeOverLifetime;
        sol.enabled = true;
        sol.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(1f, 1.5f)));

        var col = mist.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        mist.Play();
    }

    /// <summary>Small blood drip trail that follows a flying gib.</summary>
    public static void CreateTrail(Transform parent, float duration)
    {
        ParticleSystem ps = NewSystem("BloodTrail", parent.position, parent);
        var main = ps.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = duration;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.2f, 1.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.35f, 0.01f, 0.02f, 1f), new Color(0.7f, 0.04f, 0.05f, 1f));
        main.gravityModifier = 1.5f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;

        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        emission.rateOverDistance = 30f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)15) });

        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.05f;

        ps.Play();
    }
}
