using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using MacroscopLauncher.Ui;
using MacroscopLauncher.Views;

namespace MacroscopLauncher;

public partial class App : Application
{
    public static string[] StartupArgs { get; set; } = Array.Empty<string>();
    public static AppConfig Config { get; set; } = new();
    public static bool AllowExit { get; private set; }

    private MainWindow? _main;
    private TrayIcon? _tray;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;

            Config = ConfigStore.Load();

            _main = new MainWindow();
            desktop.MainWindow = _main;
            _main.Show();

            BuildTrayIcon();

            if (ConfigStore.IsFirstRun || StartupArgs.Contains("--settings"))
                _main.OpenSettings();

            SingleInstance.Listen(msg =>
            {
                _main!.ShowNormal();
                if (msg == "settings") _main.OpenSettings();
            });

            desktop.Exit += (_, _) => { _tray?.Dispose(); SingleInstance.Release(); };
        }

        base.OnFrameworkInitializationCompleted();
    }

    private void BuildTrayIcon()
    {
        var menu = new NativeMenu();

        var open = new NativeMenuItem("Открыть");
        open.Click += (_, _) => _main?.ShowNormal();
        menu.Items.Add(open);

        var connect = new NativeMenuItem("Подключиться");
        connect.Click += (_, _) => { _main?.ShowNormal(); _main?.ConnectFromTray(); };
        menu.Items.Add(connect);

        var settings = new NativeMenuItem("Настройки");
        settings.Click += (_, _) => { _main?.ShowNormal(); _main?.OpenSettings(); };
        menu.Items.Add(settings);

        menu.Items.Add(new NativeMenuItemSeparator());

        var exit = new NativeMenuItem("Выход");
        exit.Click += (_, _) => Shutdown();
        menu.Items.Add(exit);

        _tray = new TrayIcon
        {
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://MacroscopLauncher/Assets/app.ico"))),
            ToolTipText = "Macroscop Launcher",
            Menu = menu
        };
        _tray.Clicked += (_, _) => _main?.ShowNormal();

        SetValue(TrayIcon.IconsProperty, new TrayIcons { _tray });
    }

    public static void Shutdown()
    {
        AllowExit = true;
        (Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();
    }
}