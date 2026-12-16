using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Text;

namespace Battray.Windows;

internal static class NativeMethods
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct DeviceInfo
    {
        public uint Size;
        public Guid ClassGuid;
        public uint DevInst;
        public UIntPtr Reserved;

        public static DeviceInfo Create() => new() { Size = (uint)Marshal.SizeOf<DeviceInfo>() };
    }

    [StructLayout(LayoutKind.Sequential)]
    internal readonly struct PropertyKey(Guid format, uint id)
    {
        private readonly Guid _format = format;
        private readonly uint _id = id;
    }

    internal sealed class DeviceSet : SafeHandleZeroOrMinusOneIsInvalid
    {
        public DeviceSet() : base(true) { }
        protected override bool ReleaseHandle() => SetupDiDestroyDeviceInfoList(handle);
    }

    private const string Library = "setupapi.dll";

    [DllImport(Library, ExactSpelling = true, SetLastError = true)]
    internal static extern DeviceSet SetupDiGetClassDevsW(IntPtr classGuid, IntPtr enumerator, IntPtr parent, uint flags);

    [DllImport(Library, ExactSpelling = true, SetLastError = true)]
    internal static extern DeviceSet SetupDiCreateDeviceInfoList(IntPtr classGuid, IntPtr parent);

    [DllImport(Library, ExactSpelling = true, SetLastError = true, CharSet = CharSet.Unicode)]
    internal static extern bool SetupDiOpenDeviceInfoW(DeviceSet set, string id, IntPtr parent, uint flags, ref DeviceInfo info);

    [DllImport(Library, ExactSpelling = true, SetLastError = true)]
    internal static extern bool SetupDiEnumDeviceInfo(DeviceSet set, uint index, ref DeviceInfo info);

    [DllImport(Library, ExactSpelling = true, SetLastError = true, CharSet = CharSet.Unicode)]
    internal static extern bool SetupDiGetDeviceInstanceIdW(DeviceSet set, ref DeviceInfo info, StringBuilder id, uint length, out uint required);

    [DllImport(Library, ExactSpelling = true, SetLastError = true)]
    internal static extern bool SetupDiGetDevicePropertyW(DeviceSet set, ref DeviceInfo info, in PropertyKey key,
        out uint type, [Out] byte[] buffer, uint length, out uint required, uint flags);

    [DllImport(Library, ExactSpelling = true)]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
}
