using Nefarius.ViGEm.Client;
using Nefarius.ViGEm.Client.Targets;
using Nefarius.ViGEm.Client.Targets.DualShock4;
using Nefarius.ViGEm.Client.Targets.Xbox360;

namespace Core.Mapping
{
    public enum GamepadButton
    {
        South,
        East,
        West,
        North,
        LeftBumper,
        RightBumper,
        Select,
        Start,
        DPadUp,
        DPadDown,
        DPadLeft,
        DPadRight
    }

    public interface IGamePad : IDisposable
    {
        void SetButton(GamepadButton button, bool pressed);
        void SetLeftStick(float x, float y);
        void SetRightStick(float x, float y);
        void SetRightTrigger(float val);
        void SetLeftTrigger(float val);
        void Update();
    }

    public class XboxGamepad : IGamePad
    {
        private readonly IXbox360Controller _pad;
        private bool _disposed;

        public XboxGamepad(ViGEmClient client)
        {
            _pad = client.CreateXbox360Controller();
            _pad.AutoSubmitReport = false;
            _pad.Connect();
        }

        public void SetButton(GamepadButton button, bool pressed)
        {
            var mapped = button switch
            {
                GamepadButton.South => Xbox360Button.A,
                GamepadButton.East => Xbox360Button.B,
                GamepadButton.West => Xbox360Button.X,
                GamepadButton.North => Xbox360Button.Y,
                GamepadButton.LeftBumper => Xbox360Button.LeftShoulder,
                GamepadButton.RightBumper => Xbox360Button.RightShoulder,
                GamepadButton.Select => Xbox360Button.Back,
                GamepadButton.Start => Xbox360Button.Start,
                GamepadButton.DPadUp => Xbox360Button.Up,
                GamepadButton.DPadDown => Xbox360Button.Down,
                GamepadButton.DPadLeft => Xbox360Button.Left,
                GamepadButton.DPadRight => Xbox360Button.Right,
                _ => throw new ArgumentOutOfRangeException(nameof(button))
            };
            _pad.SetButtonState(mapped, pressed);
        }

        private static short ToAxis(float value) =>
            (short)(Math.Clamp(value, -1f, 1f) * 32767);

        public void SetLeftStick(float x, float y)
        {
            _pad.SetAxisValue(Xbox360Axis.LeftThumbX, ToAxis(x));
            _pad.SetAxisValue(Xbox360Axis.LeftThumbY, ToAxis(y));
        }

        public void SetRightStick(float x, float y)
        {
            _pad.SetAxisValue(Xbox360Axis.RightThumbX, ToAxis(x));
            _pad.SetAxisValue(Xbox360Axis.RightThumbY, ToAxis(y));
        }

        public void SetLeftTrigger(float val)
        {
            _pad.SetSliderValue(Xbox360Slider.LeftTrigger, (byte)(Math.Clamp(val, 0f, 1f) * 255));
        }

        public void SetRightTrigger(float val)
        {
            _pad.SetSliderValue(Xbox360Slider.RightTrigger, (byte)(Math.Clamp(val, 0f, 1f) * 255));
        }

        public void Update() => _pad.SubmitReport();

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _pad.Disconnect();
            (_pad as IDisposable)?.Dispose();
        }
    }

    public class DualShockGamepad : IGamePad
    {
        private readonly IDualShock4Controller _pad;
        private bool _up, _down, _left, _right;
        private bool _disposed;

        public DualShockGamepad(ViGEmClient client)
        {
            _pad = client.CreateDualShock4Controller();
            _pad.AutoSubmitReport = false;
            _pad.Connect();
        }

        public void SetButton(GamepadButton button, bool pressed)
        {
            if (button is GamepadButton.DPadUp or GamepadButton.DPadDown or GamepadButton.DPadLeft or GamepadButton.DPadRight)
            {
                UpdateDPad(button, pressed);
                return;
            }

            var mapped = button switch
            {
                GamepadButton.South => DualShock4Button.Cross,
                GamepadButton.East => DualShock4Button.Circle,
                GamepadButton.West => DualShock4Button.Square,
                GamepadButton.North => DualShock4Button.Triangle,
                GamepadButton.LeftBumper => DualShock4Button.ShoulderLeft,
                GamepadButton.RightBumper => DualShock4Button.ShoulderRight,
                GamepadButton.Select => DualShock4Button.Share,
                GamepadButton.Start => DualShock4Button.Options,
                _ => throw new ArgumentOutOfRangeException(nameof(button))
            };
            _pad.SetButtonState(mapped, pressed);
        }

        private void UpdateDPad(GamepadButton dir, bool pressed)
        {
            if (dir == GamepadButton.DPadUp) _up = pressed;
            if (dir == GamepadButton.DPadDown) _down = pressed;
            if (dir == GamepadButton.DPadLeft) _left = pressed;
            if (dir == GamepadButton.DPadRight) _right = pressed;

            var dpad = (_up, _down, _left, _right) switch
            {
                (true, false, false, false) => DualShock4DPadDirection.North,
                (true, false, false, true) => DualShock4DPadDirection.Northeast,
                (false, false, false, true) => DualShock4DPadDirection.East,
                (false, true, false, true) => DualShock4DPadDirection.Southeast,
                (false, true, false, false) => DualShock4DPadDirection.South,
                (false, true, true, false) => DualShock4DPadDirection.Southwest,
                (false, false, true, false) => DualShock4DPadDirection.West,
                (true, false, true, false) => DualShock4DPadDirection.Northwest,
                _ => DualShock4DPadDirection.None
            };
            _pad.SetDPadDirection(dpad);
        }

        private static byte ToAxis(float value) =>
            (byte)Math.Round((Math.Clamp(value, -1f, 1f) + 1f) * 127.5f);

        private static byte ToAxisY(float value) => ToAxis(-value);

        public void SetLeftStick(float x, float y)
        {
            _pad.SetAxisValue(DualShock4Axis.LeftThumbX, ToAxis(x));
            _pad.SetAxisValue(DualShock4Axis.LeftThumbY, ToAxisY(y));
        }

        public void SetRightStick(float x, float y)
        {
            _pad.SetAxisValue(DualShock4Axis.RightThumbX, ToAxis(x));
            _pad.SetAxisValue(DualShock4Axis.RightThumbY, ToAxisY(y));
        }

        public void SetLeftTrigger(float val)
        {
            _pad.SetSliderValue(DualShock4Slider.LeftTrigger, (byte)(Math.Clamp(val, 0f, 1f) * 255));
        }

        public void SetRightTrigger(float val)
        {
            _pad.SetSliderValue(DualShock4Slider.RightTrigger, (byte)(Math.Clamp(val, 0f, 1f) * 255));
        }

        public void Update() => _pad.SubmitReport();

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            _pad.Disconnect();
            (_pad as IDisposable)?.Dispose();
        }
    }
}