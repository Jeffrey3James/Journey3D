using System.Collections.Generic;
using Game.Core;
using Game.Weapons;
using UnityEngine;
using S = GameModel.SkojoldborgModel;

namespace GameUnity
{
    /// <summary>
    /// Mary the Fogger. Phase 1 (above 75%): her weapon only. Phase 2 (to 25%): ice circles, minions, Thornyell, and
    /// fog with cubes that gives her damage resistance. Phase 3: she consumes Thornyell and speeds up.
    /// Once phase 3 is reached, falling restarts the fight there.
    /// </summary>
    public sealed partial class BossEncounter
    {
        const float FogResistance = 60f;   // percent of damage ignored while the fog is up

        static readonly Color IceWarn = new Color(0.6f, 0.9f, 1f), Ice = new Color(0.2f, 0.5f, 1f);

        readonly List<EnemyController3D> summoned = new List<EnemyController3D>(), cubes = new List<EnemyController3D>(), clouds = new List<EnemyController3D>();
        EnemyController3D thornyell;
        float iceIn, minionIn, cloudIn, fogIn, baseRun;
        bool fogUp, reachedPhase3, fogWas;
        float densityWas;

        void TickMary()
        {
            if (Phase == 2)
            {
                if (!enemy.Combatant.IsStilled) enemy.Weapon.Tick(Time.deltaTime * 0.5f);   // every attack half again as fast
                IceCircles(3.5f);
                return;
            }
            if (Phase != 1) return;

            IceCircles(5f);
            minionIn -= Time.deltaTime;
            if (minionIn <= 0f && Alive(summoned) < 3)
            {
                minionIn = 9f;
                summoned.Add(SkojoldborgSpawn.Enemy(arena, S.EnemyKeys.MaryMinion, OnGround(home + new Vector3(Random.Range(-7f, 7f), 0f, 5f)), 20f, new Color(0.5f, 0.6f, 0.7f), 10));
            }

            if (fogUp && Alive(cubes) == 0) LiftFog(true);
            else if (fogUp)
            {
                cloudIn -= Time.deltaTime;
                if (cloudIn <= 0f && Alive(clouds) < 3)
                {
                    cloudIn = 6f;
                    var from = cubes.Find(c => c != null && !c.Dead);
                    clouds.Add(SkojoldborgSpawn.Enemy(arena, S.EnemyKeys.CloudMonster, OnGround(from.transform.position + Vector3.back * 1.5f), 15f, new Color(0.85f, 0.88f, 0.95f)));
                }
            }
            else if ((fogIn -= Time.deltaTime) <= 0f) RaiseFog();
        }

        void IceCircles(float every)
        {
            iceIn -= Time.deltaTime;
            if (iceIn > 0f) return;
            iceIn = every;
            foreach (var p in Players())
                if (!p.IsDead) Circle(OnGround(p.transform.position), 1.8f, 14f);
            for (int i = 0; i < 3; i++) Circle(OnGround(home + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f))), 1.8f, 14f);
        }

        void EnterMaryPhase()
        {
            if (Phase == 1)
            {
                warnColor = IceWarn; flameColor = Ice;
                thornyell = SkojoldborgSpawn.Enemy(arena, S.EnemyKeys.ThornyellAlly, OnGround(home + Vector3.right * 4f), 90f, new Color(0.45f, 0.15f, 0.5f));
                thornyell.name = "Captain Thornyell";
                thornyell.Combatant.Health.Floor = 1f;   // he lasts until she takes him
                iceIn = 2f; minionIn = 3f;
                Toast("Thornyell returns to help her!");
                RaiseFog();
            }
            else if (Phase == 2)
            {
                reachedPhase3 = true;
                LiftFog(false);
                if (thornyell != null) { Destroy(thornyell.gameObject); thornyell = null; }
                Toast("Mary consumes Thornyell. Christian: \"She... she just ate him.\"");
                Hasten();
            }
        }

        void Hasten()
        {
            if (enemy.brain == null) return;
            if (baseRun <= 0f) baseRun = enemy.brain.runSpeed;
            enemy.brain.runSpeed = baseRun * 1.4f;
            enemy.brain.Rebuild();
        }

        void RaiseFog()
        {
            if (fogUp) return;
            fogUp = true;
            cloudIn = 3f;
            fogWas = RenderSettings.fog; densityWas = RenderSettings.fogDensity;
            RenderSettings.fog = true; RenderSettings.fogDensity = 0.07f;
            enemy.Combatant.Stats.SetBase(StatId.DamageCut, FogResistance);
            for (int i = -1; i <= 1; i++)
                cubes.Add(SkojoldborgSpawn.FogCube(arena, OnGround(home + new Vector3(i * 7f, 0f, i == 0 ? 7f : -3f))));
            Toast("Fog rolls in. Mary shrugs off your hits. Break the cubes!");
        }

        void LiftFog(bool broken)
        {
            if (!fogUp) return;
            fogUp = false;
            fogIn = 20f;
            RenderSettings.fog = fogWas; RenderSettings.fogDensity = densityWas;
            if (enemy != null && enemy.Combatant != null) enemy.Combatant.Stats.SetBase(StatId.DamageCut, 0f);
            Remove(cubes);
            Remove(clouds);
            if (broken) Toast("The fog clears.");
        }

        void ClearMary()
        {
            LiftFog(false);
            Remove(summoned);
            if (thornyell != null) Destroy(thornyell.gameObject);
            thornyell = null;
            warnColor = Warn; flameColor = Fire;
            fogIn = 0f;
            if (enemy != null && enemy.brain != null && baseRun > 0f) { enemy.brain.runSpeed = baseRun; enemy.brain.Rebuild(); }
        }

        // ResetFight has just put her back to full. Skip to phase 3 if it was reached: that is the checkpoint.
        void ResetMary()
        {
            ClearMary();
            if (!reachedPhase3) return;
            var health = enemy.Combatant.Health;
            health.Floor = 0f;
            health.Damage(health.Max * (1f - Def.FloorOf(1)));
            Phase = 2;
            health.Floor = health.Max * Def.FloorOf(2);
            warnColor = IceWarn; flameColor = Ice;
            Hasten();
        }

        static int Alive(List<EnemyController3D> list) { list.RemoveAll(e => e == null || e.Dead); return list.Count; }

        static void Remove(List<EnemyController3D> list)
        {
            foreach (var e in list) if (e != null) Destroy(e.gameObject);
            list.Clear();
        }
    }
}
