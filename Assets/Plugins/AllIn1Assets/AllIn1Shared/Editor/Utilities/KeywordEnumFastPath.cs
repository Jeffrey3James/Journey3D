using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AllIn1Assets
{
	//Unity never caches a [KeywordEnum] property's drawer, so each draw re-parsed every attribute of the property; plain KeywordEnum properties are drawn here from data read once
#if UNITY_6000_7_OR_NEWER
	[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
	public static class KeywordEnumFastPath
	{
		public class Entry
		{
			public GUIContent[] options;
			public string[] keywords;
		}

		//Attributes the suite's own inspectors read; Unity draws nothing for them
		private static readonly HashSet<string> metadataAttributes = new HashSet<string> { "Effect", "EffectProperty", "AdvancedProperty", "SingleProperty", "FontProperty" };
		private static readonly Regex attributeRegex = new Regex(@"^\s*(\w+)\s*(?:\((.*)\))?\s*$");
		private static readonly Dictionary<(Shader shader, string property), Entry> entries = new Dictionary<(Shader, string), Entry>();

		public static void Clear()
		{
			entries.Clear();
		}

		//Null when Unity's own path should draw the property
		public static Entry Get(Shader shader, string propertyName)
		{
			if (shader == null || propertyName == null) { return null; }
			var key = (shader, propertyName);
			if (entries.TryGetValue(key, out Entry entry)) { return entry; }

			entry = Build(shader, propertyName);
			entries[key] = entry;
			return entry;
		}

		private static Entry Build(Shader shader, string propertyName)
		{
			int index = shader.FindPropertyIndex(propertyName);
			if (index < 0) { return null; }

			ShaderPropertyType type = shader.GetPropertyType(index);
			if (type != ShaderPropertyType.Float && type != ShaderPropertyType.Range) { return null; }
			if ((shader.GetPropertyFlags(index) & ShaderPropertyFlags.PerRendererData) != 0) { return null; }

			string[] options = null;
			foreach (string attribute in shader.GetPropertyAttributes(index))
			{
				Match match = attributeRegex.Match(attribute);
				if (!match.Success) { return null; }
				string name = match.Groups[1].Value;
				if (metadataAttributes.Contains(name)) { continue; }
				if (name != "KeywordEnum" || options != null || !match.Groups[2].Success) { return null; }

				options = match.Groups[2].Value.Split(',');
				for (int i = 0; i < options.Length; i++)
				{
					options[i] = options[i].Trim();
					//Unity hands a numeric argument to the drawer as a float; leave such properties to Unity
					if (options[i].Length == 0 || float.TryParse(options[i], NumberStyles.Float, CultureInfo.InvariantCulture, out _)) { return null; }
				}
			}
			if (options == null) { return null; }

			var entry = new Entry { options = new GUIContent[options.Length], keywords = new string[options.Length] };
			for (int i = 0; i < options.Length; i++)
			{
				entry.options[i] = new GUIContent(options[i]);
				entry.keywords[i] = (propertyName + "_" + options[i]).Replace(' ', '_').ToUpperInvariant();
			}
			return entry;
		}

		public static Entry Get(MaterialEditor materialEditor, MaterialProperty prop)
		{
			Material material = materialEditor != null ? materialEditor.target as Material : null;
			return material != null ? Get(material.shader, prop.name) : null;
		}

		//Same popup, float and keywords as Unity's KeywordEnum drawer, inside the property scope ShaderProperty opens
		public static void Draw(Rect position, MaterialProperty prop, GUIContent label, Entry entry)
		{
			MaterialEditor.BeginProperty(position, prop);
			EditorGUI.BeginChangeCheck();
			EditorGUI.showMixedValue = prop.hasMixedValue;
			int value = (int)prop.floatValue;
			value = EditorGUI.Popup(position, label, value, entry.options);
			EditorGUI.showMixedValue = false;
			if (EditorGUI.EndChangeCheck())
			{
				prop.floatValue = value;
				SetKeywords(prop.targets, entry, value);
			}
			MaterialEditor.EndProperty();
		}

		public static void SetKeywords(UnityEngine.Object[] targets, Entry entry, int value)
		{
			for (int i = 0; i < entry.keywords.Length; i++)
			{
				foreach (UnityEngine.Object target in targets)
				{
					if (!(target is Material material)) { continue; }
					if (i == value) { material.EnableKeyword(entry.keywords[i]); }
					else { material.DisableKeyword(entry.keywords[i]); }
				}
			}
		}
	}

	internal class KeywordEnumFastPathInvalidator : AssetPostprocessor
	{
		private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
		{
			foreach (string path in importedAssets)
			{
				if (path.EndsWith(".shader", StringComparison.OrdinalIgnoreCase))
				{
					KeywordEnumFastPath.Clear();
					return;
				}
			}
		}
	}
}
