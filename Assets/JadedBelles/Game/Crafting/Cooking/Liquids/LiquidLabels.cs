namespace CraftingSystem.Cooking.Liquids
{
    /// <summary>
    /// What the player SEES. Mechanics are never explained, so quality shows up as a name and a tint,
    /// never as a number. Swap the strings/colors freely.
    /// </summary>
    public static class LiquidLabels
    {
        public static string QualityWord(WaterQuality quality)
        {
            switch (quality)
            {
                case WaterQuality.Dirty: return "Murky";
                case WaterQuality.SemiDirty: return "Cloudy";
                case WaterQuality.SemiClean: return "Mostly Clear";
                default: return "Clear";
            }
        }

        /// <summary>"Murky Water", "Clear Milk"... The liquid's own name comes from its Liquid declaration.</summary>
        public static string Name(GameModel.Liquid liquid, WaterQuality quality)
        {
            string baseName = liquid == null ? "Nothing" : liquid.Name;
            return QualityWord(quality) + " " + baseName;
        }

        /// <summary>Suggested liquid tint for icons and canister fill.</summary>
        public static string TintHex(WaterQuality quality)
        {
            switch (quality)
            {
                case WaterQuality.Dirty: return "#6B4F2A";
                case WaterQuality.SemiDirty: return "#8E7B4E";
                case WaterQuality.SemiClean: return "#9DBFC4";
                default: return "#CFEAF7";
            }
        }
    }
}
