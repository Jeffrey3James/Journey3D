using System;
using Game.Abilities;
using Game.Combat;
using Game.Progression;
using UnityEngine;
using Game.Core;

namespace GameUnity
{
    /// <summary>
    /// Puts the ability system on the player. Add it to the player object (or any object in the scene).
    /// It finds the player's combatant by itself (2D or 3D), builds the mana pool, the hotbar and the caster, and ticks them
    /// while the game is not paused. Keys 1-4 cast the hotbar slots.
    ///
    /// Abilities come from the skill tree (call Bind(skillTreeState) once the game has one) and from direct grants.
    /// For testing, list ability ids under "Grant on start" (for example ability.stilldawn).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerAbilities : MonoBehaviour, ICasterMover, ICasterBody, IStatSource
    {
        string IStatSource.StatSourceName { get { return "Test buffs"; } }

        public static PlayerAbilities Instance { get; private set; }

        [Header("Testing")]
        [Tooltip("Ability ids unlocked on start, without the skill tree. e.g. ability.stilldawn, ability.thread, ability.iron_stance, ability.aura_pulse")]
        public string[] grantOnStart = new string[0];

        [Header("Mana")]
        public float baseMana = 100f;
        public float manaRegenPerSecond = 2f;

        [Header("Casting")]
        [Tooltip("On: abilities that pick targets (STILLDAWN, Thread) skip anything behind a wall.")]
        public bool requireLineOfSight = true;
        [Tooltip("3D only: height of the line-of-sight ray above the ground.")]
        public float eyeHeight = 1f;
        public bool showHotbar = true;

        public AbilityCaster Caster { get; private set; }
        public AbilityBook Book { get { return Caster != null ? Caster.Book : _book; } }
        public ManaPool Mana { get { return Caster != null ? Caster.Mana : null; } }
        public WeaponImbue Imbue { get { return _imbue; } }
        public AuraField Field { get { return _field; } }

        /// <summary>The charged ability whose button is being held, or null.</summary>
        public AbilityDef Holding
        {
            get
            {
                AbilityDef def;
                return _chargeSlot >= 0 && AbilityLibrary.Shared.TryGet(Book.SlotAt(_chargeSlot), out def) ? def : null;
            }
        }

        public float HeldSeconds { get { return _chargeSlot >= 0 ? Time.time - _chargeStart : 0f; } }

        readonly AbilityBook _book = new AbilityBook();
        SkillTreeState _tree;
        CombatantBase _bound;
        PhysicsLineOfSight _los;
        string _toast;
        float _toastTime;

        [Tooltip("Testing: this key swaps the four slots to the next page of Tier I abilities.")]
        /*[Tooltip("Testing only: ] or LB grants every ability and replaces the hotbar.")]*/
        public bool testPages;
        public KeyCode pageKey = KeyCode.RightBracket;
        int _page = -1;
        [Tooltip("Testing: give the player every Tier I buff without buying it.")]
        public bool applyTestBuffs;
        WeaponImbue _imbue;
        readonly PerfectGuard _guard = new PerfectGuard();
        int _chargeSlot = -1;
        AuraField _field;
        readonly System.Collections.Generic.Dictionary<AbilityZone, GameObject> _visuals = new System.Collections.Generic.Dictionary<AbilityZone, GameObject>();
        float _chargeStart;
        Game.Weapons.WeaponController _weapon;

        static readonly string[][] TestPages =
        {
            new[] { AbilityIds.ManySkins },
            new[] { AbilityIds.BoneMend, AbilityIds.WardensMantle, AbilityIds.MeteorFist, AbilityIds.SteamBurst },
            new[] { AbilityIds.Rust, AbilityIds.Quicksand, AbilityIds.HomingShot, AbilityIds.ExplosiveRound },
            new[] { AbilityIds.Overcharge, AbilityIds.ChainVolley, AbilityIds.Suppression, AbilityIds.Turret },
            new[] { AbilityIds.Greatsword, AbilityIds.SiegeCannon, AbilityIds.ChainPull, AbilityIds.HeavyChains },
            new[] { AbilityIds.GravityKnot },
            new[] { AbilityIds.Thread, AbilityIds.Pull, AbilityIds.Tangle, AbilityIds.Stilldawn },
            new[] { AbilityIds.AuraShot, AbilityIds.TwinShot, AbilityIds.SnapFire, AbilityIds.AuraPulse },
            new[] { AbilityIds.IronStance, AbilityIds.GuardBreak, AbilityIds.AuraBlade, AbilityIds.HammerStrike },
            new[] { AbilityIds.SparkTouch, AbilityIds.EmberEdge, AbilityIds.ChillTouch, AbilityIds.StickyPalm },
            new[] { AbilityIds.ShoulderCharge, AbilityIds.AnsweringBlock, AbilityIds.ChargedShot },
            new[] { AbilityIds.SlickPatch, AbilityIds.DullTheEdge, AbilityIds.Snare, AbilityIds.AuraRope },
            new[] { AbilityIds.AuraShield, AbilityIds.SpikeWall, AbilityIds.SteppingStone },
            new[] { AbilityIds.Stoneskin, AbilityIds.GroundSlam, AbilityIds.RallyingShout, AbilityIds.CounterStance },
            new[] { AbilityIds.FlameWave, AbilityIds.ShockChain, AbilityIds.BrittleFrost, AbilityIds.CorrosionTouch },
            new[] { AbilityIds.MudStep, AbilityIds.PiercingBolt, AbilityIds.ArcShot, AbilityIds.BounceShot },
            new[] { AbilityIds.RapidFire, AbilityIds.ScatterBurst, AbilityIds.ArmorPlate, AbilityIds.SpearWall },
            new[] { AbilityIds.ChainWhip, AbilityIds.RootingCord, AbilityIds.Web },
            new[] { AbilityIds.SecondWind, AbilityIds.Lighten, AbilityIds.AuraBeam, AbilityIds.Barricade },
            new[] { AbilityIds.Staircase, AbilityIds.PuppetHand, AbilityIds.LinkDamage, AbilityIds.RopeSwing },
            new[] { AbilityIds.DisarmThread, AbilityIds.SappingCord, AbilityIds.Immovable, AbilityIds.DualImbue },
            new[] { AbilityIds.MirrorSurface, AbilityIds.Glassing, AbilityIds.GolemShell, AbilityIds.AuraBridge },
            new[] { AbilityIds.MirrorShield, AbilityIds.PillarCage, AbilityIds.Puppetmaster, AbilityIds.HoldFast },
            new[] { AbilityIds.FearThread },
            new[] { AbilityIds.CinderPalm, AbilityIds.Fireball, AbilityIds.FireNova, AbilityIds.Sunfall },
            new[] { AbilityIds.AuraCleaver, AbilityIds.BindingLash },
            new[] { AbilityIds.MountainPosture, AbilityIds.Rebound, AbilityIds.Fortress, AbilityIds.Colossus },
            new[] { AbilityIds.StandingDead, AbilityIds.FlashFreeze, AbilityIds.LivingLightning, AbilityIds.MakeWeightless },
            new[] { AbilityIds.Overweight, AbilityIds.UnmakeArmor, AbilityIds.Soften, AbilityIds.Skyfall },
            new[] { AbilityIds.SeekerSwarm, AbilityIds.SnipersHour, AbilityIds.Overwatch, AbilityIds.DawnLance },
            new[] { AbilityIds.PhantomVolley, AbilityIds.CrossTheHorizon, AbilityIds.FortressWall, AbilityIds.TitanGolem },
            new[] { AbilityIds.Dome, AbilityIds.TrapField, AbilityIds.Foundry, AbilityIds.BoundaryLine },
            new[] { AbilityIds.SealedRoom, AbilityIds.DraggingSeconds, AbilityIds.Delay, AbilityIds.StasisThread },
            new[] { AbilityIds.HeldBreath, AbilityIds.BindingField, AbilityIds.FrozenInstant, AbilityIds.Pause },
            new[] { AbilityIds.UnmovingRoom, AbilityIds.QuietWorld, AbilityIds.OneHeldBreath, AbilityIds.Horizonfall },
            new[] { AbilityIds.DaybreakDomain }
        };

        // Testing: puts the abilities and the skill tree menu in any scene with no setup. ] still unlocks everything.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "MainMenu") return;   // the game scene brings its own
            if (FindAnyObjectByType<PlayerAbilities>() != null) return;
            var go = new GameObject("PlayerAbilities (test)");
            DontDestroyOnLoad(go);
            var abilities = go.AddComponent<PlayerAbilities>();
#if UNITY_EDITOR
            // Editor only: load the tree with points to spend, so nothing needs setting up. A build needs a host in the scene.
            if (FindAnyObjectByType<HemdawnSkillTreeHost>() == null)
            {
                var host = go.AddComponent<HemdawnSkillTreeHost>();
                host.treeJson = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(
                    "Assets/JadedBelles/Game/Progression/SkillTree/Data/hemdawn_skill_tree.json");
                host.bonusSkillPoints = 30;
            }
#endif
        }

