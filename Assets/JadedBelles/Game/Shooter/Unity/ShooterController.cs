using System.Collections.Generic;
using Characters;
using Game.Shooter;
using Game.Weapons;
using GameCore;
using UnityEngine;
using UnityEngine.Rendering;

namespace GameUnity.Shooter
{
    /// <summary>
    /// The shooter module. Add it to the 3D player (Tools > Journey3D > Add shooter module) and you get:
    ///   FPS / third-person views (V), aim down (right mouse), reload (R), next weapon (G), and attack (left mouse) that
    ///   draws a bow, throws a boomerang or fires a gun when that is what you hold. Other weapons swing as before.
    /// Which weapons are ranged, and how they feel, is in Game.Shooter.RangedProfiles. Without this component nothing changes.
    /// </summary>
    [RequireComponent(typeof(PlayerController3D))]
    [DefaultExecutionOrder(10)]     // after the player moved, before the camera
    public sealed class ShooterController : MonoBehaviour, IAmmoSource
    {
        [Header("View")]
        public ViewMode view = ViewMode.ThirdPerson;
        [Tooltip("Camera offset in third person while holding a ranged weapon: x = right, y = up.")]
        public Vector2 shoulder = new Vector2(0.65f, 0.1f);
        public float shoulderDistance = 0.65f;      // share of the orbit camera's distance
        public float aimDistance = 0.45f;
        public float firstPersonFov = 75f;
        public float aimFov = 48f;
        [Tooltip("Move speed share while drawing, winding up or aiming.")]
        [Range(0.1f, 1f)] public float aimMoveFactor = 0.6f;

        [Header("Keys")]
        public KeyCode viewKey = KeyCode.V;
        public KeyCode reloadKey = KeyCode.R;
        public KeyCode nextWeaponKey = KeyCode.G;
        public int aimMouseButton = 1;

        [Header("Boomerang")]
        [Tooltip("Bag item id of the blade to swing while the boomerang is out. Empty = your strongest melee weapon in the bag.")]
        public string sideWeaponItemId;

        [Header("Arrows")]
        public bool recoverArrows = true;
        public float stuckArrowSeconds = 30f;
        public int maxStuckArrows = 40;

        public RangedCore Core { get; private set; }
        /// <summary>The held weapon's shooter settings, or null for a melee weapon.</summary>
        public RangedProfile Profile { get { return Core.Profile; } }
        public bool Aiming { get; private set; }

        /// <summary>A hit by the player: where, how much, headshot, kill. The HUD shows it.</summary>
        public event System.Action<Vector3, float, bool, bool> HitLanded;

        PlayerController3D player;
        PlayerCombat3D combat;
        PlayerTargeting3D targeting;
        PhysicsTracer tracer;
        readonly System.Random rng = new System.Random();

        WeaponInstance held;
        WeaponController side;
        WeaponSocket socket;
        readonly Dictionary<int, int> magazines = new Dictionary<int, int>();   // weapon instance id -> rounds loaded

        bool uiAim, uiReload, uiView, uiNext, focusing, started, restoreHand;

        class Arrow { public ArrowFlight flight; public WeaponInstance weapon; public Transform visual; }
        class Stuck { public Transform visual; public Collider on; public Vector3 localPos; public Quaternion localRot; public float age; public bool inTarget; }
        readonly List<Arrow> arrows = new List<Arrow>();
        readonly List<Stuck> stuck = new List<Stuck>();

        BoomerangFlight boomerang;
        WeaponInstance boomerangWeapon;
        Transform boomerangVisual;
        readonly List<TraceHit> hits = new List<TraceHit>();

        // The hit being applied right now, so the weapon's Hit event knows where it landed and whether it was a head.
        Vector3 hitPoint;
        bool hitWasCritSpot, applying;

        readonly Dictionary<Renderer, ShadowCastingMode> hidden = new Dictionary<Renderer, ShadowCastingMode>();
        GameObject viewModel;
        RangedKind? viewModelKind;

        // ------------------------------------------------------------------ setup

