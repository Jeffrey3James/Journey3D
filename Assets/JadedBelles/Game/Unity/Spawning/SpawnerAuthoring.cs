using System;
using Game.Core;
using Game.Spawning;
using UnityEngine;

namespace GameUnity {
  [Serializable]
  public sealed class SpawnerEntryData {
    public GameObject prefab;
    [Tooltip("How likely this one is compared with the others in the list. 0 = never.")]
    public float weight = 1f;
    [Tooltip("Level it spawns at (the enemy's weapon and stats scale with it). Min and Max different = random in between.")]
    public int minLevel = 1;
    public int maxLevel = 1;
  }

  /// <summary>
  /// A spot in the scene that spawns things by itself, from a pool. Build the rules in the inspector; the work is
  /// done by the pure C# Spawner and SpawnSystem. Needs a SpawnWorld in the scene.
  ///
  /// Typical enemy camp:  Mode Refill, Max Alive 4, Respawn Delay 20, Radius 3, Activation Range 25, Despawn Range 40.
  /// A raid: Mode Refill, Max Alive 6, Total Limit 20 (stops after 20 have been killed), Spawned event drives the quest.
  /// </summary>
  public sealed class SpawnerAuthoring : MonoBehaviour {
    [Header("What")]
    public SpawnerEntryData[] entries = new SpawnerEntryData[1];

    [Header("How many, how fast")]
    [Tooltip("Refill: keeps Max Alive populated, replacing each loss after Respawn Delay. Trickle: adds one every Interval until Max Alive.")]
    public SpawnMode mode = SpawnMode.Refill;
    public int maxAlive = 3;
    [Tooltip("Trickle: seconds between spawns.")]
    public float interval = 5f;
    [Tooltip("Refill: seconds before a lost one is replaced.")]
    public float respawnDelay = 8f;
    [Tooltip("Trickle: spawned at once when the player first gets close. (Refill always starts full.)")]
    public int initialCount = 0;
    [Tooltip("Stops for good after this many have been spawned and used up. 0 = never stops.")]
    public int totalLimit = 0;

    [Header("Where")]
    [Tooltip("Spawns land within this distance of this object, or of each point below.")]
    public float radius = 2f;
    [Tooltip("Optional fixed spots. Empty = spawn around this object.")]
    public Transform[] points;

    [Header("Player distance")]
    [Tooltip("Only spawns while the player is this close. 0 = always on. Timers pause while away, so nothing piles up.")]
    public float activationRange = 0f;
    [Tooltip("Things farther than this from the player go back to the pool and return when the player does. 0 = never. Also stops spawning beyond it.")]
    public float despawnRange = 0f;
    [Tooltip("Never spawns closer to the player than this.")]
    public float minPlayerDistance = 0f;

    [Header("Behaviour")]
    public bool startEnabled = true;
    [Tooltip("On: turning this object off also sends everything it spawned back to the pool.")]
    public bool despawnWhenDisabled = true;

    [Header("Start gate (optional)")]
    [Tooltip("Stays off until this item is in the bag (e.g. starter_sword). Leave empty to ignore. With an item or a flag here, the spawner starts off whatever Start Enabled says.")]
    public string startWhenItemId = "";
    [Tooltip("Stays off until this flag is set (e.g. one a quest node sets with .Sets(flag)). Leave empty to ignore. Either one opens the gate.")]
    public string startWhenFlag = "";

    /// <summary>Raised for every instance this spawner brings into the world (after it is placed and enabled).</summary>
    public event Action<GameObject> Spawned;

    /// <summary>Raised once, when the start gate opens and the spawner switches on.</summary>
    public event Action GateOpened;

    /// <summary>True if an item or flag gate is set.</summary>
    public bool HasGate { get { return !string.IsNullOrEmpty(startWhenItemId) || !string.IsNullOrEmpty(startWhenFlag); } }

    /// <summary>True once the gate has opened (always true when there is no gate). It stays open for good, so Restart() or re-enabling the object doesn't shut it.</summary>
    public bool GateIsOpen { get { return !HasGate || gateOpen; } }

    bool gateOpen;
    float nextGateCheck;

    /// <summary>The rules and live counters (Alive, TotalSpawned, Finished). Null until the scene has started.</summary>
    public Spawner Spawner { get; private set; }

