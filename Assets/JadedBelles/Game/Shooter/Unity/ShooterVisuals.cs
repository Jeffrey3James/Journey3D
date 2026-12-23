using UnityEngine;

namespace GameUnity.Shooter
{
    /// <summary>Greybox shapes for arrows, boomerangs and the first-person hands. Swap in prefabs on ShooterController.</summary>
    public static class ShooterVisuals
    {
        public static readonly Color Wood = new Color(0.45f, 0.3f, 0.16f);
        public static readonly Color Steel = new Color(0.78f, 0.8f, 0.85f);
        public static readonly Color Feather = new Color(0.9f, 0.25f, 0.2f);

        /// <summary>Points along +Z, with the tip at the origin so a stuck arrow shows its shaft.</summary>
        public static GameObject Arrow()
        {
            var root = new GameObject("Arrow");
            Part(root.transform, new Vector3(0f, 0f, -0.3f), new Vector3(0.025f, 0.025f, 0.7f), Wood);
            Part(root.transform, new Vector3(0f, 0f, 0.03f), new Vector3(0.05f, 0.05f, 0.08f), Steel);
            Part(root.transform, new Vector3(0f, 0f, -0.6f), new Vector3(0.1f, 0.01f, 0.12f), Feather);
            return root;
        }

        /// <summary>Lies flat so it can spin around Y.</summary>
        public static GameObject Boomerang()
        {
            var root = new GameObject("Boomerang");
            Part(root.transform, new Vector3(0f, 0f, 0.18f), new Vector3(0.1f, 0.03f, 0.45f), Wood);
            Part(root.transform, new Vector3(0.18f, 0f, 0f), new Vector3(0.45f, 0.03f, 0.1f), Wood);
            return root;
        }

        public static GameObject Part(Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var col = go.GetComponent<Collider>();
            col.enabled = false;                 // Destroy waits for the end of the frame; a cast this frame must not hit it
            Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;

            var r = go.GetComponent<Renderer>();
            var m = r.sharedMaterial;
            string prop = m != null && m.HasProperty("_BaseColor") ? "_BaseColor" : "_Color";
            var block = new MaterialPropertyBlock();
            block.SetColor(prop, color);
            r.SetPropertyBlock(block);
            return go;
        }
    }
}
