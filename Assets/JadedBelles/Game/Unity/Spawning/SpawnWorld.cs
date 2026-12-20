using System;
using System.Collections.Generic;
using System.Text;
using Characters;
using Game.Core;
using Game.Spawning;
using GameCore;
using UnityEngine;

namespace GameUnity {
  /// <summary>
  /// One per scene. Owns the pure C# SpawnSystem, feeds it the player's position every frame, and turns its
  /// requests into pooled prefab instances. Put it on any object, for example the EngineBootstrap one.
  ///
  ///   SpawnWorld.Spawn(rabbitPrefab, position);                      // one by hand
  ///   SpawnWorld.Despawn(gameObject);                                // back to the pool
  ///   PooledObject.ReleaseOrDestroy(gameObject);                     // same, but destroys if it was never pooled
  ///
  /// Add SpawnerAuthoring components for areas that spawn by themselves.
  /// </summary>
  [DefaultExecutionOrder(-800)]   // after EngineBootstrap (-1000) and CombatWorld (-900), before everything else
  public sealed class SpawnWorld : MonoBehaviour {
    [Serializable]
    public sealed class PoolSetting {
      public GameObject prefab;
      [Tooltip("Instances built when the scene starts, so the first spawns don't hitch.")]
      public int prewarm = 0;
      [Tooltip("Parked instances kept for reuse. More than this are destroyed. 0 = keep all.")]
      public int maxIdle = 32;
    }

    public static SpawnWorld Instance { get; private set; }

    [Header("Player")]
    [Tooltip("What spawners measure distance from. Empty = EngineBootstrap's player.")]
    public Transform player;
    [Tooltip("FollowEngine uses x/y in 2D mode and x/z in 3D mode, like the player controller.")]
    public BrainPlane plane = BrainPlane.FollowEngine;

    [Header("Limits")]
    [Tooltip("Most spawned things alive at once, across every spawner. 0 = no cap.")]
    public int globalMaxAlive = 0;
    [Tooltip("How often spawners with a Despawn Range check for things that wandered too far.")]
    public float cullInterval = 0.5f;

    [Header("Pool settings (optional)")]
    [Tooltip("Only needed to prewarm or to change the idle limit of a prefab. Any prefab a spawner uses gets a pool automatically.")]
    public PoolSetting[] pools;

    public SpawnSystem<GameObject> Spawns { get; private set; }

    readonly Dictionary<GameObject, SpawnKind> kinds = new Dictionary<GameObject, SpawnKind>();

    /// <summary>Height (world Y) of each spawner, so 3D spawns can find the ground near it instead of using the prefab's own Y.</summary>
    public readonly Dictionary<Spawner, float> SourceHeights = new Dictionary<Spawner, float>();
    GameObjectSpawnHost host;
    Transform poolRoot;
    bool tornDown;

    public bool Is3D {
      get {
        if(plane == BrainPlane.XZ) return true;
        if(plane == BrainPlane.XY) return false;
        var e = EngineBootstrap.Engine;
        return e != null && e.ControllerMode == ControllerMode.ThirdPerson3D;
      }
    }

    void Awake () {
      Instance = this;

      var rootGo = new GameObject("[SpawnPool]");
      rootGo.SetActive(false);                    // before anything is parked under it
      rootGo.transform.SetParent(transform, false);
      poolRoot = rootGo.transform;

      host = new GameObjectSpawnHost(poolRoot, null, delegate () { return Is3D; });
      Spawns = new SpawnSystem<GameObject>(host);
    }

    void Start () {
      if(pools == null) return;
      for(int i = 0; i < pools.Length; i++) {
        if(pools[i] == null || pools[i].prefab == null) continue;
        var kind = KindFor(pools[i].prefab);
        kind.Prewarm = pools[i].prewarm;
        kind.MaxIdle = pools[i].maxIdle;
        if(pools[i].prewarm > 0) Spawns.Prewarm(kind);
      }
    }

    void OnDestroy () {
      tornDown = true;
      if(Instance == this) Instance = null;
    }

