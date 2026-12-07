using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartFeeder.Api.Contracts;
using SmartFeeder.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace SmartFeeder.Tests.Infrastructure;

/// <summary>
/// Entegrasyon testleri için gerçek API'yi bellekte ayağa kaldırır.
/// Veritabanı olarak Docker'da, testler için sıfırdan açılan gerçek bir PostgreSQL kullanır (Testcontainers);
/// testler bitince konteyner silinir. Geliştirme veritabanına dokunulmaz.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Test-Password-123";

    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly PostgreSqlContainer _db = new PostgreSqlBuilder("postgres:17").Build();

    public string AdminToken { get; private set; } = string.Empty;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Default", _db.GetConnectionString());
    }

    public async Task InitializeAsync()
    {
        await _db.StartAsync();

        using (var scope = Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();

        // İlk kullanıcıyı (yönetici) oluştur; diğer testler bu kullanıcının token'ını kullanır.
        var res = await CreateClient().PostAsJsonAsync("/api/auth/register",
            new { email = AdminEmail, displayName = "Test Yönetici", password = AdminPassword });
        res.EnsureSuccessStatusCode();
        AdminToken = (await res.Content.ReadFromJsonAsync<AuthResponse>(Json))!.Token;
    }

    public HttpClient CreateAuthorizedClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AdminToken);
        return client;
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _db.DisposeAsync();
    }
}

/// <summary>Bu koleksiyondaki tüm test sınıfları aynı API'yi ve veritabanını paylaşır (her sınıf için yeniden kurulmaz).</summary>
[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
