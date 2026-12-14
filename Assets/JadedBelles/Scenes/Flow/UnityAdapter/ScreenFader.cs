using System;
using System.Collections;
using UnityEngine;

namespace SceneSystem.Unity
{
    /// <summary>
    /// Put on a full-screen black UI Image under a Canvas (in the bootstrap scene), with a CanvasGroup.
    /// Starts fully black so the first load is hidden; Boot() fades it in.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class ScreenFader : MonoBehaviour, IScreenFader
    {
        [SerializeField] float duration = 0.25f;
        CanvasGroup _group;

        void Awake()
        {
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 1f;
            _group.blocksRaycasts = true;
        }

        public void FadeOut(Action onDone) => StartCoroutine(Fade(1f, onDone));
        public void FadeIn(Action onDone) => StartCoroutine(Fade(0f, onDone));

        IEnumerator Fade(float target, Action onDone)
        {
            float start = _group.alpha;
            float t = 0f;
            _group.blocksRaycasts = true;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                _group.alpha = Mathf.Lerp(start, target, t / duration);
                yield return null;
            }
            _group.alpha = target;
            _group.blocksRaycasts = target > 0.5f;
            onDone?.Invoke();
        }
    }
}
