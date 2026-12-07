using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFeeder.Api.Contracts;
using SmartFeeder.Domain.Entities;
using SmartFeeder.Infrastructure.Persistence;
using SmartFeeder.Infrastructure.Security;

namespace SmartFeeder.Api.Controllers;

/// <summary>Kullanıcı (çiftçi / panel) tarafı: cihazları yönetir.</summary>
[Authorize]
[ApiController]
[Route("api/devices")]
public class DevicesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<DeviceResponse>> GetAll([FromQuery] Guid? herdId)
    {
        var query = db.Devices.AsNoTracking();
        if (herdId is not null) query = query.Where(d => d.HerdId == herdId);

        var devices = await query.OrderBy(d => d.Name).ToListAsync();
        return devices.Select(d => d.ToResponse());
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DeviceResponse>> Get(Guid id)
    {
        var device = await db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        return device is null ? NotFound() : device.ToResponse();
    }

    [HttpPost]
    public async Task<ActionResult<CreatedDeviceResponse>> Create(CreateDeviceRequest request)
    {
        if (!await db.Herds.AnyAsync(h => h.Id == request.HerdId))
            return BadRequest(new { error = "Sürü bulunamadı." });

        var apiKey = ApiKeyHasher.GenerateKey();
        var device = new Device
        {
            Name = request.Name.Trim(),
            HerdId = request.HerdId,
            ApiKeyHash = ApiKeyHasher.Hash(apiKey)
        };

        db.Devices.Add(device);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = device.Id },
            new CreatedDeviceResponse(device.ToResponse(), apiKey));
    }

    [HttpPut("{id:guid}/config")]
    public async Task<IActionResult> UpdateConfig(Guid id, DeviceConfigRequest request)
    {
        var device = await db.Devices.FindAsync(id);
        if (device is null) return NotFound();

        device.WindowSeconds = request.WindowSeconds;
        device.DemandThreshold = request.DemandThreshold;
        device.RefractoryMinutes = request.RefractoryMinutes;
        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpGet("{id:guid}/events")]
    public async Task<ActionResult<IEnumerable<FeedEventResponse>>> GetEvents(Guid id, [FromQuery] int take = 50)
    {
        if (!await db.Devices.AnyAsync(d => d.Id == id)) return NotFound();

        take = Math.Clamp(take, 1, 500);
        var events = await db.FeedEvents.AsNoTracking()
            .Where(e => e.DeviceId == id)
            .OrderByDescending(e => e.OccurredAt)
            .Take(take)
            .ToListAsync();

        return events.Select(e => e.ToResponse()).ToList();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await db.Devices.Where(d => d.Id == id).ExecuteDeleteAsync();
        return deleted == 0 ? NotFound() : NoContent();
    }
}
