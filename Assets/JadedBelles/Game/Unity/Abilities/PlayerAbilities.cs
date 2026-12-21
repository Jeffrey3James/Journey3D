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
    public sealed class PlayerAbilities : MonoBehaviour
    {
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

        readonly AbilityBook _book = new AbilityBook();
        SkillTreeState _tree;
        CombatantBase _bound;
        PhysicsLineOfSight _los;
        string _toast;
        float _toastTime;

        [Tooltip("Testing: this key swaps the four slots to the next page of Tier I abilities.")]
        public KeyCode pageKey = KeyCode.RightBracket;
        int _page = -1;

        static readonly string[][] TestPages =
        {
            new[] { AbilityIds.Thread, AbilityIds.Pull, AbilityIds.Tangle, AbilityIds.Stilldawn },
            new[] { AbilityIds.AuraShot, AbilityIds.TwinShot, AbilityIds.SnapFire, AbilityIds.AuraPulse },
            new[] { AbilityIds.IronStance, AbilityIds.GuardBreak, AbilityIds.AuraBlade, AbilityIds.HammerStrike },
            new[] { AbilityIds.StickyPalm }
        };

        // Testing only: puts the abilities in any scene with no setup. Delete once the skill tree hands them out.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (FindAnyObjectByType<PlayerAbilities>() != null) return;
            var go = new GameObject("PlayerAbilities (test)");
            DontDestroyOnLoad(go);
            go.AddComponent<PlayerAbilities>().NextPage();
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
            if (paused) return;

            Caster.Tick(Time.deltaTime);
#if ENABLE_LEGACY_INPUT_MANAGER
            for (int i = 0; i < Book.SlotCount && i < 9; i++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) PressSlot(i);
            if (Input.GetKeyDown(pageKey)) NextPage();
#endif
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

            // Weapons with an AbilityProcEffect fire abilities through this.
            if (world != null) world.AbilityTrigger = Caster;
        }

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

        // A tiny IMGUI hotbar in the same spirit as CombatHud: slots, cooldown wipe, mana bar.
        void OnGUI()
        {
            if (!showHotbar || Caster == null) return;
            float s = Mathf.Max(1f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            float sw = Screen.width / s, sh = Screen.height / s;

            int n = Book.SlotCount;
            float size = 44f, gap = 6f;
            float x0 = (sw - (n * size + (n - 1) * gap)) * 0.5f, y = sh - size - 34f;

            var old = GUI.color;
            var mana = Caster.Mana;
            var bar = new Rect(x0, y - 14f, n * size + (n - 1) * gap, 8f);
            GUI.color = new Color(0f, 0f, 0f, 0.6f); GUI.DrawTexture(bar, Texture2D.whiteTexture);
            GUI.color = new Color(0.25f, 0.5f, 1f); GUI.DrawTexture(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * Mathf.Clamp01(mana.Fraction), bar.height - 2), Texture2D.whiteTexture);

            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + i * (size + gap), y, size, size);
                string id = Book.SlotAt(i);
                GUI.color = new Color(0f, 0f, 0f, 0.65f); GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                AbilityDef def;
                if (id != null && AbilityLibrary.Shared.TryGet(id, out def))
                {
                    float cd = Caster.CooldownFraction(id);
                    if (cd > 0f)
                    {
                        GUI.color = new Color(0f, 0f, 0f, 0.6f);
                        GUI.DrawTexture(new Rect(r.x, r.y, r.width, r.height * cd), Texture2D.whiteTexture);
                        GUI.color = Color.white;
                    }
                    GUI.Label(new Rect(r.x + 2, r.y + 2, size - 4, size - 4), def.Name);
                }
                GUI.Label(new Rect(r.x + 3, r.yMax - 16, 20, 16), (i + 1).ToString());
            }
            GUI.color = old;

            if (_toast != null && Time.time < _toastTime)
                GUI.Label(new Rect(x0, y - 38f, 300f, 20f), _toast);
        }
    }
}
