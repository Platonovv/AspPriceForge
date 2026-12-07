using System.Text.Json;
using Microsoft.AspNetCore.SignalR;
using PriceForge.Api.Hubs;

namespace PriceForge.UnitTests.NotificationTests;

public class SignalRChannelTests
{
    [Fact]
    public async Task SendAsync_BroadcastsPriceChangedWithHeaderAndBodyToAllClients()
    {
        var hub = new RecordingHubContext();
        var channel = new SignalRChannel(hub);

        await channel.SendAsync("Цена изменилась", "Продукт 42: новая цена 100 RUB", CancellationToken.None);

        var sent = Assert.Single(hub.AllClients.Calls);
        Assert.Equal("PriceChanged", sent.Method);
        var payload = Assert.Single(sent.Args);
        Assert.Equal("""{"header":"Цена изменилась","body":"Продукт 42: новая цена 100 RUB"}""",
                     JsonSerializer.Serialize(payload, new JsonSerializerOptions
                     {
                         Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                     }));
    }

    [Fact]
    public async Task SendAsync_PassesCancellationTokenToSignalR()
    {
        var hub = new RecordingHubContext();
        var channel = new SignalRChannel(hub);
        using var cts = new CancellationTokenSource();

        await channel.SendAsync("s", "m", cts.Token);

        Assert.Equal(cts.Token, Assert.Single(hub.AllClients.Calls).Token);
    }

    [Fact]
    public void Constructor_NullHubContext_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new SignalRChannel(null!));
    }

    private sealed record SentMessage(string Method, object?[] Args, CancellationToken Token);

    private sealed class RecordingClientProxy : IClientProxy
    {
        public List<SentMessage> Calls { get; } = [];

        public Task SendCoreAsync(string method, object?[] args, CancellationToken cancellationToken = default)
        {
            Calls.Add(new SentMessage(method, args, cancellationToken));
            return Task.CompletedTask;
        }
    }

    private sealed class RecordingHubContext : IHubContext<PriceHub>
    {
        private readonly RecordingHubClients _clients = new();

        public RecordingClientProxy AllClients => _clients.AllClients;
        public IHubClients Clients => _clients;
        public IGroupManager Groups => throw new NotSupportedException();
    }

    private sealed class RecordingHubClients : IHubClients
    {
        public RecordingClientProxy AllClients { get; } = new();

        public IClientProxy All => AllClients;
        public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
        public IClientProxy Client(string connectionId) => throw new NotSupportedException();
        public IClientProxy Clients(IReadOnlyList<string> connectionIds) => throw new NotSupportedException();
        public IClientProxy Group(string groupName) => throw new NotSupportedException();
        public IClientProxy Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();
        public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
        public IClientProxy User(string userId) => throw new NotSupportedException();
        public IClientProxy Users(IReadOnlyList<string> userIds) => throw new NotSupportedException();
    }
}
