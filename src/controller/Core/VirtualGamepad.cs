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
        private List<IGamePad> _vControllers = new();
        public vController()
        {
            _client = new ViGEmClient();
        }

        public IGamePad CreateController(vConType conType)
        {
            IGamePad newController;

            switch (conType)
            {
                case vConType.Xbox360:
                    newController = new XboxGamepad(_client);
                    break;
                case vConType.DualShock4:
                    newController = new DualShockGamepad(_client);
                    break;
                default:
                    // default to xbox
                    newController = new XboxGamepad(_client);
                    break;
            }

            _vControllers.Add(newController);

            return newController;
        }

        public void DisconnectController(IGamePad controller)
        {
            controller.Dispose();
            _vControllers.Remove(controller);
        }

        public void Dispose()
        {
            DumpControllers();
        }

        public void DumpControllers()
        {
            foreach (IGamePad controller in _vControllers)
            {
                controller.Dispose();
            }
            _vControllers.Clear();
            _client.Dispose();
        }

    }
}