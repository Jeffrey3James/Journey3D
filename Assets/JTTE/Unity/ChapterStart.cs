using System.Collections;
using GameModel;
using Quests;
using UnityEngine;

namespace GameUnity
{
    /// <summary>
    /// Lives in a chapter zone scene. If the zone is entered before the story has reached the chapter, skips the quest to it.
    /// In normal play, where the story is already there, it does nothing.
    /// </summary>
    public sealed class ChapterStart : MonoBehaviour
    {
        public string startAtStep;
        public bool giveAxe = true;

        IEnumerator Start()
        {
            yield return null;   // after the zone's interactables are registered

            var e = EngineBootstrap.Engine;
            var step = e == null ? null : e.Quests.Get(startAtStep);
            if (step == null || step.State != NodeState.Locked) yield break;
            if (!e.SkipTo(startAtStep))
            {
                Debug.LogError("ChapterStart: could not skip to '" + startAtStep + "'.", this);
                yield break;
            }
            if (giveAxe) e.GiveLoot(JourneyToTheEndModel.OneTimeItems.starterAxe, 1);
        }
    }
}