    bool started;
    bool registered;
    bool waitingForWorld;     // Register() found no SpawnWorld yet; Update keeps trying until one appears
    bool loggedNoWorld;
    bool loggedGateWait;
    float idleCheckAt;        // when to check that an enabled spawner actually spawned something (0 = no check pending)
    SpawnSystem<GameObject> system;

    void Start () {
      started = true;
      Register();
    }

    void OnEnable () {
      if(started) Register();
    }

    void OnDisable () {
      Unregister(despawnWhenDisabled);
    }

    void Update () {
      if(!registered) {
        // The scene can load before the Bootstrap scene's SpawnWorld is up (or Play was pressed in this scene alone).
        // Start() only runs once, so without this the spawner would stay dead for the whole session.
        if(waitingForWorld && SpawnWorld.Instance != null) Register();
        if(!registered) return;
      }
      if(Spawner == null) return;
      var w = SpawnWorld.Instance;
      if(w == null) return;

      if(idleCheckAt > 0f && Time.time >= idleCheckAt) {
        idleCheckAt = 0f;
        if(Spawner.Enabled && Spawner.TotalSpawned == 0) LogState("Nothing spawned after 3s although this spawner is on. ");
      }
      Spawner.Center = w.ToGround(transform.position);   // follows this object if it moves
      w.SourceHeights[Spawner] = transform.position.y;

      if(!GateIsOpen && Time.time >= nextGateCheck) {
        nextGateCheck = Time.time + 0.1f;   // cheap, but no need to look every frame
        if(GateConditionMet()) OpenGate();
      }
    }

    /// <summary>Opens the start gate by hand (a trigger volume, a cutscene event). Safe to call more than once.</summary>
    public void OpenGate () {
      if(gateOpen) return;
      gateOpen = true;
      Debug.Log("[Spawn] " + name + ": start gate opened" + (startEnabled ? "." : ", but Start Enabled is off so it stays off."), this);
      SetEnabled(startEnabled);   // Start Enabled still has the final say if the designer turned it off
      idleCheckAt = Time.time + 3f;
      if(GateOpened != null) GateOpened();
    }

    bool GateConditionMet () {
      var engine = EngineBootstrap.Engine;
      if(engine == null) return false;   // the engine isn't up yet
      var facts = engine.Facts;
      if(!string.IsNullOrEmpty(startWhenFlag) && facts.HasFlag(startWhenFlag)) return true;
      if(!string.IsNullOrEmpty(startWhenItemId) && facts.Count(new GameModel.Item(startWhenItemId)) > 0) return true;
      return false;
    }

    [ContextMenu("Open gate now (testing)")]
    void OpenGateFromMenu () { OpenGate(); }

    [ContextMenu("Log spawner state")]
    void LogStateFromMenu () { LogState(""); }

    void LogState ( string prefix ) {
      var w = SpawnWorld.Instance;
      Debug.Log("[Spawn] " + prefix + name + ": registered=" + registered + ", waitingForWorld=" + waitingForWorld
          + ", gate=" + (HasGate ? (GateIsOpen ? "open" : "closed") : "none")
          + (Spawner != null ? ", enabled=" + Spawner.Enabled + ", entries=" + Spawner.Entries.Count + ", alive=" + Spawner.Alive + ", spawned=" + Spawner.TotalSpawned + ", finished=" + Spawner.Finished : "")
          + ", engine=" + (EngineBootstrap.Engine != null ? "up" : "null")
          + (w != null ? " | " + w.DescribeState() : " | no SpawnWorld"), this);
    }

    /// <summary>Turns spawning on or off without touching what is alive.</summary>
    public void SetEnabled ( bool on ) {
      if(Spawner != null) Spawner.Enabled = on;
    }

    /// <summary>Forgets all progress (counts, timers, Total Limit) and starts again. Things already alive are sent back to the pool.</summary>
    public void Restart () {
      Unregister(true);
      Register();
    }

    // ------------------------------------------------------------------ wiring

