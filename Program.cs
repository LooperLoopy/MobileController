using System.Net.WebSockets;
using System.Text;

using Core.Controller;

var builder = WebApplication.CreateBuilder();
var app = builder.Build();
app.UseWebSockets();
app.UseDefaultFiles();
app.UseStaticFiles();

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

            String msg = Encoding.UTF8.GetString(buffer, 0, result.Count);
            //var parts = msg.Split(':');

            Console.WriteLine(msg);
        }
    } catch (OperationCanceledException)
    {
        
    }
    
});

app.Run("http://0.0.0");
