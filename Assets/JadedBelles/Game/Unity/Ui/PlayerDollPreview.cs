using UnityEngine;

namespace GameUnity.Ui
{
    /// <summary>
    /// The character in the middle of the equipment screen: a copy of the player's model, with every script and collider
    /// removed, standing far from the level and filmed by its own camera into a RenderTexture.
    /// Create it when the screen opens and Dispose it when the screen closes.
    /// </summary>
    public sealed class PlayerDollPreview
    {
        static readonly Vector3 Booth = new Vector3(5000f, -5000f, 5000f);
        const float Fov = 30f;

        public RenderTexture Texture { get; private set; }

        readonly Transform source;
        GameObject stage, copy;
        Camera camera;
        float yaw;

        /// <summary>Null when there is no player in the scene.</summary>
        public static PlayerDollPreview Create()
        {
            var model = FindModel();
            return model == null ? null : new PlayerDollPreview(model);
        }

        static Transform FindModel()
        {
            var three = PlayerCombat3D.Instance;
            if (three != null && three.isActiveAndEnabled)
            {
                var controller = three.GetComponent<PlayerController3D>();
                return controller.modelRoot != null ? controller.modelRoot : three.transform;
            }
            var two = PlayerCombat.Instance;
            return two != null && two.isActiveAndEnabled ? two.transform : null;
        }

        PlayerDollPreview(Transform model)
        {
            source = model;
            Texture = new RenderTexture(440, 800, 24) { name = "PlayerDoll", antiAliasing = 4 };

            stage = new GameObject("PlayerDollPreview");
            stage.transform.position = Booth;

            camera = new GameObject("DollCamera").AddComponent<Camera>();
            camera.transform.SetParent(stage.transform, false);
            camera.targetTexture = Texture;
            camera.fieldOfView = Fov;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(14, 18, 20, 255);

            // Short range, so they light the doll and nothing in the level.
            AddLight(new Vector3(1.5f, 2.2f, 2.5f), new Color(1f, 0.93f, 0.82f), 3f);
            AddLight(new Vector3(-2f, 1.5f, -1f), new Color(0.6f, 0.7f, 1f), 2f);

            Rebuild();
        }

        void AddLight(Vector3 at, Color color, float intensity)
        {
            var light = new GameObject("DollLight").AddComponent<Light>();
            light.transform.SetParent(stage.transform, false);
            light.transform.localPosition = at;
            light.type = LightType.Point;
            light.range = 8f;
            light.color = color;
            light.intensity = intensity;
        }

        /// <summary>Spins the doll, in degrees.</summary>
        public void Turn(float degrees)
        {
            yaw += degrees;
            if (copy != null) copy.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>Copies the player's model again, for when what they hold has changed.</summary>
        public void Rebuild()
        {
            if (stage == null || source == null) return;
            if (copy != null) Object.Destroy(copy);

            // Cloned under an inactive parent, so none of the player's scripts wake up before they are removed.
            var holder = new GameObject("DollHolder");
            holder.SetActive(false);
            holder.transform.SetParent(stage.transform, false);
            copy = Object.Instantiate(source.gameObject, holder.transform);
            Strip(copy);

            copy.transform.SetParent(stage.transform, false);
            copy.transform.localPosition = Vector3.zero;
            copy.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            copy.transform.localScale = source.lossyScale;
            Object.Destroy(holder);
            copy.SetActive(true);

            foreach (var animator in copy.GetComponentsInChildren<Animator>())
            {
                animator.applyRootMotion = false;
                animator.updateMode = AnimatorUpdateMode.UnscaledTime;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (animator.runtimeAnimatorController == null) continue;
                foreach (var p in animator.parameters)
                    if (p.name == "Grounded" && p.type == AnimatorControllerParameterType.Bool) animator.SetBool(p.nameHash, true);
                animator.Update(0f);
            }
            Frame();
        }

        // Points the camera at the front of the model, far enough back to fit all of it.
        void Frame()
        {
            var bounds = new Bounds(Booth + Vector3.up, Vector3.one);
            bool any = false;
            foreach (var r in copy.GetComponentsInChildren<Renderer>())
            {
                if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer) && !(r is SpriteRenderer)) continue;
                if (!r.enabled) continue;
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }

            float tan = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            float aspect = (float)Texture.width / Texture.height;
            float half = Mathf.Max(bounds.extents.y, bounds.extents.x / aspect, 0.5f);
            float distance = half * 1.15f / tan + bounds.extents.z;

            // A 3D model faces +Z, a 2D sprite is seen from -Z.
            float side = copy.GetComponentInChildren<SpriteRenderer>() != null && copy.GetComponentInChildren<MeshRenderer>() == null
                         && copy.GetComponentInChildren<SkinnedMeshRenderer>() == null ? -1f : 1f;
            var target = new Vector3(Booth.x, bounds.center.y, Booth.z);
            camera.transform.position = target + Vector3.forward * side * distance;
            camera.transform.rotation = Quaternion.LookRotation(Vector3.back * side);
            camera.farClipPlane = distance + 10f;
        }

        static void Strip(GameObject root)
        {
            // Scripts first. One that another script [RequireComponent]s has to wait for that one to go, hence the passes.
            bool removed = true;
            while (removed)
            {
                removed = false;
                foreach (var script in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (script == null || IsRequired(script)) continue;
                    Object.DestroyImmediate(script);
                    removed = true;
                }
            }
            Remove<Camera>(root);
            Remove<AudioListener>(root);
            Remove<AudioSource>(root);
            Remove<Light>(root);
            Remove<Joint>(root);
            Remove<Collider>(root);
            Remove<Rigidbody>(root);
            foreach (var canvas in root.GetComponentsInChildren<Canvas>(true)) canvas.enabled = false;
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.tag = "Untagged";
        }

        static bool IsRequired(Component component)
        {
            var type = component.GetType();
            foreach (var other in component.GetComponents<MonoBehaviour>())
            {
                if (other == null || other == component) continue;
                foreach (RequireComponent need in other.GetType().GetCustomAttributes(typeof(RequireComponent), true))
                    if (Matches(need.m_Type0, type) || Matches(need.m_Type1, type) || Matches(need.m_Type2, type)) return true;
            }
            return false;
        }

        static bool Matches(System.Type needed, System.Type type) { return needed != null && needed.IsAssignableFrom(type); }

        static void Remove<T>(GameObject root) where T : Component
        {
            foreach (var c in root.GetComponentsInChildren<T>(true)) Object.DestroyImmediate(c);
        }

        public void Dispose()
        {
            if (camera != null) camera.targetTexture = null;
            if (stage != null) Object.Destroy(stage);
            stage = null;
            if (Texture != null) { Texture.Release(); Object.Destroy(Texture); Texture = null; }
        }
    }
}
