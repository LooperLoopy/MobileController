using System.Collections.Concurrent;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Net.WebSockets;
using System.Text;

using Core.Controller;
using Core.Mapping;

var builder = WebApplication.CreateBuilder();
builder.Services.AddSingleton<vController>();

var app = builder.Build();
app.UseWebSockets();
app.UseDefaultFiles();
app.UseStaticFiles();

var controllerManager = app.Services.GetRequiredService<vController>();

VirtualMapper.LoadConfig();

var connections = new ConcurrentDictionary<string, ControllerConnection>();

app.Map("/ws/{id}", async (string id, string? conType, HttpContext context, IHostApplicationLifetime lifetime) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    vConType type;

    if (Enum.TryParse(conType, ignoreCase: true, out vConType c))
    {
        type = c;
    } 
    else
    {
        context.Response.StatusCode = 400;
        await context.Response.WriteAsync($"Invalid controller type: '{conType}'.");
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
            if (result.MessageType == WebSocketMessageType.Close) break;

            string msg = Encoding.UTF8.GetString(buffer, 0, result.Count);

            VirtualMapper.InputToGamepad(msg, gamepad);
        }
    } catch (OperationCanceledException){}
    finally
    {
        controllerManager.DisconnectController(connections[connectionId].gamepad);
        connections.TryRemove(connectionId, out _);
    }
});

// temporary
string localIp = NetworkInterface.GetAllNetworkInterfaces()
    .Where(ni => ni.OperationalStatus == OperationalStatus.Up 
              && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback
              && ni.GetIPProperties().GatewayAddresses.Any())
    .SelectMany(ni => ni.GetIPProperties().UnicastAddresses)
    .FirstOrDefault(ip => ip.Address.AddressFamily == AddressFamily.InterNetwork)
    ?.Address.ToString() ?? "Not found";

Console.WriteLine($"Local IP: {localIp}");

app.Run("http://0.0.0");

record ControllerConnection(WebSocket socket, string id, IGamePad gamepad);