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

var controller = app.Services.GetRequiredService<vController>();
var gamepad = controller.CreateController(vConType.Xbox360);

VirtualMapper.LoadConfig();

app.Map("/ws", async (HttpContext context, IHostApplicationLifetime lifetime) =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    using var ws = await context.WebSockets.AcceptWebSocketAsync();
    var buffer = new byte[1024];

    try
    {
        while (ws.State == WebSocketState.Open && !lifetime.ApplicationStopping.IsCancellationRequested)
        {
            var result = await ws.ReceiveAsync(buffer, lifetime.ApplicationStopping);
            if (result.MessageType == WebSocketMessageType.Close) break;

            string msg = Encoding.UTF8.GetString(buffer, 0, result.Count);

            VirtualMapper.InputToGamepad(msg, gamepad);
        }
    } catch (OperationCanceledException)
    {
        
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
