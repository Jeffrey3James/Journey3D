namespace CraftingSystem.Cooking.Liquids
{
    /// <summary>Ordered: higher value = cleaner. Comparisons like (a > b) are intentional.</summary>
    public enum WaterQuality { Dirty = 0, SemiDirty = 1, SemiClean = 2, Clean = 3 }

    /// <summary>One value per quality tier. Used for heal amounts and any future quality-scaled effect.</summary>
    public sealed class QualityTable<T>
    {
        readonly T[] _values = new T[4];

        public QualityTable(T dirty, T semiDirty, T semiClean, T clean)
        {
            _values[(int)WaterQuality.Dirty] = dirty;
            _values[(int)WaterQuality.SemiDirty] = semiDirty;
            _values[(int)WaterQuality.SemiClean] = semiClean;
            _values[(int)WaterQuality.Clean] = clean;
        }

        public T Get(WaterQuality quality)
        {
            return _values[(int)quality];
        }
    }
}
