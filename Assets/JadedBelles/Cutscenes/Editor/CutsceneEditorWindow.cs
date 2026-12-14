using Cutscenes.Core;
using Cutscenes.Runtime;
using UnityEditor;
using UnityEngine;

namespace Cutscenes.EditorTools
{
    public sealed class CutsceneEditorWindow : EditorWindow
    {
        private const float ListWidth = 270f;

        private enum LineAction { None, Add, Duplicate, Delete, MoveUp, MoveDown }

        [SerializeField] private CutsceneAsset asset;
        [SerializeField] private int selected;
        [SerializeField] private bool showSetup = true;

        private SerializedObject _serialized;
        private Vector2 _listScroll;
        private Vector2 _detailScroll;

        [MenuItem("Window/Cutscene Editor")]
        public static void Open()
        {
            var window = GetWindow<CutsceneEditorWindow>("Cutscene Editor");
            window.minSize = new Vector2(720f, 480f);
            window.OnSelectionChange();
        }

        private void OnEnable() => Undo.undoRedoPerformed += Repaint;
        private void OnDisable() => Undo.undoRedoPerformed -= Repaint;

        private void OnSelectionChange()
        {
            if (Selection.activeObject is CutsceneAsset picked && picked != asset)
                SetAsset(picked);
            Repaint();
        }

        private void SetAsset(CutsceneAsset next)
        {
            asset = next;
            _serialized = null;
            selected = 0;
            GUI.FocusControl(null);
        }

        private void OnGUI()
        {
            DrawToolbar();

            if (asset == null)
            {
                EditorGUILayout.HelpBox("Select a cutscene asset, or press New.", MessageType.Info);
                return;
            }

            if (_serialized == null || _serialized.targetObject != asset)
                _serialized = new SerializedObject(asset);
            _serialized.Update();

            var lines = _serialized.FindProperty("lines");
            selected = Mathf.Clamp(selected, 0, Mathf.Max(0, lines.arraySize - 1));
            var action = LineAction.None;

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUILayout.VerticalScope(GUILayout.Width(ListWidth)))
                    action = DrawLineList(lines);

                using (var scroll = new EditorGUILayout.ScrollViewScope(_detailScroll))
                {
                    _detailScroll = scroll.scrollPosition;
                    DrawSetup();
                    EditorGUILayout.Space();
                    DrawSelectedLine(lines);
                    EditorGUILayout.Space();
                    DrawPreviewAndWarnings();
                }
            }

