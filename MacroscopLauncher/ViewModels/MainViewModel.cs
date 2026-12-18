using System.Diagnostics;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MacroscopLauncher.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty, NotifyPropertyChangedFor(nameof(ButtonText)), NotifyPropertyChangedFor(nameof(StatusBrush))]
    private bool _isBusy;

    [ObservableProperty, NotifyPropertyChangedFor(nameof(StatusBrush))]
    private bool _isError;

    [ObservableProperty] private string _status = "Готов к подключению";
    [ObservableProperty] private string _hint = "";

    private CancellationTokenSource? _cts;

    public Func<string, string, Task<bool>>? Confirm { get; set; }
    public Action? OpenSettings { get; set; }
    public Action? HideToTray { get; set; }

    public string ButtonText => IsBusy ? "Отмена" : "Подключиться";

    public IBrush StatusBrush => new SolidColorBrush(Color.Parse(
        IsError ? "#F85149" : IsBusy ? "#4C8BF5" : "#3FB950"));

    public void RefreshHint()
    {
        var cfg = App.Config;
        int n = cfg.Servers.Count(s => s.Enabled && !string.IsNullOrWhiteSpace(s.Host));
        Hint = $"{n} активн. сервер(ов) · таймаут {cfg.TimeoutMs} мс";
    }

    [RelayCommand]
    private async Task ConnectOrCancelAsync()
    {
        if (IsBusy) { _cts?.Cancel(); return; }

        IsError = false;
        var cfg = App.Config;
        RefreshHint();

        if (string.IsNullOrWhiteSpace(cfg.ClientPath) || !ClientLauncher.IsPathValid(cfg.ClientPath))
        {
            Fail("Путь к клиенту не найден — откройте настройки.");
            OpenSettings?.Invoke();
            return;
        }

        var servers = cfg.Servers
            .Where(s => s.Enabled && !string.IsNullOrWhiteSpace(s.Host))
            .ToList();

        if (servers.Count == 0)
        {
            Fail("Нет включённых серверов — откройте настройки.");
            OpenSettings?.Invoke();
            return;
        }

        _cts = new CancellationTokenSource();
        IsBusy = true;

        try
        {
            var running = ClientLauncher.FindRunning(cfg.ClientPath);
            if (running.Length > 0)
            {
                bool closeIt = !cfg.AskCloseRunningClient;
                if (!closeIt)
                {
                    Status = "Клиент уже запущен — жду решения…";
                    closeIt = Confirm is not null && await Confirm(
                        "Клиент уже запущен",
                        "Закрыть текущий процесс Macroscop Client и подключиться к доступному серверу?");
                }

                if (!closeIt)
                {
                    foreach (var p in running) p.Dispose();
                    Status = "Отменено: клиент уже запущен.";
                    return;
                }
                Status = "Закрываю запущенный клиент…";
                await ClientLauncher.KillAsync(cfg, running);
            }

            ServerEntry? alive = null;
            foreach (var s in servers)
            {
                _cts.Token.ThrowIfCancellationRequested();
                Status = $"Пробую {s.Host}:{s.Port}…";

                if (await ServerProbe.IsPortOpenAsync(s.Host.Trim(), s.Port, cfg.TimeoutMs, _cts.Token))
                {
                    alive = s;
                    break;
                }

                Status = $"{s.Host}:{s.Port} недоступен → следующий…";
                await Task.Delay(150, _cts.Token);
            }

            if (alive is null)
            {
                ErrorLog.Write("Ни один сервер не доступен: " +
                               string.Join(", ", servers.Select(s => $"{s.Host}:{s.Port}")));
                Fail("Ни один из серверов Macroscop не доступен.");
                return;
            }

            Status = $"Запускаю клиент → {alive.Host}:{alive.Port}…";
            ClientLauncher.Start(cfg, alive);
            Status = $"Клиент запущен → {alive.Host}:{alive.Port}";

            if (cfg.HideToTrayAfterConnect)
            {
                await Task.Delay(700);
                HideToTray?.Invoke();
            }
        }
        catch (OperationCanceledException) { Status = "Отменено."; }
        catch (Exception ex)
        {
            ErrorLog.Write("Ошибка подключения", ex);
            Fail("Ошибка: " + ex.Message);
        }
        finally
        {
            IsBusy = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    private void Fail(string text) { IsError = true; Status = text; }
}