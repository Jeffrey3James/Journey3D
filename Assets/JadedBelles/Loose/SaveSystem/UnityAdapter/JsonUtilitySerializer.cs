using UnityEngine;

namespace SaveSystem
{
    /// <summary>The Unity side of saving: plugs JsonUtility into the pure C# file service.</summary>
    public sealed class JsonUtilitySerializer : ISerializer
    {
        readonly bool pretty;

        public JsonUtilitySerializer(bool pretty = true) { this.pretty = pretty; }

        public string Serialize<T>(T value) { return JsonUtility.ToJson(value, pretty); }
        public T Deserialize<T>(string text) { return JsonUtility.FromJson<T>(text); }
    }
}
