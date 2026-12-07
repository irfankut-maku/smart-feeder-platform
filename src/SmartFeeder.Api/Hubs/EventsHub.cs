using Microsoft.AspNetCore.SignalR;

namespace SmartFeeder.Api.Hubs;

/// <summary>
/// Panele canlı olay akışı sağlayan SignalR hub'ı.
/// Sunucu "feedEvents" mesajıyla yeni olayları bağlı tüm panellere iter.
/// </summary>
public class EventsHub : Hub
{
    public const string Path = "/hubs/events";
    public const string FeedEventsMethod = "feedEvents";
}
