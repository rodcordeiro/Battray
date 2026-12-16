<img src="docs/img/logo.png" width="96" alt="Battray icon">

# Battray

[Português](README.md) · **English**

This fork of [Battray](https://github.com/dellabeneta/Battray) monitors Bluetooth peripherals in the Windows tray alongside the Logitech PRO X Superlight 2 and AULA F75.

Pair a device in Windows and click **Atualizar agora** to discover it. Battray reads the battery percentage exposed by Windows and the driver offline. It also refreshes after resume. A cached value may lag behind the device. A reading of 100% alone does not establish charging status.

The LIFT B and KD-780 were detected automatically. Headphones share one icon across audio profiles when Windows supplies a common container ID. Devices without a battery property are skipped on first discovery. A menu icon remains available when no devices are visible. See the [validation report in Portuguese](docs/validacao-bluetooth.md).

![Tray icons in each state](docs/img/tray-icons.png)

Each device has its own icon, and the color shows the level:

| Color | Meaning |
|---|---|
| White | above 50% |
| Yellow | 21 to 50% |
| Red | 20% or less |
| Green | charging |
| Gray | no reading |

The app's interface is in Brazilian Portuguese.

## Usage

- **Hover over an icon:** shows the percentage, availability and the time of the last successful reading.
- **Left-click:** reads the battery right away. Otherwise it reads every 2 minutes.
- **Right-click:** opens a menu with the time of the last reading, *Atualizar agora* (refresh now), *Iniciar com o Windows* (start with Windows) and *Sair* (exit).

There is also a terminal version, which reads once and exits:

```
> Battray-cli.exe
Superlight 2: 89% (descarregando)
AULA F75: 88% (descarregando)
LIFT B: 70%
KD-780: 90%
```

## Supported devices

| Device | Connection | USB (VID:PID) |
|---|---|---|
| Logitech PRO X Superlight 2 | LIGHTSPEED receiver | `046D:C547` |
| Logitech PRO X Superlight 2 | USB cable | `046D:C094` |
| AULA F75 | 2.4 GHz dongle | `3554:FA09` |

The F75 is only read with its switch set to **2.4 GHz**. Bluetooth and wired modes are not supported. The table lists dedicated USB providers.

## Build

You need 64-bit Windows and the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```powershell
git clone https://github.com/rodcordeiro/Battray.git
cd Battray
dotnet publish Battray.Tray -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
dotnet publish Battray.Cli -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o dist
```

Use the executables in the `dist` folder. To run on another PC, install the .NET 8 Desktop Runtime there, or build with `--self-contained true` for a larger file with no dependencies.

## Windows warning on first run

The first time you open the executables from the Releases page, Windows may show the message **"Windows protected your PC"**. It appears because the files are not digitally signed.

Battray is a small project made for personal use, and the cost of a signing certificate would not make sense for it.

To open it anyway, click **More info** and then **Run anyway**. If you would rather not trust a prebuilt executable, all the code is here and you can build your own, as explained above.

## Common questions

**An icon stays gray right after login.** The device is probably asleep, or the dongle has not answered yet. Battray tries again every 5 seconds, up to 12 times, and then every 2 minutes.

**The F75 stops at 99% while plugged in.** That is how the keyboard reports its charge. In our test it only moved to 100% after the cable was unplugged and plugged back in.

**I can't see the icons.** Windows 11 hides new icons behind the `^` arrow. Drag them to the taskbar to keep them visible.

## Documentation

- [AULA F75 battery protocol](docs/aula-f75-protocol.md): how the reading was found, and the message format.
- [Development guide](docs/development.md): code layout and how to add a device.

## License

[MIT](LICENSE). USB access uses the [HidSharp](https://www.nuget.org/packages/HidSharp) library, licensed under Apache 2.0.

Independent project, not affiliated with Logitech or AULA. Trademarks belong to their owners.
