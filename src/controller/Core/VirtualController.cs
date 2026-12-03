using Nefarius.ViGEm.Client;
using Core.Mapping;

namespace Core.Controller
{
    public enum vConType
    {
        Xbox360,
        DualShock4
    }

    public class vController : IDisposable
    {
        private readonly ViGEmClient _client;
        private readonly List<IGamePad> _vControllers = new();
        private readonly object _lock = new();
        private bool _disposed;

        public vController()
        {
            try
            {
                _client = new ViGEmClient();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    "Could not connect to the ViGEmBus driver. " +
                    "Make sure it is installed (https://github.com/nefarius/ViGEmBus/releases) " +
                    "and restart your PC if you just installed it.", ex);
            }
        }

        public IGamePad CreateController(vConType conType)
        {
            lock (_lock)
            {
                ObjectDisposedException.ThrowIf(_disposed, this);

                IGamePad newController = conType switch
                {
                    vConType.DualShock4 => new DualShockGamepad(_client),
                    // default to xbox
                    _ => new XboxGamepad(_client)
                };

                _vControllers.Add(newController);
                return newController;
            }
        }

        public void DisconnectController(IGamePad controller)
        {
            lock (_lock)
            {
                if (_vControllers.Remove(controller))
                {
                    controller.Dispose();
                }
            }
        }

        public void Dispose()
        {
            DumpControllers();
        }

        public void DumpControllers()
        {
            lock (_lock)
            {
                if (_disposed) return;
                _disposed = true;

                foreach (IGamePad controller in _vControllers)
                {
                    try
                    {
                        controller.Dispose();
                    }
                    catch
                    {
                    }
                }

                _vControllers.Clear();
                _client.Dispose();
            }
        }
    }
}