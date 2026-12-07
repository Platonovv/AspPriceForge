using Microsoft.AspNetCore.SignalR;
using PriceForge.Application.Notifications;

namespace PriceForge.Api.Hubs;

public class SignalRChannel : INotificationChannel
{
    private readonly IHubContext<PriceHub> _hubContext;

    public SignalRChannel(IHubContext<PriceHub> priceHub)
    {
        ArgumentNullException.ThrowIfNull(priceHub);

        _hubContext = priceHub;
    }

    public async Task SendAsync(string subject, string message, CancellationToken ct)
    {
        await _hubContext.Clients.All.SendAsync("PriceChanged", new {header = subject, body = message}, ct);
    }
}
