#if ENABLE_INPUT_SYSTEM
using Game.Weapons;
using JadedBelles.LocalPlayers;
using UnityEngine;
using PlayerInput = Characters.PlayerInput;

namespace GameUnity
{
    /// <summary>
    /// Plays an empty seat: follows player one and joins fights that have already started
    /// (player one's lock target, or an enemy that is swinging or hurt). Leaves peaceful animals alone.
    /// </summary>
    public sealed class CompanionPilot
    {
        const float NoticeRange = 8f, LeaveRange = 12f, ReachRange = 1.3f, SwingEvery = 0.7f;

        float nextSwing, nextSearch;
        EnemyController3D foe;

        public PlayerInput Think(Vector3 self, Vector3 post, PlayerController3D leader)
        {
            if (Time.time >= nextSearch)
            {
                nextSearch = Time.time + 0.25f;
                foe = FindFoe(self, leader);
            }

            var input = new PlayerInput();
            bool fighting = foe != null && !foe.Dead && foe.isActiveAndEnabled;
            Vector3 goal = fighting ? foe.transform.position : post;
            float x, z;
            PartyRules.Steer(self.x, self.z, goal.x, goal.z, fighting ? ReachRange : 0.5f, out x, out z);
            input.MoveX = x;          // CameraYaw stays 0, so these are world directions
            input.MoveY = z;
            input.Sprint = !fighting && (goal - self).sqrMagnitude > 25f;

            if (fighting && x == 0f && z == 0f && Time.time >= nextSwing)
            {
                nextSwing = Time.time + SwingEvery;
                input.Attack = true;   // one frame on, so each press is one swing
            }
            return input;
        }

        public Transform Foe { get { return foe != null && !foe.Dead ? foe.transform : null; } }

        static EnemyController3D FindFoe(Vector3 self, PlayerController3D leader)
        {
            var targeting = leader.GetComponent<PlayerTargeting3D>();
            EnemyController3D best = targeting != null ? targeting.Target : null;
            if (best != null && !best.Dead) return best;

            best = null;
            float closest = NoticeRange;
            foreach (var enemy in Object.FindObjectsByType<EnemyController3D>(FindObjectsSortMode.None))
            {
                if (enemy.Dead || Vector3.Distance(enemy.transform.position, leader.transform.position) > LeaveRange) continue;
                bool engaged = enemy.Weapon.State != AttackState.Idle || enemy.Combatant.Health.Fraction < 1f;
                float distance = Vector3.Distance(self, enemy.transform.position);
                if (engaged && distance < closest) { best = enemy; closest = distance; }
            }
            return best;
        }
    }
}
#endif
