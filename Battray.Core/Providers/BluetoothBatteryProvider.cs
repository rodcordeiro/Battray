using Battray.Windows;

namespace Battray.Providers;

/// <summary>Consulta os nós do mesmo periférico que já expuseram bateria.</summary>
internal sealed class BluetoothBatteryProvider(string name, string[] instances) : IBatteryProvider
{
    public string Name => name;

    public BatteryReading? ReadBattery()
    {
        foreach (string instance in instances)
            if (WindowsDeviceProperties.ReadBattery(instance) is int percent)
                return new(Name, percent, ChargeStatus.Unknown);
        return null;
    }
}
