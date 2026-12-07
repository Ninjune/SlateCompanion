using System.Buffers.Binary;
using System.Text;

namespace SlateCompanion.Totk;

/// <summary>
/// A Tears of the Kingdom save file (progress.sav, caption.sav): a header, then (hash, value) pairs in 33 sections,
/// one per data type, each opened by a zero entry; values of small types are inline, the rest are offsets into the
/// file. Names are MurmurHash3 of the game's data names ("PlayerStatus.CurrentRupee"). The file is read in one go
/// (opened shared) and closed; <see cref="SetInt"/> changes a number in the copy in memory, which <see cref="Data"/>
/// gives back to be written (TotkEquip does that, with a backup first).
/// </summary>
public sealed class TotkSave
{
    public enum T
    {
        Bool, BoolArray, Int, IntArray, Float, FloatArray, Enum, EnumArray, Vector2, Vector2Array, Vector3, Vector3Array,
        String16, String16Array, String32, String32Array, String64, String64Array, Binary, BinaryArray, UInt, UIntArray,
        Int64, Int64Array, UInt64, UInt64Array, WString16, WString16Array, WString32, WString32Array, WString64, WString64Array,
        Bool64bitKey,
    }

    readonly byte[] d;
    readonly Dictionary<uint, (T type, uint v)> e = [];
    readonly Dictionary<uint, int> at = [];  // where each entry is in the table (an inline value is 4 bytes after)
    readonly HashSet<ulong> keys = [];
    public uint Version { get; }

    public TotkSave(byte[] data)
    {
        d = data;
        if (d.Length < 0x28 || BinaryPrimitives.ReadUInt32LittleEndian(d) != 0x01020304) throw new InvalidDataException("not a Tears of the Kingdom save");
        Version = U32(4);
        int end = (int)U32(8);
        if (end <= 0x20 || end > d.Length) throw new InvalidDataException("damaged save header");
        int sec = -1;
        for (int i = 0x20; i + 8 <= end; i += 8)
        {
            uint h = U32(i), v = U32(i + 4);
            if (h == 0) { sec++; continue; }
            if (sec < 0 || sec > (int)T.Bool64bitKey) continue;
            var t = (T)sec;
            if (t == T.Bool64bitKey)
            {
                // the keys that are set, as 64-bit numbers from the offset to the end of the file
                for (int p = (int)v; p + 8 <= d.Length; p += 8)
                {
                    ulong k = BinaryPrimitives.ReadUInt64LittleEndian(d.AsSpan(p));
                    if (k != 0) keys.Add(k);
                }
                continue;
            }
            e[h] = (t, v);
            at[h] = i;
        }
    }

    public static TotkSave Load(string path)
    {
        using var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var b = new byte[f.Length];
        f.ReadExactly(b);
        return new TotkSave(b);
    }

    uint U32(int at) => BinaryPrimitives.ReadUInt32LittleEndian(d.AsSpan(at));
    int I32(int at) => BinaryPrimitives.ReadInt32LittleEndian(d.AsSpan(at));

    public bool Has(string name) => e.ContainsKey(Mm3.Hash(name));
    public bool Has(uint hash) => e.ContainsKey(hash);
    public T? TypeOf(uint hash) => e.TryGetValue(hash, out var x) ? x.type : null;

    public bool Bool(string name) => Bool(Mm3.Hash(name));
    public bool Bool(uint h) => e.TryGetValue(h, out var x) && x.type == T.Bool && x.v != 0;
    public int? Int(string name) => e.TryGetValue(Mm3.Hash(name), out var x) && x.type == T.Int ? unchecked((int)x.v) : null;
    public uint? UInt(string name) => e.TryGetValue(Mm3.Hash(name), out var x) && x.type == T.UInt ? x.v : null;
    public float? Float(string name) => e.TryGetValue(Mm3.Hash(name), out var x) && x.type == T.Float ? BitConverter.UInt32BitsToSingle(x.v) : null;
    /// <summary>An enum's value: the hash of its value's name (Mm3.Hash("Clear")).</summary>
    public uint? Enum(string name) => Enum(Mm3.Hash(name));
    public uint? Enum(uint h) => e.TryGetValue(h, out var x) && x.type == T.Enum ? x.v : null;
    public bool Key(ulong instance) => keys.Contains(instance);

    public float[]? Vector3(string name)
    {
        if (!e.TryGetValue(Mm3.Hash(name), out var x) || x.type != T.Vector3 || x.v + 12 > d.Length) return null;
        int o = (int)x.v;
        return [BitConverter.Int32BitsToSingle(I32(o)), BitConverter.Int32BitsToSingle(I32(o + 4)), BitConverter.Int32BitsToSingle(I32(o + 8))];
    }