    void Register () {
      if(registered) return;
      var w = SpawnWorld.Instance;
      if(w == null) {
        waitingForWorld = true;   // Update retries once a SpawnWorld exists
        if(!loggedNoWorld) {
          loggedNoWorld = true;
          Debug.LogError("[Spawn] " + name + " needs a SpawnWorld (it lives in the Bootstrap scene). Waiting for one; nothing will spawn until it exists.", this);
        }
        return;
      }
      waitingForWorld = false;

      Spawner = Build(w);
      w.SourceHeights[Spawner] = transform.position.y;
      if(Spawner.Entries.Count == 0) {
        Debug.LogWarning("[Spawn] " + name + " has no prefab in its entries, so it will never spawn.", this);
        return;
      }

      system = w.Spawns;
      system.Spawned += OnSystemSpawned;
      system.AddSpawner(Spawner);
      registered = true;
      if(GateIsOpen) idleCheckAt = Time.time + 3f;

      if(!GateIsOpen && !loggedGateWait) {
        loggedGateWait = true;
        Debug.Log("[Spawn] " + name + " is registered but waiting for its start gate:"
            + (string.IsNullOrEmpty(startWhenFlag) ? "" : " flag '" + startWhenFlag + "'")
            + (string.IsNullOrEmpty(startWhenFlag) || string.IsNullOrEmpty(startWhenItemId) ? "" : " or")
            + (string.IsNullOrEmpty(startWhenItemId) ? "" : " item '" + startWhenItemId + "'")
            + ". Nothing spawns until it opens.", this);
      }
    }

    void Unregister ( bool despawnAlive ) {
      if(!registered) return;
      registered = false;

      if(system != null) {
        system.Spawned -= OnSystemSpawned;
        if(SpawnWorld.Instance != null) {
          system.RemoveSpawner(Spawner, despawnAlive);
          SpawnWorld.Instance.SourceHeights.Remove(Spawner);
        }
      }
      if(Spawner != null) Spawner.Reset();
      system = null;
    }

    void OnSystemSpawned ( GameObject go, SpawnRequest request ) {
      if(request.Source != Spawner) return;
      Debug.Log("[Spawn] " + name + " spawned " + go.name + " at " + go.transform.position + " (alive " + Spawner.Alive + ", total " + Spawner.TotalSpawned + ").", go);
      if(Spawned != null) Spawned(go);
    }

    Spawner Build ( SpawnWorld w ) {
      var s = new Spawner(name) {
        Center = w.ToGround(transform.position),
        Radius = radius,
        Mode = mode,
        MaxAlive = Mathf.Max(1, maxAlive),
        Interval = Mathf.Max(0.05f, interval),
        RespawnDelay = Mathf.Max(0f, respawnDelay),
        InitialCount = Mathf.Max(0, initialCount),
        TotalLimit = Mathf.Max(0, totalLimit),
        ActivationRange = Mathf.Max(0f, activationRange),
        DespawnRange = Mathf.Max(0f, despawnRange),
        MinPlayerDistance = Mathf.Max(0f, minPlayerDistance),
        Enabled = startEnabled && GateIsOpen
      };

      if(entries != null) {
        for(int i = 0; i < entries.Length; i++) {
          var e = entries[i];
          if(e == null || e.prefab == null) continue;
          s.Entries.Add(new SpawnEntry(w.KindFor(e.prefab), e.weight, e.minLevel, e.maxLevel));
        }
      }

      if(points != null) {
        for(int i = 0; i < points.Length; i++)
          if(points[i] != null) s.Points.Add(w.ToGround(points[i].position));
      }
      return s;
    }

    void OnValidate () {
      maxAlive = Mathf.Max(1, maxAlive);
      radius = Mathf.Max(0f, radius);
      interval = Mathf.Max(0.05f, interval);
      if(entries != null)
        for(int i = 0; i < entries.Length; i++) {
          if(entries[i] == null) continue;
          entries[i].minLevel = Mathf.Max(1, entries[i].minLevel);
          entries[i].maxLevel = Mathf.Max(entries[i].minLevel, entries[i].maxLevel);
          entries[i].weight = Mathf.Max(0f, entries[i].weight);
        }
    }

    // ------------------------------------------------------------------ gizmos

    void OnDrawGizmosSelected () {
      Gizmos.color = new Color(0.3f, 1f, 0.4f);
      Gizmos.DrawWireSphere(transform.position, radius);
      if(points != null)
        for(int i = 0; i < points.Length; i++)
          if(points[i] != null) Gizmos.DrawWireSphere(points[i].position, radius);

      if(activationRange > 0f) {
        Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, activationRange);
      }
      if(despawnRange > 0f) {
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.7f);
        Gizmos.DrawWireSphere(transform.position, despawnRange);
      }
    }
  }
}