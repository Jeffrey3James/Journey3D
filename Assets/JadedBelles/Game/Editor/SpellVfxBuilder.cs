using System;
using System.Collections.Generic;
using System.IO;
using GameUnity;
using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>
    /// Tools > Game Engine > Build spell VFX (wave 1). Makes textures, materials (All In 1 VFX shader) and a prefab for each
    /// spell effect, and adds them to the VfxLibrary. Prefabs and library rows that already exist are left alone, so your
    /// tuning is safe; delete a prefab to have it rebuilt.
    /// </summary>
    public static partial class SpellVfxBuilder
    {
        const string Root = "Assets/JadedBelles/Art/SpellVfx";
        const string LibraryPath = "Assets/Resources/VfxLibrary.asset";

        static readonly Color Reach = new Color(0.25f, 0.8f, 1f);
        static readonly Color Bind = new Color(0.7f, 0.35f, 1f);
        static readonly Color Ward = new Color(1f, 0.75f, 0.25f);
        static readonly Color Forge = new Color(0.6f, 1f, 0.9f);
        static readonly Color Lightning = new Color(1f, 0.95f, 0.35f);
        static readonly Color Fire = new Color(1f, 0.4f, 0.08f);
        static readonly Color Ice = new Color(0.65f, 0.9f, 1f);

        static Shader shader;
        static bool toolkit;
        static Mesh quad;
        static List<VfxLibrary.Entry> entries;
        static int made;

        [MenuItem("Tools/Game Engine/Build spell VFX (wave 1)")]
        static void Build()
        {
            var library = Begin();
            if (library == null) return;
            BuildWave1();
            End(library, 1);
        }

        static VfxLibrary Begin()
        {
            VfxMenu.CreateLibrary();
            var library = AssetDatabase.LoadAssetAtPath<VfxLibrary>(LibraryPath);
            if (library == null) { Debug.LogError("[VFX] Could not load " + LibraryPath); return null; }
            entries = new List<VfxLibrary.Entry>(library.entries);
            made = 0;

            Folder(Root + "/Textures");
            Folder(Root + "/Materials");
            Folder(Root + "/Prefabs");
            shader = FindShader();
            quad = FlatQuad();
            return library;
        }

        static void BuildWave1()
        {
            var dot = Texture("dot", (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)), 1.6f));
            var ring = Texture("ring", (u, v) => Mathf.Clamp01(1f - Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 0.82f) / 0.12f));
            var star = Texture("star", (u, v) => Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v)) * Mathf.Clamp01(0.06f / (Mathf.Abs(u * v) + 0.02f) - 0.2f));
            var streak = Texture("streak", (u, v) => Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(v)), 2f));
            // A crescent opening backwards, so its bright edge faces +V: the way the caster looks.
            var arc = Texture("arc", (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                float band = Mathf.Clamp01((r - 0.5f) / 0.35f) * Mathf.Clamp01((0.98f - r) / 0.08f);
                float sweep = Mathf.Clamp01((v / Mathf.Max(0.001f, r) - 0.15f) / 0.5f);
                return band * sweep;
            });

            // ---- Aura Shot: gather, muzzle flash, glowing bolt, star burst
            Make("charge.ability.aura_shot", 1f, go => Gather(go, dot, Reach, 0.6f));
            Make("cast.ability.aura_shot", 1f, go => Burst(go, star, Reach, 1, 0.3f, 1.4f, 0f, 0.15f));
            Make("bolt.ability.aura_shot", 0f, go => { Orb(go, dot, Reach, 0.55f); Trail(go, streak, Reach, 0.3f, 0.18f); });
            Make("strike.ability.aura_shot", 0f, go => { Burst(go, star, Reach, 1, 0f, 1.8f, 0f, 0.2f); Burst(Child(go), dot, Reach, 18, 0.2f, 0.18f, 5f, 0.35f); });

            // ---- Aura Pulse: two rings racing out to the spell's 3 unit radius
            Make("charge.ability.aura_pulse", 1f, go => Gather(go, dot, Reach, 1.2f));
            Make("cast.ability.aura_pulse", 0.1f, go =>
            {
                Ring(go, ring, Reach, 6f, 0.35f, false, 0f);
                Ring(Child(go), ring, Color.white, 4.5f, 0.3f, false, 0.05f);
                Burst(Child(go), dot, Reach, 30, 0.3f, 0.2f, 8f, 0.3f);
            });
            Make("strike.ability.aura_pulse", 1f, go => Burst(go, dot, Reach, 10, 0.2f, 0.2f, 3f, 0.3f));

            // ---- Thread: a thin violet line shot at the target, and a loop around its feet while it is slowed
            Make("cast.ability.thread", 1f, go => Burst(go, dot, Bind, 8, 0.2f, 0.15f, 2f, 0.3f));
            Make("bolt.ability.thread", 0f, go => { Orb(go, dot, Bind, 0.2f); Trail(go, streak, Bind, 0.09f, 0.6f); });
            Make("strike.ability.thread", 0f, go => Ring(go, ring, Bind, 1.6f, 0.35f, true, 0f));
            Make("status.slowed", 0.1f, go => { Pulse(go, ring, Bind, 1.3f, 0.8f); Rise(Child(go), dot, Bind, 0.5f, 10f); });

            // ---- Iron Stance: a ring slamming inward, then a golden guard while braced
            Make("cast.ability.iron_stance", 0.1f, go => { Ring(go, ring, Ward, 3.5f, 0.3f, true, 0f); Burst(Child(go), star, Ward, 1, 0.5f, 1.6f, 0f, 0.25f); });
            Make("status.braced", 0.1f, go => { Pulse(go, ring, Ward, 1.8f, 0.6f); Rise(Child(go), dot, Ward, 0.7f, 18f); });

            // ---- Aura Blade: a slash in front, sparks where it lands
            Make("cast.ability.aura_blade", 1f, go => Slash(go, arc, Forge, 4f, 0.22f));
            Make("strike.ability.aura_blade", 0f, go => Burst(go, star, Forge, 5, 0.3f, 0.7f, 3f, 0.25f));

            // ---- Elements: a flash as the weapon takes it, then a loop on the weapon
            Make("cast.ability.spark_touch", 1f, go => Burst(go, star, Lightning, 8, 0.4f, 0.6f, 3f, 0.3f));
            Make("cast.ability.ember_edge", 1f, go => Burst(go, dot, Fire, 24, 0.4f, 0.25f, 3f, 0.4f));
            Make("cast.ability.chill_touch", 1f, go => Burst(go, star, Ice, 12, 0.5f, 0.35f, 2f, 0.5f));
            Make("imbue.lightning", 0f, go => Motes(go, star, Lightning, 0.3f, 25f, 0.15f, 0.3f, 0f, 0.25f));
            Make("imbue.fire", 0f, go => Motes(go, dot, Fire, 0.45f, 35f, 0.45f, 0.22f, -0.15f, 0.2f));
            Make("imbue.ice", 0f, go => Motes(go, star, Ice, 0.7f, 16f, 0.1f, 0.18f, 0.06f, 0.25f));

        }

        static void End(VfxLibrary library, int wave)
        {
            library.entries = entries.ToArray();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log("[VFX] Spell VFX wave " + wave + ": " + made + " new prefab(s) in " + Root + "/Prefabs, using shader " + shader.name + ".");
            if (!toolkit) Debug.LogWarning("[VFX] No All In 1 VFX shader found, so the materials use " + shader.name + " and will not glow. Import the toolkit, delete " + Root + "/Materials and Prefabs, and build again.");
        }

        // ------------------------------------------------------------------ assets

        static void Folder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            var parent = Path.GetDirectoryName(path).Replace('\\', '/');
            Folder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        static Shader FindShader()
        {
            string best = null;
            foreach (var info in ShaderUtil.GetAllShaderInfo())
            {
                if (info.name.IndexOf("AllIn1Vfx", StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (info.name.EndsWith("/AllIn1Vfx", StringComparison.OrdinalIgnoreCase)) { best = info.name; break; }
                if (best == null || info.name.Length < best.Length) best = info.name;
            }
            toolkit = best != null;
            return Shader.Find(best ?? "Sprites/Default");
        }

        // u and v run -1..1. White, with the shape in alpha.
        static Texture2D Texture(string name, Func<float, float, float> alpha)
        {
            string path = Root + "/Textures/" + name + ".png";
            var found = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (found != null) return found;

            const int size = 128;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha(x / (size - 1f) * 2f - 1f, y / (size - 1f) * 2f - 1f))));
            File.WriteAllBytes(path, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // solid: ordinary alpha blending with no glow, for dark things (mud, rust) that additive blending would hide.
        static Material Mat(Texture2D texture, Color color, bool solid = false)
        {
            string path = Root + "/Materials/" + texture.name + "_" + ColorUtility.ToHtmlStringRGB(color) + (solid ? "_solid" : "") + ".mat";
            var found = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (found != null) return found;

            var m = new Material(shader);
            m.mainTexture = texture;
            if (toolkit)
            {
                if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
                if (m.HasProperty("_Alpha")) m.SetFloat("_Alpha", 1f);
                if (!solid) m.EnableKeyword("GLOW_ON");
                if (m.HasProperty("_GlowColor")) m.SetColor("_GlowColor", color);
                if (m.HasProperty("_Glow")) m.SetFloat("_Glow", 1.5f);
                if (m.HasProperty("_SrcMode") && m.HasProperty("_DstMode"))
                {
                    m.SetFloat("_SrcMode", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    m.SetFloat("_DstMode", (float)(solid ? UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha : UnityEngine.Rendering.BlendMode.One));
                }
                else Debug.LogWarning("[VFX] Set the blend mode of " + path + " to " + (solid ? "Transparent" : "Additive") + " by hand.");
            }
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static Mesh FlatQuad()
        {
            string path = Root + "/Materials/FlatQuad.asset";
            var found = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (found != null) return found;

            var mesh = new Mesh { name = "FlatQuad" };
            mesh.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, -0.5f) };
            mesh.uv = new[] { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // height: where it sits above the character's feet.
        static void Make(string id, float height, Action<GameObject> build)
        {
            string path = Root + "/Prefabs/" + id + ".prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null)
            {
                var go = new GameObject(id);
                build(go);
                prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
                UnityEngine.Object.DestroyImmediate(go);
                made++;
            }
            if (!entries.Exists(e => e.id == id))
                entries.Add(new VfxLibrary.Entry { id = id, prefab = prefab, offset = new Vector3(0f, height, 0f), scale = 1f });
        }

        static GameObject Child(GameObject parent)
        {
            var go = new GameObject("part");
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        // ------------------------------------------------------------------ particle shapes

        static ParticleSystem Particles(GameObject go, Texture2D texture, Color color, bool loop, float life, float speed, float size)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = loop;
            main.duration = loop ? 1f : Mathf.Max(0.1f, life);
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = size;
            main.startColor = color;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.maxParticles = 200;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = Mat(texture, color);
            return ps;
        }

        static void Sphere(ParticleSystem ps, float radius)
        {
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;
        }

        static void Shrink(ParticleSystem ps)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        }

        static void Fade(ParticleSystem ps)
        {
            var colour = ps.colorOverLifetime;
            colour.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colour.color = g;
        }

        static void Burst(GameObject go, Texture2D texture, Color color, int count, float radius, float size, float speed, float life)
        {
            var ps = Particles(go, texture, color, false, life, speed, size);
            ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            if (radius > 0f) Sphere(ps, radius);
            Shrink(ps);
        }

        static void Motes(GameObject go, Texture2D texture, Color color, float life, float rate, float size, float radius, float gravity, float speed)
        {
            var ps = Particles(go, texture, color, true, life, speed, size);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            Sphere(ps, radius);
            Shrink(ps);
        }

        // Motes drawn in to the caster during a wind-up.
        static void Gather(GameObject go, Texture2D texture, Color color, float radius)
        {
            var ps = Particles(go, texture, color, true, 0.25f, -radius / 0.25f, 0.14f);
            var emission = ps.emission;
            emission.rateOverTime = 50f;
            Sphere(ps, radius);
        }

        static void Orb(GameObject go, Texture2D texture, Color color, float size)
        {
            var ps = Particles(go, texture, color, true, 0.12f, 0f, size);
            var emission = ps.emission;
            emission.rateOverTime = 60f;
        }

        static void Rise(GameObject go, Texture2D texture, Color color, float radius, float rate)
        {
            var ps = Particles(go, texture, color, true, 0.8f, 0f, 0.12f);
            var main = ps.main;
            main.gravityModifier = -0.15f;
            var emission = ps.emission;
            emission.rateOverTime = rate;
            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius;
            shape.rotation = new Vector3(90f, 0f, 0f);
            Fade(ps);
        }

        static void Flat(ParticleSystem ps)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = quad;
            renderer.alignment = ParticleSystemRenderSpace.Local;
        }

        static void Ring(GameObject go, Texture2D texture, Color color, float diameter, float life, bool inward, float delay)
        {
            var ps = Particles(go, texture, color, false, life, 0f, diameter);
            var main = ps.main;
            main.startDelay = delay;
            ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)1) });
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, inward ? AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f) : AnimationCurve.EaseInOut(0f, 0.1f, 1f, 1f));
            Fade(ps);
            Flat(ps);
        }

        static void Pulse(GameObject go, Texture2D texture, Color color, float diameter, float life)
        {
            var ps = Particles(go, texture, color, true, life, 0f, diameter);
            var emission = ps.emission;
            emission.rateOverTime = 2f / life;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.5f));
            Fade(ps);
            Flat(ps);
        }

        static void Slash(GameObject go, Texture2D texture, Color color, float diameter, float life)
        {
            var ps = Particles(go, texture, color, false, life, 0f, diameter);
            ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)1) });
            var main = ps.main;
            main.startRotation3D = true;
            main.startRotationY = -50f * Mathf.Deg2Rad;
            var spin = ps.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = 0f;
            spin.y = 100f * Mathf.Deg2Rad / life;   // sweeps from one side of the aim to the other
            spin.z = 0f;
            Fade(ps);
            Flat(ps);
        }

        static void Trail(GameObject go, Texture2D texture, Color color, float width, float seconds)
        {
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Mat(texture, color);
            trail.time = seconds;
            trail.widthMultiplier = width;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            trail.minVertexDistance = 0.05f;
        }
    }
}
