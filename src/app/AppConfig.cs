using System.Text.Json;

namespace App.Config
{
    public class AppConfig
    {
        public static string Host {get; set;} = "0.0.0.0";
        public static int Port {get; set;}
        public static int MaxConnections {get; set;}

        private static AppConfig? config = null;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        public static void LoadConfig(string path = "src/app/Config/appconfig.json")
        {
            var json = File.ReadAllText(path);
            
            config = JsonSerializer.Deserialize<AppConfig>(json, JsonOptions)
                         ?? throw new InvalidDataException($"'{path}' is empty or invalid.");
        }
    }
}