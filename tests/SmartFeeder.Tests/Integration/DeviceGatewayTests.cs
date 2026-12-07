using System.Net;
using System.Net.Http.Json;
using SmartFeeder.Api.Contracts;
using SmartFeeder.Domain.Entities;
using SmartFeeder.Tests.Infrastructure;

namespace SmartFeeder.Tests.Integration;

[Collection(ApiCollection.Name)]
public class DeviceGatewayTests(ApiFactory api)
{
    private readonly HttpClient _admin = api.CreateAuthorizedClient();

    [Fact]
    public async Task Valid_key_accepts_events_and_stores_time_in_utc()
    {
        var (deviceId, key) = await CreateDeviceAsync();

        var res = await api.CreateClient().SendAsync(EventsRequest(key, new[]
        {
            new { type = "DemandDetected", confidence = 0.9, vocalizationCount = 7, occurredAt = "2026-12-07T08:00:00+03:00" }
        }));
        Assert.Equal(HttpStatusCode.Accepted, res.StatusCode);

        var events = await _admin.GetFromJsonAsync<List<FeedEventResponse>>($"/api/devices/{deviceId}/events", ApiFactory.Json);
        var e = Assert.Single(events!);
        Assert.Equal(FeedEventType.DemandDetected, e.Type);
        Assert.Equal(new DateTime(2026, 12, 7, 5, 0, 0, DateTimeKind.Utc), e.OccurredAt); // 08:00 (+03) = 05:00 UTC
    }

    [Fact]
    public async Task Missing_key_returns_401()
    {
        var res = await api.CreateClient().SendAsync(EventsRequest(null, new[] { ValidEvent() }));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Wrong_key_returns_401()
    {
        var res = await api.CreateClient().SendAsync(EventsRequest("sf_yanlis_anahtar", new[] { ValidEvent() }));
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task Empty_batch_returns_400()
    {
        var (_, key) = await CreateDeviceAsync();
        var res = await api.CreateClient().SendAsync(EventsRequest(key, Array.Empty<object>()));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Confidence_outside_0_and_1_returns_400()
    {
        var (_, key) = await CreateDeviceAsync();
        var res = await api.CreateClient().SendAsync(EventsRequest(key, new[]
        {
            new { type = "DemandDetected", confidence = 1.5, vocalizationCount = 7, occurredAt = "2026-12-07T08:00:00Z" }
        }));
        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task Device_receives_config_updated_from_the_dashboard()
    {
        var (deviceId, key) = await CreateDeviceAsync();

        var put = await _admin.PutAsJsonAsync($"/api/devices/{deviceId}/config",
            new { windowSeconds = 45, demandThreshold = 9, refractoryMinutes = 90 });
        Assert.Equal(HttpStatusCode.NoContent, put.StatusCode);

        var req = new HttpRequestMessage(HttpMethod.Get, "/api/device/config");
        req.Headers.Add("X-Device-Key", key);
        var res = await api.CreateClient().SendAsync(req);
        var config = await res.Content.ReadFromJsonAsync<DeviceConfigResponse>(ApiFactory.Json);

        Assert.Equal(new DeviceConfigResponse(45, 9, 90), config);
    }

    [Fact]
    public async Task Deleting_herd_also_deletes_its_devices()
    {
        // Arrange: bir sürü ve ona bağlı bir cihaz
        var (deviceId, _) = await CreateDeviceAsync();
        var device = await _admin.GetFromJsonAsync<DeviceResponse>($"/api/devices/{deviceId}", ApiFactory.Json);

        // Act: sürüyü sil
        var delete = await _admin.DeleteAsync($"/api/herds/{device!.HerdId}");

        // Assert: sürü silindi, cihaz da onunla birlikte silindi (OnDelete(DeleteBehavior.Cascade))
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        var after = await _admin.GetAsync($"/api/devices/{deviceId}");
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
    }

    // --- Yardımcılar ---

    private async Task<(Guid DeviceId, string ApiKey)> CreateDeviceAsync()
    {
        var herdRes = await _admin.PostAsJsonAsync("/api/herds", new { name = "Test sürüsü", breed = "Saanen", animalCount = 10 });
        var herd = await herdRes.Content.ReadFromJsonAsync<HerdResponse>(ApiFactory.Json);

        var devRes = await _admin.PostAsJsonAsync("/api/devices", new { name = "Test-Pi", herdId = herd!.Id });
        var created = await devRes.Content.ReadFromJsonAsync<CreatedDeviceResponse>(ApiFactory.Json);

        return (created!.Device.Id, created.ApiKey);
    }

    private static object ValidEvent() =>
        new { type = "DemandDetected", confidence = 0.9, vocalizationCount = 7, occurredAt = "2026-12-07T08:00:00Z" };

    private static HttpRequestMessage EventsRequest<T>(string? key, T body)
    {
        var req = new HttpRequestMessage(HttpMethod.Post, "/api/device/events") { Content = JsonContent.Create(body) };
        if (key is not null) req.Headers.Add("X-Device-Key", key);
        return req;
    }
}
