using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameUnity
{
    /// <summary>
    /// Shows a hero as a tinted silhouette wherever something is in front of them. Added by code, so no scene setup.
    /// It draws extra copies of the meshes and adds no objects under the model, so armor, weapons and hit flashes
    /// that walk the model's renderers never see them.
    /// </summary>
    [DefaultExecutionOrder(200)]   // after the camera and the animation
    public sealed class SeeThroughWalls : MonoBehaviour
    {
        public Color color = new Color(0.3f, 0.75f, 1f, 0.55f);
        public Transform model;                 // defaults to this object
        const float RescanSeconds = 0.5f;       // picks up swapped armor, weapons and beast forms

        Material mask, silhouette;
        Renderer[] found = new Renderer[0];
        readonly Dictionary<SkinnedMeshRenderer, Mesh> baked = new Dictionary<SkinnedMeshRenderer, Mesh>();
        float rescanAt;

        void Start()
        {
            var maskShader = Resources.Load<Shader>("SeeThrough/SeeThroughMask");
            var silhouetteShader = Resources.Load<Shader>("SeeThrough/SeeThroughSilhouette");
            if (maskShader == null || silhouetteShader == null) { enabled = false; return; }
            mask = new Material(maskShader);
            silhouette = new Material(silhouetteShader);
            silhouette.SetColor("_SilhouetteColor", color);
        }

        void LateUpdate()
        {
            var engine = EngineBootstrap.Engine;
            if (engine != null && engine.CutsceneActive) return;
            var cam = Camera.main;
            if (cam == null) return;
            if (!Hidden(cam)) return;   // in plain view: draw nothing, so no tint can ring the hero

            if (Time.unscaledTime >= rescanAt)
            {
                rescanAt = Time.unscaledTime + RescanSeconds;
                found = (model != null ? model : transform).GetComponentsInChildren<Renderer>();
            }

            foreach (var r in found)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy || r.forceRenderingOff) continue;
                if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
                var mat = r.sharedMaterial;
                if (mat == null || mat.renderQueue >= (int)RenderQueue.Transparent) continue;   // effects, text

                var skin = r as SkinnedMeshRenderer;
                if (skin != null)
                {
                    if (skin.sharedMesh == null) continue;
                    Mesh pose;
                    if (!baked.TryGetValue(skin, out pose)) baked[skin] = pose = new Mesh();
                    skin.BakeMesh(pose, true);
                    pose.RecalculateBounds();
                    Draw(pose, Matrix4x4.TRS(skin.transform.position, skin.transform.rotation, Vector3.one), r.gameObject.layer, cam);
                }
                else if (r is MeshRenderer)
                {
                    var filter = r.GetComponent<MeshFilter>();
                    if (filter != null && filter.sharedMesh != null)
                        Draw(filter.sharedMesh, r.localToWorldMatrix, r.gameObject.layer, cam);
                }
            }
        }

        static readonly float[] CheckHeights = { 0.3f, 0.6f, 0.95f };
        readonly RaycastHit[] hits = new RaycastHit[16];

        /// <summary>Is there something solid between the camera and the hero's legs, chest or head?</summary>
        bool Hidden(Camera cam)
        {
            var body = GetComponent<CharacterController>();
            float height = body != null ? body.height : 1.8f;
            var from = cam.transform.position;
            foreach (var h in CheckHeights)
            {
                var to = transform.position + Vector3.up * (height * h) - from;
                int count = Physics.RaycastNonAlloc(from, to.normalized, hits, to.magnitude, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    var c = hits[i].collider;
                    if (c is CharacterController || c.transform.IsChildOf(transform)) continue;   // people don't count as walls
                    return true;
                }
            }
            return false;
        }

        void Draw(Mesh mesh, Matrix4x4 matrix, int layer, Camera cam)
        {
            for (int i = 0; i < mesh.subMeshCount; i++)
            {
                Graphics.DrawMesh(mesh, matrix, mask, layer, cam, i, null, false, false);
                Graphics.DrawMesh(mesh, matrix, silhouette, layer, cam, i, null, false, false);
            }
        }

        void OnDestroy()
        {
            foreach (var pose in baked.Values) Destroy(pose);
            if (mask != null) Destroy(mask);
            if (silhouette != null) Destroy(silhouette);
        }
    }
}
