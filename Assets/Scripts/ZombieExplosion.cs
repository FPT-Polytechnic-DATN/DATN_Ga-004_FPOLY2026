using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Fat Zombie "pop" effect.
///   Phase 1: the belly bloats up, shakes and flushes red.
///   Phase 2: the skinned mesh is cut (by bone weights) into physical body-part chunks that fly apart,
///            blood sprays, and blood splats are painted on the floor / walls.
///
/// Usage: add to the root of the FatZombie prefab (the object with the Animator) and call Explode().
/// Requires "Read/Write" enabled on the FBX model import settings (Tools > Fat Zombie menu does it).
/// </summary>
[DisallowMultipleComponent]
public class ZombieExplosion : MonoBehaviour
{
    [Header("Trigger")]
    [Tooltip("Press E in Play Mode to explode (for testing).")]
    public bool debugKeyE = false;
    [Tooltip("Explode automatically after this many seconds. Negative = off.")]
    public float autoExplodeAfter = -1f;

    [Header("Phase 1 - Bloat")]
    [Tooltip("Seconds the zombie swells before popping. 0 = pop instantly.")]
    public float bloatDuration = 0.8f;
    public float bloatScale = 1.5f;
    public Color bloatTint = new Color(1f, 0.45f, 0.4f, 1f);
    [Tooltip("Bones that swell. Empty = auto-pick FatZombie_Spine1.")]
    public Transform[] bloatBones;

    [Header("Phase 2 - Burst")]
    [Tooltip("Speed (m/s) given to the chunks.")]
    public float explosionSpeed = 9f;
    public float explosionRadius = 3f;
    public float upwardsBias = 1.5f;
    public float spin = 10f;
    [Tooltip("Seconds before chunks shrink away. 0 = keep forever.")]
    public float gibLifetime = 25f;
    [Tooltip("Layer name for the flying chunks. 'Ignore Raycast' stops them blocking rays. Empty = same layer as zombie.")]
    public string gibLayer = "Ignore Raycast";
    [Tooltip("Cut the fat torso into 4 extra pieces.")]
    public bool splitTorso = true;
    [Tooltip("Surfaces that blood can land on.")]
    public LayerMask surfaceMask = ~0;

    [Header("Blood")]
    public float bloodScale = 1f;
    public int radialSplats = 36;
    public float splatRadius = 4f;
    public float puddleSize = 2.2f;
    [Tooltip("Splats at least this big (metres) also hurt the player. The main puddle always does.")]
    public float hazardMinSplatSize = 0.8f;

    [Header("Explosion damage")]
    [Tooltip("Damage at point-blank range. 0 = no damage.")]
    public float explosionDamage = 60f;
    public float damageRadius = 4f;
    [Tooltip("Walls between the zombie and the target block the blast.")]
    public bool requireLineOfSight = true;
    public LayerMask damageMask = ~0;
    [Tooltip("Print damage info to the Console (turn off when everything works).")]
    public bool debugLog = true;

    [Header("Misc")]
    [Tooltip("Scripts (AI, movement...) to switch off when exploding.")]
    public Behaviour[] disableOnExplode;
    public AudioClip explosionSound;
    public UnityEvent onExploded;

    public bool IsExploded { get { return state == State.Exploded; } }

    enum State { Idle, Bloating, Exploded }
    State state = State.Idle;
    float bloatT;
    float idleTimer;

    SkinnedMeshRenderer[] smrs;
    Vector3[] bloatBaseScale;
    MaterialPropertyBlock mpb;

    // Body part ids (chosen from bone names).
    const int HEAD = 0, TORSO = 1, PELVIS = 2, L_ARM = 3, L_FOREARM = 4, R_ARM = 5, R_FOREARM = 6,
              L_THIGH = 7, L_SHIN = 8, R_THIGH = 9, R_SHIN = 10, PART_COUNT = 11;

