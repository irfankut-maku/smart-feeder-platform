using System.ComponentModel.DataAnnotations;
using SmartFeeder.Domain.Entities;

namespace SmartFeeder.Api.Contracts;

public record HerdRequest(
    [Required, StringLength(100, MinimumLength = 1)] string Name,
    [StringLength(100)] string? Breed,
    [Range(1, 100_000)] int AnimalCount);

public record HerdResponse(
    Guid Id,
    string Name,
    string Breed,
    int AnimalCount,
    DateTime CreatedAt,
    int DeviceCount);

public static class HerdMappings
{
    public static HerdResponse ToResponse(this Herd h, int deviceCount) =>
        new(h.Id, h.Name, h.Breed, h.AnimalCount, h.CreatedAt, deviceCount);
}
