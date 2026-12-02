using System.Globalization;

namespace Core.Mapping
{
    public class VirtualMapper
    {
        public static void InputToGamepad(string msg, IGamePad gamepad)
        {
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
    }
    
}