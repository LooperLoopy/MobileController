using System.Globalization;
using System.Text.Json;

namespace Core.Mapping
{
    public class MappingConfig
    {
        public Dictionary<string, string> Buttons {get; set;} = new();

        public Dictionary<string, JoystickConfig> Joysticks {get; set;} = new();

        public Dictionary<string, TriggerConfig> Triggers {get; set;} = new();
    }

    public class JoystickConfig
    {
        public string Target {get; set;} = "Left";
        public double Sensitivity {get; set;} = 1;
        public bool InvertX {get; set;} = false;
        public bool InvertY {get; set;} = false;
    }

    public class TriggerConfig
    {
        public string Target {get; set;} = "Left";
        public double Sensitivity {get; set;} = 1;
    }

    public class VirtualMapper
    {
        private static MappingConfig? config = null;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        public static void LoadConfig(string path = "src/controller/Config/controllerconfig.json")
        {
            var json = File.ReadAllText(path);
            
            config = JsonSerializer.Deserialize<MappingConfig>(json, JsonOptions)
                         ?? throw new InvalidDataException($"'{path}' is empty or invalid.");
        }

        public static void InputToGamepad(string msg, IGamePad gamepad)
        {
            if(config == null) {return;}

            var parts = msg.Split(':');

            string input = parts[0];
            string map = parts[1];

            if (input == "B" && parts.Length == 3)
            {
                bool pressed = parts[2] == "1";

                if (Enum.TryParse(config.Buttons[map], ignoreCase: true, out GamepadButton result))
                {
                    gamepad.SetButton(result, pressed);
                    gamepad.Update();
                }
            } 
            else if (input == "J" && parts.Length == 4)
            {
                if(float.TryParse(parts[2], CultureInfo.InvariantCulture, out float normX) && float.TryParse(parts[3], CultureInfo.InvariantCulture, out float normY))
                {
                    string target = config.Joysticks[map].Target;

                    switch (target)
                    {
                        case "Left":
                            gamepad.SetLeftStick(normX, normY);
                            break;
                        case "Right":
                            gamepad.SetRightStick(normX, normY);
                            break;
                    }

                    gamepad.Update();
                }
            } 
            else if (input == "T" && parts.Length == 3)
            {
                if(float.TryParse(parts[2], CultureInfo.InvariantCulture, out float normVal))
                {
                    string target = config.Triggers[map].Target;

                    switch (target)
                    {
                        case "Left":
                            gamepad.SetLeftTrigger(normVal);
                            break;
                        case "Right":
                            gamepad.SetRightTrigger(normVal);
                            break;
                    }

                    gamepad.Update();
                }
            }
        }
    }
    
}