using Battray.Discovery;
using Battray.Providers;
using Battray.Windows;
using System.Diagnostics;

namespace Battray.Devices;

public sealed record DeviceSample(BatteryDevice Device, BatteryReading? Reading, bool Dynamic, DateTime QueriedAt = default);

/// <summary>Catálogo por sessão. O consumidor serializa atualizações e tentativas rápidas.</summary>
public sealed class DeviceCatalog
{
    private readonly LogitechProvider _mouse = new();
    private readonly AulaProvider _keyboard = new();
    private Dictionary<string, BatteryDevice> _known = new(StringComparer.OrdinalIgnoreCase);
    private List<DeviceNode> _nodes = [];
    private DeviceSample[] _last = [];

    public bool DiscoveryFailed { get; private set; }

    /// <summary>Descobre novamente ou repete apenas consultas indisponíveis.</summary>
    public DeviceSample[] Refresh(bool onlyMissing = false)
    {
        if (!onlyMissing || DiscoveryFailed)
        {
            try
            {
                var nodes = WindowsDeviceProperties.Enumerate();
                _known = BluetoothDeviceDiscovery.Discover(nodes, _known)
                    .ToDictionary(d => d.Id, StringComparer.OrdinalIgnoreCase);
                _nodes = nodes;
                DiscoveryFailed = false;
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("Descoberta indisponível: {0}", ex.GetType().Name);
                DiscoveryFailed = true;
            }
        }

        BatteryDevice[] originals =
        [
            new("original:logitech", _mouse.Name, DeviceKind.Mouse, null, _mouse),
            new("original:aula", _keyboard.Name, DeviceKind.Keyboard, null, _keyboard)
        ];
        var devices = originals.Concat(_known.Values).ToArray();
        var samples = new DeviceSample[devices.Length];
        Parallel.For(0, devices.Length, i =>
        {
            var device = devices[i];
            bool dynamicDevice = i >= originals.Length;
            var previous = onlyMissing ? _last.FirstOrDefault(s => s.Device.Id == device.Id) : null;
            var reading = dynamicDevice && DiscoveryFailed ? null : previous?.Reading ?? Read(device.Provider);
            if (!dynamicDevice)
            {
                string? path = device.Provider == _mouse ? _mouse.LastDevicePath : _keyboard.LastDevicePath;
                device = device with { ContainerId = FindContainer(path) };
            }
            samples[i] = new(device, reading, dynamicDevice, previous?.Reading is null ? DateTime.Now : previous.QueriedAt);
        });
        _last = samples;
        return Consolidate(samples);
    }

    // Compara o caminho HID efetivamente aberto com a instância completa, sem adivinhar pelo VID/PID.
    private Guid? FindContainer(string? path)
    {
        if (path is null) return null;
        return _nodes.FirstOrDefault(n => path.StartsWith(@"\\?\" + n.InstanceId.Replace('\\', '#') + "#{",
            StringComparison.OrdinalIgnoreCase))?.ContainerId;
    }

    internal static DeviceSample[] Consolidate(IEnumerable<DeviceSample> samples) =>
        samples.GroupBy(s => s.Device.ContainerId?.ToString() ?? s.Device.Id, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.OrderBy(s => s.Reading is null ? 2 : s.Dynamic ? 1 : 0).First()).ToArray();

    private static BatteryReading? Read(IBatteryProvider provider)
    {
        try { return provider.ReadBattery(); }
        catch (Exception ex)
        {
            Trace.TraceWarning("Falha de leitura: {0}", ex.GetType().Name);
            return null;
        }
    }
}