        void Awake()
        {
            player = GetComponent<PlayerController3D>();
            Core = new RangedCore(this);
            Core.Fired += OnFired;
            Core.DryFired += () => Toast(Profile != null && Profile.Kind == RangedKind.Bow ? "Out of arrows." : "Out of ammo.");
            tracer = new PhysicsTracer(transform);
            RegisterDefault(ExampleWeapons.HuntingBow, RangedProfile.Bow());
            RegisterDefault(ExampleWeapons.Boomerang, RangedProfile.Boomerang());
            RegisterDefault(ExampleWeapons.Pistol, RangedProfile.Pistol());
        }

        static void RegisterDefault(int id, RangedProfile p)
        {
            if (!RangedProfiles.IsRanged(id)) RangedProfiles.Register(id, p);   // your own registration wins
        }

        void Start()
        {
            combat = GetComponent<PlayerCombat3D>();    // PlayerController3D added these in its Awake
            targeting = GetComponent<PlayerTargeting3D>();
            socket = GetComponent<WeaponSocket>();
            if (combat == null) { Debug.LogError("ShooterController needs PlayerCombat3D.", this); enabled = false; return; }

            side = new WeaponController(combat.Combatant, CombatWorld.Services);
            side.AttackStarted += (step, combo) => combat.Puppet.PlayAttack(step, combo, side.AttackSpeed);
            side.Hit += OnWeaponHit;
            combat.Weapon.Hit += OnWeaponHit;
            if (GetComponent<ShooterHud>() == null) gameObject.AddComponent<ShooterHud>();
            started = true;
            Hook();
        }

        void OnEnable() { if (started) Hook(); }

        void Hook()
        {
            player.InputFilter = Filter;
            if (player.cameraRig == null)
                Debug.LogWarning("ShooterController: PlayerController3D has no Camera Rig, so there is no FPS view or aiming.", this);
        }

        void OnDisable()
        {
            if (player != null) { player.InputFilter = null; StopFocus(); }
            Core.Cancel();
            if (gameObject.scene.isLoaded) EndBoomerang();     // not during scene teardown, which must not create objects
            foreach (var a in arrows) if (a.visual != null) Destroy(a.visual.gameObject);
            arrows.Clear();
            ResetCamera();
            ShowBody();
            SetViewModel(null);
        }

        void OnDestroy()
        {
            if (side != null) side.Hit -= OnWeaponHit;
            if (combat != null && combat.Weapon != null) combat.Weapon.Hit -= OnWeaponHit;
            if (boomerangVisual != null) Destroy(boomerangVisual.gameObject);
            foreach (var s in stuck) if (s.visual != null) Destroy(s.visual.gameObject);
        }

        // ------------------------------------------------------------------ for touch buttons

        public void SetAim(bool on) { uiAim = on; }
        public void PressReload() { uiReload = true; }
        public void ToggleView() { uiView = true; }
        public void NextWeapon() { uiNext = true; }

        // ------------------------------------------------------------------ ammo

        public int Count(string itemId)
        {
            var e = EngineBootstrap.Engine;
            return e != null ? e.Inventory.Bag.CountOf(itemId) : 0;
        }

        public bool TryTake(string itemId, int amount)
        {
            var e = EngineBootstrap.Engine;
            return e != null && e.Inventory.Bag.Remove(itemId, amount);
        }

        // ------------------------------------------------------------------ input, called by PlayerController3D before its core

