using Characters;
using Game.Spawning;
using GameCore;
using GameModel;
using UnityEngine;

namespace GameUnity {
  /// <summary>
  /// An item lying in the world. Pops out of where it was dropped, then the player picks it up by walking close
  /// (a short magnet pull, then it goes into the bag). If the bag is full it stays on the ground and retries.
  ///
  ///   WorldPickup.Spawn(Items.rabbitMeat, 2, transform.position);
  ///
  /// With no prefab it builds a small tinted dot (colour from the item's kind) so it works before you have art.
  /// To use your own art, make a prefab with a SpriteRenderer and pass it as the prefab; WorldPickup is added to it.
  /// </summary>
  public sealed class WorldPickup : MonoBehaviour, IPoolable {
    [Tooltip("Close enough to be collected.")]
    public float collectRadius = 0.45f;
    [Tooltip("Inside this distance the item slides toward the player.")]
    public float magnetRadius = 1.6f;
    public float magnetSpeed = 7f;
    [Tooltip("Seconds after dropping before it can be collected (lets it pop out first).")]
    public float collectDelay = 0.4f;
    [Tooltip("Seconds before it disappears. 0 = never.")]
    public float lifetime = 90f;

    public Item Item { get; private set; }
    public int Amount { get; private set; }

    const float PopTime = 0.25f;
    const float PopDistance = 0.7f;

    static Sprite dotSprite;

    float age;
    float retryAt;
    float bobOffset;
    Vector3 from, to;
    bool billboard;
    Transform visual;
    Transform player;
    float nextFind;
    bool warnedNoPlayer;

    public static WorldPickup Spawn ( Item item, int amount, Vector3 at, GameObject prefab = null ) {
      if(item == null || amount < 1) return null;

      // From the spawn pool when the scene has a SpawnWorld; the old Instantiate path otherwise.
      GameObject go = SpawnWorld.Instance != null ? SpawnWorld.Spawn(prefab != null ? prefab : GetDotTemplate(), at) : null;
      bool pooled = go != null;
      if(!pooled) {
        go = prefab != null
            ? Instantiate(prefab, at, Quaternion.identity)
            : new GameObject("Pickup_" + item.Id);
      }
      go.transform.position = at;

      var p = go.GetComponent<WorldPickup>();
      if(p == null) {
        p = go.AddComponent<WorldPickup>();
        var po = go.GetComponent<PooledObject>();
        if(po != null) po.Cache();   // it now has an IPoolable the pool didn't know about
      }
      p.Init(item, amount, prefab == null);
      return p;
    }

    // The default look (a coloured dot) is pooled from one hidden template, since there is no prefab to key the pool on.
    static GameObject dotTemplate;

    static GameObject GetDotTemplate () {
      if(dotTemplate != null) return dotTemplate;
      dotTemplate = new GameObject("PickupTemplate");
      dotTemplate.SetActive(false);
      dotTemplate.AddComponent<WorldPickup>();
      return dotTemplate;
    }

    /// <summary>Pool hook: runs each time this pickup is put into the world, before Init gives it an item.</summary>
    public void OnSpawned ( SpawnRequest request ) {
      age = 0f;
      retryAt = 0f;
      nextFind = 0f;
      warnedNoPlayer = false;
      player = null;
      if(visual != null) visual.localPosition = Vector3.zero;
    }

    public void OnDespawned () { Item = null; Amount = 0; }

    void Init ( Item item, int amount, bool buildVisual ) {
      Item = item;
      Amount = amount;
      from = transform.position;
      var r = Random.insideUnitCircle * PopDistance;
      to = from + (Is3D ? new Vector3(r.x, 0f, r.y) : new Vector3(r.x, r.y, 0f));   // pop along the ground plane
      bobOffset = Random.value * 6.28f;

      // A 2D sprite (the default dot, or your prefab's) turns to face the camera in 3D, so it reads from any angle.
      billboard = Is3D && GetComponentInChildren<SpriteRenderer>(true) != null;

      if(!buildVisual) return;

      // A reused pickup already has its dot: only the size and tint change.
      SpriteRenderer sr;
      if(visual == null) {
        var v = new GameObject("Visual");
        v.transform.SetParent(transform, false);
        sr = v.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 10;
        visual = v.transform;
      } else sr = visual.GetComponent<SpriteRenderer>();

      billboard = Is3D;   // the dot is a 2D sprite: in 3D it turns to face the camera, on first use and on reuse alike
      visual.localScale = Vector3.one * (amount > 1 ? 0.4f : 0.3f);
      sr.sprite = GetDot();
      sr.color = TintFor(item.Kind);
    }

