using UnityEditor;
using UnityEngine;

namespace GameEditor
{
    /// <summary>
    /// Shows a SerializableGuid as one line of hex text instead of four hidden numbers. When it is empty a New button fills it in;
    /// once it has a value there is no button, so a guid that saves point at cannot be changed by accident.
    /// </summary>
    [CustomPropertyDrawer(typeof(SerializableGuid))]
    public sealed class SerializableGuidDrawer : PropertyDrawer
    {
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            var p1 = property.FindPropertyRelative("Part1");
            var p2 = property.FindPropertyRelative("Part2");
            var p3 = property.FindPropertyRelative("Part3");
            var p4 = property.FindPropertyRelative("Part4");
            var guid = new SerializableGuid(p1.uintValue, p2.uintValue, p3.uintValue, p4.uintValue);

            EditorGUI.BeginProperty(position, label, property);
            position = EditorGUI.PrefixLabel(position, label);

            if (guid.IsEmpty)
            {
                float button = 48f;
                var textRect = new Rect(position.x, position.y, position.width - button - 2f, position.height);
                var buttonRect = new Rect(position.xMax - button, position.y, button, position.height);
                EditorGUI.SelectableLabel(textRect, "(empty)", EditorStyles.textField);
                if (GUI.Button(buttonRect, "New"))
                {
                    var made = SerializableGuid.NewGuid();
                    p1.uintValue = made.Part1; p2.uintValue = made.Part2; p3.uintValue = made.Part3; p4.uintValue = made.Part4;
                }
            }
            else
            {
                EditorGUI.SelectableLabel(position, guid.ToHexString(), EditorStyles.textField);
            }

            EditorGUI.EndProperty();
        }
    }
}
