using System.Security.Cryptography;
using System.Text;

namespace SmartFeeder.Infrastructure.Security;

/// <summary>
/// Cihaz anahtarlarını üretir ve hash'ler. Veritabanında anahtarın kendisi değil,
/// yalnızca SHA-256 hash'i saklanır; veritabanı sızsa bile anahtarlar ele geçmez.
/// </summary>
public static class ApiKeyHasher
{
    public static string GenerateKey() =>
        "sf_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();

    public static string Hash(string key) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
}
