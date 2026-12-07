using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SmartFeeder.Api.Contracts;
using SmartFeeder.Tests.Infrastructure;

namespace SmartFeeder.Tests.Integration;

[Collection(ApiCollection.Name)]
public class AuthTests(ApiFactory api)
{
    [Fact]
    public async Task Protected_endpoint_without_token_returns_401()
    {
        var res = await api.CreateClient().GetAsync("/api/herds");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Protected_endpoint_with_token_returns_200()
    {
        var res = await api.CreateAuthorizedClient().GetAsync("/api/herds");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task Login_with_correct_password_returns_token_that_identifies_the_user()
    {
        var client = api.CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login",
            new { email = ApiFactory.AdminEmail, password = ApiFactory.AdminPassword });
        login.EnsureSuccessStatusCode();
        var auth = await login.Content.ReadFromJsonAsync<AuthResponse>(ApiFactory.Json);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        var me = await client.GetFromJsonAsync<UserResponse>("/api/auth/me", ApiFactory.Json);

        Assert.Equal(ApiFactory.AdminEmail, me!.Email);
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var res = await api.CreateClient().PostAsJsonAsync("/api/auth/login",
            new { email = ApiFactory.AdminEmail, password = "yanlis-sifre" });
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Register_without_token_is_forbidden_once_a_user_exists()
    {
        var res = await api.CreateClient().PostAsJsonAsync("/api/auth/register",
            new { email = "saldirgan@test.local", displayName = "Saldırgan", password = "Password-123" });
        Assert.Equal(HttpStatusCode.Forbidden, res.StatusCode);
    }

    [Fact]
    public async Task Tampered_token_is_rejected()
    {
        // Token'ın imza kısmında tek bir karakteri değiştir: mühür artık tutmamalı.
        var parts = api.AdminToken.Split('.');
        var sig = parts[2].ToCharArray();
        sig[10] = sig[10] == 'A' ? 'B' : 'A';
        var tampered = $"{parts[0]}.{parts[1]}.{new string(sig)}";

        var client = api.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tampered);
        var res = await client.GetAsync("/api/herds");

        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }
}
