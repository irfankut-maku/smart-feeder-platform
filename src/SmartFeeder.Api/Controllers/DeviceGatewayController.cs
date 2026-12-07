using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFeeder.Api.Contracts;
using SmartFeeder.Domain.Entities;
using SmartFeeder.Infrastructure.Persistence;
using SmartFeeder.Infrastructure.Security;

namespace SmartFeeder.Api.Controllers;

/// <summary>
/// Cihaz (Raspberry Pi) tarafı. Her istek X-Device-Key başlığıyla kimlik doğrular.
/// Yem verme kararı cihazda kalır; burası yalnızca olayları kaydeder ve ayarları sunar.
/// </summary>
[ApiController]
[Route("api/device")]
public class DeviceGatewayController(AppDbContext db) : ControllerBase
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

        foreach (var e in events)
        {
            db.FeedEvents.Add(new FeedEvent
            {
                DeviceId = device.Id,
                Type = e.Type,
                Confidence = e.Confidence,
                VocalizationCount = e.VocalizationCount,
                OccurredAt = e.OccurredAt.UtcDateTime
            });
        }

        device.LastSeenAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return Accepted(new { accepted = events.Count });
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
        return await db.Devices.FirstOrDefaultAsync(d => d.ApiKeyHash == hash);
    }
}
