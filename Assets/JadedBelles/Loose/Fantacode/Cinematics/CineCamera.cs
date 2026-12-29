using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The cutscene's own camera: cuts, slow moves, shake, and letterbox bars. It renders above the graph's cameras
/// (depth 50), and the bars sit under the dialogue canvas.
/// </summary>
public sealed class CineCamera
{
    readonly Camera cam;
    readonly GameObject bars;
    Vector3 fromPos, toPos, fromLook, toLook;
    float fromFov, toFov, time, duration = 1f, shake;

    public CineCamera()
    {
        var go = new GameObject("CineCamera");
        cam = go.AddComponent<Camera>();
        cam.depth = 50f;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 300f;
        cam.enabled = false;                 // until the first shot

        bars = new GameObject("CineBars", typeof(Canvas));
        var canvas = bars.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -100;
        Bar(0f, 0.09f);
        Bar(0.91f, 1f);
    }

    void Bar(float bottom, float top)
    {
        var go = new GameObject("Bar", typeof(Image));
        go.transform.SetParent(bars.transform, false);
        var image = go.GetComponent<Image>();
        image.color = Color.black;
        image.raycastTarget = false;
        var rt = image.rectTransform;
        rt.anchorMin = new Vector2(0f, bottom);
        rt.anchorMax = new Vector2(1f, top);
        rt.offsetMin = rt.offsetMax = Vector2.zero;
    }

    /// <summary>Cut to a still shot.</summary>
    public void Cut(Vector3 position, Vector3 lookAt, float fov = 45f)
    {
        Move(position, position, lookAt, lookAt, fov, fov, 1f);
    }

    /// <summary>Cut to the start pose, then glide to the end pose.</summary>
    public void Move(Vector3 from, Vector3 to, Vector3 lookFrom, Vector3 lookTo, float fovFrom, float fovTo, float seconds)
    {
        fromPos = from; toPos = to;
        fromLook = lookFrom; toLook = lookTo;
        fromFov = fovFrom; toFov = fovTo;
        duration = Mathf.Max(0.01f, seconds);
        time = 0f;
        cam.enabled = true;
        Apply();
    }

    public void Shake(float amount) { shake = amount; }

    public void Tick(float dt)
    {
        if (cam == null || !cam.enabled) return;
        time += dt;
        shake = Mathf.MoveTowards(shake, 0f, dt * 0.35f);
        Apply();
    }

    void Apply()
    {
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / duration));
        var position = Vector3.Lerp(fromPos, toPos, k) + Random.insideUnitSphere * shake;
        var look = Vector3.Lerp(fromLook, toLook, k);
        cam.transform.position = position;
        cam.transform.rotation = Quaternion.LookRotation(look - position);
        cam.fieldOfView = Mathf.Lerp(fromFov, toFov, k);
    }

    public void Destroy()
    {
        if (cam != null) Object.Destroy(cam.gameObject);
        if (bars != null) Object.Destroy(bars);
    }
}
