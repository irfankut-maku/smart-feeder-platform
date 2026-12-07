namespace SmartFeeder.Api.Auth;

/// <summary>appsettings içindeki "Jwt" bölümü.</summary>
public class JwtOptions
{
    public const string Section = "Jwt";

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;

    /// <summary>İmzalama anahtarı. En az 32 karakter. Üretimde ortam değişkeninden verilmeli, koda yazılmamalı.</summary>
    public string Key { get; set; } = string.Empty;

    public int ExpiresMinutes { get; set; } = 480;
}
