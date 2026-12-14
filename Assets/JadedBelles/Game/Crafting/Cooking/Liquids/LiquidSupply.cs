using System;

namespace CraftingSystem.Cooking.Liquids
{
    /// <summary>What one press on a reservoir hands over.</summary>
    public struct LiquidDraw
    {
        public readonly GameModel.Liquid Liquid;
        public readonly WaterQuality Quality;
        /// <summary>One unit = half a canister = one "water" in a recipe.</summary>
        public readonly int Units;

        public LiquidDraw(GameModel.Liquid liquid, WaterQuality quality, int units)
        {
            Liquid = liquid;
            Quality = quality;
            Units = units;
        }
    }

    /// <summary>
    /// A source of one liquid at one quality: a well, a wash basin, a cow (milk), a stream. It is NOT an item, so
    /// it never goes in the bag; the player draws from it and the engine pours the liquid into the selected canister
    /// (see GameEngine.ActiveCanister).
    ///
    /// Capacity 0 means it never runs out (a well). Otherwise it holds Capacity units, gives UnitsPerDraw per press,
    /// and, when RefillSeconds is above 0, regains one unit every RefillSeconds (a cow that gives milk again later).
    /// Pure C#: time comes from Tick(dt), so it is easy to test.
    /// </summary>
    public sealed class LiquidSupply
    {
        public readonly GameModel.Liquid Liquid;
        public readonly WaterQuality Quality;
        public readonly int UnitsPerDraw;
        public readonly int Capacity;
        public readonly float RefillSeconds;

        int _units;
        float _refillTimer;

        public LiquidSupply(GameModel.Liquid liquid, WaterQuality quality = WaterQuality.Clean, int unitsPerDraw = 1,
                            int capacity = 0, float refillSeconds = 0f, bool startsFull = true)
        {
            if (liquid == null) throw new ArgumentNullException("liquid");
            if (unitsPerDraw < 1) throw new ArgumentOutOfRangeException("unitsPerDraw", "A draw gives at least one unit.");
            if (capacity < 0) throw new ArgumentOutOfRangeException("capacity", "Capacity can't be negative (0 = never runs out).");
            if (refillSeconds < 0f) throw new ArgumentOutOfRangeException("refillSeconds", "Refill time can't be negative (0 = never refills).");

            Liquid = liquid;
            Quality = quality;
            UnitsPerDraw = unitsPerDraw;
            Capacity = capacity;
            RefillSeconds = refillSeconds;
            _units = startsFull ? capacity : 0;
        }

        public bool IsUnlimited { get { return Capacity == 0; } }

        /// <summary>Units left. int.MaxValue for an unlimited supply.</summary>
        public int Units { get { return IsUnlimited ? int.MaxValue : _units; } }

        public bool IsEmpty { get { return !IsUnlimited && _units <= 0; } }

        /// <summary>Takes up to UnitsPerDraw (fewer when that is all that is left). False when there is nothing to take.</summary>
        public bool TryDraw(out LiquidDraw draw)
        {
            draw = default(LiquidDraw);
            int take = UnitsPerDraw;
            if (!IsUnlimited)
            {
                if (_units <= 0) return false;
                take = Math.Min(UnitsPerDraw, _units);
                _units -= take;
            }
            draw = new LiquidDraw(Liquid, Quality, take);
            return true;
        }

        /// <summary>Gives back units nobody had room for.</summary>
        public void Return(int units)
        {
            if (IsUnlimited || units <= 0) return;
            _units = Math.Min(Capacity, _units + units);
        }

        /// <summary>Advances the refill clock. Does nothing for unlimited or non-refilling supplies.</summary>
        public void Tick(float dt)
        {
            if (IsUnlimited || RefillSeconds <= 0f || dt <= 0f) return;
            if (_units >= Capacity) { _refillTimer = 0f; return; }

            _refillTimer += dt;
            while (_refillTimer >= RefillSeconds && _units < Capacity)
            {
                _refillTimer -= RefillSeconds;
                _units++;
            }
            if (_units >= Capacity) _refillTimer = 0f;
        }
    }
}
