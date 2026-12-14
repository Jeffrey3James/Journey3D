using System;
using Interactions;

namespace GameCore
{
    // Lets the view layer act an interaction out (reach for the item, pull the lever) before its action happens.
    //
    //   press interact      ->  InteractionPresenter(it)          true = "I'll play it", false = run it now
    //   the hand connects   ->  InteractionContact()              the action runs
    //   the clip is over    ->  InteractionFinished()             the player is free again
    //   hit, unplugged...   ->  CancelInteraction()               nothing happens if contact was not reached
    //
    // With no presenter every action runs the moment the button is pressed, as before.
    public partial class GameEngine
    {
        /// <summary>Set by the view layer. Return true to take the interaction, then report contact and finish.</summary>
        public Func<Interactable, bool> InteractionPresenter;

        Interactable presenting;
        bool contactMade;

        /// <summary>
        /// True while an interaction is being acted out: the player's input is locked. The world is not frozen
        /// (that is UiBlocking), so enemies can still interrupt.
        /// </summary>
        public bool InteractionBusy { get { return presenting != null; } }

        bool TryPresent(Interactable it)
        {
            if (InteractionPresenter == null || !WouldSucceed(it)) return false;

            presenting = it;
            contactMade = false;
            // Not used up until contact, so it stays visible, and a save or an interruption mid-reach loses nothing.
            if (it.Once) it.Used = false;
            if (InteractionPresenter(it)) return true;

            presenting = null;
            if (it.Once) it.Used = true;
            return false;
        }

        // Refusals (locked, bag full, nothing to draw) run at once, so the player gets the usual toast or rattle
        // instead of a success animation.
        bool WouldSucceed(Interactable it)
        {
            switch (it.Action)
            {
                case null:
                    return false;
                case PickAction pick:
                    return Facts.CanGive(pick.Item, 1);
                case OpeningAction door:
                    var o = door.Opening;
                    if (o.IsOpen) return false;
                    return !o.IsLocked || (o.NeedsKey && !o.NeedsPasscode && Facts.Count(o.Key) > 0);
                case DrawAction draw:
                    CraftingSystem.Cooking.Liquids.LiquidSupply supply;
                    var canister = ActiveCanister;
                    return canister != null
                        && Supplies.TryGetValue(draw.SupplyId ?? it.Id, out supply) && !supply.IsEmpty
                        && canister.CanFill(supply.Liquid, supply.Quality) == CraftingSystem.Cooking.Liquids.FillCheck.Ok;
                default:
                    return true;
            }
        }

        /// <summary>The moment the animation touches the thing: run the action.</summary>
        public void InteractionContact()
        {
            if (presenting == null || contactMade) return;
            var it = presenting;
            if (Interactions.Get(it.Id) != it) { CancelInteraction(); return; }   // its scene unloaded mid-reach
            contactMade = true;
            if (it.Once) it.Used = true;
            RunAction(it);
        }

        /// <summary>The animation is over. Runs the action first if contact was never reported, so it can't be lost.</summary>
        public void InteractionFinished()
        {
            InteractionContact();
            presenting = null;
        }

        /// <summary>Interrupted. Before contact nothing has happened; after it, the action stands.</summary>
        public void CancelInteraction()
        {
            presenting = null;
        }
    }
}
