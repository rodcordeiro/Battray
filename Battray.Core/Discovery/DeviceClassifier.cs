using Battray.Devices;
using Battray.Windows;

namespace Battray.Discovery;

/// <summary>Combina categorias do contêiner e usos HID sem consultar nomes localizados.</summary>
internal static class DeviceClassifier
{
    private static readonly Guid Mouse = new("4d36e96f-e325-11ce-bfc1-08002be10318");
    private static readonly Guid Keyboard = new("4d36e96b-e325-11ce-bfc1-08002be10318");

    public static DeviceKind Classify(IEnumerable<DeviceNode> nodes)
    {
        var categories = nodes.SelectMany(n => n.Category.Split(['\0', '.'], StringSplitOptions.RemoveEmptyEntries))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        bool HasUsage(string usage) => nodes.Any(n => n.HardwareIds.Contains(
            "HID_DEVICE_UP:0001_U:" + usage, StringComparison.OrdinalIgnoreCase));

        if (categories.Overlaps(["Headset", "Headsets", "Headphone", "Headphones",
            "Earbud", "Earbuds", "Earphone", "Earphones", "InEar"]))
            return DeviceKind.Headphone;
        if (categories.Overlaps(["GameController", "Gamepad", "Joystick"]) || HasUsage("0004") || HasUsage("0005"))
            return DeviceKind.Controller;
        if (categories.Contains("Mouse")) return DeviceKind.Mouse;
        if (categories.Contains("Keyboard")) return DeviceKind.Keyboard;
        if (nodes.Any(n => n.ClassGuid == Mouse) || HasUsage("0002")) return DeviceKind.Mouse;
        if (nodes.Any(n => n.ClassGuid == Keyboard) || HasUsage("0006")) return DeviceKind.Keyboard;
        return DeviceKind.Battery;
    }
}
