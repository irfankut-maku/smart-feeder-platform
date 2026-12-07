namespace SmartFeeder.Domain.Entities;

public class Device
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string ApiKeyHash { get; set; } = string.Empty;

    public Guid HerdId { get; set; }
    public Herd? Herd { get; set; }

    // Tezdeki karar mekanizması (Bölüm 4.3) ayarları
    public int WindowSeconds { get; set; } = 30;
    public int DemandThreshold { get; set; } = 5;
    public int RefractoryMinutes { get; set; } = 60;

    public DateTime? LastSeenAt { get; set; }
    public List<FeedEvent> Events { get; set; } = new();
}
