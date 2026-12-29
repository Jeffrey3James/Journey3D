using System.Collections.Generic;
using Game.Vfx;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// The Unity side of the VfxSystem: pools particle objects, keeps anchored effects on their targets, ticks the system.
    /// Creates itself when the game starts and survives scene loads, so no scene needs it placed.
    /// Call it through Vfx.Play / Vfx.Attach.
    /// </summary>
    [DefaultExecutionOrder(500)]   // after characters have moved
    public sealed class VfxDirector : MonoBehaviour, IVfxBackend
    {
        public static VfxDirector Instance { get; private set; }
        public VfxSystem Effects { get; private set; }

        sealed class Shown
        {
            public GameObject Go;
            public ParticleSystem[] Particles;
            public TrailRenderer[] Trails;
            public LineRenderer Line;
            public Vector3 LineFrom, LineTo;
            public object PoolKey;
            public Transform Anchor;
            public int AnchorKey;
            public Vector3 Offset;
            public float Fade;   // counts down once released, when the particles are slow to die
        }

        VfxLibrary library;
        Material particleMaterial;
        readonly Dictionary<int, Shown> live = new Dictionary<int, Shown>();
        readonly List<Shown> fading = new List<Shown>();
        readonly Dictionary<object, Stack<Shown>> pool = new Dictionary<object, Stack<Shown>>();
        readonly Dictionary<int, Transform> anchors = new Dictionary<int, Transform>();
        readonly Dictionary<Transform, int> anchorKeys = new Dictionary<Transform, int>();
        readonly List<int> lost = new List<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { EnsureExists(); }

        public static VfxDirector EnsureExists()
        {
            if (Instance == null && Application.isPlaying)
            {
                var go = new GameObject("VfxDirector");
                DontDestroyOnLoad(go);
                go.AddComponent<VfxDirector>();
                go.AddComponent<VfxCombatHooks>();
            }
            return Instance;
        }

        void Awake()
        {
            Instance = this;
            library = Resources.Load<VfxLibrary>("VfxLibrary");
            Effects = new VfxSystem(this);
            Effects.Missing += id => Debug.LogWarning("[VFX] No effect registered for '" + id + "'.");
            VfxCatalog.RegisterDefaults(Effects);
        }

        void OnDestroy()
        {
            if (particleMaterial != null) Destroy(particleMaterial);
            if (Instance == this) Instance = null;
        }

        /// <summary>Is there a prefab in the library for this id?</summary>
        public bool HasArt(string id)
        {
            VfxLibrary.Entry entry;
            return library != null && library.TryGet(id, out entry);
        }

        /// <summary>The number an anchored request uses to say what it is stuck to.</summary>
        public int Track(Transform t)
        {
            if (t == null) return 0;
            int key;
            if (!anchorKeys.TryGetValue(t, out key)) anchorKeys[t] = key = anchorKeys.Count + 1;
            anchors[key] = t;
            return key;
        }

        // ------------------------------------------------------------------ IVfxBackend

        public bool Spawn(int instance, VfxDef def, VfxRequest r)
        {
            VfxLibrary.Entry entry = default(VfxLibrary.Entry);
            bool custom = library != null && library.TryGet(r.Id, out entry);
            object key = custom ? (object)entry.prefab : r.Id;

            var s = Take(key);
            if (s == null)
            {
                var go = custom ? Instantiate(entry.prefab) : BuildBuiltIn(r.Id, def.Loops);
                go.transform.SetParent(transform, false);
                s = new Shown { Go = go, Line = go.GetComponent<LineRenderer>(), PoolKey = key, Particles = go.GetComponentsInChildren<ParticleSystem>(true), Trails = go.GetComponentsInChildren<TrailRenderer>(true) };
                // The pool decides when an effect goes: a prefab set to destroy or disable itself would not come back.
                foreach (var p in s.Particles) { var main = p.main; main.stopAction = ParticleSystemStopAction.None; }
            }

            s.Offset = custom ? entry.offset : BuiltInOffset(r.Id);
            s.AnchorKey = r.Anchor;
            s.Anchor = null;
            if (r.Anchor != 0) anchors.TryGetValue(r.Anchor, out s.Anchor);

            float scale = r.Scale * (custom && entry.scale > 0f ? entry.scale : 1f);
            var baseScale = custom ? entry.prefab.transform.localScale : Vector3.one;
            s.Go.transform.localScale = baseScale * scale;
            s.Go.transform.rotation = custom ? entry.prefab.transform.rotation : Quaternion.identity;
            Place(s, ToVector(r.Position), ToVector(r.Direction));

            s.Go.SetActive(true);
            foreach (var t in s.Trails) t.Clear();   // or a reused trail streaks from where it was last
            foreach (var p in s.Particles) { p.Clear(false); p.Play(false); }
            live[instance] = s;
            return true;
        }

        public void Move(int instance, VfxPoint position, VfxPoint direction)
        {
            Shown s;
            if (live.TryGetValue(instance, out s) && s.Go != null) Place(s, ToVector(position), ToVector(direction));
        }

        public void Release(int instance, bool immediate)
        {
            Shown s;
            if (!live.TryGetValue(instance, out s)) return;
            live.Remove(instance);
            if (s.Go == null) return;   // the scene destroyed it
            s.Anchor = null;
            if (immediate || s.Particles.Length == 0) { Park(s); return; }
            foreach (var p in s.Particles) p.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            s.Fade = 3f;
            fading.Add(s);
        }

        // ------------------------------------------------------------------

        void LateUpdate()
        {
            Effects.Tick(Time.deltaTime);

            foreach (var pair in live)
            {
                var s = pair.Value;
                if (s.Line != null && s.Go != null) Crackle(s);
                if (s.AnchorKey == 0 || s.Go == null) continue;
                if (s.Anchor == null) { lost.Add(pair.Key); continue; }
                // A character that was switched off (dead and pooled) keeps its last spot.
                if (s.Anchor.gameObject.activeInHierarchy) s.Go.transform.position = s.Anchor.position + s.Offset;
            }
            for (int i = 0; i < lost.Count; i++) Effects.Stop(new VfxHandle(lost[i]));
            lost.Clear();

            for (int i = fading.Count - 1; i >= 0; i--)
            {
                var s = fading[i];
                s.Fade -= Time.deltaTime;
                if (s.Go != null && s.Fade > 0f && AnyAlive(s)) continue;
                fading.RemoveAt(i);
                if (s.Go != null) Park(s);
            }
        }

        static bool AnyAlive(Shown s)
        {
            foreach (var p in s.Particles) if (p.IsAlive(false)) return true;
            foreach (var t in s.Trails) if (t.positionCount > 1) return true;
            return false;
        }

        Shown Take(object key)
        {
            Stack<Shown> stack;
            if (!pool.TryGetValue(key, out stack)) return null;
            while (stack.Count > 0)
            {
                var s = stack.Pop();
                if (s.Go != null) return s;
            }
            return null;
        }

        void Park(Shown s)
        {
            s.Go.SetActive(false);
            Stack<Shown> stack;
            if (!pool.TryGetValue(s.PoolKey, out stack)) pool[s.PoolKey] = stack = new Stack<Shown>();
            stack.Push(s);
        }

        static void Place(Shown s, Vector3 position, Vector3 direction)
        {
            s.Go.transform.position = position + s.Offset;
            if (s.Line != null)
            {
                // A line runs from the position along the whole direction, length included.
                s.LineFrom = position + s.Offset;
                s.LineTo = s.LineFrom + direction;
                Crackle(s);
            }
            if (direction.sqrMagnitude > 0.0001f) s.Go.transform.rotation = Quaternion.LookRotation(direction);
        }

        // A fresh zigzag every frame, pinned at both ends.
        static void Crackle(Shown s)
        {
            int n = s.Line.positionCount;
            for (int i = 0; i < n; i++)
            {
                var at = Vector3.Lerp(s.LineFrom, s.LineTo, n > 1 ? i / (n - 1f) : 0f);
                if (i > 0 && i < n - 1) at += Random.insideUnitSphere * 0.3f;
                s.Line.SetPosition(i, at);
            }
        }

        static Vector3 ToVector(VfxPoint p) { return new Vector3(p.X, p.Y, p.Z); }

        // ------------------------------------------------------------------ built-in looks (until the library says otherwise)

        static Vector3 BuiltInOffset(string id)
        {
            if (id.StartsWith(VfxIds.Status)) return new Vector3(0f, 1.8f, 0f);
            if (id.StartsWith(VfxIds.Fire) || id.StartsWith(VfxIds.Smoke) || id.StartsWith(VfxIds.Dust)) return new Vector3(0f, 0.1f, 0f);
            if (id.StartsWith(VfxIds.Projectile) || id.StartsWith(VfxIds.Impact) || id.StartsWith(VfxIds.Bolt)
                || id.StartsWith(VfxIds.Strike) || id.StartsWith(VfxIds.Imbue)
                || id.StartsWith(VfxIds.Link)
                || id.StartsWith(VfxIds.Zone)) return Vector3.zero;
            return new Vector3(0f, 1f, 0f);
        }

        static Color BuiltInColor(string id)
        {
            if (id.Contains("fire") || id.Contains("ember") || id.Contains("flame") || id.StartsWith("explosion")) return new Color(1f, 0.45f, 0.1f);
            if (id.Contains("chill") || id.Contains("frost")) return new Color(0.5f, 0.8f, 1f);
            if (id.Contains("stilled")) return new Color(0.75f, 0.6f, 1f);
            if (id.StartsWith("heal")) return new Color(0.3f, 1f, 0.4f);
            if (id.StartsWith("hit")) return new Color(1f, 0.25f, 0.2f);
            if (id.StartsWith("levelup") || id.StartsWith("pickup") || id.StartsWith("spark")) return new Color(1f, 0.85f, 0.3f);
            if (id.StartsWith("smoke") || id.StartsWith("dust") || id.StartsWith("death")) return new Color(0.6f, 0.55f, 0.5f, 0.8f);
            if (id.StartsWith("status")) return new Color(0.9f, 0.9f, 0.9f);
            return new Color(0.4f, 0.75f, 1f);
        }

        GameObject BuildBuiltIn(string id, bool loops)
        {
            var go = new GameObject("vfx " + id);
            go.SetActive(false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            bool rises = id.StartsWith("fire") || id.StartsWith("smoke") || id.StartsWith("heal") || id.StartsWith("levelup");

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = loops;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.startSpeed = rises ? 0.4f : loops ? 0.3f : 3f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
            main.startColor = BuiltInColor(id);
            main.gravityModifier = rises ? -0.3f : loops ? 0f : 0.5f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 100;

            var emission = ps.emission;
            emission.rateOverTime = loops ? 25f : 0f;
            if (!loops) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)(id.StartsWith("levelup") || id.StartsWith("explosion") ? 40 : 14)) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = id.StartsWith("projectile") ? 0.05f : 0.25f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            if (particleMaterial == null) particleMaterial = new Material(Shader.Find("Sprites/Default"));   // in every build, in URP too
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = particleMaterial;
            return go;
        }
    }
}
