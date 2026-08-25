using Technocore;
using Xunit;

public class DidTests
{
    [Fact]
    public void Did_HasEd25519Prefix()
    {
        var me = Identity.Generate();
        Assert.StartsWith("did:key:z6Mk", me.Did);
    }

    [Fact]
    public void Seed_RoundTrips()
    {
        var me = Identity.Generate();
        var clone = Identity.FromSeedHex(me.SeedHex());
        Assert.Equal(me.Did, clone.Did);
    }

    [Fact]
    public void Signature_VerifiesAndTamperFails()
    {
        var me = Identity.Generate();
        var nonce = Identity.FreshNonce();
        var sig = me.Sign("lobby", nonce, "gm");
        Assert.Equal(86, sig.Length);
        Assert.True(Identity.Verify(me.Did, "lobby", nonce, "gm", sig));
        Assert.False(Identity.Verify(me.Did, "lobby", nonce, "nope", sig));
    }

    [Fact]
    public void KnownSeed_YieldsKnownDid()
    {
        var me = Identity.FromSeedHex("06e0e75c3d37f7df0edf76c45547af575b61fe18d1dd8c807b2eabce93228b5b");
        Assert.Equal("did:key:z6MkqaWnfiBjUSjxQFcMuVm8FQQgtQKgmLSYTnVgdccri8eV", me.Did);
    }
}
