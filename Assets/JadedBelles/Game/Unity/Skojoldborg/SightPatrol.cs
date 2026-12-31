using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// A library guard who can't be fought. Walks between where he stands and `travel` away. If he sees the player
    /// (in his cone, nothing in the way) the player goes back to the last checkpoint.
    /// </summary>
    public sealed class SightPatrol : MonoBehaviour
    {
        public Vector3 travel = new Vector3(8f, 0f, 0f);
        public float speed = 1.6f;
        public float range = 6f;
        [Range(10f, 180f)] public float angle = 70f;
        public float noticeSeconds = 0.35f;

        Vector3 from, to;
        float seen;
        bool back;
        Renderer body;

        void Start()
        {
            from = transform.position;
            to = from + travel;
            body = GetComponentInChildren<Renderer>();
            for (int i = -1; i <= 1; i += 2)   // the edges of what he can see
            {
                var edge = GameObject.CreatePrimitive(PrimitiveType.Cube);
                var c = edge.GetComponent<Collider>(); c.enabled = false; Destroy(c);
                var direction = Quaternion.Euler(0f, i * angle * 0.5f, 0f) * Vector3.forward;
                edge.transform.SetParent(transform, false);
                edge.transform.localPosition = direction * (range * 0.5f) + Vector3.down * 0.9f;
                edge.transform.localRotation = Quaternion.LookRotation(direction);
                edge.transform.localScale = new Vector3(0.05f, 0.02f, range);
                SkojoldborgSpawn.Paint(edge.GetComponent<Renderer>(), Color.yellow);
            }
        }

        void Update()
        {
            var engine = EngineBootstrap.Engine;
            if (engine == null || engine.UiBlocking || engine.Conversation.Active) return;

            var goal = back ? from : to;
            var way = goal - transform.position;
            if (way.sqrMagnitude < 0.04f) back = !back;
            else
            {
                transform.rotation = Quaternion.LookRotation(new Vector3(way.x, 0f, way.z));
                transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
            }

            var player = PlayerCombat3D.Instance;
            seen = player != null && !player.IsDead && Sees(player.transform) ? seen + Time.deltaTime : 0f;
            SkojoldborgSpawn.Paint(body, seen > 0f ? Color.red : new Color(0.3f, 0.3f, 0.35f));
            if (seen < noticeSeconds) return;
            seen = 0f;
            engine.ShowToast("Seen! Back to the last checkpoint.");
            player.ReturnToCheckpoint();
        }

        bool Sees(Transform player)
        {
            var eye = transform.position + Vector3.up * 0.6f;
            var chest = player.position + Vector3.up;
            var way = chest - eye;
            var flat = new Vector3(way.x, 0f, way.z);
            if (flat.magnitude > range || Vector3.Angle(transform.forward, flat) > angle * 0.5f) return false;
            foreach (var hit in Physics.RaycastAll(eye, way.normalized, way.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(player) && !hit.transform.IsChildOf(transform)) return false;
            return true;
        }
    }
}
