using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using MacroscopLauncher.ViewModels;

namespace MacroscopLauncher.Views;

public partial class SettingsWindow : Window
{
    private readonly SettingsViewModel _vm = new();

    public event Action<AppConfig>? Saved;

    public SettingsWindow()
    {
        InitializeComponent();
        _vm.Load(ConfigStore.Clone(App.Config));
        DataContext = _vm;

        // узкое поле пути: всегда показываем начало, хвост обрезается визуально
        _vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(SettingsViewModel.ClientPath) && !PathBox.IsFocused)
                Dispatcher.UIThread.Post(() => PathBox.CaretIndex = 0);
        };
        Loaded += (_, _) => PathBox.CaretIndex = 0;
    }

    private void Caption_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void Cancel_Click(object? sender, RoutedEventArgs e) => Close();

    private async void Browse_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Выберите файл клиента Macroscop",
                AllowMultiple = false,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Macroscop Client")
                    {
                        Patterns = OperatingSystem.IsWindows()
                            ? new[] { "MacroscopClient.exe" }
                            : new[] { "*.exe", "*" }
                    }
                }
            });

            var path = files.FirstOrDefault()?.TryGetLocalPath();
            if (!string.IsNullOrEmpty(path)) _vm.ClientPath = path;
        }
        catch (Exception ex) { ErrorLog.Write("Выбор файла", ex); }
    }

    private void Save_Click(object? sender, RoutedEventArgs e)
    {
        if (!_vm.TryBuild(out var cfg)) return;
        try
        {
            ConfigStore.Save(cfg);
            Saved?.Invoke(cfg);
            Close();
        }
        catch (Exception ex)
        {
            ErrorLog.Write("Сохранение config.json", ex);
            _vm.Error = "Не удалось сохранить конфиг: " + ex.Message;
        }
    }
}