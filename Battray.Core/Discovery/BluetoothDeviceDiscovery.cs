using Battray.Devices;
using Battray.Providers;
using Battray.Windows;

namespace Battray.Discovery;

internal static class BluetoothDeviceDiscovery
{
    private static readonly Guid BluetoothClass = new("e0cbf06c-cd8b-4647-bb8a-263b43f0f974");

    private static bool IsBluetooth(DeviceNode node) =>
        node.ClassGuid == BluetoothClass ||
        node.InstanceId.StartsWith(@"BTHENUM\", StringComparison.OrdinalIgnoreCase) ||
        node.InstanceId.StartsWith(@"BTHLE\", StringComparison.OrdinalIgnoreCase);

    /// <summary>Associa também perfis System/HID usando apenas identidade física verificável.</summary>
    public static IEnumerable<BatteryDevice> Discover(IEnumerable<DeviceNode> nodes,
        IReadOnlyDictionary<string, BatteryDevice>? known = null)
    {
        foreach (var group in nodes.GroupBy(n => n.ContainerId?.ToString() ?? n.InstanceId, StringComparer.OrdinalIgnoreCase))
        {
            var bluetooth = group.Where(IsBluetooth).OrderByDescending(n => n.Connected)
                .ThenByDescending(n => n.InstanceId.Contains(@"\DEV_", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (bluetooth.Length == 0 || (bluetooth.Any(n => n.Connected == false) && !bluetooth.Any(n => n.Connected == true))) continue;

            var instances = group.Where(n => n.Percent.HasValue && n.Connected != false)
                .OrderByDescending(n => n.Connected).ThenBy(n => n.InstanceId, StringComparer.OrdinalIgnoreCase)
                .Select(n => n.InstanceId).ToArray();
            if (instances.Length == 0)
            {
                if (known != null && known.TryGetValue(group.Key, out var previous))
                {
                    // Uma interface removida pode conservar um percentual em cache no Windows.
                    var present = group.Where(n => n.Connected != false).Select(n => n.InstanceId).ToArray();
                    yield return previous with { Provider = new BluetoothBatteryProvider(previous.Name, present) };
                }
                continue;
            }

            string name = bluetooth.Select(n => n.Name).FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)) ?? "Bluetooth";
            yield return new(group.Key, name, DeviceClassifier.Classify(group), bluetooth[0].ContainerId,
                new BluetoothBatteryProvider(name, instances));
        }
    }
}
