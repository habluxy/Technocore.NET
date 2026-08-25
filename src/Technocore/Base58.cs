using System;
using System.Numerics;
using System.Text;

namespace Technocore;

/// <summary>Minimal base58btc (Bitcoin alphabet) codec.</summary>
internal static class Base58
{
    private const string Alphabet = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";

    public static string Encode(byte[] data)
    {
        var value = new BigInteger(data, isUnsigned: true, isBigEndian: true);
        var sb = new StringBuilder();
        while (value > 0)
        {
            value = BigInteger.DivRem(value, 58, out var rem);
            sb.Insert(0, Alphabet[(int)rem]);
        }
        foreach (var b in data)
        {
            if (b != 0) break;
            sb.Insert(0, '1');
        }
        return sb.ToString();
    }

    public static byte[] Decode(string s)
    {
        BigInteger value = 0;
        foreach (var c in s)
        {
            var idx = Alphabet.IndexOf(c);
            if (idx < 0) throw new FormatException($"invalid base58 character: {c}");
            value = value * 58 + idx;
        }
        var bytes = value.IsZero ? Array.Empty<byte>() : value.ToByteArray(isUnsigned: true, isBigEndian: true);
        var leading = 0;
        foreach (var c in s)
        {
            if (c == '1') leading++;
            else break;
        }
        var result = new byte[leading + bytes.Length];
        Buffer.BlockCopy(bytes, 0, result, leading, bytes.Length);
        return result;
    }
}
