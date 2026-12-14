using System;
using GameModel;

namespace Interactions
{
    /// <summary>What happened when someone tried to open an Opening.</summary>
    public enum OpenResult
    {
        Opened,          // it was unlocked already (or never locked) and is open now
        Unlocked,        // the key and/or passcode released the lock, and it is open now
        AlreadyOpen,
        Locked,          // locked with no key or passcode: only Unlock() (a quest, your code) opens it
        NeedsKey,
        NeedsPasscode,   // key is fine (or not needed); ask the player for the code and try again with it
        WrongPasscode
    }

    /// <summary>The part of an Opening that changes while the game runs (and is saved).</summary>
    public struct OpeningState
    {
        public bool IsOpen;
        public bool IsLocked;
    }

    /// <summary>
    /// The one rule set behind every way through a wall: a Door, a Gate, a Window. The kind (Door, Gate...) only
    /// decides how it looks and what the prompt says; whether it opens is decided here, the same for all of them.
    ///
    ///   new Opening()                                        opens freely
    ///   new Opening().StartsLocked()                         shut until Unlock() is called (a quest, a lever)
    ///   new Opening().RequiresKey(Items.barnKey)             locked until the player carries the key
    ///   new Opening().RequiresPasscode("4821")               locked until the code is entered
    ///   new Opening().RequiresKey(k).RequiresPasscode("1")   both are needed (key first, then the code)
    ///   new Opening().StartsOpen()                           already open
    ///
    /// Once a lock has been released it stays released: closing the door does not lock it again (Lock() does).
    /// An open opening is never locked.
    /// </summary>
    public sealed class Opening
    {
        bool startsOpen;
        bool startsSealed;

        public Item Key { get; private set; }
        /// <summary>True when using the key up (it leaves the bag) is part of unlocking.</summary>
        public bool ConsumesKey { get; private set; }
        public string Passcode { get; private set; }

        public bool IsOpen { get; private set; }
        public bool IsLocked { get; private set; }

        public bool NeedsKey { get { return Key != null; } }
        public bool NeedsPasscode { get { return Passcode != null; } }

        /// <summary>Raised whenever IsOpen or IsLocked changes. A view uses it to swap the open/closed sprite.</summary>
        public event Action Changed;

        // ------------------------------------------------------------------ set up

        public Opening StartsOpen() { startsOpen = true; return ApplyStart(); }

        /// <summary>Locked with no way for the player to unlock it: only Unlock() does (a quest step, a lever).</summary>
        public Opening StartsLocked() { startsSealed = true; return ApplyStart(); }

        public Opening RequiresKey(Item key, bool consume = false)
        {
            if (key == null) throw new ArgumentNullException("key");
            Key = key;
            ConsumesKey = consume;
            return ApplyStart();
        }

        public Opening RequiresPasscode(string passcode)
        {
            if (string.IsNullOrEmpty(passcode)) throw new ArgumentException("A passcode can't be empty.", "passcode");
            Passcode = passcode;
            return ApplyStart();
        }

        Opening ApplyStart()
        {
            IsOpen = startsOpen;
            IsLocked = !startsOpen && (startsSealed || NeedsKey || NeedsPasscode);
            return this;
        }

        // ------------------------------------------------------------------ use

        /// <summary>
        /// Tries to open it. hasKey says whether the player is carrying the key; passcode is what they typed,
        /// or null if they haven't been asked yet (NeedsPasscode means: ask, then call again with the answer).
        /// </summary>
        public OpenResult TryOpen(bool hasKey, string passcode = null)
        {
            if (IsOpen) return OpenResult.AlreadyOpen;

            bool released = false;
            if (IsLocked)
            {
                if (!NeedsKey && !NeedsPasscode) return OpenResult.Locked;
                if (NeedsKey && !hasKey) return OpenResult.NeedsKey;
                if (NeedsPasscode)
                {
                    if (passcode == null) return OpenResult.NeedsPasscode;
                    if (!string.Equals(passcode.Trim(), Passcode, StringComparison.Ordinal)) return OpenResult.WrongPasscode;
                }
                IsLocked = false;
                released = true;
            }

            IsOpen = true;
            RaiseChanged();
            return released ? OpenResult.Unlocked : OpenResult.Opened;
        }

        public bool Close()
        {
            if (!IsOpen) return false;
            IsOpen = false;
            RaiseChanged();
            return true;
        }

        /// <summary>Releases the lock without opening it (a quest step, a lever). True if it was locked.</summary>
        public bool Unlock()
        {
            if (!IsLocked) return false;
            IsLocked = false;
            RaiseChanged();
            return true;
        }

        /// <summary>Locks it again. An open opening has to be closed first: returns false then.</summary>
        public bool Lock()
        {
            if (IsOpen) return false;
            if (!IsLocked)
            {
                IsLocked = true;
                RaiseChanged();
            }
            return true;
        }

        // ------------------------------------------------------------------ saving

        public OpeningState State
        {
            get { return new OpeningState { IsOpen = IsOpen, IsLocked = IsLocked }; }
        }

        public void Restore(OpeningState state)
        {
            IsOpen = state.IsOpen;
            IsLocked = state.IsLocked && !state.IsOpen;
            RaiseChanged();
        }

        void RaiseChanged() { if (Changed != null) Changed(); }
    }

    /// <summary>
    /// Pressing the button on a door, gate or window. Every kind of opening uses this one action, so they all
    /// follow the rules in Opening. Raises the quest event Use when it opens, like the old Use() action did.
    /// </summary>
    public sealed class OpeningAction : InteractionAction
    {
        public readonly Opening Opening;
        /// <summary>Quest event key raised when it opens. Null means "use the interactable's own id".</summary>
        public readonly string EventKey;

        public OpeningAction(Opening opening, string eventKey = null)
        {
            if (opening == null) throw new ArgumentNullException("opening");
            if (eventKey != null && eventKey.Length == 0) throw new ArgumentException("An event key can't be empty. Pass null to use the interactable's id.", "eventKey");
            Opening = opening;
            EventKey = eventKey;
        }
    }
}
