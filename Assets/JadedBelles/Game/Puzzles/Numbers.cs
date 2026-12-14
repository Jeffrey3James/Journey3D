using System;
using System.Collections.Generic;
using System.Text;

namespace Game.Puzzles
{
    /// <summary>
    /// Helpers for the one rule of this engine: any data structure reverts to ints.
    /// Use these inside your puzzle's ToNumbers().
    /// </summary>
    public static class Numbers
    {
        public static int[] Of(int[,] grid)
        {
            int h = grid.GetLength(0), w = grid.GetLength(1);
            var result = new int[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) result[y * w + x] = grid[y, x];
            return result;
        }

        public static int[] Of(bool[,] grid)
        {
            int h = grid.GetLength(0), w = grid.GetLength(1);
            var result = new int[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++) result[y * w + x] = grid[y, x] ? 1 : 0;
            return result;
        }

        /// <summary>Any sequence of T, converted item by item.</summary>
        public static int[] Of<T>(IEnumerable<T> items, Func<T, int> toInt)
        {
            var result = new List<int>();
            foreach (T item in items) result.Add(toInt(item));
            return result.ToArray();
        }

        public static int[] OfEnums<TEnum>(IEnumerable<TEnum> items) where TEnum : struct
        {
            var result = new List<int>();
            foreach (TEnum item in items) result.Add(Convert.ToInt32((object)item));
            return result.ToArray();
        }

        /// <summary>Jagged arrays / lists of int arrays, flattened in order.</summary>
        public static int[] Flatten(IEnumerable<int[]> rows)
        {
            var result = new List<int>();
            foreach (int[] row in rows) result.AddRange(row);
            return result.ToArray();
        }

        /// <summary>Dictionary as [key, value, key, value, ...] sorted by key so the order is stable.</summary>
        public static int[] OfDictionary<TKey, TValue>(IDictionary<TKey, TValue> dict, Func<TKey, int> key, Func<TValue, int> value)
        {
            var pairs = new List<KeyValuePair<int, int>>();
            foreach (KeyValuePair<TKey, TValue> kv in dict)
                pairs.Add(new KeyValuePair<int, int>(key(kv.Key), value(kv.Value)));
            pairs.Sort((a, b) => a.Key.CompareTo(b.Key));

            var result = new int[pairs.Count * 2];
            for (int i = 0; i < pairs.Count; i++)
            {
                result[i * 2] = pairs[i].Key;
                result[i * 2 + 1] = pairs[i].Value;
            }
            return result;
        }

        public static int[] Join(params int[][] parts)
        {
            var result = new List<int>();
            for (int i = 0; i < parts.Length; i++) result.AddRange(parts[i]);
            return result.ToArray();
        }

        /// <summary>Stable string key for a state (used for solver de-duplication and saves).</summary>
        public static string Key(IList<int> numbers)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < numbers.Count; i++)
            {
                if (i > 0) sb.Append(',');
                sb.Append(numbers[i]);
            }
            return sb.ToString();
        }
    }
}
