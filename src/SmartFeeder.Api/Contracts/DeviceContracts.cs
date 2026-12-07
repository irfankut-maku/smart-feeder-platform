using System.ComponentModel.DataAnnotations;
using SmartFeeder.Domain.Entities;

namespace SmartFeeder.Api.Contracts;

public record CreateDeviceRequest(
    [Required, StringLength(100, MinimumLength = 1)] string Name,
    Guid HerdId);

public record DeviceConfigRequest(
    [Range(5, 600)] int WindowSeconds,
    [Range(1, 1000)] int DemandThreshold,
    [Range(0, 1440)] int RefractoryMinutes);

public record DeviceResponse(
    Guid Id,
    string Name,
    Guid HerdId,
    int WindowSeconds,
    int DemandThreshold,
    int RefractoryMinutes,
    DateTime? LastSeenAt);

/// <summary>Anahtar yalnızca cihaz oluşturulurken bir kez gösterilir.</summary>
public record CreatedDeviceResponse(DeviceResponse Device, string ApiKey);

public record DeviceConfigResponse(int WindowSeconds, int DemandThreshold, int RefractoryMinutes);

public record DeviceEventRequest(
    [EnumDataType(typeof(FeedEventType))] FeedEventType Type,
    [Range(0.0, 1.0)] double Confidence,
    [Range(0, 10_000)] int VocalizationCount,
    DateTimeOffset OccurredAt);

public record FeedEventResponse(
    long Id,
    Guid DeviceId,
    FeedEventType Type,
    double Confidence,
    int VocalizationCount,
    DateTime OccurredAt,
    DateTime ReceivedAt);

public static class DeviceMappings
{
    public static DeviceResponse ToResponse(this Device d) =>
        new(d.Id, d.Name, d.HerdId, d.WindowSeconds, d.DemandThreshold, d.RefractoryMinutes, d.LastSeenAt);

    public static DeviceConfigResponse ToConfig(this Device d) =>
        new(d.WindowSeconds, d.DemandThreshold, d.RefractoryMinutes);

    public static FeedEventResponse ToResponse(this FeedEvent e) =>
        new(e.Id, e.DeviceId, e.Type, e.Confidence, e.VocalizationCount, e.OccurredAt, e.ReceivedAt);
}
