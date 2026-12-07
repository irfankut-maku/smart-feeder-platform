using SmartFeeder.Infrastructure.Security;

namespace SmartFeeder.Tests.Unit;

/// <summary>Birim testi: veritabanı ya da sunucu olmadan tek bir sınıfı test eder.</summary>
public class ApiKeyHasherTests
{
    [Fact]
    public void Generated_keys_are_unique_and_prefixed()
    {
        var a = ApiKeyHasher.GenerateKey();
        var b = ApiKeyHasher.GenerateKey();

        Assert.StartsWith("sf_", a);
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Hash_is_deterministic_and_does_not_reveal_the_key()
    {
        var key = ApiKeyHasher.GenerateKey();

        var hash1 = ApiKeyHasher.Hash(key);
        var hash2 = ApiKeyHasher.Hash(key);

        Assert.Equal(hash1, hash2);                          // aynı anahtar → aynı hash (doğrulama bu sayede çalışır)
        Assert.NotEqual(hash1, ApiKeyHasher.Hash(key + "x")); // tek karakter fark → bambaşka hash
        Assert.DoesNotContain(key, hash1);
        Assert.Equal(64, hash1.Length);                      // SHA-256 = 32 bayt = 64 hex karakter
    }
}
