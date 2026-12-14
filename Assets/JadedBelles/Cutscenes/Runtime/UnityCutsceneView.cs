using Cutscenes.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Cutscenes.Runtime
{
    public sealed class UnityCutsceneView : MonoBehaviour, ICutsceneView
    {
        [Header("Scene references")]
        [SerializeField] private GameObject root;
        [SerializeField] private Image leftPortrait;
        [SerializeField] private Image rightPortrait;
        [SerializeField] private GameObject nameBox;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text bodyText;

        [Header("Speaker highlight")]
        [SerializeField] private Color activeTint = Color.white;
        [SerializeField] private Color inactiveTint = new Color(0.4f, 0.4f, 0.4f, 1f);
        [SerializeField] private float activeScale = 1.06f;
        [SerializeField] private float inactiveScale = 1f;
        [SerializeField] private float transitionSpeed = 12f;

        private CutsceneContent _content;
        private Speaker _speaker;

        public void SetContent(CutsceneContent content) => _content = content;

        public void Show(CutsceneScript script)
        {
            if (root != null) root.SetActive(true);

            // Start from a clean, dimmed state so nothing carries over from the last scene.
            _speaker = Speaker.None;
            ApplyHighlight(leftPortrait, false, IsFlipped(Speaker.Left), 1f);
            ApplyHighlight(rightPortrait, false, IsFlipped(Speaker.Right), 1f);
        }

        public void ShowLine(CutsceneScript script, int lineIndex)
        {
            var line = script.Lines[lineIndex];
            _speaker = line.Speaker;

            SetPortrait(leftPortrait, script.GetPortraitKey(Speaker.Left, lineIndex));
            SetPortrait(rightPortrait, script.GetPortraitKey(Speaker.Right, lineIndex));

            string speakerName = script.GetSpeakerName(line);
            if (nameBox != null) nameBox.SetActive(speakerName.Length > 0);
            if (nameText != null) nameText.text = speakerName;
            if (bodyText != null)
            {
                bodyText.maxVisibleCharacters = 0;
                bodyText.text = line.Text;
            }

            // Draw the speaker above the listener in case the portraits overlap.
            var active = _speaker == Speaker.Left ? leftPortrait
                       : _speaker == Speaker.Right ? rightPortrait : null;
            var other = active == leftPortrait ? rightPortrait : leftPortrait;
            if (active != null && other != null &&
                active.transform.GetSiblingIndex() < other.transform.GetSiblingIndex())
                active.transform.SetSiblingIndex(other.transform.GetSiblingIndex());
        }

        public void SetVisibleCharacters(int count)
        {
            if (bodyText == null) return;
            // Once the whole string is revealed, lift the limit entirely.
            bodyText.maxVisibleCharacters = count >= bodyText.text.Length ? int.MaxValue : count;
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        private void Update()
        {
            // Unscaled time, so cutscenes still animate while the game is paused.
            float t = 1f - Mathf.Exp(-transitionSpeed * Time.unscaledDeltaTime);
            ApplyHighlight(leftPortrait, _speaker == Speaker.Left, IsFlipped(Speaker.Left), t);
            ApplyHighlight(rightPortrait, _speaker == Speaker.Right, IsFlipped(Speaker.Right), t);
        }

        private bool IsFlipped(Speaker side)
        {
            if (_content == null) return false;
            return side == Speaker.Left ? _content.FlipLeft : _content.FlipRight;
        }

        private void SetPortrait(Image image, string key)
        {
            if (image == null) return;
            var sprite = _content?.GetSprite(key);
            image.sprite = sprite;
            image.enabled = sprite != null; // otherwise Unity draws a white box
        }

        private void ApplyHighlight(Image image, bool active, bool flip, float t)
        {
            if (image == null) return;

            image.color = Color.Lerp(image.color, active ? activeTint : inactiveTint, t);

            var current = image.rectTransform.localScale;
            float size = Mathf.Lerp(Mathf.Abs(current.x), active ? activeScale : inactiveScale, t);
            image.rectTransform.localScale = new Vector3(flip ? -size : size, size, 1f);
        }
    }
}
