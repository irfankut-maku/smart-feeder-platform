using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using SmartFeeder.Api.Contracts;
using SmartFeeder.Api.Hubs;
using SmartFeeder.Domain.Entities;
using SmartFeeder.Infrastructure.Persistence;
using SmartFeeder.Infrastructure.Security;

namespace SmartFeeder.Api.Controllers;

/// <summary>
/// Cihaz (Raspberry Pi) tarafı. Her istek X-Device-Key başlığıyla kimlik doğrular.
/// Yem verme kararı cihazda kalır; burası olayları kaydeder, panele canlı iletir ve ayarları sunar.
/// </summary>
[AllowAnonymous] // Kullanıcı JWT'si yerine X-Device-Key ile doğrulanır
[ApiController]
[Route("api/device")]
public class DeviceGatewayController(AppDbContext db, IHubContext<EventsHub> hub) : ControllerBase
{
    private const int MaxBatchSize = 500;

    /// <summary>Olayları toplu alır (internet kesintisinden sonra kuyruktaki olaylar bir seferde gelebilir).</summary>
    [HttpPost("events")]
    public async Task<IActionResult> PostEvents(
        [FromHeader(Name = "X-Device-Key")] string? deviceKey,
        [FromBody] List<DeviceEventRequest> events)
    {
        var device = await AuthenticateAsync(deviceKey);
        if (device is null) return Unauthorized();

        if (events.Count is 0 or > MaxBatchSize)
            return BadRequest(new { error = $"Bir istekte 1 ile {MaxBatchSize} arasında olay gönderilebilir." });

        var saved = events.Select(e => new FeedEvent
        {
            DeviceId = device.Id,
            Type = e.Type,
            Confidence = e.Confidence,
            VocalizationCount = e.VocalizationCount,
            OccurredAt = e.OccurredAt.UtcDateTime
        }).ToList();

        db.FeedEvents.AddRange(saved);
        device.LastSeenAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        // Kayıttan sonra panellere canlı ilet
        var messages = saved.Select(e => new LiveEventMessage(
            e.Id, device.Id, device.Name, device.Herd?.Name ?? string.Empty,
            e.Type, e.Confidence, e.VocalizationCount, e.OccurredAt, e.ReceivedAt));
        await hub.Clients.All.SendAsync(EventsHub.FeedEventsMethod, messages);

        return Accepted(new { accepted = saved.Count });
    }

    /// <summary>Cihaz birkaç dakikada bir güncel eşik/pencere/refrakter ayarlarını çeker.</summary>
    [HttpGet("config")]
    public async Task<ActionResult<DeviceConfigResponse>> GetConfig(
        [FromHeader(Name = "X-Device-Key")] string? deviceKey)
    {
        var device = await AuthenticateAsync(deviceKey);
        if (device is null) return Unauthorized();

        device.LastSeenAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return device.ToConfig();
    }

    private async Task<Device?> AuthenticateAsync(string? deviceKey)
    {
        if (string.IsNullOrWhiteSpace(deviceKey)) return null;
        var hash = ApiKeyHasher.Hash(deviceKey);
        return await db.Devices.Include(d => d.Herd).FirstOrDefaultAsync(d => d.ApiKeyHash == hash);
    }
}
