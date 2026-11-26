using System.Globalization;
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
            var parts = msg.Split(':');

            string input = parts[0];
            string map = parts[1];

            if (input == "B" && parts.Length == 3)
            {
                bool pressed = parts[2] == "1";
                switch (map)
                {
                    case "North": gamepad.SetButton(GamepadButton.North, pressed); break;
                    case "East": gamepad.SetButton(GamepadButton.East, pressed); break;
                    case "South": gamepad.SetButton(GamepadButton.South, pressed); break;
                    case "West": gamepad.SetButton(GamepadButton.West, pressed); break;
                    case "LB": gamepad.SetButton(GamepadButton.LeftBumper, pressed); break;
                    case "RB": gamepad.SetButton(GamepadButton.RightBumper, pressed); break;
                    case "Select": gamepad.SetButton(GamepadButton.Select, pressed); break;
                    case "Start": gamepad.SetButton(GamepadButton.Start, pressed); break;
                    case "Up": gamepad.SetButton(GamepadButton.DPadUp, pressed); break;
                    case "Down": gamepad.SetButton(GamepadButton.DPadDown, pressed); break;
                    case "Left": gamepad.SetButton(GamepadButton.DPadLeft, pressed); break;
                    case "Right": gamepad.SetButton(GamepadButton.DPadRight, pressed); break;
                }

                gamepad.Update();
            } 
            else if (input == "J" && parts.Length == 4)
            {
                if(float.TryParse(parts[2], CultureInfo.InvariantCulture, out float normX) && float.TryParse(parts[3], CultureInfo.InvariantCulture, out float normY))
                {
                    switch (map)
                    {
                        case "L":
                            gamepad.SetLeftStick(normX, normY);
                            break;
                        case "R":
                            gamepad.SetRightStick(normX, normY);
                            break;
                    }

                    gamepad.Update();
                }
            } else if (input == "T")
            {
                if(float.TryParse(parts[2], CultureInfo.InvariantCulture, out float normVal))
                {
                    switch (map)
                    {
                        case "L":
                            gamepad.SetLeftTrigger(normVal);
                            break;
                        case "R":
                            gamepad.SetRightTrigger(normVal);
                            break;
                    }

                    gamepad.Update();
                }
            }
        }
    } catch (OperationCanceledException)
    {
        
    }
    
});

string localIp = NetworkInterface.GetAllNetworkInterfaces()
    .Where(ni => ni.OperationalStatus == OperationalStatus.Up 
              && ni.NetworkInterfaceType != NetworkInterfaceType.Loopback
              && ni.GetIPProperties().GatewayAddresses.Any())
    .SelectMany(ni => ni.GetIPProperties().UnicastAddresses)
    .FirstOrDefault(ip => ip.Address.AddressFamily == AddressFamily.InterNetwork)
    ?.Address.ToString() ?? "Not found";

Console.WriteLine($"Local IP: {localIp}");

app.Run("http://0.0.0");