        PlayerInput Filter(PlayerInput input)
        {
            SyncWeapon();

            var engine = EngineBootstrap.Engine;
            bool menu = PlayerInputSource3D.MenuOpen || player.Core.Locked || combat.IsDead;
            bool aimKey = uiAim, viewPressed = uiView, reloadPressed = uiReload, nextPressed = uiNext;
            uiView = uiReload = uiNext = false;
#if ENABLE_LEGACY_INPUT_MANAGER
            aimKey |= Input.GetMouseButton(aimMouseButton);
            viewPressed |= Input.GetKeyDown(viewKey);
            reloadPressed |= Input.GetKeyDown(reloadKey);
            nextPressed |= Input.GetKeyDown(nextWeaponKey);
#endif
            aimKey |= Pad.Aim;
            viewPressed |= Pad.ToggleView;
            reloadPressed |= Pad.Reload;
            nextPressed |= Pad.NextWeapon;
            if (menu)
            {
                Aiming = false;
                Core.Cancel();
                return input;
            }

            if (viewPressed) view = view == ViewMode.FirstPerson ? ViewMode.ThirdPerson : ViewMode.FirstPerson;
            if (nextPressed && engine != null) { EquipNext(engine); SyncWeapon(); }

            bool ranged = Profile != null;
            Aiming = ranged && aimKey && Core.State != RangedState.Thrown;
            UpdateFocus(ranged || view == ViewMode.FirstPerson);

            if (!ranged) return input;

            bool stunned = input.Roll || player.Core.State == PlayerState.Roll || player.Core.State == PlayerState.Hurt;
            if (stunned) Core.Cancel();
            else
            {
                if (reloadPressed) Core.Reload();
                Core.Update(Time.deltaTime, input.Attack, Aiming);
            }

            // Attack only reaches the sword code while the boomerang is out and there is a blade to swing.
            if (Core.State != RangedState.Thrown || side.Weapon == null) input.Attack = false;

            if (Aiming || Core.State == RangedState.Drawing)
            {
                input.MoveX *= aimMoveFactor;
                input.MoveY *= aimMoveFactor;
                input.Sprint = false;
            }
            return input;
        }

        // Shooters face where they look. A lock-on target still wins.
        void UpdateFocus(bool faceCamera)
        {
            if (targeting != null && targeting.Target != null) { focusing = false; return; }
            if (!faceCamera || player.cameraRig == null) { StopFocus(); return; }
            float yaw = player.cameraRig.Yaw * Mathf.Deg2Rad;
            player.Core.SetFocus(Mathf.Sin(yaw), Mathf.Cos(yaw));
            focusing = true;
        }

        void StopFocus()
        {
            if (!focusing) return;
            focusing = false;
            if (targeting == null || targeting.Target == null) player.Core.ClearFocus();
        }

        // ------------------------------------------------------------------ weapons

        void SyncWeapon()
        {
            var now = combat.Weapon.Weapon;
            if (ReferenceEquals(now, held)) return;
            if (held != null && Profile != null && Profile.Kind == RangedKind.Gun) magazines[held.InstanceId] = Core.Loaded;
            EndBoomerang();
            held = now;

            RangedProfile profile = null;
            if (now != null) RangedProfiles.TryGet(now.Data.Id, out profile);
            int loaded;
            if (now == null || !magazines.TryGetValue(now.InstanceId, out loaded)) loaded = -1;
            Core.Equip(profile, loaded);
        }

        void EquipNext(GameEngine engine)
        {
            var bag = new List<WeaponInstance>(engine.Gear.AllInBag);
            bag.RemoveAll(w => combat.Combatant.Level < w.Data.RequiredLevel);
            if (bag.Count == 0) return;
            bag.Sort((a, b) => a.InstanceId.CompareTo(b.InstanceId));
            int current = held != null ? held.InstanceId : -1;
            var next = bag.Find(w => w.InstanceId > current) ?? bag[0];
            engine.Gear.EquipFromBag(combat.Weapon, next);
        }

        // The side blade stays in the bag (so saving never loses it); the side controller only swings it.
        WeaponInstance PickSideWeapon()
        {
            var engine = EngineBootstrap.Engine;
            if (engine == null) return null;
            WeaponInstance best = null;
            foreach (var w in engine.Gear.AllInBag)
            {
                if (!IsMelee(w.Data) || combat.Combatant.Level < w.Data.RequiredLevel) continue;
                if (!string.IsNullOrEmpty(sideWeaponItemId) && engine.Gear.ItemIdFor(w.Data.Id) != sideWeaponItemId) continue;
                if (best == null || w.BaseDamage > best.BaseDamage) best = w;
            }
            return best;
        }

