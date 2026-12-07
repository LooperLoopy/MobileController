using System.Collections.Concurrent;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;

using Core.Controller;
using Core.Mapping;
using App.Config;

var builder = WebApplication.CreateBuilder();
builder.Services.AddSingleton<vController>();

var app = builder.Build();
app.UseWebSockets();
app.UseDefaultFiles();
app.UseStaticFiles();

var controllerManager = app.Services.GetRequiredService<vController>();

VirtualMapper.LoadConfig();
AppConfig.LoadConfig();

var connections = new ConcurrentDictionary<string, ControllerConnection>();

app.Map("/ws/{id}", async (string id, string? conType, HttpContext context, IHostApplicationLifetime lifetime) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        return;
    }

    // Forces the connection to be local!
    var remoteIp = context.Connection.RemoteIpAddress;
    if (remoteIp is null || !IsPrivateLanOrLoopback(remoteIp))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return;
    }

    if (string.IsNullOrWhiteSpace(conType) ||
        !Enum.TryParse<vConType>(conType, ignoreCase: true, out var type) ||
        !Enum.IsDefined(type))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsync("Invalid controller type.");
        return;
    }

    if (connections.Count >= AppConfig.MaxConnections)
    {
        context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return;
    }

    using var ws = await context.WebSockets.AcceptWebSocketAsync();
    var connectionId = Guid.NewGuid().ToString();
    var buffer = new byte[1024];

    var gamepad = controllerManager.CreateController(type);

    var client = new ControllerConnection(ws, id, gamepad);
    connections.TryAdd(connectionId, client);

    try
    {
        while (ws.State == WebSocketState.Open && !lifetime.ApplicationStopping.IsCancellationRequested)
        {
            var result = await ws.ReceiveAsync(buffer, lifetime.ApplicationStopping);
            if (result.MessageType == WebSocketMessageType.Close)
            {
                await ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "Closing", CancellationToken.None);
                break;
            }
            if (result.MessageType != WebSocketMessageType.Text || !result.EndOfMessage)
            {
                await ws.CloseAsync(WebSocketCloseStatus.MessageTooBig, "Invalid or oversized frame", CancellationToken.None);
                break;
            }

            string msg = Encoding.UTF8.GetString(buffer, 0, result.Count);

            VirtualMapper.InputToGamepad(msg, gamepad);
        }
    } 
    catch (OperationCanceledException){}
    catch (WebSocketException){}
    finally
    {
        if (connections.TryRemove(connectionId, out var removed))
        {
            controllerManager.DisconnectController(removed.gamepad);
        }
    }
});

static bool IsPrivateLanOrLoopback(System.Net.IPAddress ip)
{
    if (System.Net.IPAddress.IsLoopback(ip)) return true;
    if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
    if (ip.AddressFamily != AddressFamily.InterNetwork) return false;

    byte[] bytes = ip.GetAddressBytes();
    return bytes[0] == 10 ||
           (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
           (bytes[0] == 192 && bytes[1] == 168);
}

// temporary
string localIp = NetworkInterface.GetAllNetworkInterfaces()
    .Where(ni => ni.OperationalStatus == OperationalStatus.Up 
              && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback
              && ni.GetIPProperties().GatewayAddresses.Any())
    .SelectMany(ni => ni.GetIPProperties().UnicastAddresses)
    .FirstOrDefault(ip => ip.Address.AddressFamily == AddressFamily.InterNetwork)
    ?.Address.ToString() ?? "Not found";

Console.WriteLine($"Local IP: {localIp}");

app.Run($"http://{AppConfig.Host}:{AppConfig.Port}");

record ControllerConnection(WebSocket socket, string id, IGamePad gamepad);