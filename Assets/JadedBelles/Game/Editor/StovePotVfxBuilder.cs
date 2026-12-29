using System.IO;
using GameUnity;
using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>
    /// JadedBelles > VFX > Build Stove Pot. Writes the prefab (overwritten each time) and its All In 1 materials
    /// (only created when missing, so your material tweaks survive). With a stove selected, it also adds the prefab to it.
    /// </summary>
    public static class StovePotVfxBuilder
    {
        const string Folder = "Assets/JadedBelles/VFX";
        const string PrefabPath = Folder + "/StovePotVfx.prefab";

        [MenuItem("JadedBelles/VFX/Build Stove Pot")]
        static void Build()
        {
            var shader = FindShader();
            if (shader == null)
            {
                Debug.LogError("All In 1 VFX shader 'AllIn1Vfx' not found. Import the asset (and ImportUrpPackage) first.");
                return;
            }
            var selected = Selection.activeGameObject;
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();

            var texture = SoftCircle();
            var fire = Mat("PotFire", shader, texture);
            var soft = Mat("PotSoft", shader, texture);

            var root = new GameObject("StovePotVfx");
            var vfx = root.AddComponent<StovePotVfx>();
            //                        name      material  height  color                               rate life  speed size  radius
            vfx.flame = System(root, "Flame",   fire, 0.00f, new Color(1f, 0.55f, 0.1f, 0.9f),   30, 0.45f, 0.5f,  0.18f, 0.18f);
            vfx.steam = System(root, "Steam",   soft, 0.45f, new Color(1f, 1f, 1f, 0.3f),         8, 1.8f,  0.4f,  0.30f, 0.12f);
            vfx.bubbles = System(root, "Bubbles", soft, 0.40f, new Color(0.8f, 0.9f, 1f, 0.8f),  14, 0.35f, 0.08f, 0.06f, 0.16f);
            vfx.ready = System(root, "Ready",   fire, 0.55f, new Color(1f, 0.9f, 0.4f, 1f),       6, 0.9f,  0.35f, 0.07f, 0.25f);
            vfx.smoke = System(root, "Smoke",   soft, 0.50f, new Color(0.12f, 0.1f, 0.09f, 0.7f), 12, 2.2f, 0.55f, 0.35f, 0.14f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();

            var stove = selected != null ? selected.GetComponent<InteractableAuthoring>() : null;
            if (stove != null && stove.GetComponentInChildren<StovePotVfx>() == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, stove.transform);
                Undo.RegisterCreatedObjectUndo(instance, "Add pot VFX");
                Debug.Log("Pot VFX added to " + stove.name + ". Move it so the flame sits under the pot, then save the scene.", instance);
            }
            else Debug.Log("Built " + PrefabPath + ". Select a stove and run this again to add it.", prefab);
        }

        static Shader FindShader()
        {
            foreach (var guid in AssetDatabase.FindAssets("AllIn1Vfx t:Shader"))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path) == "AllIn1Vfx") return AssetDatabase.LoadAssetAtPath<Shader>(path);
            }
            return null;
        }

        static Material Mat(string name, Shader shader, Texture2D texture)
        {
            string path = Folder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(shader);
            material.SetTexture("_MainTex", texture);
            material.SetColor("_Color", Color.white);
            material.SetFloat("_Alpha", 1f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        static Texture2D SoftCircle()
        {
            string path = Folder + "/SoftCircle.png";
            if (!File.Exists(path))
            {
                const int size = 64;
                var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), Vector2.one * size * 0.5f) / (size * 0.5f);
                        float a = Mathf.Clamp01(1f - d);
                        t.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                    }
                File.WriteAllBytes(path, t.EncodeToPNG());
                Object.DestroyImmediate(t);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static ParticleSystem System(GameObject root, string name, Material material, float height, Color color,
                                     float rate, float life, float speed, float size, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            var ps = go.AddComponent<ParticleSystem>();

            var main = ps.main;
            main.playOnAwake = false;
            main.startLifetime = life;
            main.startSpeed = speed;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.2f);
            main.startColor = color;
            main.maxParticles = 40;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;

            var emission = ps.emission;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 6f;
            shape.radius = radius;
            shape.rotation = new Vector3(-90f, 0f, 0f);   // point the cone up

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return ps;
        }
    }
}