        public void NextPage()
        {
            _page = (_page + 1) % TestPages.Length;
            foreach (var page in TestPages)
                foreach (var id in page) Book.Grant(id);
            for (int i = 0; i < Book.SlotCount; i++) Book.ClearSlot(i);
            for (int i = 0; i < TestPages[_page].Length; i++) Book.Assign(i, TestPages[_page][i]);
        }

        void Awake()
        {
            Instance = this;
            if (GetComponent<SkillTreeMenu>() == null) gameObject.AddComponent<SkillTreeMenu>();
            if (GetComponent<StatsMenu>() == null) gameObject.AddComponent<StatsMenu>();
            if (GetComponent<WerewolfForm>() == null) gameObject.AddComponent<WerewolfForm>();
            for (int i = 0; i < grantOnStart.Length; i++)
                if (!string.IsNullOrEmpty(grantOnStart[i])) _book.Grant(grantOnStart[i].Trim());
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>Follow this skill tree: buying a node with an AbilityId unlocks the ability, refunding it locks it again.</summary>
        public void Bind(SkillTreeState tree)
        {
            _tree = tree;
            _book.BindSkillTree(tree);
        }

        // Placeholder look: a flat disc for ground zones, a solid slab for Stepping Stone. 3D only.
        void ShowZone(AbilityZone zone)
        {
            var player = PlayerCombat3D.Instance;
            if (player == null) return;
            bool wall = zone.Kind == ZoneKind.Wall;
            bool solid = zone.Kind == ZoneKind.Platform || wall;
            // A ground zone with its own effect needs no placeholder disc.
            if (!solid && VfxDirector.Instance != null && VfxDirector.Instance.HasArt("zone." + zone.Kind.ToString().ToLowerInvariant())) return;
            bool golem = zone.Kind == ZoneKind.Golem;
            var go = GameObject.CreatePrimitive(golem ? PrimitiveType.Capsule : solid ? PrimitiveType.Cube : PrimitiveType.Cylinder);
            go.name = "Aura " + zone.Kind;
            float y = player.transform.position.y + (wall ? 1.1f : solid ? (zone.Height != 0f ? zone.Height : 0.8f) : 0.05f);
            go.transform.position = new Vector3(zone.Center.X, y, zone.Center.Y);
            go.transform.localScale = solid ? new Vector3(zone.Radius * 2f, 0.3f, zone.Radius * 2f)
                                            : new Vector3(zone.Radius * 2f, 0.03f, zone.Radius * 2f);
            if (wall)
            {
                go.transform.localScale = new Vector3(zone.Radius * 2f, 2.2f, 0.5f);
                go.transform.rotation = Quaternion.LookRotation(new Vector3(zone.Facing.X, 0f, zone.Facing.Y));
            }
            if (golem)
            {
                float size = zone.Radius * 1.7f;
                go.transform.localScale = new Vector3(size, size, size);
                go.transform.position += Vector3.up * size;
            }
            if (!solid) Destroy(go.GetComponent<Collider>());
            _visuals[zone] = go;
        }

        void HideZone(AbilityZone zone)
        {
            GameObject go;
            if (!_visuals.TryGetValue(zone, out go)) return;
            if (go != null) Destroy(go);
            _visuals.Remove(zone);
        }

        // Only the 3D player can dash for now.
        public void Dash(Vec2 direction, float speed, float duration)
        {
            var combat = PlayerCombat3D.Instance;
            if (combat != null) combat.GetComponent<PlayerController3D>().Dash(new Vector3(direction.X, 0f, direction.Y), speed, duration);
        }

        static PlayerController3D Body
        {
            get { var combat = PlayerCombat3D.Instance; return combat != null ? combat.GetComponent<PlayerController3D>() : null; }
        }

        public void RestoreStamina(float fraction) { var body = Body; if (body != null) body.RestoreStamina(fraction); }
        public void Lighten(float seconds) { var body = Body; if (body != null) body.Lighten(seconds); }

        // Placeholder beam: a thin bar that flashes on each pulse.
        void ShowBeam(Vec2 from, Vec2 to)
        {
            var player = PlayerCombat3D.Instance;
            if (player == null) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            float y = player.transform.position.y + 1f;
            var a = new Vector3(from.X, y, from.Y);
            var b = new Vector3(to.X, y, to.Y);
            go.transform.position = (a + b) * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(b - a);
            go.transform.localScale = new Vector3(0.15f, 0.15f, (b - a).magnitude);
            Destroy(go, 0.15f);
        }

        // Charged abilities start on press and fire on release; everything else fires on press.
        void KeyDown(int slot)
        {
            AbilityDef def;
            if (AbilityLibrary.Shared.TryGet(Book.SlotAt(slot), out def) && def.MaxChargeTime > 0f)
            {
                _chargeSlot = slot;
                _chargeStart = Time.time;
            }
            else PressSlot(slot);
        }

        void ReleaseCharge()
        {
            string id = Book.SlotAt(_chargeSlot);
            _chargeSlot = -1;
            AbilityDef def;
            if (!AbilityLibrary.Shared.TryGet(id, out def)) return;
            Caster.TryCast(id, _bound.Facing, (Time.time - _chargeStart) / def.MaxChargeTime);
        }

        public void PressSlot(int slot)
        {
            if (Caster == null) return;
            Vec2 aim = _bound != null ? _bound.Facing : new Vec2(1, 0);
            Caster.CastSlot(slot, aim);
        }

        void Update()
        {
            var combatant = PlayerCombatLink.Combatant;
            if (combatant == null) return;
            if (combatant != _bound) Rebuild(combatant);
            if (Caster == null) return;

            var engine = EngineBootstrap.Engine;
            bool paused = engine != null && (engine.UiBlocking || engine.Conversation.Active);
            if (paused || SkillTreeMenu.IsOpen || StatsMenu.IsOpen) { _chargeSlot = -1; return; }

            // Follow whichever weapon controller the player is using, so imbues see its hits.
            var weapon = PlayerCombatLink.Weapon;
            if (weapon != _weapon)
            {
                if (_weapon != null) _weapon.Hit -= OnWeaponHit;
                _weapon = weapon;
                if (_weapon != null) _weapon.Hit += OnWeaponHit;
            }

            Caster.Tick(Time.deltaTime);
            _imbue.Tick(Time.deltaTime);
            _guard.Tick(Time.deltaTime);
            _field.Tick(Time.deltaTime);
            foreach (var pair in _visuals)
                if (pair.Key.Kind == ZoneKind.Golem && pair.Value != null)
                    pair.Value.transform.position = new Vector3(pair.Key.Center.X, pair.Value.transform.position.y, pair.Key.Center.Y);
#if ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < Book.SlotCount && i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) KeyDown(i);
            if (_chargeSlot >= 0 && Input.GetKeyUp(KeyCode.Alpha1 + _chargeSlot)) ReleaseCharge();
            if (testPages && Input.GetKeyDown(pageKey)) { _chargeSlot = -1; NextPage(); }
#endif
            if (!PlayerInputSource3D.MenuOpen)
            {
                for (int i = 0; i < Book.SlotCount && i < 4; i++)
                {
                    if (GamepadInput.AbilityPressed(i)) KeyDown(i);
                    if (_chargeSlot == i && GamepadInput.AbilityReleased(i)) ReleaseCharge();
                }
                if (testPages && GamepadInput.NextAbilityPage) { _chargeSlot = -1; NextPage(); }
            }
            if (_los != null) _los.Height = eyeHeight;
        }

        void Rebuild(CombatantBase combatant)
        {
            _bound = combatant;
            _los = new PhysicsLineOfSight { Height = eyeHeight };

            var world = CombatWorld.Services;
            var services = new AbilityServices { Query = world != null ? world.Query : null };
            if (world != null) services.Rng = world.Rng;
            if (requireLineOfSight) services.LineOfSight = _los;

            var mana = new ManaPool(combatant, baseMana) { RegenPerSecond = manaRegenPerSecond };
            Caster = new AbilityCaster(combatant, AbilityLibrary.Shared, services, mana, _book);
            Caster.CastFailed += OnCastFailed;

            _imbue = new WeaponImbue(services);
            services.Imbue = _imbue;
            services.Mover = this;
            services.Body = this;
            services.Projectiles = world != null ? world.Projectiles : null;
            services.Guard = _guard;
            _field = new AuraField(services);
            services.Field = _field;
            _field.Added += ShowZone;
            _field.Removed += HideZone;
            _field.Beam += ShowBeam;
            combatant.Guard = hit => _guard.TryBlock(hit) || _field.TryAbsorb(hit);

            if (applyTestBuffs && HemdawnSkillTreeHost.Instance == null)
                foreach (var buff in TierOneBuffs.CreateDefault().Values)
                    combatant.Stats.AddModifier(this, buff.Stat, buff.FlatPerRank, buff.PercentPerRank);

            // Weapons with an AbilityProcEffect fire abilities through this.
            if (world != null) world.AbilityTrigger = Caster;
        }

        void OnWeaponHit(Game.Weapons.DamageResult hit) { if (_imbue != null) _imbue.OnHit(hit); }

        void OnCastFailed(string id, CastFail fail)
        {
            string text = null;
            switch (fail)
            {
                case CastFail.OnCooldown: text = "Not ready yet."; break;
                case CastFail.NotEnoughMana: text = "Not enough mana."; break;
                case CastFail.NoTargets: text = "Nothing in sight."; break;
                case CastFail.Stilled: text = "You can't move."; break;
            }
            if (text == null) return;
            var engine = EngineBootstrap.Engine;
            if (engine != null) engine.ShowToast(text);
            else { _toast = text; _toastTime = Time.time + 1.5f; }
        }

        // IMGUI hotbar in the bottom-right corner: four diamonds that together make one diamond, mana bar above.
        // Slot order is clockwise from the top: 1 top, 2 right, 3 bottom, 4 left.
        static readonly Vector2[] Diamond = { new Vector2(0f, -1f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(-1f, 0f) };

        void OnGUI()
        {
            if (!showHotbar || Caster == null) return;
            var engine = EngineBootstrap.Engine;
            if (engine != null && (engine.UiBlocking || engine.Conversation.Active || engine.CutsceneActive)) return;

            float s = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float sw = Screen.width / s, sh = Screen.height / s;

            const float side = 54f, margin = 20f, gap = 4f;
            float half = side * 0.7071f;                 // centre to corner of one diamond
            float step = half + gap;                     // cluster centre to slot centre
            float radius = step + half;                  // cluster centre to its outer points
            var centre = new Vector2(sw - margin - radius, sh - margin - radius);

            var old = GUI.color;
            var mana = Caster.Mana;
            var bar = new Rect(centre.x - radius, centre.y - radius - 14f, radius * 2f, 8f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = new Color(0.25f, 0.5f, 1f); GUI.DrawTexture(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * Mathf.Clamp01(mana.Fraction), bar.height - 2), Texture2D.whiteTexture);

            var text = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 10, wordWrap = true };

            for (int i = 0; i < Book.SlotCount && i < Diamond.Length; i++)
            {
                var c = centre + Diamond[i] * step;
                DrawDiamond(c, side, new Color(0.85f, 0.7f, 0.35f, 0.9f));   // rim
                DrawDiamond(c, side - 4f, new Color(0f, 0f, 0f, 0.75f));

                string id = Book.SlotAt(i);
                AbilityDef def;
                if (id != null && AbilityLibrary.Shared.TryGet(id, out def))
                {
                    float cd = Caster.CooldownFraction(id);
                    if (cd > 0f) DrawDiamond(c, (side - 4f) * Mathf.Clamp01(cd), new Color(0.35f, 0.35f, 0.35f, 0.85f));
                    GUI.color = Color.white;
                    GUI.Label(new Rect(c.x - 28f, c.y - 22f, 56f, 36f), def.Name, text);
                }
                GUI.color = Color.white;
                GUI.Label(new Rect(c.x - 10f, c.y + half - 22f, 20f, 16f), (i + 1).ToString(), text);
            }
            GUI.color = old;

            float left = centre.x - radius;
            if (_imbue != null && _imbue.Active)
                GUI.Label(new Rect(left, bar.y - 38f, radius * 2f, 20f), "Imbued: " + _imbue.Element + " " + _imbue.Remaining.ToString("0.0") + "s");

            if (_toast != null && Time.time < _toastTime)
                GUI.Label(new Rect(left, bar.y - 20f, radius * 2f, 20f), _toast);
        }

        static void DrawDiamond(Vector2 centre, float side, Color colour)
        {
            var matrix = GUI.matrix;
            var pivot = new Vector3(centre.x, centre.y, 0f);
            GUI.matrix = matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, 45f), Vector3.one) * Matrix4x4.Translate(-pivot);
            GUI.color = colour;
            GUI.DrawTexture(new Rect(centre.x - side * 0.5f, centre.y - side * 0.5f, side, side), Texture2D.whiteTexture);
            GUI.matrix = matrix;
        }
    }
}
