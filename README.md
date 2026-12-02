# Mobile Controller

Turn any phone, tablet, or other device into a game controller for your PC, right from the browser.

This program runs a small web server on your local network. Open its address on any device (a mobile device works best), and the page becomes a virtual gamepad. Button presses and stick movements are sent to the computer running the server, which presents them to games as a real controller.

This project is unfinished and may be buggy! Still working on it!

## Requirements

- **Windows** PC (ViGEm is Windows-only)
- [.NET SDK](https://dotnet.microsoft.com/download)
- [ViGEmBus driver](https://github.com/nefarius/ViGEmBus/releases) installed on the PC
- The PC and the controlling device on the **same local network**

## Getting Started

### 1. Install the ViGEmBus driver

Download and install the latest ViGEmBus release from the link above, then restart if prompted.

### 2. Clone and build

```bash
git clone https://github.com/LooperLoopy/MobileController.git
cd MobileController
dotnet build
```

### 3. Run the server

```bash
dotnet run
```

The server will print the address it is listening on, for example `http://192.168.1.50:5000`.

### 4. Connect a device

On your phone, open the printed address in a browser. The controller interface will load, and your inputs will show up on the PC as a gamepad.

## Acknowledgements

- [Nefarius.ViGEm.Client](https://github.com/nefarius/ViGEm.NET) and [ViGEmBus](https://github.com/nefarius/ViGEmBus) for virtual gamepad emulation