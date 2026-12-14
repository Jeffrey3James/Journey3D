using System.Collections.Generic;
using CraftingSystem.Cooking.Liquids;

namespace GameCore
{
    /// <summary>
    /// What is inside each canister the player owns. A canister ITEM is just an id in the stash or the loadout; its
    /// contents live here, keyed by that id, so they stay with the canister when it is swapped between stash and loadout.
    /// Two canisters that should hold different things need two different item ids (declare two items).
    /// </summary>
    public sealed class CanisterBank
    {
        readonly Dictionary<string, Canister> _byItem = new Dictionary<string, Canister>();

        /// <summary>The contents of this canister item, created empty the first time it is asked for. Null for a null or empty id.</summary>
        public Canister For(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return null;
            Canister canister;
            if (!_byItem.TryGetValue(itemId, out canister))
            {
                canister = new Canister();
                _byItem[itemId] = canister;
            }
            return canister;
        }

        public IEnumerable<KeyValuePair<string, Canister>> All { get { return _byItem; } }

        public void Clear() { _byItem.Clear(); }
    }
}
