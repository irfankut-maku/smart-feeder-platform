namespace SmartFeeder.Domain.Entities;

public class Herd
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public int AnimalCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Device> Devices { get; set; } = new();
}
