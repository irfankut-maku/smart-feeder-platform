using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartFeeder.Api.Contracts;
using SmartFeeder.Domain.Entities;
using SmartFeeder.Infrastructure.Persistence;

namespace SmartFeeder.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/herds")]
public class HerdsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<HerdResponse>> GetAll() =>
        await db.Herds.AsNoTracking()
            .OrderBy(h => h.Name)
            .Select(h => new HerdResponse(h.Id, h.Name, h.Breed, h.AnimalCount, h.CreatedAt, h.Devices.Count))
            .ToListAsync();

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<HerdResponse>> Get(Guid id)
    {
        var herd = await db.Herds.AsNoTracking()
            .Where(h => h.Id == id)
            .Select(h => new HerdResponse(h.Id, h.Name, h.Breed, h.AnimalCount, h.CreatedAt, h.Devices.Count))
            .FirstOrDefaultAsync();

        return herd is null ? NotFound() : herd;
    }

    [HttpPost]
    public async Task<ActionResult<HerdResponse>> Create(HerdRequest request)
    {
        var herd = new Herd
        {
            Name = request.Name.Trim(),
            Breed = request.Breed?.Trim() ?? string.Empty,
            AnimalCount = request.AnimalCount
        };

        db.Herds.Add(herd);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = herd.Id }, herd.ToResponse(0));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, HerdRequest request)
    {
        var herd = await db.Herds.FindAsync(id);
        if (herd is null) return NotFound();

        herd.Name = request.Name.Trim();
        herd.Breed = request.Breed?.Trim() ?? string.Empty;
        herd.AnimalCount = request.AnimalCount;
        await db.SaveChangesAsync();

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await db.Herds.Where(h => h.Id == id).ExecuteDeleteAsync();
        return deleted == 0 ? NotFound() : NoContent();
    }
}