        static bool IsMelee(WeaponData data)
        {
            return !RangedProfiles.IsRanged(data.Id) && data.Combo.Count > 0 && data.Combo[0].Style != AttackStyle.Projectile;
        }

        // ------------------------------------------------------------------ firing

        Vector3 Chest { get { return transform.position + Vector3.up * 1.4f; } }

        Camera ViewCamera { get { return player.cameraRig != null ? player.cameraRig.GetComponent<Camera>() : Camera.main; } }

        /// <summary>The point under the crosshair (or the locked target), which every shot heads for.</summary>
        public Vector3 AimPoint()
        {
            if (targeting != null && targeting.Target != null)
            {
                var c = targeting.Target.GetComponent<Collider>();
                return c != null ? c.bounds.center : targeting.Target.transform.position + Vector3.up;
            }

            var cam = ViewCamera;
            if (cam == null) return Chest + player.modelRoot.forward * 30f;
            var origin = cam.transform.position;
            var dir = cam.transform.forward;
            origin += dir * Mathf.Max(0f, Vector3.Dot(Chest - origin, dir));   // ignore things between camera and player

            float range = Mathf.Max(60f, Profile != null ? Profile.Range : 0f);
            hits.Clear();
            tracer.Trace(origin.ToShooter(), (origin + dir * range).ToShooter(), 0f, hits);
            return hits.Count > 0 ? hits[0].Point.ToUnity() : origin + dir * range;
        }

        Vector3 Muzzle()
        {
            var cam = ViewCamera;
            if (view == ViewMode.FirstPerson && cam != null)
                return cam.transform.TransformPoint(new Vector3(0.15f, -0.12f, 0.45f));
            var facing = Quaternion.Euler(0f, player.Core.YawDegrees, 0f);
            return Chest + facing * new Vector3(0.25f, 0f, 0.55f);
        }

        void OnFired(ShotRequest shot)
        {
            var weapon = held;
            if (weapon == null) return;

            var aim = AimPoint();
            var muzzle = Muzzle();
            var dir = aim - muzzle;
            if (dir.sqrMagnitude < 0.04f) dir = player.modelRoot.forward;
            var p = shot.Profile;

            // Is there a wall or a target between the body and the muzzle? Then the shot starts from the body.
            hits.Clear();
            tracer.Trace(Chest.ToShooter(), muzzle.ToShooter(), 0f, hits);
            if (hits.Count > 0) { muzzle = Chest; dir = aim - Chest; }

            switch (p.Kind)
            {
                case RangedKind.Gun:
                    FireGun(weapon, shot, muzzle, dir);
                    break;

                case RangedKind.Bow:
                    var flight = new ArrowFlight(p, muzzle.ToShooter(), dir.normalized.ToShooter(), shot.Charge);
                    var visual = ShooterVisuals.Arrow().transform;
                    visual.SetPositionAndRotation(muzzle, Quaternion.LookRotation(dir));
                    arrows.Add(new Arrow { flight = flight, weapon = weapon, visual = visual });
                    break;

                case RangedKind.Boomerang:
                    float range = Mathf.Min(BoomerangFlight.RangeFor(p, shot.Charge), Mathf.Max(2f, dir.magnitude));
                    boomerang = new BoomerangFlight(p, muzzle.ToShooter(), dir.normalized.ToShooter(), range);
                    boomerangWeapon = weapon;
                    boomerangVisual = ShooterVisuals.Boomerang().transform;
                    boomerangVisual.position = muzzle;
                    side.Equip(PickSideWeapon());
                    combat.SwingWeapon = side;
                    if (socket != null) socket.ShowInstead(side.Weapon);
                    break;
            }
        }

