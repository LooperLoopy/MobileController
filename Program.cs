using System.Globalization;
using System.Net.WebSockets;
using System.Text;

using Core.Controller;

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

            if (parts[0] == "B" && parts.Length == 3)
            {
                bool pressed = parts[2] == "1";
                switch (parts[1])
                {
                    case "North": gamepad.SetButton(Core.Mapping.GamepadButton.North, pressed); break;
                    case "East": gamepad.SetButton(Core.Mapping.GamepadButton.East, pressed); break;
                    case "South": gamepad.SetButton(Core.Mapping.GamepadButton.South, pressed); break;
                    case "West": gamepad.SetButton(Core.Mapping.GamepadButton.West, pressed); break;
                    case "LB": gamepad.SetButton(Core.Mapping.GamepadButton.LeftBumper, pressed); break;
                    case "RB": gamepad.SetButton(Core.Mapping.GamepadButton.RightBumper, pressed); break;
                    case "Select": gamepad.SetButton(Core.Mapping.GamepadButton.Select, pressed); break;
                    case "Start": gamepad.SetButton(Core.Mapping.GamepadButton.Start, pressed); break;
                    case "Up": gamepad.SetButton(Core.Mapping.GamepadButton.DPadUp, pressed); break;
                    case "Down": gamepad.SetButton(Core.Mapping.GamepadButton.DPadDown, pressed); break;
                    case "Left": gamepad.SetButton(Core.Mapping.GamepadButton.DPadLeft, pressed); break;
                    case "Right": gamepad.SetButton(Core.Mapping.GamepadButton.DPadRight, pressed); break;
                }

                gamepad.Update();
            } 
            else if (parts[0] == "J" && parts.Length == 4)
            {
                if(float.TryParse(parts[2], CultureInfo.InvariantCulture, out float normX) && float.TryParse(parts[3], CultureInfo.InvariantCulture, out float normY))
                {
                    switch (parts[1])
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
            }
        }
    } catch (OperationCanceledException)
    {
        
    }
    
});

app.Run("http://0.0.0");
