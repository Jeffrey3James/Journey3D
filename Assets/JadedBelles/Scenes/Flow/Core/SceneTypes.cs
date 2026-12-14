using System;

namespace SceneSystem
{
    public enum SceneKind { Zone, Dungeon, Interior }

    public enum TransitionKind
    {
        /// <summary>Go to Target at TargetSpawn. No return point.</summary>
        Normal,
        /// <summary>Go to Target, and remember where to come back to (current scene + ReturnSpawn).</summary>
        Enter,
        /// <summary>Go back to the most recent Enter's return point.</summary>
        Exit,
    }

    public enum TransitionStyle { Fade, Cut }

    /// <summary>A place in the world: which scene, and where in it.</summary>
    [Serializable]
    public struct SceneLocation
    {
        public SceneId Scene;
        public SpawnId Spawn;

        public SceneLocation(SceneId scene, SpawnId spawn)
        {
            Scene = scene;
            Spawn = spawn;
        }
    }

    /// <summary>Data describing one door / edge exit / cave mouth.</summary>
    public readonly struct SceneTransition
    {
        public readonly TransitionKind Kind;
        public readonly SceneId Target;
        public readonly SpawnId TargetSpawn;
        public readonly SpawnId ReturnSpawn;
        public readonly TransitionStyle Style;

        SceneTransition(TransitionKind kind, SceneId target, SpawnId targetSpawn,
                        SpawnId returnSpawn, TransitionStyle style)
        {
            Kind = kind;
            Target = target;
            TargetSpawn = targetSpawn;
            ReturnSpawn = returnSpawn;
            Style = style;
        }

        public static SceneTransition Normal(SceneId target, SpawnId spawn,
                                             TransitionStyle style = TransitionStyle.Fade)
            => new SceneTransition(TransitionKind.Normal, target, spawn, SpawnId.None, style);

        public static SceneTransition Enter(SceneId target, SpawnId spawn, SpawnId returnSpawn,
                                            TransitionStyle style = TransitionStyle.Fade)
            => new SceneTransition(TransitionKind.Enter, target, spawn, returnSpawn, style);

        public static SceneTransition Exit(TransitionStyle style = TransitionStyle.Fade)
            => new SceneTransition(TransitionKind.Exit, SceneId.None, SpawnId.None, SpawnId.None, style);
    }

    /// <summary>Everything needed to save/restore where the player is, including the dungeon return stack.</summary>
    [Serializable]
    public class SceneFlowSnapshot
    {
        public SceneLocation Current;
        /// <summary>Return points, bottom of the stack first.</summary>
        public SceneLocation[] Returns = new SceneLocation[0];

        public SceneFlowSnapshot() { }

        public SceneFlowSnapshot(SceneLocation current, SceneLocation[] returns)
        {
            Current = current;
            Returns = returns ?? new SceneLocation[0];
        }
    }
}
