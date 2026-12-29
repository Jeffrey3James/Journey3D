using UnityEngine;

namespace GameUnity
{
    /// <summary>The hub portal: red and dead until its flag is set, then blue, and it carries the player to Target.</summary>
    public sealed class CastlePortal : MonoBehaviour
    {
        public string flag = "";
        public Transform target;
        public float radius = 1.8f;

        void Update()
        {
            var e = EngineBootstrap.Engine;
            bool open = e != null && e.Facts.HasFlag(flag);
            Paint(open ? new Color(0.15f, 0.45f, 1f) : new Color(0.85f, 0.1f, 0.05f));
            if (!open || target == null) return;

            foreach (var p in FindObjectsByType<PlayerCombat3D>(FindObjectsSortMode.None))
            {
                var d = p.transform.position - transform.position;
                d.y = 0f;
                if (p.IsDead || d.magnitude > radius) continue;
                var body = p.GetComponent<PlayerController3D>();
                if (body != null) body.Warp(target.position);
            }
        }

        void Paint(Color color)
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
        }
    }
}
