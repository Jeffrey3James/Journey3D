using Game.Combat;
using Game.Weapons;

namespace GameUnity
{
    /// <summary>
    /// "The player's combat", whichever controller is running (2D PlayerCombat or 3D PlayerCombat3D). The HUD, healing from food
    /// and enemy XP go through this, so none of them care which player is in the scene.
    /// In a scene that has both (ControllerModeSelector), the one that matches the engine's controller mode wins.
    /// </summary>
    public static class PlayerCombatLink
    {
        public static CombatantBase Combatant
        {
            get
            {
                CombatantBase c2 = PlayerCombat.Instance != null ? PlayerCombat.Instance.Combatant : null;
                CombatantBase c3 = PlayerCombat3D.Instance != null ? PlayerCombat3D.Instance.Combatant : null;
                if (CombatWorld.Is3D) return c3 ?? c2;
                return c2 ?? c3;
            }
        }

        public static WeaponController Weapon
        {
            get
            {
                WeaponController w2 = PlayerCombat.Instance != null ? PlayerCombat.Instance.Weapon : null;
                WeaponController w3 = PlayerCombat3D.Instance != null ? PlayerCombat3D.Instance.Weapon : null;
                if (CombatWorld.Is3D) return w3 ?? w2;
                return w2 ?? w3;
            }
        }
    }
}
