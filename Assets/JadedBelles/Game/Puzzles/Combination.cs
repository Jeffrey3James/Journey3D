using System;
using System.Collections.Generic;
using System.Text;

namespace Game.Puzzles
{
    /// <summary>
    /// A number combination: fixed-length list of digits, each in [0, Base).
    /// This is where every puzzle ends up: any state reduces to ints, and ints fold into a combination.
    /// </summary>
    public sealed class Combination : IEquatable<Combination>
    {
        private readonly int[] _digits;

        public int Base { get; private set; }
        public int Length { get { return _digits.Length; } }
        public int this[int index] { get { return _digits[index]; } }

        public Combination(IList<int> digits, int numberBase = 10)
        {
            if (digits == null) throw new ArgumentNullException("digits");
            if (numberBase < 2) throw new ArgumentOutOfRangeException("numberBase");
            Base = numberBase;
            _digits = new int[digits.Count];
            for (int i = 0; i < _digits.Length; i++) _digits[i] = Mod(digits[i], numberBase);
        }

        public static int Mod(int n, int b)
        {
            int r = n % b;
            return r < 0 ? r + b : r;
        }

        /// <summary>
        /// Folds any list of ints into exactly 'length' digits. Deterministic (no hash codes).
        /// Exactly 'length' numbers map straight through (mod base); more are folded in; fewer are zero-padded.
        /// </summary>
        public static Combination FromNumbers(IList<int> numbers, int length, int numberBase = 10)
        {
            if (numbers == null) throw new ArgumentNullException("numbers");
            if (length < 1) throw new ArgumentOutOfRangeException("length");
            if (numberBase < 2) throw new ArgumentOutOfRangeException("numberBase");

            var acc = new int[length];
            for (int i = 0; i < numbers.Count; i++)
            {
                int slot = i % length;
                acc[slot] = (int)(((long)acc[slot] * 31 + Mod(numbers[i], numberBase)) % numberBase);
            }
            return new Combination(acc, numberBase);
        }

        /// <summary>"4-8-1-5", "4,8,1,5", "4 8 1 5", or "4815" (base 10 only for the contiguous form).</summary>
        public static Combination Parse(string text, int numberBase = 10)
        {
            if (text == null) throw new ArgumentNullException("text");
            var list = new List<int>();
            string[] parts = text.Split(new[] { '-', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length == 1 && parts[0].Length > 1 && numberBase <= 10)
            {
                foreach (char c in parts[0])
                {
                    if (c < '0' || c > '9') throw new FormatException("Not a digit: " + c);
                    list.Add(c - '0');
                }
            }
            else
            {
                foreach (string part in parts) list.Add(int.Parse(part));
            }
            return new Combination(list, numberBase);
        }

        public static bool TryParse(string text, out Combination result, int numberBase = 10)
        {
            try { result = Parse(text, numberBase); return true; }
            catch (Exception) { result = null; return false; }
        }

        public int[] ToArray() { return (int[])_digits.Clone(); }

        /// <summary>Reads the digits as one number in this base (throws on overflow).</summary>
        public int ToInt()
        {
            checked
            {
                int value = 0;
                for (int i = 0; i < _digits.Length; i++) value = value * Base + _digits[i];
                return value;
            }
        }

        public bool Equals(Combination other)
        {
            if (ReferenceEquals(other, null)) return false;
            if (Base != other.Base || Length != other.Length) return false;
            for (int i = 0; i < _digits.Length; i++)
                if (_digits[i] != other._digits[i]) return false;
            return true;
        }

        public override bool Equals(object obj) { return Equals(obj as Combination); }

        public override int GetHashCode()
        {
            int h = Base;
            for (int i = 0; i < _digits.Length; i++) h = unchecked(h * 31 + _digits[i]);
            return h;
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < _digits.Length; i++)
            {
                if (i > 0) sb.Append('-');
                sb.Append(_digits[i]);
            }
            return sb.ToString();
        }
    }
}
