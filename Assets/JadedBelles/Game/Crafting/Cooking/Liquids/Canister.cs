using System;

namespace CraftingSystem.Cooking.Liquids
{
    public enum CanisterLevel { Empty = 0, Half = 1, Full = 2 }

    /// <summary>Why a canister would refuse a fill.</summary>
    public enum FillCheck { Ok, Full, Mismatch }

    /// <summary>
    /// Holds exactly one liquid at one quality, in three levels: empty, half, full.
    /// It cannot hold or combine ingredients, and refuses to mix liquids or qualities.
    /// One unit = one "water" in a recipe, so half a canister = 1 water.
    /// </summary>
    public sealed class Canister
    {
        public const int MaxUnits = 2;

        GameModel.Liquid _liquid;
        WaterQuality _quality;
        int _units;

        public int Units { get { return _units; } }
        public CanisterLevel Level { get { return (CanisterLevel)_units; } }
        public bool IsEmpty { get { return _units == 0; } }
        public bool IsFull { get { return _units >= MaxUnits; } }
        public WaterQuality Quality { get { return _quality; } }

        /// <summary>What it holds, or null when empty.</summary>
        public GameModel.Liquid Liquid
        {
            get { return _units > 0 ? _liquid : null; }
        }

        /// <summary>Ok when a fill would work: the canister is empty, or holds the same liquid at the same quality, and has room.</summary>
        public FillCheck CanFill(GameModel.Liquid liquid, WaterQuality quality)
        {
            if (liquid == null) return FillCheck.Mismatch;
            if (IsFull) return FillCheck.Full;
            if (_units > 0 && (!liquid.Equals(_liquid) || quality != _quality)) return FillCheck.Mismatch;
            return FillCheck.Ok;
        }

        /// <summary>Fills an empty canister, or tops up one that already holds the same liquid and quality.</summary>
        public bool TryFill(GameModel.Liquid liquid, WaterQuality quality, int units)
        {
            if (units < 1 || CanFill(liquid, quality) != FillCheck.Ok) return false;

            _liquid = liquid;
            _quality = quality;
            _units = Math.Min(MaxUnits, _units + units);
            return true;
        }

        public bool TryPeek(out GameModel.Liquid liquid, out WaterQuality quality)
        {
            liquid = _units > 0 ? _liquid : null;
            quality = _quality;
            return _units > 0;
        }

        /// <summary>Removes one unit and reports what it was.</summary>
        public bool TryDraw(out GameModel.Liquid liquid, out WaterQuality quality)
        {
            liquid = _liquid;
            quality = _quality;
            if (_units == 0) { liquid = null; return false; }
            _units--;
            return true;
        }

        /// <summary>Cleans the contents with a solution, magic, etc. Fresh water only. Returns true if quality changed.</summary>
        public bool Purify(IPurifier purifier)
        {
            if (purifier == null || _units == 0 || !_liquid.Equals(GameModel.Liquid.Water)) return false;
            WaterQuality next = purifier.Apply(_quality);
            if (next == _quality) return false;
            _quality = next;
            return true;
        }

        /// <summary>For loading saves: puts the contents back exactly as saved. Zero units (or no liquid) empties it.</summary>
        public void Restore(GameModel.Liquid liquid, WaterQuality quality, int units)
        {
            if (liquid == null || units < 1) { _liquid = null; _quality = WaterQuality.Dirty; _units = 0; return; }
            _liquid = liquid;
            _quality = quality;
            _units = Math.Min(MaxUnits, units);
        }
    }
}
