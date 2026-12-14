using System;
using System.Collections.Generic;

namespace SceneSystem
{
    public sealed class SceneDefinition
    {
        public SceneId Id;
        /// <summary>The Unity scene name (as in Build Settings). This is the ONLY place a scene string lives.</summary>
        public string UnitySceneName;
        public SceneKind Kind;

        public SceneDefinition(SceneId id, string unitySceneName, SceneKind kind)
        {
            Id = id;
            UnitySceneName = unitySceneName;
            Kind = kind;
        }
    }

    /// <summary>The single lookup table: SceneId -> scene definition.</summary>
    public sealed class SceneRegistry
    {
        readonly Dictionary<SceneId, SceneDefinition> _defs = new Dictionary<SceneId, SceneDefinition>();

        public void Register(SceneDefinition def)
        {
            if (def == null) throw new ArgumentNullException(nameof(def));
            if (def.Id == SceneId.None) throw new ArgumentException("SceneId.None cannot be registered.");
            _defs[def.Id] = def;
        }

        public bool TryGet(SceneId id, out SceneDefinition def) => _defs.TryGetValue(id, out def);

        public SceneDefinition Get(SceneId id)
        {
            if (!_defs.TryGetValue(id, out var def))
                throw new KeyNotFoundException($"SceneId.{id} is not registered.");
            return def;
        }

        /// <summary>Returns every SceneId (except None) that has no registered definition.</summary>
        public List<SceneId> FindMissing()
        {
            var missing = new List<SceneId>();
            foreach (SceneId id in Enum.GetValues(typeof(SceneId)))
            {
                if (id == SceneId.None) continue;
                if (!_defs.ContainsKey(id)) missing.Add(id);
            }
            return missing;
        }
    }
}
