using Battray.Devices;
using Battray.Providers;

foreach (var sample in new DeviceCatalog().Refresh())
{
    var r = sample.Reading;
    if (r is null)
    {
        Console.WriteLine($"{sample.Device.Name}: não encontrado / sem resposta");
        continue;
    }
    if (sample.Dynamic)
    {
        Console.WriteLine($"{sample.Device.Name}: {r.Percent}%");
        continue;
    }
    string status = r.Status switch
    {
        ChargeStatus.Discharging => "descarregando",
        ChargeStatus.Charging => "carregando",
        ChargeStatus.Full => "carga completa",
        ChargeStatus.Error => "erro de carga",
        _ => "status desconhecido",
    };
    string value = r.Percent is int p ? $"{p}%" : r.Detail ?? "?";
    Console.WriteLine($"{r.DeviceName}: {value} ({status})");
}
