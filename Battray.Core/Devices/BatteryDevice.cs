using Battray.Providers;

namespace Battray.Devices;

public enum DeviceKind { Mouse, Keyboard, Headphone, Controller, Battery }

/// <summary>Descritor local compartilhado entre CLI e bandeja. Id nunca deve ser exibido.</summary>
public sealed record BatteryDevice(string Id, string Name, DeviceKind Kind, Guid? ContainerId, IBatteryProvider Provider);
