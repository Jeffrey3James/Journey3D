using UnityEngine;

namespace JadedBelles.Trail
{
    /// <summary>
    /// Shows a TrailEmitter's trail as a line that fades from the oldest end to the newest. Add it next to the emitter
    /// (it adds the LineRenderer itself). Leave it off for a trail the player should not see.
    /// </summary>
    [RequireComponent(typeof(TrailEmitter), typeof(LineRenderer))]
    public class TrailView : MonoBehaviour
    {
        [SerializeField] Color color = new Color(1f, 0.85f, 0.2f, 1f);
        [SerializeField] float width = 0.15f;
        [Tooltip("Leave empty to use the built-in sprite shader.")]
        [SerializeField] Material material;

        TrailEmitter emitter;
        LineRenderer line;
        Vector3[] buffer;
        Gradient gradient;
        GradientColorKey[] colorKeys;
        GradientAlphaKey[] alphaKeys;

        void Awake()
        {
            emitter = GetComponent<TrailEmitter>();
            line = GetComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.startWidth = width;
            line.endWidth = width;
            if (material != null) line.material = material;
            else
            {
                Shader shader = Shader.Find("Sprites/Default");
                if (shader != null) line.material = new Material(shader);
            }
            gradient = new Gradient();
            colorKeys = new GradientColorKey[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) };
            alphaKeys = new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) };
        }

        void LateUpdate()
        {
            TrailPath path = emitter.Path;
            if (path == null || path.Count < 2) { line.positionCount = 0; return; }

            int n = path.Count;
            if (buffer == null || buffer.Length < n) buffer = new Vector3[path.Capacity];
            for (int i = 0; i < n; i++)
            {
                TrailPoint p = path[i];
                buffer[i] = new Vector3(p.X, p.Y, p.Z);
            }
            line.positionCount = n;
            line.SetPositions(buffer);

            // strength rises evenly from the oldest point to the newest, so two alpha keys draw the fade exactly
            float now = Time.time;
            alphaKeys[0] = new GradientAlphaKey(color.a * path.Strength(0, now), 0f);
            alphaKeys[1] = new GradientAlphaKey(color.a * path.Strength(n - 1, now), 1f);
            gradient.SetKeys(colorKeys, alphaKeys);
            line.colorGradient = gradient;
        }
    }
}