        void FireGun(WeaponInstance weapon, ShotRequest shot, Vector3 muzzle, Vector3 dir)
        {
            var p = shot.Profile;
            var spread = ShotMath.Spread(dir.ToShooter(), shot.SpreadDegrees, rng);
            var end = muzzle + spread.ToUnity() * p.Range;

            hits.Clear();
            tracer.Trace(muzzle.ToShooter(), end.ToShooter(), p.HitRadius, hits);
            if (hits.Count > 0)
            {
                var h = hits[0];
                end = h.Point.ToUnity();
                Apply(weapon, h, p.DamageMultiplier * p.Falloff(h.Distance), p.Knockback, spread);
            }

            DrawTracer(muzzle, end);
            if (player.cameraRig != null)
                player.cameraRig.Kick(p.RecoilPitch * (Aiming ? 0.6f : 1f), Random.Range(-p.RecoilYaw, p.RecoilYaw));
        }

        static void DrawTracer(Vector3 from, Vector3 to)
        {
            var d = to - from;
            if (d.magnitude < 0.1f) return;
            var holder = new GameObject("Tracer");
            holder.transform.SetPositionAndRotation(from, Quaternion.LookRotation(d));
            ShooterVisuals.Part(holder.transform, new Vector3(0f, 0f, d.magnitude * 0.5f), new Vector3(0.015f, 0.015f, d.magnitude), new Color(1f, 0.85f, 0.4f));
            Destroy(holder, 0.04f);
        }

        void Apply(WeaponInstance weapon, TraceHit hit, float multiplier, float knockback, Vec3 direction)
        {
            if (hit.Target == null) return;
            hitPoint = hit.Point.ToUnity();
            hitWasCritSpot = hit.Multiplier > 1f;
            applying = true;
            combat.Weapon.ApplyHit(weapon, hit.Target, multiplier * hit.Multiplier, knockback, ShotMath.Flat(direction));
            applying = false;
        }

        void OnWeaponHit(DamageResult r)
        {
            if (HitLanded == null || r.Target == null) return;
            var at = applying ? hitPoint : new Vector3(r.Target.Position.X, transform.position.y + 1.2f, r.Target.Position.Y);
            HitLanded(at, r.Amount, applying && hitWasCritSpot, !r.Target.IsAlive);
        }

        // ------------------------------------------------------------------ every frame

        void Update()
        {
            if (!started) return;
            var engine = EngineBootstrap.Engine;
            if (restoreHand)
            {
                restoreHand = false;
                if (socket != null) socket.ShowInstead(combat.Weapon.Weapon);
            }
            if (combat.IsDead) { Core.Cancel(); EndBoomerang(); }     // shots already in the air carry on
            if (engine != null && (engine.UiBlocking || engine.Conversation.Active)) return;   // shots freeze with everything else

            SyncWeapon();
            side.Tick(Time.deltaTime);
            TickArrows();
            TickBoomerang();
            TickStuck(engine);
        }

        void TickArrows()
        {
            for (int i = arrows.Count - 1; i >= 0; i--)
            {
                var a = arrows[i];
                TraceHit hit;
                bool struck = a.flight.Tick(Time.deltaTime, tracer, out hit);
                var velocity = a.flight.Velocity.ToUnity();
                if (a.visual != null)
                {
                    a.visual.position = a.flight.Position.ToUnity();
                    if (velocity.sqrMagnitude > 0.01f) a.visual.rotation = Quaternion.LookRotation(velocity);
                }

                if (struck)
                {
                    Apply(a.weapon, hit, a.flight.DamageScale, a.flight.Profile.Knockback, a.flight.Velocity);
                    Stick(a.visual, hit.Anchor as Collider, hit.Target != null);
                }
                else if (a.flight.Alive) continue;
                else if (a.visual != null) Destroy(a.visual.gameObject);

                arrows.RemoveAt(i);
            }
        }

        void Stick(Transform visual, Collider on, bool inTarget)
        {
            if (visual == null) return;
            if (on == null) { Destroy(visual.gameObject); return; }
            stuck.Add(new Stuck
            {
                visual = visual, on = on, inTarget = inTarget,
                localPos = on.transform.InverseTransformPoint(visual.position),
                localRot = Quaternion.Inverse(on.transform.rotation) * visual.rotation
            });
            if (stuck.Count > maxStuckArrows) RemoveStuck(0);
        }

