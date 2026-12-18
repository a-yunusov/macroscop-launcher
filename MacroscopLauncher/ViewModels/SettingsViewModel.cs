using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MacroscopLauncher.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(PathTip))]
    private string _clientPath = "";
    [ObservableProperty] private string _user = "root";
    [ObservableProperty] private string _password = "";
    [ObservableProperty, NotifyPropertyChangedFor(nameof(PasswordMask))]
    private bool _showPassword;
    [ObservableProperty] private int _timeoutMs = 1500;
    [ObservableProperty] private bool _askCloseRunningClient = true;
    [ObservableProperty] private bool _hideToTrayAfterConnect = true;
    [ObservableProperty] private string _wineBinary = "wine";
    [ObservableProperty] private string _winePrefix = "";
    [ObservableProperty] private string? _error;
    [ObservableProperty] private bool _isChecking;

    public ObservableCollection<ServerEntry> Servers { get; } = new();
    public bool IsLinux => !OperatingSystem.IsWindows();
    public char PasswordMask => ShowPassword ? '\0' : '●';
    public string PathTip => string.IsNullOrWhiteSpace(ClientPath)
    ? "Файл клиента не выбран"
    : ClientPath;

    public void Load(AppConfig cfg)
    {
        ClientPath = cfg.ClientPath;
        User = cfg.User;
        Password = cfg.Password;
        TimeoutMs = cfg.TimeoutMs;
        AskCloseRunningClient = cfg.AskCloseRunningClient;
        HideToTrayAfterConnect = cfg.HideToTrayAfterConnect;
        WineBinary = cfg.WineBinary;
        WinePrefix = cfg.WinePrefix;

        Servers.Clear();
        foreach (var s in cfg.Servers)
            Servers.Add(new ServerEntry { Host = s.Host, Port = s.Port, Enabled = s.Enabled });
    }

    public bool TryBuild(out AppConfig cfg)
    {
        cfg = ConfigStore.Clone(App.Config);
        Error = null;

        var path = ClientPath.Trim();
        if (string.IsNullOrWhiteSpace(path) || !ClientLauncher.IsPathValid(path))
        { Error = "Укажите существующий файл клиента или команду запуска (flatpak run …)."; return false; }

        var list = Servers.Where(s => !string.IsNullOrWhiteSpace(s.Host)).ToList();
        if (list.Count == 0) { Error = "Добавьте хотя бы один сервер."; return false; }
        if (!list.Any(s => s.Enabled)) { Error = "Включите хотя бы один сервер."; return false; }
        if (list.Any(s => s.Port is < 1 or > 65535)) { Error = "Порт должен быть в диапазоне 1–65535."; return false; }

        cfg.ClientPath = ClientPath.Trim();
        cfg.User = User.Trim();
        cfg.Password = Password;
        cfg.TimeoutMs = Math.Clamp(TimeoutMs, 200, 15000);
        cfg.AskCloseRunningClient = AskCloseRunningClient;
        cfg.HideToTrayAfterConnect = HideToTrayAfterConnect;
        cfg.WineBinary = string.IsNullOrWhiteSpace(WineBinary) ? "wine" : WineBinary.Trim();
        cfg.WinePrefix = WinePrefix.Trim();
        cfg.Servers = list.Select(s => new ServerEntry
        {
            Host = s.Host.Trim(),
            Port = s.Port,
            Enabled = s.Enabled
        }).ToList();

        return true;
    }

    [RelayCommand] private void AddServer() => Servers.Add(new ServerEntry { Port = 8080 });

    [RelayCommand]
    private void RemoveServer(ServerEntry? s) { if (s is not null) Servers.Remove(s); }

    [RelayCommand]
    private void MoveUp(ServerEntry? s)
    {
        if (s is null) return;
        int i = Servers.IndexOf(s);
        if (i > 0) Servers.Move(i, i - 1);
    }

    [RelayCommand]
    private void MoveDown(ServerEntry? s)
    {
        if (s is null) return;
        int i = Servers.IndexOf(s);
        if (i >= 0 && i < Servers.Count - 1) Servers.Move(i, i + 1);
    }

    [RelayCommand]
    private void Detect()
    {
        var found = ClientLauncher.DetectClientPath();
        if (found is null) Error = "Автопоиск не нашёл клиент — выберите файл вручную.";
        else { ClientPath = found; Error = null; }
    }

    [RelayCommand]
    private async Task CheckAllAsync()
    {
        if (IsChecking) return;
        IsChecking = true;
        Error = null;
        try
        {
            var targets = Servers.Where(s => !string.IsNullOrWhiteSpace(s.Host)).ToList();
            foreach (var s in targets) s.State = ProbeState.Checking;

            await Task.WhenAll(targets.Select(async s =>
            {
                bool ok = await ServerProbe.IsPortOpenAsync(s.Host.Trim(), s.Port,
                    Math.Clamp(TimeoutMs, 200, 15000), CancellationToken.None);
                s.State = ok ? ProbeState.Ok : ProbeState.Fail;
            }));
        }
        catch (Exception ex) { ErrorLog.Write("Проверка связи", ex); Error = ex.Message; }
        finally { IsChecking = false; }
    }
}