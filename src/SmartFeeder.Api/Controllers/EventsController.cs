using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFeeder.Api.Contracts;
using SmartFeeder.Domain.Entities;
using SmartFeeder.Infrastructure.Persistence;

namespace SmartFeeder.Api.Controllers;

/// <summary>Tüm cihazların olaylarına panel için toplu bakış.</summary>
[Authorize]
[ApiController]
[Route("api/events")]
public class EventsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<LiveEventMessage>> GetRecent([FromQuery] int take = 50)
    {
        take = Math.Clamp(take, 1, 500);
        return await db.FeedEvents.AsNoTracking()
            .OrderByDescending(e => e.ReceivedAt).ThenByDescending(e => e.Id)
            .Take(take)
            .Select(e => new LiveEventMessage(
                e.Id, e.DeviceId, e.Device!.Name, e.Device.Herd!.Name,
                e.Type, e.Confidence, e.VocalizationCount, e.OccurredAt, e.ReceivedAt))
            .ToListAsync();
    }

    [HttpGet("summary")]
    public async Task<EventSummaryResponse> GetSummary([FromQuery] int hours = 24)
    {
        hours = Math.Clamp(hours, 1, 24 * 30);
        var since = DateTime.UtcNow.AddHours(-hours);

        var counts = await db.FeedEvents.AsNoTracking()
            .Where(e => e.OccurredAt >= since)
            .GroupBy(e => e.Type)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count);

        int Count(FeedEventType t) => counts.GetValueOrDefault(t);

        return new EventSummaryResponse(
            hours,
            Count(FeedEventType.DemandDetected),
            Count(FeedEventType.FeedDispensed),
            Count(FeedEventType.EmergencyLock),
            Count(FeedEventType.FalseAlarmSuspected));
    }
}
