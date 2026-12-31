using System.Security.Cryptography;

namespace Chd.UnitTest.Common;

public class CryptographyTests
{
    [Fact]
    public void EncryptV2_RoundTrip_UsesV2PrefixAndRandomNonce()
    {
        using var crypto = new Cryptography("test-secret-key");
        var c1 = crypto.EncryptV2("hello-world");
        var c2 = crypto.EncryptV2("hello-world");

        Assert.StartsWith("v2:", c1, StringComparison.Ordinal);
        Assert.StartsWith("v2:", c2, StringComparison.Ordinal);
        Assert.NotEqual(c1, c2);
        var a = Convert.FromBase64String(c1.Substring(3));
        var b = Convert.FromBase64String(c2.Substring(3));
        Assert.Equal(12 + "hello-world".Length + 16, a.Length);
        Assert.False(a.AsSpan(0, 12).SequenceEqual(b.AsSpan(0, 12)));
        Assert.Equal("hello-world", crypto.Decrypt(c1));
        Assert.Equal("hello-world", crypto.Decrypt(c2));
    }

    [Fact]
    public void Decrypt_HandlesLegacyAndV2Ciphertext()
    {
        using var crypto = new Cryptography("test-secret-key");
        var legacy = crypto.Encrypt("legacy-payload");
        var v2 = crypto.Encrypt("v2-payload", useV2: true);

        Assert.DoesNotContain("v2:", legacy, StringComparison.Ordinal);
        Assert.StartsWith("v2:", v2, StringComparison.Ordinal);
        Assert.Equal("legacy-payload", crypto.Decrypt(legacy));
        Assert.Equal("v2-payload", crypto.Decrypt(v2));
    }

    [Fact]
    public void Decrypt_TamperedV2Ciphertext_Throws()
    {
        using var crypto = new Cryptography("test-secret-key");
        var v2 = crypto.EncryptV2("sensitive");
        var raw = Convert.FromBase64String(v2.Substring(3));
        raw[^1] ^= 0xFF;
        var tampered = "v2:" + Convert.ToBase64String(raw);

        Assert.ThrowsAny<CryptographicException>(() => crypto.Decrypt(tampered));

        raw[^1] ^= 0xFF;
        raw[12] ^= 0xFF;
        var tamperedCipher = "v2:" + Convert.ToBase64String(raw);
        Assert.ThrowsAny<CryptographicException>(() => crypto.Decrypt(tamperedCipher));
    }

    [Fact]
    public void EncryptV2_RepeatedRoundTrips_ReuseDerivedKey()
    {
        using (var warm = new Cryptography("perf-secret-key"))
            warm.EncryptV2("warmup");

        var sw = System.Diagnostics.Stopwatch.StartNew();
        System.Threading.Tasks.Parallel.For(0, 1000, i =>
        {
            using var crypto = new Cryptography("perf-secret-key");
            var text = "message-" + i;
            Assert.Equal(text, crypto.Decrypt(crypto.EncryptV2(text)));
        });
        sw.Stop();

        Assert.True(sw.Elapsed < TimeSpan.FromSeconds(10), $"1000 roundtrips took {sw.Elapsed}");
    }
}