    void Update () {
      var engine = EngineBootstrap.Engine;
      if(engine != null && (engine.UiBlocking || engine.Conversation.Active)) return;   // freeze like everything else

      Spawns.GlobalMaxAlive = globalMaxAlive;
      Spawns.CullInterval = cullInterval;

      Vec2 p;
      bool hasPlayer = TryGetPlayerPosition(out p);
      Spawns.Tick(Time.deltaTime, p, hasPlayer);
    }

    // ------------------------------------------------------------------ kinds

    /// <summary>The SpawnKind for a prefab: made on first use, one per prefab. This is the pool's key.</summary>
    public SpawnKind KindFor ( GameObject prefab ) {
      SpawnKind kind;
      if(kinds.TryGetValue(prefab, out kind)) return kind;

      kind = new SpawnKind(prefab.name);
      kinds[prefab] = kind;
      host.Register(kind, prefab);
      return kind;
    }

    // ------------------------------------------------------------------ static helpers

    /// <summary>Spawns a prefab from its pool. Position is a world position; its height (3D) or depth (2D) is ignored.</summary>
    public static GameObject Spawn ( GameObject prefab, Vector3 worldPosition, int level = 1 ) {
      var w = Instance;
      if(w == null || prefab == null) return null;
      return w.Spawns.Spawn(w.KindFor(prefab), w.ToGround(worldPosition), level);
    }

    /// <summary>Sends a spawned object back to its pool. False if it wasn't spawned by a pool.</summary>
    public static bool Despawn ( GameObject go, DespawnReason reason = DespawnReason.Died ) {
      var w = Instance;
      if(w == null || w.tornDown || go == null) return false;
      return w.Spawns.Despawn(go, reason);
    }

    public Vec2 ToGround ( Vector3 p ) { return Is3D ? new Vec2(p.x, p.z) : new Vec2(p.x, p.y); }

    bool TryGetPlayerPosition ( out Vec2 pos ) {
      Transform t = player != null ? player : (EngineBootstrap.Instance != null ? EngineBootstrap.Instance.player : null);
      if(t == null || !t.gameObject.activeInHierarchy) { pos = Vec2.Zero; return false; }

      var pc = PlayerCombat.Instance;
      if(pc != null && pc.transform == t && pc.IsDead) { pos = Vec2.Zero; return false; }   // nothing spawns on a corpse

      pos = ToGround(t.position);
      return true;
    }

    // ------------------------------------------------------------------ debug

    /// <summary>One line on why spawning might be idle: frozen by UI, no player, wrong ground plane, pool counts.</summary>
    public string DescribeState () {
      var sb = new StringBuilder();
      var engine = EngineBootstrap.Engine;
      sb.Append("SpawnWorld[Is3D=").Append(Is3D);
      sb.Append(", frozen=").Append(engine != null && (engine.UiBlocking || engine.Conversation.Active));
      if(engine != null) sb.Append(" (uiBlocking=").Append(engine.UiBlocking).Append(", conversation=").Append(engine.Conversation.Active).Append(")");
      Vec2 p;
      bool has = TryGetPlayerPosition(out p);
      sb.Append(", player=").Append(has ? p.ToString() : "NONE");
      sb.Append(", globalMax=").Append(globalMaxAlive);
      if(Spawns != null) {
        sb.Append(", alive=").Append(Spawns.AliveCount).Append(", spawners=").Append(Spawns.Spawners.Count);
        foreach(var pair in kinds) {
          var st = Spawns.GetStats(pair.Value);
          sb.Append(", ").Append(pair.Value).Append("(built ").Append(st.Created).Append(", active ").Append(st.Active).Append(", idle ").Append(st.Idle).Append(")");
        }
      }
      sb.Append("]");
      return sb.ToString();
    }

    [ContextMenu("Log pool stats")]
    void LogStats () {
      if(Spawns == null) { Debug.Log("[Spawn] Not running."); return; }
      var sb = new StringBuilder();
      sb.AppendLine("[Spawn] alive: " + Spawns.AliveCount + ", spawners: " + Spawns.Spawners.Count);
      foreach(var pair in kinds) {
        var s = Spawns.GetStats(pair.Value);
        sb.AppendLine("  " + pair.Value + ": built " + s.Created + ", active " + s.Active + ", idle " + s.Idle);
      }
      Debug.Log(sb.ToString());
    }
  }
}