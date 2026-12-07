using SmartFeeder.Domain.Entities;

namespace SmartFeeder.Api.Contracts;

/// <summary>Panelde gösterilen olay: cihaz ve sürü adıyla birlikte.</summary>
public record LiveEventMessage(
    long Id,
    Guid DeviceId,
    string DeviceName,
    string HerdName,
    FeedEventType Type,
    double Confidence,
    int VocalizationCount,
    DateTime OccurredAt,
    DateTime ReceivedAt);

public record EventSummaryResponse(
    int Hours,
    int DemandDetected,
    int FeedDispensed,
    int EmergencyLock,
    int FalseAlarmSuspected);
