using System;
using System.Collections.Generic;
using Game.Core;
using Game.Spawning;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GameUnity {
  /// <summary>
  /// The Unity side of ISpawnHost: turns "create / activate / deactivate / destroy" into prefab instances.
  ///
  /// Parked instances live under an INACTIVE parent. That means a freshly built instance runs no Awake or OnEnable
  /// until it is first spawned, and parking one is just a re-parent, with no SetActive flip needed.
  /// </summary>
  public sealed class GameObjectSpawnHost : ISpawnHost<GameObject> {
    readonly Dictionary<SpawnKind, GameObject> prefabs = new Dictionary<SpawnKind, GameObject>();
    readonly Transform poolRoot;
    readonly Transform liveRoot;
    readonly Func<bool> is3D;

    /// <param name="poolRoot">An inactive object parked instances are put under.</param>
    /// <param name="liveRoot">Where spawned instances go (null = the scene root).</param>
    /// <param name="is3D">True when the ground plane is XZ (3D controller), false for XY.</param>
    public GameObjectSpawnHost ( Transform poolRoot, Transform liveRoot, Func<bool> is3D ) {
      this.poolRoot = poolRoot;
      this.liveRoot = liveRoot;
      this.is3D = is3D;
    }

    public void Register ( SpawnKind kind, GameObject prefab ) { prefabs[kind] = prefab; }

    public GameObject Create ( SpawnKind kind ) {
      GameObject prefab;
      if(!prefabs.TryGetValue(kind, out prefab) || prefab == null) {
        Debug.LogError("[Spawn] No prefab registered for " + kind + ".");
        return null;
      }

      var go = Object.Instantiate(prefab, poolRoot);   // inactive parent: nothing runs yet
      go.name = prefab.name;

      var po = go.GetComponent<PooledObject>();
      if(po == null) po = go.AddComponent<PooledObject>();
      po.Kind = kind;
      po.BasePosition = prefab.transform.position;
      po.BaseRotation = prefab.transform.rotation;
      po.BaseScale = prefab.transform.localScale;
      po.Cache();
      return go;
    }

    public void Activate ( GameObject go, SpawnRequest r ) {
      var po = go.GetComponent<PooledObject>();

      go.transform.SetParent(liveRoot, false);        // leaving the inactive root: Awake/OnEnable run now
      if(!go.activeSelf) go.SetActive(true);         // a prefab saved switched off

      Vector3 b = po.BasePosition;
      Vector3 pos;
      if(is3D()) {
        // Y used to be the prefab asset's own height, which put spawns under any raised ground.
        // Probe for the ground just above the spawner instead, and keep the prefab's pivot offset.
        float probeY = b.y;
        var world = SpawnWorld.Instance;
        float h;
        if(world != null && r.Source != null && world.SourceHeights.TryGetValue(r.Source, out h)) probeY = h;

        float y;
        var origin = new Vector3(r.Position.X, probeY + 2f, r.Position.Y);
        if(Physics.Raycast(origin, Vector3.down, out var hit, 20f, ~0, QueryTriggerInteraction.Ignore))
          y = hit.point.y + b.y;
        else
          y = probeY + b.y;   // no ground found: at least use the spawner's height
        pos = new Vector3(r.Position.X, y, r.Position.Y);
      } else {
        pos = new Vector3(r.Position.X, r.Position.Y, b.z);
      }
      po.Place(pos, po.BaseRotation);
      po.IsSpawned = true;

      var list = po.Poolables;
      for(int i = 0; i < list.Length; i++) list[i].OnSpawned(r);
    }

    public void Deactivate ( GameObject go ) {
      if(go == null) return;
      var po = go.GetComponent<PooledObject>();
      if(po != null) {
        if(po.IsSpawned) {
          var list = po.Poolables;
          for(int i = 0; i < list.Length; i++) list[i].OnDespawned();
        }
        po.IsSpawned = false;
      }
      go.transform.SetParent(poolRoot, false);        // inactive parent: OnDisable runs, nothing updates
    }

    public void Destroy ( GameObject go ) {
      if(go != null) Object.Destroy(go);
    }

    public Vec2 GetPosition ( GameObject go ) {
      if(go == null) return Vec2.Zero;
      var p = go.transform.position;
      return is3D() ? new Vec2(p.x, p.z) : new Vec2(p.x, p.y);
    }
  }
}