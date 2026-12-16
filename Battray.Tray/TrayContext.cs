using Battray.Devices;
using Battray.Providers;
using Microsoft.Win32;

namespace Battray.Tray;

internal sealed class TrayContext : ApplicationContext
{
    private readonly DeviceCatalog _catalog = new();
    private readonly Dictionary<string, NotifyIcon> _icons = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTime> _lastSuccess = new(StringComparer.OrdinalIgnoreCase);
    private readonly ContextMenuStrip _menu = new();
    private readonly ToolStripMenuItem _lastRead = new("Última consulta: --") { Enabled = false };
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 120_000 };
    private readonly System.Windows.Forms.Timer _retry = new() { Interval = 5_000 };
    private readonly Control _dispatcher = new();
    private int _remaining;
    private bool _busy, _pending, _closed;

    public TrayContext()
    {
        _menu.Items.Add(_lastRead);
        _menu.Items.Add("Atualizar agora", null, (_, _) => RefreshAll());
        var autoStart = new ToolStripMenuItem("Iniciar com o Windows") { Checked = AutoStart.IsEnabled, CheckOnClick = true };
        autoStart.CheckedChanged += (_, _) => AutoStart.Set(autoStart.Checked);
        _menu.Items.Add(autoStart);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add("Sair", null, (_, _) => ExitThread());

        _timer.Tick += (_, _) => RefreshAll();
        _retry.Tick += (_, _) => RefreshAll(true);
        _timer.Start();
        _dispatcher.CreateControl();
        SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        Show("menu", DeviceKind.Battery, null, "Battray — consultando…");
        RefreshAll();
    }

    private async void RefreshAll(bool retry = false)
    {
        if (_closed) return;
        if (_busy)
        {
            if (!retry) _pending = true;
            return;
        }
        _busy = true;
        _retry.Stop();
        if (!retry) _remaining = 12;
        try
        {
            var samples = await Task.Run(() => _catalog.Refresh(retry));
            if (_closed) return;
            Reconcile(samples);
            _lastRead.Text = $"Última consulta: {DateTime.Now:HH:mm:ss}";
            if ((_catalog.DiscoveryFailed || samples.Any(s => s.Reading is null)) && _remaining-- > 0)
                _retry.Start();
        }
        finally
        {
            _busy = false;
            if (!_closed && _pending)
            {
                _pending = false;
                RefreshAll();
            }
        }
    }
    private void Reconcile(DeviceSample[] samples)
    {
        HashSet<string> active = new(StringComparer.OrdinalIgnoreCase);
        foreach (var sample in samples)
        {
            var device = sample.Device;
            string key = device.ContainerId?.ToString() ?? device.Id;
            if (!sample.Dynamic && sample.Reading is null && !_icons.ContainsKey(key)) continue;
            active.Add(key);
            if (sample.Reading != null) _lastSuccess[key] = sample.QueriedAt;
            Show(key, device.Kind, sample.Reading, Tooltip(sample, _lastSuccess.GetValueOrDefault(key)));
        }
        if (active.Count == 0)
        {
            active.Add("menu");
            Show("menu", DeviceKind.Battery, null, "Battray — sem dispositivos disponíveis");
        }
        foreach (string id in _icons.Keys.Where(id => !active.Contains(id)).ToArray()) Remove(id);
    }

    private static string Tooltip(DeviceSample sample, DateTime last)
    {
        string value = sample.Reading switch
        {
            null => "indisponível",
            { Percent: int p } => $"{p}%",
            { Detail: string text } => text.Length > 55 ? text[..55] : text,
            _ => "sem percentual"
        };
        string status = sample.Reading?.Status switch
        {
            ChargeStatus.Discharging => " descarregando",
            ChargeStatus.Charging => " carregando",
            ChargeStatus.Full => " carga completa",
            ChargeStatus.Error => " erro de carga",
            _ => ""
        };
        string time = last == default ? "" : $"\nÚltima leitura: {last:dd/MM HH:mm:ss}";
        string suffix = $": {value}{status}{time}";
        var name = sample.Device.Name;
        int limit = 127 - suffix.Length;
        if (name.Length > limit) name = name[..(limit - 1)] + "…";
        return name + suffix;
    }

    private void Show(string id, DeviceKind kind, BatteryReading? reading, string tooltip)
    {
        if (!_icons.TryGetValue(id, out var icon))
        {
            icon = new NotifyIcon { ContextMenuStrip = _menu };
            icon.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) RefreshAll(); };
            _icons.Add(id, icon);
        }
        var old = icon.Icon;
        icon.Icon = DeviceIcons.Render(reading, kind, GlyphStyle.Parts);
        old?.Dispose();
        icon.Text = tooltip;
        icon.Visible = true;
    }

    private void Remove(string id)
    {
        var icon = _icons[id];
        icon.Visible = false;
        icon.Icon?.Dispose();
        icon.Dispose();
        _icons.Remove(id);
        _lastSuccess.Remove(id);
    }

    private void OnDisplayChanged(object? sender, EventArgs e) => RequestRefresh();

    private void OnPowerModeChanged(object? sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Resume) RequestRefresh();
    }

    private void RequestRefresh()
    {
        try { _dispatcher.BeginInvoke((Action)(() => RefreshAll())); }
        catch (InvalidOperationException) when (_closed) { }
    }

    protected override void ExitThreadCore()
    {
        _closed = true;
        SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
        SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        _timer.Dispose();
        _retry.Dispose();
        foreach (var id in _icons.Keys.ToArray()) Remove(id);
        _menu.Dispose();
        _dispatcher.Dispose();
        base.ExitThreadCore();
    }
}

/// <summary>Liga/desliga a inicialização com o Windows (HKCU\...\Run).</summary>
internal static class AutoStart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Battray";

    public static bool IsEnabled
    {
        get
        {
            using var k = Registry.CurrentUser.OpenSubKey(RunKey);
            return k?.GetValue(ValueName) is string;
        }
    }

    public static void Set(bool enabled)
    {
        using var k = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) k.SetValue(ValueName, $"\"{Environment.ProcessPath}\"");
        else k.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
