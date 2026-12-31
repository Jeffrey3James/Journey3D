using System.Collections.Generic;
using Characters;
using Game.Combat;
using Game.Core;
using Game.Weapons;
using UnityEngine;

namespace GameUnity {
  /// <summary>
  /// Anything a weapon can hit in the scene (the player, enemies). Put the component on the same object as a
  /// Collider2D, or on a parent of one. Physics2DTargetQuery finds these through the colliders.
  /// </summary>
  public abstract class DamageableBehaviour : MonoBehaviour {
    public abstract IDamageable Damageable { get; }

    // Everything damageable that is in the world right now (a pooled enemy leaves when it is parked).
    // UI listens to these. A subclass with its own OnEnable/OnDisable replaces these two (PlayerCombat3D does, which is fine).
    public static readonly List<DamageableBehaviour> Live = new List<DamageableBehaviour>();
    public static event System.Action<DamageableBehaviour> Entered, Left;

    void OnEnable () { Live.Add(this); if(Entered != null) Entered(this); }
    void OnDisable () { if(Live.Remove(this) && Left != null) Left(this); }
  }

  /// <summary>The weapon system's "who is in this circle?" question, answered with a Physics2D overlap.</summary>
  public sealed class Physics2DTargetQuery : ITargetQuery {
    readonly LayerMask mask;

    public Physics2DTargetQuery ( LayerMask mask ) { this.mask = mask; }

    public void QueryCircle ( Vec2 center, float radius, List<IDamageable> results ) {
      var cols = Physics2D.OverlapCircleAll(new Vector2(center.X, center.Y), radius, mask);
      for(int i = 0; i < cols.Length; i++) {
        var d = cols[i].GetComponentInParent<DamageableBehaviour>();
        if(d == null) continue;
        var target = d.Damageable;
        if(target == null || results.Contains(target)) continue;   // one entity can own several colliders
        results.Add(target);
      }
    }
  }

  /// <summary>
  /// The same question for the 3D scene: who is within this distance on the ground plane (world X and Z)?
  /// The weapon system only knows (x, y) points, so in 3D the ground plane is passed as (x, z) and every collider in that
  /// vertical column counts, whatever its height.
  /// </summary>
  public sealed class Physics3DTargetQuery : ITargetQuery {
    readonly LayerMask mask;

    public Physics3DTargetQuery ( LayerMask mask ) { this.mask = mask; }

    public void QueryCircle ( Vec2 center, float radius, List<IDamageable> results ) {
      var bottom = new Vector3(center.X, -200f, center.Y);
      var top = new Vector3(center.X, 200f, center.Y);
      var cols = Physics.OverlapCapsule(bottom, top, radius, mask, QueryTriggerInteraction.Ignore);
      for(int i = 0; i < cols.Length; i++) {
        var d = cols[i].GetComponentInParent<DamageableBehaviour>();
        if(d == null) continue;
        var target = d.Damageable;
        if(target == null || results.Contains(target)) continue;   // one entity can own several colliders
        results.Add(target);
      }
    }
  }

  /// <summary>Picks the 2D or the 3D query each time, by the engine's controller mode, so one CombatWorld serves both.</summary>
  public sealed class ModeTargetQuery : ITargetQuery {
    readonly ITargetQuery q2, q3;

    public ModeTargetQuery ( ITargetQuery q2, ITargetQuery q3 ) { this.q2 = q2; this.q3 = q3; }

    public void QueryCircle ( Vec2 center, float radius, List<IDamageable> results ) {
      (CombatWorld.Is3D ? q3 : q2).QueryCircle(center, radius, results);
    }
  }

  /// <summary>
  /// One per scene. Builds the shared WeaponServices (target query + projectile manager), hands out entity ids,
  /// registers the default enemy weapon, and ticks projectiles. Put it on any object, for example the EngineBootstrap one.
  /// </summary>
  [DefaultExecutionOrder(-900)]   // after EngineBootstrap (-1000), before player and enemies
  public sealed class CombatWorld : MonoBehaviour {
    public const int TeamPlayer = 0;
    public const int TeamEnemy = 1;

    /// <summary>Weapon id of the built-in "Beast Claw" that enemies use by default.</summary>
    public const int BeastClawId = EnemyWeapons.BeastClaw;
    /// <summary>Jedburg's quick, light swings.</summary>
    public const int FrenzyId = 190;   // 100-105 are EnemyWeapons

    public static CombatWorld Instance { get; private set; }
    public static WeaponServices Services { get { return Instance != null ? Instance.services : null; } }

    /// <summary>True while the engine runs the 3D controller: positions are (x, z) and visuals sit in 3D space.</summary>
    public static bool Is3D {
      get { var e = EngineBootstrap.Engine; return e != null && e.ControllerMode == ControllerMode.ThirdPerson3D; }
    }

    /// <summary>The 3D player and enemies call this so a scene works without anyone remembering to place a CombatWorld.</summary>
    public static CombatWorld EnsureExists () {
      if(Instance == null) new GameObject("CombatWorld").AddComponent<CombatWorld>();
      return Instance;
    }

    [Tooltip("Which physics layers weapons can hit. Leave on Everything unless you have a dedicated layer.")]
    public LayerMask targetLayers = ~0;

