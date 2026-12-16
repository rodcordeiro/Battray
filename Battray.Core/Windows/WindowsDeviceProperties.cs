using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using static Battray.Windows.NativeMethods;

namespace Battray.Windows;

internal sealed record DeviceNode(string InstanceId, Guid? ContainerId, Guid ClassGuid, string Name,
    string Category, string HardwareIds, bool? Connected, int? Percent);

/// <summary>Consultas somente leitura aos nós PnP presentes e às suas propriedades.</summary>
internal static class WindowsDeviceProperties
{
    private static readonly Guid Device = new("a45c254e-df1c-4efd-8020-67d146a850e0");
    private static readonly Guid Container = new("78c34fc8-104a-4aca-9ea4-524d52996e57");
    private static readonly Guid Computer = new("00000000-0000-0000-ffff-ffffffffffff");
    private static readonly PropertyKey ContainerId = new(new("8c7ed206-3f8a-4827-b3ab-ae9e1faefc6c"), 2);
    private static readonly PropertyKey IsPresent = new(new("540b947e-8b40-45bc-a8a2-6a0b894cbda2"), 5);
    private static readonly PropertyKey Connected = new(Container, 55);
    private static readonly PropertyKey Battery = new(new("104ea319-6ee2-4701-bd47-8ddbf425bbe5"), 2);

    public static List<DeviceNode> Enumerate(out bool incomplete)
    {
        incomplete = false;
        const uint presentAllClasses = 0x02 | 0x04;
        using var set = SetupDiGetClassDevsW(0, 0, 0, presentAllClasses);
        if (set.IsInvalid) throw new Win32Exception(Marshal.GetLastWin32Error());

        List<DeviceNode> nodes = [];
        var id = new StringBuilder(256);
        var buffer = new byte[4096];
        for (uint index = 0; ; ++index)
        {
            var info = DeviceInfo.Create();
            if (!SetupDiEnumDeviceInfo(set, index, ref info))
            {
                int error = Marshal.GetLastWin32Error();
                if (error == 259) return nodes; // ERROR_NO_MORE_ITEMS
                throw new Win32Exception(error);
            }
            if (!SetupDiGetDeviceInstanceIdW(set, ref info, id, (uint)id.Capacity, out _))
            {
                Trace.TraceWarning("Instância PnP indisponível durante a enumeração.");
                incomplete = true;
                continue;
            }

            ReadOnlySpan<byte> Read(PropertyKey key, uint type) => Property(set, ref info, key, type, buffer);
            string Text(PropertyKey key, uint type = 0x12) => Encoding.Unicode.GetString(Read(key, type)).TrimEnd('\0');

            var bytes = Read(ContainerId, 0x0d);
            Guid container = bytes.Length == 16 ? new Guid(bytes) : Guid.Empty;
            string name = Text(new(Device, 14));
            var state = Read(Connected, 0x11);
            bool? connected = state.Length == 1 ? state[0] != 0 : null;
            nodes.Add(new(id.ToString(), container == Guid.Empty || container == Computer ? null : container,
                info.ClassGuid, name.Length > 0 ? name : Text(new(Device, 2)),
                Text(new(Container, 90), 0x2012) + "\0" + Text(new(Container, 97)),
                Text(new(Device, 3), 0x2012), connected, Percent(Read(Battery, 3))));
        }
    }

    /// <summary>Reabre apenas a instância escolhida, sem enumerar o computador.</summary>
    public static int? ReadBattery(string instanceId)
    {
        using var set = SetupDiCreateDeviceInfoList(0, 0);
        var info = DeviceInfo.Create();
        if (set.IsInvalid || !SetupDiOpenDeviceInfoW(set, instanceId, 0, 0, ref info)) return null;
        var buffer = new byte[16];
        // Uma instância removida ainda pode expor a bateria em cache.
        if (Property(set, ref info, IsPresent, 0x11, buffer) is not [> 0] ||
            Property(set, ref info, Connected, 0x11, buffer) is [0]) return null;
        return Percent(Property(set, ref info, Battery, 3, buffer));
    }

    internal static int? Percent(ReadOnlySpan<byte> value)
    {
        if (value is [<= 100]) return value[0];
        if (!value.IsEmpty) Trace.TraceWarning("Percentual PnP inválido.");
        return null;
    }

    private static ReadOnlySpan<byte> Property(DeviceSet set, scoped ref DeviceInfo info, PropertyKey key,
        uint expected, byte[] buffer)
    {
        if (!SetupDiGetDevicePropertyW(set, ref info, key, out uint actual, buffer, (uint)buffer.Length, out uint size, 0))
        {
            if (Marshal.GetLastWin32Error() == 5) Trace.TraceWarning("Acesso negado à propriedade PnP.");
            return default;
        }
        if (actual == expected && size <= buffer.Length) return buffer.AsSpan(0, (int)size);
        Trace.TraceWarning("Tipo ou tamanho de propriedade PnP inesperado.");
        return default;
    }
}
