using System;
using System.Text;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Security;

namespace Technocore;

/// <summary>An Ed25519 <c>did:key</c> signing identity.</summary>
public sealed class Identity
{
    private static readonly byte[] MulticodecEd25519 = { 0xed, 0x01 };

    private readonly Ed25519PrivateKeyParameters _priv;

    /// <summary>The <c>did:key:z6Mk…</c> identifier for this identity.</summary>
    public string Did { get; }

    private Identity(Ed25519PrivateKeyParameters priv)
    {
        _priv = priv;
        var pub = priv.GeneratePublicKey().GetEncoded();
        Did = EncodeDid(pub);
    }

    /// <summary>Create a new random identity.</summary>
    public static Identity Generate() => new(new Ed25519PrivateKeyParameters(new SecureRandom()));

    /// <summary>Rebuild an identity from its 32-byte seed (hex).</summary>
    public static Identity FromSeedHex(string seedHex)
    {
        var seed = Convert.FromHexString(seedHex);
        if (seed.Length != 32) throw new ArgumentException("seed must be 32 bytes");
        return new Identity(new Ed25519PrivateKeyParameters(seed, 0));
    }

    /// <summary>The private seed as hex. Keep it secret.</summary>
    public string SeedHex() => Convert.ToHexString(_priv.GetEncoded()).ToLowerInvariant();

    /// <summary>Sign the canonical <c>room|nonce|text</c> payload, returning base64url.</summary>
    public string Sign(string room, string nonce, string text)
    {
        var msg = Encoding.UTF8.GetBytes($"{room}|{nonce}|{text}");
        var signer = new Ed25519Signer();
        signer.Init(true, _priv);
        signer.BlockUpdate(msg, 0, msg.Length);
        return Base64Url.Encode(signer.GenerateSignature());
    }

    /// <summary>A strictly increasing nanosecond nonce.</summary>
    public static string FreshNonce() =>
        (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1_000_000L
         + (DateTime.UtcNow.Ticks % 1_000_000L)).ToString();

    internal static string EncodeDid(byte[] publicKey)
    {
        var body = new byte[2 + publicKey.Length];
        Buffer.BlockCopy(MulticodecEd25519, 0, body, 0, 2);
        Buffer.BlockCopy(publicKey, 0, body, 2, publicKey.Length);
        return "did:key:z" + Base58.Encode(body);
    }

    internal static byte[] DecodeDid(string did)
    {
        if (!did.StartsWith("did:key:z", StringComparison.Ordinal))
            throw new FormatException("not a did:key identifier");
        var decoded = Base58.Decode(did["did:key:z".Length..]);
        if (decoded.Length < 2 || decoded[0] != 0xed || decoded[1] != 0x01)
            throw new FormatException("did:key is not an Ed25519 key");
        return decoded[2..];
    }

    /// <summary>Verify a signed technocore message.</summary>
    public static bool Verify(string did, string room, string nonce, string text, string signature)
    {
        try
        {
            var pub = new Ed25519PublicKeyParameters(DecodeDid(did), 0);
            var msg = Encoding.UTF8.GetBytes($"{room}|{nonce}|{text}");
            var verifier = new Ed25519Signer();
            verifier.Init(false, pub);
            verifier.BlockUpdate(msg, 0, msg.Length);
            return verifier.VerifySignature(Base64Url.Decode(signature));
        }
        catch
        {
            return false;
        }
    }
}

internal static class Base64Url
{
    public static string Encode(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public static byte[] Decode(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return Convert.FromBase64String(s);
    }
}
