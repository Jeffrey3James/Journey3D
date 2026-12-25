using System.IO;
using System.Text;
using Conversations;
using GameCore;
using UnityEditor;

namespace GameEditor
{
    /// <summary>
    /// Tools > Game Engine > Export Voice Script (CSV).
    /// Builds the Journey to the End content, then writes every registered conversation to a CSV for the voice actor.
    /// All the real work is in Conversations.VoiceScriptExport (pure C#); this is only the menu item and the save dialog.
    /// </summary>
    public static class VoiceScriptMenu
    {
        [MenuItem("Tools/Game Engine/Export Voice Script (CSV)")]
        static void Export()
        {
            string path = EditorUtility.SaveFilePanel("Export voice script", "", "VoiceScript.csv", "csv");
            if (string.IsNullOrEmpty(path)) return;

            var engine = JourneyToTheEnd.Create();
            string csv = VoiceScriptExport.ToCsv(engine.ConversationLibrary.Values);

            // UTF-8 with a byte-order mark so Excel shows accents and curly quotes correctly.
            File.WriteAllText(path, csv, new UTF8Encoding(true));
            EditorUtility.RevealInFinder(path);
        }
    }
}