        void TickStuck(GameEngine engine)
        {
            for (int i = stuck.Count - 1; i >= 0; i--)
            {
                var s = stuck[i];
                s.age += Time.deltaTime;
                if (s.visual == null || s.age > stuckArrowSeconds) { RemoveStuck(i); continue; }

                if (s.on != null && s.on.enabled && s.on.gameObject.activeInHierarchy)
                {
                    s.visual.position = s.on.transform.TransformPoint(s.localPos);
                    s.visual.rotation = s.on.transform.rotation * s.localRot;
                }
                else if (s.inTarget)
                {
                    // The target died or was pooled: the arrow drops to the floor, where it can be picked up.
                    RaycastHit ground;
                    if (!Physics.Raycast(s.visual.position + Vector3.up * 0.2f, Vector3.down, out ground, 10f, tracer.mask, QueryTriggerInteraction.Ignore))
                    {
                        RemoveStuck(i);
                        continue;
                    }
                    s.inTarget = false;
                    s.on = ground.collider;
                    s.visual.position = ground.point + Vector3.up * 0.03f;
                    s.visual.rotation = Quaternion.Euler(0f, s.visual.eulerAngles.y, 0f);
                    s.localPos = s.on.transform.InverseTransformPoint(s.visual.position);
                    s.localRot = Quaternion.Inverse(s.on.transform.rotation) * s.visual.rotation;
                }
                else { RemoveStuck(i); continue; }

                if (!recoverArrows || s.inTarget || s.age < 0.5f || engine == null) continue;
                var d = s.visual.position - transform.position;
                if (d.x * d.x + d.z * d.z > 1.44f || d.y < -0.5f || d.y > 2.2f) continue;
                if (engine.Inventory.Bag.Add("arrow", 1) == 0) RemoveStuck(i);
            }
        }

        void RemoveStuck(int i)
        {
            if (stuck[i].visual != null) Destroy(stuck[i].visual.gameObject);
            stuck.RemoveAt(i);
        }

        void TickBoomerang()
        {
            if (boomerang == null) return;
            hits.Clear();
            var before = boomerang.Position;
            boomerang.Tick(Time.deltaTime, Chest.ToShooter(), tracer, hits);
            var travel = boomerang.Position - before;
            foreach (var h in hits)
                Apply(boomerangWeapon, h, boomerang.Profile.DamageMultiplier, boomerang.Profile.Knockback, travel);

            if (boomerangVisual != null)
            {
                boomerangVisual.position = boomerang.Position.ToUnity();
                boomerangVisual.Rotate(0f, 1400f * Time.deltaTime, 0f, Space.World);
            }
            if (boomerang.Caught) EndBoomerang();
        }

        // Caught, or recalled because the player switched weapons, died or left 3D. A side swing in progress still lands.
        void EndBoomerang()
        {
            if (boomerang == null) return;
            boomerang = null;
            if (boomerangVisual != null) Destroy(boomerangVisual.gameObject);
            Core.Caught();
            if (combat == null) return;
            combat.SwingWeapon = null;
            // Unity will not let a model be parented while this object is being switched off (2D/3D toggle): do it on return.
            if (!gameObject.activeInHierarchy) restoreHand = true;
            else if (socket != null) socket.ShowInstead(combat.Weapon.Weapon);
        }

        // ------------------------------------------------------------------ camera, body and hands

        void LateUpdate()
        {
            var rig = player.cameraRig;
            if (rig == null) return;
            var engine = EngineBootstrap.Engine;
            if (!rig.isActiveAndEnabled || (engine != null && engine.CutsceneActive))
            {
                ShowBody();
                SetViewModel(null);
                return;
            }

            bool fps = view == ViewMode.FirstPerson;
            bool ranged = Profile != null;
            rig.firstPerson = fps;
            rig.freeAim = ranged;
            rig.shoulderOffset = !fps && ranged ? shoulder : Vector2.zero;
            rig.distanceScale = fps || !ranged ? 1f : Aiming ? aimDistance : shoulderDistance;
            rig.fovOverride = Aiming ? aimFov : fps ? firstPersonFov : 0f;

            if (fps)
            {
                HideBody();
                SetViewModel(held != null ? (RangedKind?)(ranged ? Profile.Kind : RangedKind.Gun) : null);
                PoseViewModel(ranged);
            }
            else
            {
                ShowBody();
                SetViewModel(null);
            }
        }