    public string? String(string name)
    {
        if (!e.TryGetValue(Mm3.Hash(name), out var x)) return null;
        int w = x.type switch { T.String16 => 16, T.String32 => 32, T.String64 => 64, _ => 0 };
        if (w == 0 || x.v + w > d.Length) return null;
        return CStr((int)x.v, w);
    }

    string CStr(int at, int w)
    {
        var s = d.AsSpan(at, w);
        int z = s.IndexOf((byte)0);
        return Encoding.UTF8.GetString(z < 0 ? s : s[..z]);
    }

    /// <summary>A string array (the pouch's item names).</summary>
    public string[] Strings(string name)
    {
        if (!e.TryGetValue(Mm3.Hash(name), out var x)) return [];
        int w = x.type switch { T.String16Array => 16, T.String32Array => 32, T.String64Array => 64, _ => 0 };
        if (w == 0) return [];
        int o = (int)x.v, n = (int)U32(o);
        if (o + 4 + (long)n * w > d.Length) return [];
        var r = new string[n];
        for (int i = 0; i < n; i++) r[i] = CStr(o + 4 + i * w, w);
        return r;
    }

    /// <summary>An int, uint or enum array (enums as their value hashes, cast).</summary>
    public int[] Ints(string name)
    {
        if (!e.TryGetValue(Mm3.Hash(name), out var x) || x.type is not (T.IntArray or T.UIntArray or T.EnumArray)) return [];
        int o = (int)x.v, n = (int)U32(o);
        if (o + 4 + (long)n * 4 > d.Length) return [];
        var r = new int[n];
        for (int i = 0; i < n; i++) r[i] = I32(o + 4 + i * 4);
        return r;
    }

    public bool[] Bools(string name)
    {
        if (!e.TryGetValue(Mm3.Hash(name), out var x) || x.type != T.BoolArray) return [];
        int o = (int)x.v, n = (int)U32(o);
        if (o + 4 + (n + 31) / 32 * 4 > d.Length) return [];
        var r = new bool[n];
        for (int i = 0; i < n; i++) r[i] = ((U32(o + 4 + i / 32 * 4) >> (i % 32)) & 1) != 0;
        return r;
    }

    public byte[]? Binary(string name)
    {
        if (!e.TryGetValue(Mm3.Hash(name), out var x) || x.type != T.Binary) return null;
        int o = (int)x.v, n = (int)U32(o);
        return o + 4 + n > d.Length ? null : d.AsSpan(o + 4, n).ToArray();
    }

    /// <summary>The first binary value that's a JPEG (caption.sav's picture of the save spot).</summary>
    public byte[]? Jpeg()
    {
        foreach (var (h, x) in e)
            if (x.type == T.Binary && x.v + 8 <= d.Length)
            {
                int o = (int)x.v, n = (int)U32(o);
                if (n > 4 && o + 4 + n <= d.Length && d[o + 4] == 0xFF && d[o + 5] == 0xD8) return d.AsSpan(o + 4, n).ToArray();
            }
        return null;
    }

    /// <summary>The first 64-character string (caption.sav: where the save was made, e.g. "Dungeon080").</summary>
    public string? FirstString64()
    {
        foreach (var (_, x) in e.OrderBy(kv => kv.Value.v))
            if (x.type == T.String64 && x.v + 64 <= d.Length && CStr((int)x.v, 64) is { Length: > 0 } s) return s;
        return null;
    }

    /// <summary>The file's bytes, with any changes made by <see cref="SetInt"/>.</summary>
    public byte[] Data => d;

    /// <summary>
    /// Sets an int, or element <paramref name="index"/> of an int array, in place (the file's size and layout stay the
    /// same). False when the save has no such int or the index is outside the array.
    /// </summary>
    public bool SetInt(string name, int value, int index = 0)
    {
        uint h = Mm3.Hash(name);
        if (!e.TryGetValue(h, out var x)) return false;
        if (x.type == T.Int)
        {
            if (index != 0) return false;
            BinaryPrimitives.WriteInt32LittleEndian(d.AsSpan(at[h] + 4), value);
            e[h] = (T.Int, unchecked((uint)value));
            return true;
        }
        if (x.type != T.IntArray) return false;
        int o = (int)x.v, n = (int)U32(o);
        if (index < 0 || index >= n || o + 4 + (long)n * 4 > d.Length) return false;
        BinaryPrimitives.WriteInt32LittleEndian(d.AsSpan(o + 4 + index * 4), value);
        return true;
    }

    public IEnumerable<(uint hash, T type, uint value)> Entries => e.Select(kv => (kv.Key, kv.Value.type, kv.Value.v));
    public int KeyCount => keys.Count;
}