    void Awake()
    {
        smrs = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        mpb = new MaterialPropertyBlock();

        if (bloatBones == null || bloatBones.Length == 0)
        {
            Transform b = FindBone("Spine1");
            bloatBones = b != null ? new[] { b } : new Transform[0];
        }
        bloatBaseScale = new Vector3[bloatBones.Length];
        for (int i = 0; i < bloatBones.Length; i++)
            if (bloatBones[i] != null) bloatBaseScale[i] = bloatBones[i].localScale;
    }

    void Update()
    {
        if (state != State.Idle) return;

        idleTimer += Time.deltaTime;
        if (autoExplodeAfter >= 0f && idleTimer >= autoExplodeAfter) Explode();
        else if (debugKeyE && DebugKeyPressed()) Explode();
    }

    static bool DebugKeyPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
        return Input.GetKeyDown(KeyCode.E);
#else
        return false;
#endif
    }

    [ContextMenu("Explode")]
    public void Explode()
    {
        if (state != State.Idle) return;
        StartCoroutine(ExplodeRoutine());
    }

    /// <summary>
    /// Pops immediately (no bloat phase). Everything it spawns (chunks, blood, decals) is independent of the zombie,
    /// so it is safe to Destroy the zombie right after calling this.
    /// </summary>
    public void ExplodeNow()
    {
        if (state == State.Exploded) return;
        StopAllCoroutines();
        Burst();
        state = State.Exploded;
    }

    IEnumerator ExplodeRoutine()
    {
        state = State.Bloating;
        bloatT = 0f;
        while (bloatT < bloatDuration)
        {
            bloatT += Time.deltaTime;
            yield return null;
        }
        Burst();
        state = State.Exploded;
    }

    // Runs after the Animator so the swelling isn't overwritten by animation.
    void LateUpdate()
    {
        if (state != State.Bloating) return;

        float k = Mathf.Clamp01(bloatT / Mathf.Max(0.0001f, bloatDuration));
        float e = k * k;
        float pulse = 1f + Mathf.Sin(Time.time * 55f) * 0.04f * k;
        float s = Mathf.Lerp(1f, bloatScale, e) * pulse;
        for (int i = 0; i < bloatBones.Length; i++)
            if (bloatBones[i] != null) bloatBones[i].localScale = bloatBaseScale[i] * s;

        ApplyTint(Color.Lerp(Color.white, bloatTint, e));
    }

    void ApplyTint(Color c)
    {
        foreach (var r in smrs)
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", c); // URP / HDRP
            mpb.SetColor("_Color", c);     // Built-in
            r.SetPropertyBlock(mpb);
        }
    }

    // ------------------------------------------------------------------------------------
    void Burst()
    {
        // Pick the highest-detail renderer (LOD0).
        SkinnedMeshRenderer main = null;
        int best = -1;
        foreach (var r in smrs)
        {
            if (r == null || r.sharedMesh == null) continue;
            if (r.sharedMesh.vertexCount > best) { best = r.sharedMesh.vertexCount; main = r; }
        }

        Vector3 center = ExplosionCenter(main);

        // Stop the zombie acting / colliding so rays and particles ignore its old body.
        var animator = GetComponent<Animator>();
        if (animator != null) animator.enabled = false;
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = false;
        if (disableOnExplode != null)
            foreach (var b in disableOnExplode) if (b != null) b.enabled = false;

        DealExplosionDamage(center);
        SplatSurfaces(center);

        List<GameObject> gibs = main != null ? BuildGibs(main) : new List<GameObject>();

        // Hide the original body (LODGroup would re-enable renderers, so turn it off first).
        var lod = GetComponentInChildren<LODGroup>(true);
        if (lod != null) lod.enabled = false;
        foreach (var r in smrs) if (r != null) r.enabled = false;

        BloodFX.SpawnBurst(center, bloodScale, surfaceMask);

        LaunchGibs(gibs, center);

        if (explosionSound != null) AudioSource.PlayClipAtPoint(explosionSound, center);
        if (onExploded != null) onExploded.Invoke();
    }

    Vector3 ExplosionCenter(SkinnedMeshRenderer main)
    {
        Transform belly = FindBone("Spine1");
        if (belly != null) return belly.position;
        if (main != null) return main.bounds.center;
        return transform.position + Vector3.up;
    }

    Transform FindBone(string suffix)
    {
        foreach (var t in GetComponentsInChildren<Transform>(true))
            if (t.name.EndsWith(suffix, System.StringComparison.OrdinalIgnoreCase)) return t;
        return null;
    }

    // Blood splats on whatever is around: one big puddle under the body + rays flung outwards.
    void SplatSurfaces(Vector3 center)
    {
        BloodDecalManager mgr = BloodDecalManager.Instance;
        RaycastHit hit;

        if (Physics.Raycast(center, Vector3.down, out hit, 10f, surfaceMask, QueryTriggerInteraction.Ignore))
            mgr.Spawn(hit.point, hit.normal, puddleSize, 1.5f, 0.1f, true);

        for (int i = 0; i < radialSplats; i++)
        {
            float a = Random.value * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(a), -Random.Range(0.15f, 1.3f), Mathf.Sin(a)).normalized;
            if (Physics.Raycast(center, dir, out hit, splatRadius, surfaceMask, QueryTriggerInteraction.Ignore))
            {
                float size = Mathf.Lerp(1.1f, 0.3f, hit.distance / splatRadius) * Random.Range(0.7f, 1.3f);
                // Delay by distance so the splatter spreads outwards like a shock-wave.
                mgr.Spawn(hit.point, hit.normal, size, 0.15f, hit.distance / Mathf.Max(1f, explosionSpeed),
                          size >= hazardMinSplatSize);
            }
        }
    }

    // Area damage with falloff (100% at the centre, 20% at the edge) to anything implementing IDamageable.
    void DealExplosionDamage(Vector3 center)
    {
        if (explosionDamage <= 0f) return;

        Collider[] cols = Physics.OverlapSphere(center, damageRadius, damageMask, QueryTriggerInteraction.Ignore);
        var done = new HashSet<IDamageable>();
        int damaged = 0;
        if (debugLog)
            Debug.Log("[ZombieExplosion] t=" + Time.time.ToString("0.0") + " Blast at " + center + ", radius " + damageRadius + ", colliders in range: " + cols.Length);
        foreach (Collider col in cols)
        {
            IDamageable target = col.GetComponentInParent<IDamageable>();
            if (target == null || !done.Add(target)) continue;

            Vector3 p = col.bounds.ClosestPoint(center);
            float dist = Vector3.Distance(center, p);

            if (requireLineOfSight && dist > 0.01f)
            {
                RaycastHit hit;
                if (Physics.Linecast(center, p, out hit, damageMask, QueryTriggerInteraction.Ignore) &&
                    hit.collider.transform.root != col.transform.root)
                {
                    if (debugLog) Debug.Log("[ZombieExplosion] Blast blocked for " + col.name + " by " + hit.collider.name);
                    continue; // something solid is in the way
                }
            }

            float t = 1f - Mathf.Clamp01(dist / Mathf.Max(0.01f, damageRadius));
            float amount = explosionDamage * Mathf.Lerp(0.2f, 1f, t);
            target.TakeDamage(amount);
            damaged++;
            if (debugLog) Debug.Log("[ZombieExplosion] t=" + Time.time.ToString("0.0") + " Hit " + col.name + " for " + amount.ToString("0.0") + " damage");
        }

        if (debugLog)
            Debug.Log("[ZombieExplosion] Targets damaged: " + damaged +
                      (damaged == 0 ? " (no IDamageable found in range, or blocked)" : ""));
    }

    // ------------------------------------------------------------------------------------
    // Mesh cutting: each vertex goes to the body part of its strongest bone; each triangle to the
    // part most of its vertices belong to. Each part becomes its own mesh baked in the current pose.
    List<GameObject> BuildGibs(SkinnedMeshRenderer smr)
    {
        var gibs = new List<GameObject>();
        Mesh src = smr.sharedMesh;

        if (!src.isReadable)
        {
            Debug.LogError("ZombieExplosion: the FatZombie model is not Read/Write enabled, so it can't be cut into chunks. " +
                           "Select the FBX > Model tab > tick 'Read/Write', or use Tools > Fat Zombie > Enable Read-Write.", this);
            return gibs;
        }

        var baked = new Mesh();
        smr.BakeMesh(baked, false); // vertices in the renderer's local space, current pose

        Vector3[] verts = baked.vertices;
        int vc = verts.Length;
        BoneWeight[] bw = src.boneWeights;
        Transform[] bones = smr.bones;
        if (bw.Length != vc || bones.Length == 0)
        {
            Debug.LogWarning("ZombieExplosion: mesh has no usable skin weights; skipping chunks.", this);
            return gibs;
        }

        Vector3[] norms = baked.normals;
        if (norms.Length != vc) { baked.RecalculateNormals(); norms = baked.normals; }
        Vector2[] uvs = baked.uv;
        Vector4[] tans = baked.tangents;

        // 1) bone -> part, vertex -> group
        int[] boneToPart = new int[bones.Length];
        for (int i = 0; i < bones.Length; i++)
            boneToPart[i] = bones[i] != null ? PartOfBone(bones[i].name) : TORSO;

        int[] vg = new int[vc];
        Vector3 torsoSum = Vector3.zero;
        int torsoCount = 0;
        for (int v = 0; v < vc; v++)
        {
            int bi = Mathf.Clamp(DominantBone(bw[v]), 0, bones.Length - 1);
            vg[v] = boneToPart[bi];
            if (vg[v] == TORSO) { torsoSum += verts[v]; torsoCount++; }
        }

        if (splitTorso && torsoCount > 0)
        {
            Vector3 c = torsoSum / torsoCount;
            for (int v = 0; v < vc; v++)
            {
                if (vg[v] != TORSO) continue;
                int q = (verts[v].x > c.x ? 1 : 0) + (verts[v].y > c.y ? 2 : 0);
                if (q > 0) vg[v] = PART_COUNT + q - 1;
            }
        }
        int groups = PART_COUNT + 3;

        // 2) triangles -> group, per submesh
        int subCount = src.subMeshCount;
        var tl = new List<int>[groups, subCount];
        for (int s = 0; s < subCount; s++)
        {
            int[] t = src.GetTriangles(s);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                int a = t[i], b = t[i + 1], c = t[i + 2];
                int g = (vg[a] == vg[b] || vg[a] == vg[c]) ? vg[a] : (vg[b] == vg[c] ? vg[b] : vg[a]);
                if (tl[g, s] == null) tl[g, s] = new List<int>();
                tl[g, s].Add(a); tl[g, s].Add(b); tl[g, s].Add(c);
            }
        }

        Material[] gibMats = MakeGibMaterials(smr.sharedMaterials);
        Transform st = smr.transform;
        var colliders = new List<Collider>();

        // 3) build one mesh + rigidbody per group
        for (int g = 0; g < groups; g++)
        {
            bool any = false;
            for (int s = 0; s < subCount; s++) if (tl[g, s] != null) { any = true; break; }
            if (!any) continue;

            int[] remap = new int[vc];
            for (int i = 0; i < vc; i++) remap[i] = -1;

            var nv = new List<Vector3>();
            var nn = new List<Vector3>();
            var nu = new List<Vector2>();
            var nt = new List<Vector4>();
            var newTris = new List<int>[subCount];
            Vector3 pivot = Vector3.zero;

            for (int s = 0; s < subCount; s++)
            {
                newTris[s] = new List<int>();
                if (tl[g, s] == null) continue;
                foreach (int idx in tl[g, s])
                {
                    if (remap[idx] < 0)
                    {
                        remap[idx] = nv.Count;
                        nv.Add(verts[idx]);
                        nn.Add(norms[idx]);
                        if (uvs.Length == vc) nu.Add(uvs[idx]);
                        if (tans.Length == vc) nt.Add(tans[idx]);
                        pivot += verts[idx];
                    }
                    newTris[s].Add(remap[idx]);
                }
            }

            pivot /= nv.Count;
            for (int i = 0; i < nv.Count; i++) nv[i] -= pivot; // centre the chunk on its own pivot

            var m = new Mesh { name = "FatZombieGib" + g };
            if (nv.Count > 65535) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(nv);
            m.SetNormals(nn);
            if (nu.Count == nv.Count) m.SetUVs(0, nu);
            if (nt.Count == nv.Count) m.SetTangents(nt);
            m.subMeshCount = subCount;
            for (int s = 0; s < subCount; s++) m.SetTriangles(newTris[s], s);
            m.RecalculateBounds();

            var go = new GameObject("Gib_" + g);
            go.layer = gameObject.layer;
            int gl = LayerMask.NameToLayer(gibLayer);
            if (gl >= 0) go.layer = gl; // keeps chunks out of other scripts' raycasts (AI sight, bullets...)
            go.transform.SetPositionAndRotation(st.TransformPoint(pivot), st.rotation);
            go.transform.localScale = st.lossyScale;

            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = gibMats;

            var box = go.AddComponent<BoxCollider>();
            box.center = m.bounds.center;
            box.size = Vector3.Max(m.bounds.size * 0.85f, Vector3.one * 0.05f);
            colliders.Add(box);

            Vector3 sz = Vector3.Scale(m.bounds.size, st.lossyScale);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = Mathf.Clamp(sz.x * sz.y * sz.z * 120f, 0.5f, 15f);
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            var gb = go.AddComponent<GibBlood>();
            gb.lifetime = gibLifetime;

            BloodFX.CreateTrail(go.transform, 3f);
            gibs.Add(go);
        }

        // Chunks start overlapping each other; don't let them fight on spawn.
        for (int i = 0; i < colliders.Count; i++)
            for (int j = i + 1; j < colliders.Count; j++)
                Physics.IgnoreCollision(colliders[i], colliders[j]);

        Destroy(baked);
        return gibs;
    }

    void LaunchGibs(List<GameObject> gibs, Vector3 center)
    {
        foreach (var go in gibs)
        {
            var rb = go.GetComponent<Rigidbody>();
            rb.AddExplosionForce(explosionSpeed, center, explosionRadius, upwardsBias, ForceMode.VelocityChange);
            rb.AddForce(Random.insideUnitSphere * 2f, ForceMode.VelocityChange);
            rb.AddTorque(Random.onUnitSphere * spin, ForceMode.VelocityChange);
        }
    }

    // Chunk surfaces are open shells, so draw both sides (URP/HDRP Lit have _Cull).
    static Material[] MakeGibMaterials(Material[] src)
    {
        var res = new Material[src.Length];
        for (int i = 0; i < src.Length; i++)
        {
            var m = new Material(src[i]);
            if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            res[i] = m;
        }
        return res;
    }

    static int DominantBone(BoneWeight w)
    {
        int b = w.boneIndex0;
        float m = w.weight0;
        if (w.weight1 > m) { m = w.weight1; b = w.boneIndex1; }
        if (w.weight2 > m) { m = w.weight2; b = w.boneIndex2; }
        if (w.weight3 > m) { b = w.boneIndex3; }
        return b;
    }

    // FatZombie bones: Hips, Spine/1/2, Neck, Head, Left/Right Shoulder/Arm/ForeArm/Hand*, UpLeg/Leg/Foot/ToeBase.
    static int PartOfBone(string boneName)
    {
        string n = boneName.ToLowerInvariant();
        bool left = n.Contains("left");
        if (n.Contains("head") || n.Contains("neck")) return HEAD;
        if (n.Contains("forearm") || n.Contains("hand")) return left ? L_FOREARM : R_FOREARM;
        if (n.Contains("shoulder")) return TORSO;
        if (n.Contains("arm")) return left ? L_ARM : R_ARM;
        if (n.Contains("upleg")) return left ? L_THIGH : R_THIGH;
        if (n.Contains("leg") || n.Contains("foot") || n.Contains("toe")) return left ? L_SHIN : R_SHIN;
        if (n.Contains("hips")) return PELVIS;
        return TORSO;
    }
}
