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
    private bool _incomplete;
    private List<DeviceNode> _nodes = [];
    private DeviceSample[] _last = [];

    public bool DiscoveryFailed { get; private set; }

    /// <summary>Descobre novamente ou repete apenas consultas indisponíveis.</summary>
    public DeviceSample[] Refresh(bool onlyMissing = false)
    {
        bool rediscover = !onlyMissing || DiscoveryFailed || _incomplete;
        if (rediscover)
        {
            try
            {
                var nodes = WindowsDeviceProperties.Enumerate(out _incomplete);
                var discovered = BluetoothDeviceDiscovery.Discover(nodes, _known)
                    .ToDictionary(d => d.Id, StringComparer.OrdinalIgnoreCase);
                if (_incomplete)
                {
                    // Sem o ID de um dos nós, a ausência no resultado não comprova remoção.
                    foreach (var (id, previous) in _known)
                        discovered.TryAdd(id, previous with { Provider = new BluetoothBatteryProvider(previous.Name, []) });
                }
                _known = discovered;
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
        // A identidade do HID só é conhecida após a consulta. Finalize os originais antes das alternativas.
        Parallel.For(0, originals.Length, Sample);
        Parallel.For(originals.Length, devices.Length, Sample);
        _last = samples;
        return Consolidate(samples);

        void Sample(int i)
        {
            var device = devices[i];
            bool dynamicDevice = i >= originals.Length;
            var previous = onlyMissing && !rediscover ? _last.FirstOrDefault(s => s.Device.Id == device.Id) : null;
            bool hasSpecific = dynamicDevice && device.ContainerId != null &&
                samples.Take(originals.Length).Any(s => s.Device.ContainerId == device.ContainerId && s.Reading != null);
            var reading = dynamicDevice && (DiscoveryFailed || hasSpecific) ? null : previous?.Reading ?? Read(device.Provider);
            if (!dynamicDevice)
            {
                string? path = device.Provider == _mouse ? _mouse.LastDevicePath : _keyboard.LastDevicePath;
                var container = FindContainer(path);
                if (container is null && reading is null)
                    container = _last.FirstOrDefault(s => s.Device.Id == device.Id)?.Device.ContainerId;
                device = device with { ContainerId = container };
            }
            samples[i] = new(device, reading, dynamicDevice, previous?.Reading is null ? DateTime.Now : previous.QueriedAt);
        }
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
