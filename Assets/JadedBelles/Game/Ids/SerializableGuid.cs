using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// An id that cannot be misspelled and compares as four integers. Pure C# (no UnityEngine) so the engine can use it;
/// Unity still serializes it, because public fields of a [Serializable] struct are serialized (JsonUtility included).
///
/// Where a guid comes from:
///   - content declared in code (items, quests, ...): FromName("Item", "iron_chest"). The same name always gives the
///     same guid, so saves stay valid and nothing has to be assigned by hand. Never rename a shipped id.
///   - objects placed in a scene: NewGuid() once in the editor (OnValidate when Empty) and keep it in a serialized field.
///   - runtime things (a rolled weapon, a spawned pickup): NewGuid() when created, and save it.
/// </summary>
[Serializable]
public struct SerializableGuid : IEquatable<SerializableGuid>
{
    public uint Part1;
    public uint Part2;
    public uint Part3;
    public uint Part4;

    public static SerializableGuid Empty { get { return new SerializableGuid(0, 0, 0, 0); } }

    public bool IsEmpty { get { return Part1 == 0 && Part2 == 0 && Part3 == 0 && Part4 == 0; } }

    public SerializableGuid(uint val1, uint val2, uint val3, uint val4)
    {
        Part1 = val1;
        Part2 = val2;
        Part3 = val3;
        Part4 = val4;
    }

    public SerializableGuid(Guid guid)
    {
        byte[] bytes = guid.ToByteArray();
        Part1 = BitConverter.ToUInt32(bytes, 0);
        Part2 = BitConverter.ToUInt32(bytes, 4);
        Part3 = BitConverter.ToUInt32(bytes, 8);
        Part4 = BitConverter.ToUInt32(bytes, 12);
    }

    public static SerializableGuid NewGuid() { return new SerializableGuid(Guid.NewGuid()); }

    /// <summary>The same name always gives the same guid (a hash of the name, not a secret).</summary>
    public static SerializableGuid FromName(string name)
    {
        if (string.IsNullOrEmpty(name)) throw new ArgumentException("A guid needs a name to come from.", "name");
        using (var md5 = MD5.Create())
        {
            byte[] h = md5.ComputeHash(Encoding.UTF8.GetBytes(name));
            return new SerializableGuid(BitConverter.ToUInt32(h, 0), BitConverter.ToUInt32(h, 4),
                                        BitConverter.ToUInt32(h, 8), BitConverter.ToUInt32(h, 12));
        }
    }

    /// <summary>Same as FromName, but a quest called "water" and a liquid called "water" get different guids.</summary>
    public static SerializableGuid FromName(string kind, string name)
    {
        if (string.IsNullOrEmpty(kind)) throw new ArgumentException("A guid needs a kind.", "kind");
        return FromName(kind + ":" + name);
    }

    public static SerializableGuid FromHexString(string hexString)
    {
        if (hexString == null || hexString.Length != 32) return Empty;
        uint a, b, c, d;
        if (!uint.TryParse(hexString.Substring(0, 8), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out a) ||
            !uint.TryParse(hexString.Substring(8, 8), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out b) ||
            !uint.TryParse(hexString.Substring(16, 8), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out c) ||
            !uint.TryParse(hexString.Substring(24, 8), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out d))
            return Empty;
        return new SerializableGuid(a, b, c, d);
    }

    public string ToHexString()
    {
        return Part1.ToString("X8") + Part2.ToString("X8") + Part3.ToString("X8") + Part4.ToString("X8");
    }

    public Guid ToGuid()
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(Part1).CopyTo(bytes, 0);
        BitConverter.GetBytes(Part2).CopyTo(bytes, 4);
        BitConverter.GetBytes(Part3).CopyTo(bytes, 8);
        BitConverter.GetBytes(Part4).CopyTo(bytes, 12);
        return new Guid(bytes);
    }

    public static implicit operator Guid(SerializableGuid serializableGuid) { return serializableGuid.ToGuid(); }
    public static implicit operator SerializableGuid(Guid guid) { return new SerializableGuid(guid); }

    public override string ToString() { return ToHexString(); }

    public override bool Equals(object obj) { return obj is SerializableGuid && Equals((SerializableGuid)obj); }

    public bool Equals(SerializableGuid other)
    {
        return Part1 == other.Part1 && Part2 == other.Part2 && Part3 == other.Part3 && Part4 == other.Part4;
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int h = (int)Part1;
            h = h * 397 ^ (int)Part2;
            h = h * 397 ^ (int)Part3;
            h = h * 397 ^ (int)Part4;
            return h;
        }
    }

    public static bool operator ==(SerializableGuid left, SerializableGuid right) { return left.Equals(right); }
    public static bool operator !=(SerializableGuid left, SerializableGuid right) { return !left.Equals(right); }
}
