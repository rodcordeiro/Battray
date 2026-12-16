# Development guide

[Português](desenvolvimento.md) · **English**

## Layout

| Folder | Content |
|---|---|
| `Battray.Core` | catalog, PnP discovery and providers |
| `Battray.Tray` | system tray app (WinForms) |
| `Battray.Cli` | terminal version |
| `assets` | program icon and its generator (`IconGen`) |

The executables' version, company and copyright are set in `Directory.Build.props`. Code comments are in Portuguese.

## Adding a device

For Bluetooth, inspect `Windows/WindowsDeviceProperties.cs` and `Discovery/BluetoothDeviceDiscovery.cs` in the Core. SetupAPI reads present nodes across classes. The KD-780 reports its category on Bluetooth and its battery on System. Group by valid `ContainerId`, falling back to the instance ID. Keep hardware identifiers out of logs.

For a custom protocol, implement `IBatteryProvider` and register it in `Devices/DeviceCatalog.cs` for both clients. Return null for an unavailable reading. Preserve zero as a valid percentage. Check the CLI and tray using the [validation report](validacao-bluetooth.md).

## Reading the Superlight 2

The mouse uses Logitech's HID++ 2.0 protocol, with 20-byte `0x11` reports:

1. Function 0 of the root feature returns the index of feature `0x1004` (Unified Battery).
2. Function 1 of that feature returns the percentage and charging status.

The device index is `1` through the receiver and `0xFF` over the cable. Each request uses a different software ID. Without that, a late answer can be mistaken for the answer to the next request and produce a wrong percentage.

To see the messages exchanged with the mouse:

```powershell
$env:BATTRAY_DEBUG = '1'
dotnet run --project Battray.Cli
```

## Icons

Tray icons are drawn on a 16×16 grid, because that is their size when the display is at 100% scale. To generate an image with every style and state:

```powershell
dotnet build Battray.Tray
.\Battray.Tray\bin\Debug\net8.0-windows\Battray.exe --preview-icons preview
```

To regenerate the program icon, run `dotnet run` inside `assets/IconGen`.

## Before publishing

Close any running Battray, because Windows will not overwrite an executable in use. The build also leaves a copy of the program in `Battray.Tray/bin/Release`; only create shortcuts to the version in `dist`.