    [Tooltip("Optional. A prefab spawned for each projectile (bows, staves). Without one projectiles still work but are invisible in play (they draw as gizmos in the Scene view).")]
    public GameObject projectilePrefab;

    static int nextId = 1000;
    public static int NextEntityId () { return nextId++; }

    WeaponServices services;
    readonly Dictionary<int, Transform> visuals = new Dictionary<int, Transform>();

    void Awake () {
      Instance = this;

      var query = new ModeTargetQuery(new Physics2DTargetQuery(targetLayers), new Physics3DTargetQuery(targetLayers));
      services = new WeaponServices { Query = query };
      services.Projectiles = new ProjectileManager(query);
      services.Projectiles.Spawned += OnProjectileSpawned;
      services.Projectiles.Removed += OnProjectileRemoved;

      RegisterEnemyWeapons(EngineBootstrap.Engine);
    }

    void OnDestroy () {
      if(Instance == this) Instance = null;
    }

    void Update () {
      var e = EngineBootstrap.Engine;
      if(e != null && e.UiBlocking) return;   // freeze shots during dialogue and menus, like everything else
      services.Projectiles.Tick(Time.deltaTime);
    }

    void LateUpdate () {
      var active = services.Projectiles.Active;
      for(int i = 0; i < active.Count; i++) {
        Transform t;
        if(visuals.TryGetValue(active[i].Id, out t) && t != null) {
          // 2D: the weapon system's (x, y) is the world's (x, y). 3D: it is the ground plane (x, z), height is left alone.
          if(Is3D) t.position = new Vector3(active[i].Position.X, t.position.y, active[i].Position.Y);
          else t.position = new Vector3(active[i].Position.X, active[i].Position.Y, t.position.z);
        }
      }
    }

    void OnProjectileSpawned ( Projectile p ) {
      if(projectilePrefab == null) return;
      GameObject go;
      if(Is3D) {
        // Fired from about chest height, pointing along the ground-plane direction.
        go = Instantiate(projectilePrefab, new Vector3(p.Position.X, 1f, p.Position.Y), Quaternion.identity);
        var flat = new Vector3(p.Direction.X, 0f, p.Direction.Y);
        if(flat.sqrMagnitude > 0.0001f) go.transform.rotation = Quaternion.LookRotation(flat);
      } else {
        go = Instantiate(projectilePrefab, new Vector3(p.Position.X, p.Position.Y, 0f), Quaternion.identity);
        float angle = Mathf.Atan2(p.Direction.Y, p.Direction.X) * Mathf.Rad2Deg;
        go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
      }
      visuals[p.Id] = go.transform;
    }

    void OnProjectileRemoved ( Projectile p ) {
      Transform t;
      if(visuals.TryGetValue(p.Id, out t)) {
        if(t != null) Destroy(t.gameObject);
        visuals.Remove(p.Id);
      }
    }

    static void RegisterEnemyWeapons ( GameCore.GameEngine engine ) {
      if(engine == null) return;

      // Elite Rend, Brute Slam, Titan Cleave and Titan Fury (ids 101 to 104). Skips any that are already registered.
      EnemyWeapons.RegisterTiered(engine.WeaponDb);

      WeaponData existing;
      if(!engine.WeaponDb.TryGet(FrenzyId, out existing)) {
        // A short wind-up and almost no rest: about two and a half swings for every one Beast Claw makes.
        engine.WeaponDb.Register(new WeaponData {
          Id = FrenzyId,
          DisplayName = "Frenzy",
          Type = WeaponType.Dagger,
          BaseDamage = 4f,
          DamagePerLevel = 1f,
          AttackSpeed = 1f,
          Combo = new List<AttackStep>
            {
              new AttackStep
              {
                Style = AttackStyle.Swing, DamageMultiplier = 1f, WindUp = 0.25f, Recovery = 0.2f, ComboWindow = 0f,
                Shape = new AttackShape { Kind = ShapeKind.Cone, Range = 1.3f, ArcDegrees = 110f }
              }
            }
        });
      }

      if(engine.WeaponDb.TryGet(BeastClawId, out existing)) return;

      // One slow, telegraphed swipe: long wind-up so the player has time to roll through it.
      engine.WeaponDb.Register(new WeaponData {
        Id = BeastClawId,
        DisplayName = "Beast Claw",
        Type = WeaponType.Dagger,
        BaseDamage = 5f,
        DamagePerLevel = 1f,
        AttackSpeed = 1f,
        Combo = new List<AttackStep>
          {
                    new AttackStep
                    {
                        Style = AttackStyle.Swing, DamageMultiplier = 1f, WindUp = 0.4f, Recovery = 0.7f, ComboWindow = 0f,
                        Shape = new AttackShape { Kind = ShapeKind.Cone, Range = 1.2f, ArcDegrees = 110f }
                    }
                }
      });
    }

    void OnDrawGizmos () {
      if(services == null) return;
      Gizmos.color = Color.yellow;
      var active = services.Projectiles.Active;
      for(int i = 0; i < active.Count; i++)
        Gizmos.DrawWireSphere(new Vector3(active[i].Position.X, active[i].Position.Y, 0f), active[i].Radius);
    }
  }
}
