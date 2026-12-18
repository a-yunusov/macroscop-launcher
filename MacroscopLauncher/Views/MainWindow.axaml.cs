using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using MacroscopLauncher.ViewModels;

namespace MacroscopLauncher.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm = new();

    public MainWindow()
    {
        InitializeComponent();
        _vm.Confirm = (title, text) => ConfirmWindow.ShowAsync(this, title, text,
            "Закрыть и подключиться", "Отмена");
        _vm.OpenSettings = OpenSettings;
        _vm.HideToTray = Hide;
        _vm.RefreshHint();
        DataContext = _vm;
    }

    private void Caption_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e);
    }

    private void Minimize_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Hide_Click(object? sender, RoutedEventArgs e) => Hide();
    private void Settings_Click(object? sender, RoutedEventArgs e) => OpenSettings();

    public void ConnectFromTray() => _vm.ConnectOrCancelCommand.Execute(null);

    public void OpenSettings()
    {
        var win = new SettingsWindow();
        win.Saved += cfg =>
        {
            App.Config = cfg;
            _vm.RefreshHint();
        };
        win.ShowDialog(this);
    }

    public void ShowNormal()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
        Topmost = true;
        Topmost = false;
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (!App.AllowExit) { e.Cancel = true; Hide(); }
        base.OnClosing(e);
    }
}