            // Change the list only after drawing, so IMGUI's layout stays consistent.
            if (action != LineAction.None) Apply(action, lines);
            if (_serialized.ApplyModifiedProperties()) Repaint();
        }

        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                var next = (CutsceneAsset)EditorGUILayout.ObjectField(
                    asset, typeof(CutsceneAsset), false, GUILayout.Width(ListWidth));
                if (next != asset) SetAsset(next);

                if (GUILayout.Button("New", EditorStyles.toolbarButton, GUILayout.Width(50f)))
                {
                    CreateAsset();
                    GUIUtility.ExitGUI();
                }

                GUILayout.FlexibleSpace();

                using (new EditorGUI.DisabledScope(!Application.isPlaying || asset == null))
                {
                    if (GUILayout.Button("Play In Scene", EditorStyles.toolbarButton))
                    {
                        var bootstrapper = Object.FindAnyObjectByType<CutsceneBootstrapper>();
                        if (bootstrapper != null) bootstrapper.Play(asset);
                        else ShowNotification(new GUIContent("No CutsceneBootstrapper in the scene."));
                    }
                }
            }
        }

        private void CreateAsset()
        {
            string path = EditorUtility.SaveFilePanelInProject(
                "New Cutscene", "NewCutscene", "asset", "Choose where to save the cutscene.");
            if (string.IsNullOrEmpty(path)) return;

            // The save panel may offer to replace a file; never overwrite an existing cutscene.
            path = AssetDatabase.GenerateUniqueAssetPath(path);
            var created = CreateInstance<CutsceneAsset>();
            AssetDatabase.CreateAsset(created, path);
            AssetDatabase.SaveAssets();
            SetAsset(created);
            Selection.activeObject = created;
        }

        private LineAction DrawLineList(SerializedProperty lines)
        {
            var action = LineAction.None;
            EditorGUILayout.LabelField($"Lines ({lines.arraySize})", EditorStyles.boldLabel);

            using (var scroll = new EditorGUILayout.ScrollViewScope(_listScroll))
            {
                _listScroll = scroll.scrollPosition;
                for (int i = 0; i < lines.arraySize; i++)
                {
                    var line = lines.GetArrayElementAtIndex(i);
                    var speaker = (Speaker)line.FindPropertyRelative("speaker").intValue;
                    string text = (line.FindPropertyRelative("text").stringValue ?? "").Replace('\n', ' ');
                    if (text.Length > 28) text = text.Substring(0, 28) + "...";
                    string tag = speaker == Speaker.Left ? "L" : speaker == Speaker.Right ? "R" : "-";

                    var style = new GUIStyle(EditorStyles.miniButton)
                    {
                        alignment = TextAnchor.MiddleLeft,
                        richText = false
                    };
                    if (GUILayout.Toggle(i == selected, $"{i + 1}. [{tag}] {text}", style) && i != selected)
                    {
                        selected = i;
                        GUI.FocusControl(null);
                    }
                }
            }

            bool any = lines.arraySize > 0;
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Add")) action = LineAction.Add;
                using (new EditorGUI.DisabledScope(!any))
                {
                    if (GUILayout.Button("Duplicate")) action = LineAction.Duplicate;
                    if (GUILayout.Button("Delete")) action = LineAction.Delete;
                }
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(selected <= 0))
                    if (GUILayout.Button("Move Up")) action = LineAction.MoveUp;
                using (new EditorGUI.DisabledScope(selected >= lines.arraySize - 1))
                    if (GUILayout.Button("Move Down")) action = LineAction.MoveDown;
            }
            return action;
        }

        private void Apply(LineAction action, SerializedProperty lines)
        {
            GUI.FocusControl(null);
            switch (action)
            {
                case LineAction.Add:
                    int index = lines.arraySize == 0 ? 0 : selected + 1;
                    // Alternate sides by default, which is what most conversations do.
                    var speaker = Speaker.Left;
                    if (lines.arraySize > 0 &&
                        lines.GetArrayElementAtIndex(selected).FindPropertyRelative("speaker").intValue == (int)Speaker.Left)
                        speaker = Speaker.Right;

                    // Unity copies the neighbouring element on insert, so reset every field.
                    lines.InsertArrayElementAtIndex(index);
                    var line = lines.GetArrayElementAtIndex(index);
                    line.FindPropertyRelative("speaker").intValue = (int)speaker;
                    line.FindPropertyRelative("speakerNameOverride").stringValue = "";
                    line.FindPropertyRelative("text").stringValue = "";
                    line.FindPropertyRelative("portraitOverride").objectReferenceValue = null;
                    line.FindPropertyRelative("voice").objectReferenceValue = null;
                    selected = index;
                    break;

                case LineAction.Duplicate:
                    lines.InsertArrayElementAtIndex(selected);
                    selected++;
                    break;

                case LineAction.Delete:
                    lines.DeleteArrayElementAtIndex(selected);
                    selected = Mathf.Max(0, selected - 1);
                    break;

                case LineAction.MoveUp:
                    lines.MoveArrayElement(selected, selected - 1);
                    selected--;
                    break;

                case LineAction.MoveDown:
                    lines.MoveArrayElement(selected, selected + 1);
                    selected++;
                    break;
            }
            Repaint();
        }

        private void DrawSetup()
        {
            showSetup = EditorGUILayout.Foldout(showSetup, "Characters and music", true);
            if (!showSetup) return;

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawCharacter("Left", _serialized.FindProperty("left"));
                DrawCharacter("Right", _serialized.FindProperty("right"));
            }
            EditorGUILayout.PropertyField(_serialized.FindProperty("music"),
                new GUIContent("Music (optional)"));
        }

        private static void DrawCharacter(string title, SerializedProperty character)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
                float oldWidth = EditorGUIUtility.labelWidth;
                EditorGUIUtility.labelWidth = 70f;
                EditorGUILayout.PropertyField(character.FindPropertyRelative("displayName"), new GUIContent("Name"));
                EditorGUILayout.PropertyField(character.FindPropertyRelative("portrait"), new GUIContent("Portrait"));
                EditorGUILayout.PropertyField(character.FindPropertyRelative("flipX"), new GUIContent("Flip X"));
                EditorGUIUtility.labelWidth = oldWidth;
            }
        }

        private void DrawSelectedLine(SerializedProperty lines)
        {
            if (lines.arraySize == 0)
            {
                EditorGUILayout.HelpBox("Press Add to write the first line.", MessageType.Info);
                return;
            }

            var line = lines.GetArrayElementAtIndex(selected);
            EditorGUILayout.LabelField($"Line {selected + 1}", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(line.FindPropertyRelative("speaker"));
            EditorGUILayout.PropertyField(line.FindPropertyRelative("speakerNameOverride"),
                new GUIContent("Name Override"));

            EditorGUILayout.LabelField("Text");
            var text = line.FindPropertyRelative("text");
            var wrap = new GUIStyle(EditorStyles.textArea) { wordWrap = true };
            EditorGUI.BeginChangeCheck();
            string edited = EditorGUILayout.TextArea(text.stringValue, wrap, GUILayout.MinHeight(70f));
            if (EditorGUI.EndChangeCheck()) text.stringValue = edited;

            EditorGUILayout.PropertyField(line.FindPropertyRelative("portraitOverride"),
                new GUIContent("Expression (optional)"));
            EditorGUILayout.PropertyField(line.FindPropertyRelative("voice"),
                new GUIContent("Voice (optional)"));
        }

        private void DrawPreviewAndWarnings()
        {
            // Same Build() and core rules as the game, so the preview matches playback.
            var content = asset.Build();
            var script = content.Script;

            if (script.Lines.Count > 0)
            {
                int index = Mathf.Clamp(selected, 0, script.Lines.Count - 1);
                var line = script.Lines[index];

                EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);
                var area = GUILayoutUtility.GetRect(200f, 260f, GUILayout.ExpandWidth(true));
                EditorGUI.DrawRect(area, new Color(0.12f, 0.12f, 0.15f));

                float width = area.width * 0.4f;
                var leftRect = new Rect(area.x + 8f, area.y + 8f, width, area.height - 16f);
                var rightRect = new Rect(area.xMax - width - 8f, area.y + 8f, width, area.height - 16f);
                DrawSprite(leftRect, content.GetSprite(script.GetPortraitKey(Speaker.Left, index)),
                    content.FlipLeft, line.Speaker == Speaker.Left);
                DrawSprite(rightRect, content.GetSprite(script.GetPortraitKey(Speaker.Right, index)),
                    content.FlipRight, line.Speaker == Speaker.Right);

                var box = new Rect(area.x + 8f, area.yMax - 88f, area.width - 16f, 80f);
                EditorGUI.DrawRect(box, new Color(0f, 0f, 0f, 0.85f));
                var nameStyle = new GUIStyle(EditorStyles.boldLabel) { richText = false };
                nameStyle.normal.textColor = Color.yellow;
                var bodyStyle = new GUIStyle(EditorStyles.wordWrappedLabel) { richText = true };
                bodyStyle.normal.textColor = Color.white;
                GUI.Label(new Rect(box.x + 8f, box.y + 4f, box.width - 16f, 18f),
                    script.GetSpeakerName(line), nameStyle);
                GUI.Label(new Rect(box.x + 8f, box.y + 24f, box.width - 16f, box.height - 28f),
                    line.Text, bodyStyle);
            }

            foreach (var issue in CutsceneValidator.Validate(script))
                EditorGUILayout.HelpBox(issue.ToString(), MessageType.Warning);
        }

        private static void DrawSprite(Rect area, Sprite sprite, bool flip, bool active)
        {
            if (sprite == null || sprite.texture == null) return;

            var source = sprite.rect;
            float scale = Mathf.Min(area.width / source.width, area.height / source.height);
            if (!active) scale *= 0.94f;
            var size = new Vector2(source.width * scale, source.height * scale);
            var target = new Rect(area.center.x - size.x / 2f, area.yMax - size.y, size.x, size.y);

            var texture = sprite.texture;
            var uv = new Rect(source.x / texture.width, source.y / texture.height,
                              source.width / texture.width, source.height / texture.height);
            if (flip) uv = new Rect(uv.xMax, uv.y, -uv.width, uv.height);

            var oldColor = GUI.color;
            GUI.color = active ? Color.white : new Color(0.4f, 0.4f, 0.4f, 1f);
            GUI.DrawTextureWithTexCoords(target, texture, uv);
            GUI.color = oldColor;
        }
    }
}