    void Update () {
      var engine = EngineBootstrap.Engine;
      if(engine != null && (engine.UiBlocking || engine.Conversation.Active)) return;

      age += Time.deltaTime;

      if(lifetime > 0f && age >= lifetime) { PooledObject.ReleaseOrDestroy(gameObject, DespawnReason.Cleared); return; }

      if(age < PopTime) {
        transform.position = Vector3.Lerp(from, to, age / PopTime);
        FaceCamera();
        return;
      }

      if(visual != null)
        visual.localPosition = new Vector3(0f, (Is3D ? 0.3f : 0f) + Mathf.Sin(Time.time * 4f + bobOffset) * 0.05f, 0f);
      FaceCamera();

      if(age < collectDelay || Time.time < retryAt) return;

      var target = GetPlayer();
      if(target == null) return;
      var combat = PlayerCombat.Instance;
      if(combat != null && combat.IsDead) return;

      Vector2 pos = GroundSpace.Of(transform.position);               // (x, y) in 2D, (x, z) in 3D
      Vector2 toPlayer = GroundSpace.Of(target.position) - pos;
      float dist = toPlayer.magnitude;

      if(dist <= magnetRadius && dist > 0.001f) {
        float step = Mathf.Min(dist, magnetSpeed * Time.deltaTime);
        Vector2 move = toPlayer / dist * step;
        transform.position += Is3D ? new Vector3(move.x, 0f, move.y) : new Vector3(move.x, move.y, 0f);
        dist -= step;
      }

      if(dist <= collectRadius) TryCollect(engine);
    }

    /// <summary>
    /// Just use the Transform of the Empty Player class, so
    /// pickups work whether or not the weapon system is on the player. Looks again at most once a second.
    /// </summary>
    Transform GetPlayer () {
      if(player != null) return player;
      if(Time.time < nextFind) return null;
      nextFind = Time.time + 1f;

      var boot = EngineBootstrap.Instance;
      var combat = PlayerCombat.Instance;
      if(boot != null && boot.player != null) player = boot.player;   // the 3D player (or whichever the bootstrap follows)
      else if(combat != null) player = combat.transform;
      else {
#if UNITY_2023_1_OR_NEWER
        var ctl = FindFirstObjectByType<Player>();
#else
                var ctl = FindObjectOfType<PlayerController>();
#endif
        if(ctl != null) player = ctl.transform;
      }

      if(player == null && !warnedNoPlayer) {
        warnedNoPlayer = true;
        Debug.LogWarning("WorldPickup: no player found (no PlayerCombat or PlayerController in the scene), so " + Item.Name + " can't be picked up.", this);
      }
      return player;
    }

    void TryCollect ( GameEngine engine ) {
      if(engine == null) return;

      // GiveLoot returns how many did NOT fit, and raises the quest Collect event for the ones that did.
      int left = engine.GiveLoot(Item, Amount);
      int taken = Amount - left;
      if(taken > 0) engine.ShowToast("+" + taken + " " + Item.Name);

      if(left <= 0) { PooledObject.ReleaseOrDestroy(gameObject, DespawnReason.Died); return; }

      Amount = left;
      retryAt = Time.time + 2f;   // bag full: stay put, and don't spam the "bag full" toast every frame
    }

    static bool Is3D {
      get {
        var e = EngineBootstrap.Engine;
        return e != null && e.ControllerMode == ControllerMode.ThirdPerson3D;
      }
    }

    void FaceCamera () {
      if(!billboard) return;
      var cam = Camera.main;
      if(cam != null) transform.rotation = Quaternion.Euler(0f, cam.transform.eulerAngles.y, 0f);
    }

    static Sprite GetDot () {
      if(dotSprite != null) return dotSprite;
      const int n = 16;
      var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
      float c = (n - 1) * 0.5f;
      for(int y = 0; y < n; y++)
        for(int x = 0; x < n; x++) {
          float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
          tex.SetPixel(x, y, d <= n * 0.5f - 0.5f ? Color.white : Color.clear);
        }
      tex.Apply();
      dotSprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
      return dotSprite;
    }

    static Color TintFor ( ItemKind kind ) {
      switch(kind) {
      case ItemKind.Material: return new Color(0.80f, 0.45f, 0.35f);
      case ItemKind.Consumable: return new Color(0.45f, 0.85f, 0.45f);
      case ItemKind.Weapon: return new Color(0.75f, 0.80f, 0.90f);
      case ItemKind.Quest: return new Color(1.00f, 0.85f, 0.30f);
      default: return Color.white;
      }
    }
  }
}