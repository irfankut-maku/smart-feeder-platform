namespace SmartFeeder.Domain.Entities;

public enum FeedEventType
{
    DemandDetected = 1,
    FeedDispensed = 2,
    EmergencyLock = 3,
    FalseAlarmSuspected = 4
}

public class FeedEvent
{
    public long Id { get; set; }
    public Guid DeviceId { get; set; }
    public Device? Device { get; set; }

    public FeedEventType Type { get; set; }
    public double Confidence { get; set; }
    public int VocalizationCount { get; set; }
    public DateTime OccurredAt { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
}