        void ResetCamera()
        {
            var rig = player != null ? player.cameraRig : null;
            if (rig == null) return;
            rig.firstPerson = rig.freeAim = false;
            rig.shoulderOffset = Vector2.zero;
            rig.distanceScale = 1f;
            rig.fovOverride = 0f;
        }

        // First person keeps the body's shadow but does not draw it, so the camera is not inside a head.
        void HideBody()
        {
            foreach (var r in player.modelRoot.GetComponentsInChildren<Renderer>())
            {
                if (!hidden.ContainsKey(r)) hidden[r] = r.shadowCastingMode;
                r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            }
        }

        void ShowBody()
        {
            if (hidden.Count == 0) return;
            foreach (var kv in hidden) if (kv.Key != null) kv.Key.shadowCastingMode = kv.Value;
            hidden.Clear();
        }

        void SetViewModel(RangedKind? kind)
        {
            // A melee weapon has no profile and is shown as a blade; the name tells a blade from a gun.
            if (kind == viewModelKind && (kind == null || (viewModel != null && viewModel.name == ViewModelName()))) return;
            if (viewModel != null) Destroy(viewModel);
            viewModel = null;
            viewModelKind = kind;
            var cam = ViewCamera;
            if (kind == null || cam == null) return;

            viewModel = new GameObject(ViewModelName());
            viewModel.transform.SetParent(cam.transform, false);
            var t = viewModel.transform;
            if (Profile == null)
                ShooterVisuals.Part(t, new Vector3(0f, 0.2f, 0f), new Vector3(0.04f, 0.6f, 0.015f), ShooterVisuals.Steel);
            else if (kind == RangedKind.Bow)
            {
                ShooterVisuals.Part(t, Vector3.zero, new Vector3(0.025f, 0.7f, 0.04f), ShooterVisuals.Wood);
                ShooterVisuals.Part(t, new Vector3(0f, 0f, -0.05f), new Vector3(0.006f, 0.66f, 0.006f), ShooterVisuals.Steel);
            }
            else if (kind == RangedKind.Boomerang)
            {
                ShooterVisuals.Part(t, new Vector3(0f, 0.1f, 0f), new Vector3(0.06f, 0.26f, 0.02f), ShooterVisuals.Wood);
                ShooterVisuals.Part(t, new Vector3(-0.1f, 0.22f, 0f), new Vector3(0.24f, 0.06f, 0.02f), ShooterVisuals.Wood);
            }
            else
                ShooterVisuals.Part(t, Vector3.zero, new Vector3(0.05f, 0.07f, 0.26f), ShooterVisuals.Steel);
        }

        string ViewModelName() { return Profile == null ? "ViewModelBlade" : "ViewModel" + Profile.Kind; }

        void PoseViewModel(bool ranged)
        {
            if (viewModel == null) return;
            // While the boomerang is out the hand holds the side blade, or nothing.
            bool thrown = Core.State == RangedState.Thrown;
            bool show = !thrown || side.Weapon != null;
            foreach (var r in viewModel.GetComponentsInChildren<Renderer>()) r.enabled = show;

            float draw = Core.State == RangedState.Drawing ? Core.Charge : 0f;
            var pos = new Vector3(Aiming ? 0.08f : 0.26f, -0.22f, 0.55f - 0.12f * draw);
            var rot = Quaternion.identity;
            if (side.State != AttackState.Idle) rot = Quaternion.Euler(60f, -30f, 20f);
            viewModel.transform.localPosition = Vector3.Lerp(viewModel.transform.localPosition, pos, 20f * Time.deltaTime);
            viewModel.transform.localRotation = rot;
        }

        void Toast(string message)
        {
            var e = EngineBootstrap.Engine;
            if (e != null) e.ShowToast(message);
        }
    }
}
