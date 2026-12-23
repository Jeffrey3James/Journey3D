using System;
using Cutscenes.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace Cutscenes.Runtime
{
    /// <summary>
    /// The cutscene dialogue drawn with UI Toolkit in the Synty Interface look (Resources/UI/Cutscene.uxml): two portraits,
    /// a name plate, a text box that types itself out, and Skip / Audio buttons. It does the same job as UnityCutsceneView
    /// and plugs into the same CutsceneBootstrapper (assign it to the bootstrapper's "Toolkit View" field).
    /// It owns a UIDocument of its own so the Cutscenes assemblies need nothing from the game; give it the project's PanelSettings.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ToolkitCutsceneView : MonoBehaviour, ICutsceneView
    {
        const string ThemeResource = "UI/Theme";
        const string SkinResource = "UI/Synty";
        const string LayoutResource = "UI/Cutscene";
        const string LayoutStyleResource = "UI/CutsceneStyle";

        [SerializeField] private PanelSettings panelSettings;
        [Tooltip("Above the HUD and menus that share the same Panel Settings.")]
        [SerializeField] private float sortingOrder = 100f;

        [Header("Speaker highlight")]
        [SerializeField] private Color activeTint = Color.white;
        [SerializeField] private Color inactiveTint = new Color(0.4f, 0.4f, 0.4f, 1f);
        [SerializeField] private float activeScale = 1.06f;
        [SerializeField] private float inactiveScale = 1f;
        [SerializeField] private float transitionSpeed = 12f;

        public event Action AdvanceClicked;
        public event Action SkipClicked;
        public event Action AudioClicked;

        UIDocument document;
        VisualElement root, left, right, nameBox;
        Label nameLabel, body;
        Button audioButton, skipButton;

        CutsceneContent content;
        Speaker speaker = Speaker.None;
        string fullText = "";
        bool plainReveal;
        bool visible;
        bool built;
        string audioLabel = "Audio: On";

        Color leftColor = Color.white, rightColor = Color.white;
        float leftSize = 1f, rightSize = 1f;

        public PanelSettings PanelSettings { get { return panelSettings; } set { panelSettings = value; } }

        public void SetContent(CutsceneContent value) { content = value; }

        // The bootstrapper sets this in its Awake, before any UI exists; the label is applied when the view is built.
        public void SetAudioLabel(string text)
        {
            audioLabel = text;
            if (built) audioButton.text = text;
        }

        public void Show(CutsceneScript script)
        {
            if (!Build()) return;
            visible = true;
            root.style.display = DisplayStyle.Flex;

            // Start from a clean, dimmed state so nothing carries over from the last scene.
            speaker = Speaker.None;
            leftColor = rightColor = inactiveTint;
            leftSize = rightSize = inactiveScale;
            ApplyLook(left, leftColor, leftSize, IsFlipped(Speaker.Left));
            ApplyLook(right, rightColor, rightSize, IsFlipped(Speaker.Right));
        }

        public void ShowLine(CutsceneScript script, int lineIndex)
        {
            if (!Build()) return;
            var line = script.Lines[lineIndex];
            speaker = line.Speaker;

            SetPortrait(left, script.GetPortraitKey(Speaker.Left, lineIndex));
            SetPortrait(right, script.GetPortraitKey(Speaker.Right, lineIndex));

            string speakerName = script.GetSpeakerName(line);
            nameBox.style.display = speakerName.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            nameLabel.text = speakerName;

            fullText = line.Text ?? "";
            plainReveal = fullText.IndexOf('<') >= 0;    // rich-text tags in the line would break the hidden-tail trick
            body.text = plainReveal ? "" : Tail(0);

            // Draw the speaker above the listener in case the portraits overlap.
            if (speaker == Speaker.Left) left.BringToFront();
            else if (speaker == Speaker.Right) right.BringToFront();
        }

        public void SetVisibleCharacters(int count)
        {
            if (!built) return;
            if (count >= fullText.Length) { body.text = fullText; return; }
            if (count < 0) count = 0;
            // Typing out by hiding the tail (transparent text) keeps the line wrapping where it will end up, so words don't jump.
            body.text = plainReveal ? fullText.Substring(0, count) : Tail(count);
        }

        public void Hide()
        {
            visible = false;
            if (built) root.style.display = DisplayStyle.None;
        }

        void Update()
        {
            if (!visible || !built) return;

            // Unscaled time, so cutscenes still animate while the game is paused.
            float t = 1f - Mathf.Exp(-transitionSpeed * Time.unscaledDeltaTime);
            Step(left, Speaker.Left, ref leftColor, ref leftSize, t);
            Step(right, Speaker.Right, ref rightColor, ref rightSize, t);

            bool pad = GameUnity.Pad.Fresh(GameUnity.Pad.Button.South);
            if (pad) GameUnity.Pad.Consume(GameUnity.Pad.Button.South);
            if (pad || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                Raise(AdvanceClicked);
        }

        void OnDestroy()
        {
            if (root != null) root.RemoveFromHierarchy();
        }

        // ------------------------------------------------------------------ building

        // Lazy, so Show works even if the bootstrapper calls it before this component's own Awake.
        bool Build()
        {
            if (built && root.panel != null) return true;
            if (built) { document.rootVisualElement.Add(root); return true; }      // the document rebuilt its root

            if (panelSettings == null)
            {
                var other = FindFirstObjectByType<UIDocument>();
                if (other != null) panelSettings = other.panelSettings;
            }
            if (panelSettings == null)
            {
                Debug.LogError("ToolkitCutsceneView needs PanelSettings (the same asset your UIDocument uses).", this);
                return false;
            }

            var tree = Resources.Load<VisualTreeAsset>(LayoutResource);
            if (tree == null) { Debug.LogError("[Cutscene UI] Missing Resources/" + LayoutResource + ".uxml", this); return false; }

            document = GetComponent<UIDocument>();
            if (document == null) document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            document.sortingOrder = sortingOrder;

            root = tree.Instantiate();
            root.AddToClassList("panel-root");
            root.AddToClassList("ui-layer");
            root.style.position = Position.Absolute;
            root.style.left = 0; root.style.right = 0; root.style.top = 0; root.style.bottom = 0;
            AddSheet(ThemeResource);
            AddSheet(LayoutStyleResource);
            AddSheet(SkinResource);

            var plates = root.Query<VisualElement>(className: "synty-plate").ToList();
            for (int i = 0; i < plates.Count; i++)
            {
                var frame = new VisualElement { pickingMode = PickingMode.Ignore };
                frame.AddToClassList("synty-frame");
                plates[i].Add(frame);
            }

            left = root.Q<VisualElement>("cs-left");
            right = root.Q<VisualElement>("cs-right");
            nameBox = root.Q<VisualElement>("cs-namebox");
            nameLabel = root.Q<Label>("cs-name");
            body = root.Q<Label>("cs-body");
            audioButton = root.Q<Button>("cs-audio");
            skipButton = root.Q<Button>("cs-skip");
            audioButton.text = audioLabel;

            audioButton.clicked += () => Raise(AudioClicked);
            skipButton.clicked += () => Raise(SkipClicked);
            root.RegisterCallback<ClickEvent>(evt =>
            {
                var target = evt.target as VisualElement;
                if (target != null && (target is Button || target.GetFirstAncestorOfType<Button>() != null)) return;
                Raise(AdvanceClicked);
            });

            document.rootVisualElement.Add(root);
            built = true;
            root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            return true;
        }

        void AddSheet(string resource)
        {
            var sheet = Resources.Load<StyleSheet>(resource);
            if (sheet != null) root.styleSheets.Add(sheet);
            else Debug.LogWarning("[Cutscene UI] Missing Resources/" + resource + ".uss", this);
        }

        static void Raise(Action action) { if (action != null) action(); }

        // ------------------------------------------------------------------ text and portraits

        string Tail(int shown)
        {
            if (shown >= fullText.Length) return fullText;
            return fullText.Substring(0, shown) + "<color=#00000000>" + fullText.Substring(shown) + "</color>";
        }

        bool IsFlipped(Speaker side)
        {
            if (content == null) return false;
            return side == Speaker.Left ? content.FlipLeft : content.FlipRight;
        }

        void SetPortrait(VisualElement el, string key)
        {
            var sprite = content != null ? content.GetSprite(key) : null;
            if (sprite == null) { el.style.display = DisplayStyle.None; return; }
            el.style.backgroundImage = new StyleBackground(sprite);
            el.style.display = DisplayStyle.Flex;
        }

        void Step(VisualElement el, Speaker side, ref Color color, ref float size, float t)
        {
            bool active = speaker == side;
            color = Color.Lerp(color, active ? activeTint : inactiveTint, t);
            size = Mathf.Lerp(size, active ? activeScale : inactiveScale, t);
            ApplyLook(el, color, size, IsFlipped(side));
        }

        static void ApplyLook(VisualElement el, Color color, float size, bool flip)
        {
            el.style.unityBackgroundImageTintColor = color;
            el.style.scale = new Scale(new Vector3(flip ? -size : size, size, 1f));
        }
    }
}
