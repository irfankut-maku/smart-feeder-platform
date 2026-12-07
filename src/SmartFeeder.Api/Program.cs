using System.Text.Json.Serialization;
using Scalar.AspNetCore;
using SmartFeeder.Api.Hubs;
using SmartFeeder.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddSignalR()
    .AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddInfrastructure(builder.Configuration.GetConnectionString("Default")!);
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // Test arayüzü: /scalar
}

app.UseHttpsRedirection();
app.UseDefaultFiles();   // "/" adresinde wwwroot/index.html (canlı panel)
app.UseStaticFiles();
app.UseAuthorization();

app.MapControllers();
app.MapHub<EventsHub>(EventsHub.Path);

app.Run();
