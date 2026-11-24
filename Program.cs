using System.Net.WebSockets;
using System.Text;

using Core.Controller;

var builder = WebApplication.CreateBuilder();
var app = builder.Build();
app.UseWebSockets();



app.Run("http://localhost:5000");
